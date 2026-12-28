#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace DotVfxLab.Editor
{
    internal static class ArenaCreator
    {
        const string Folder = "Assets/DotVfxLab";
        [MenuItem("Tools/Dot VFX Lab/Create New Arena")]
        static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "Exit Play Mode first.", "OK"); return;
            }
            // No pipeline mutation, no template/project creation, don't touch an existing scene.
            if (GraphicsSettings.currentRenderPipeline == null ||
                !GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("UniversalRenderPipeline"))
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "Use a Unity URP 3D project first; this tool does not change the render pipeline.", "OK");
                return;
            }
            var fx = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Shaders/DotEnergy.shader");
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "/Data/LabCatalog.json");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (fx == null || data == null || lit == null)
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "Missing catalog or shader. Import the complete Assets/DotVfxLab folder.", "OK");
                return;
            }
            try { LabCatalog.Parse(data.text); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Catalog error", e.Message, "OK"); return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(Folder + "/Generated"))
                AssetDatabase.CreateFolder(Folder, "Generated");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Lab camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.105f, 0.15f);
            camera.allowHDR = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            cameraObject.transform.position = new Vector3(7.4f, 6.45f, -6.55f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.15f, 1.75f));

            var lightObject = new GameObject("Key - warm");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.78f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.52f, 0.62f);

            var host = new GameObject("Dot VFX Lab");
            var lab = host.AddComponent<VfxLab>();
            lab.Configure(camera, fx, lit, data);
            EditorUtility.SetDirty(lab);
            string scenePath = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/VfxLabArena.unity");
            if (!EditorSceneManager.SaveScene(scene, scenePath))
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "New arena could not be saved. Check the Console; existing scenes were not overwritten.", "OK");
                return;
            }
            Selection.activeGameObject = host;
            LabWindow.Open();
        }
    }

    // Utility panel lives in the Editor, not the runtime game layer; UI Toolkit needs no runtime UI prefabs.
    internal sealed class LabWindow : EditorWindow
    {
        Label status, hp, perf, subtitle;
        VisualElement body;
        DropdownField spell, mastery, casterRoot, stress, view;
        EnumField quality;
        Slider speed;
        SliderInt scrub;
        IntegerField seed;
        FloatField dummyX, dummyZ;
        Toggle realm, showFx;
        Button play;
        VfxLab lab;
        bool populated;
        static readonly List<string> Roots = new List<string> { "Kim", "Moc", "Thuy", "Hoa", "Tho", "Loi" };
        static readonly List<string> Stresses = new List<string> { "1", "4", "8", "16" };
        static readonly List<string> Views = new List<string> { "Chéo", "Cao", "Ngang" };

        [MenuItem("Tools/Dot VFX Lab/Controls")]
        public static void Open()
        {
            var window = GetWindow<LabWindow>("VFX Lab");
            window.minSize = new Vector2(350f, 520f);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.backgroundColor = new Color(0.10f, 0.13f, 0.17f);
            root.style.paddingTop = 12; root.style.paddingBottom = 12;
            root.style.paddingLeft = 12; root.style.paddingRight = 12;

            var heading = new Label("DOT / TRẬN ĐÀI VFX");
            heading.style.color = new Color(0.91f, 0.79f, 0.51f);
            heading.style.fontSize = 18; heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            root.Add(heading);
            subtitle = new Label("PROCEDURAL LAB  •  60 ticks/s");
            subtitle.style.color = new Color(0.56f, 0.75f, 0.80f);
            subtitle.style.marginBottom = 10; root.Add(subtitle);
            status = new Label("Open the generated arena and enter Play Mode.");
            status.style.whiteSpace = WhiteSpace.Normal; root.Add(status);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1f;
            root.Add(scroll);
            body = new VisualElement();
            body.style.marginTop = 10;
            scroll.Add(body);

            spell = new DropdownField("Công pháp", new List<string> { "—" }, 0);
            mastery = new DropdownField("Thông thạo", new List<string> { "Sơ thành", "Bán thành", "Đại thành" }, 0);
            casterRoot = new DropdownField("Linh căn", Roots, 0);
            realm = new Toggle("Luyện Khí trở lên");
            spell.RegisterValueChangedCallback(e => { if (lab != null) lab.SetSpell(spell.index); });
            mastery.RegisterValueChangedCallback(e => { if (lab != null) lab.SetRank(mastery.index); });
            casterRoot.RegisterValueChangedCallback(e => { if (lab != null) lab.SetRoot(e.newValue); });
            realm.RegisterValueChangedCallback(e => { if (lab != null) lab.SetRealm(e.newValue); });
            body.Add(spell); body.Add(mastery); body.Add(casterRoot); body.Add(realm);

            var row = Row();
            play = new Button(() => { if (lab != null) lab.PlayPause(); }) { text = "Play" };
            row.Add(play);
            row.Add(new Button(() => { if (lab != null) lab.ResetPreview(); }) { text = "Reset" });
            row.Add(new Button(() => { if (lab != null) lab.Step(-1); }) { text = "−1t" });
            row.Add(new Button(() => { if (lab != null) lab.Step(1); }) { text = "+1t" });
            body.Add(row);
            scrub = new SliderInt("Tick", 0, 1) { showInputField = true };
            speed = new Slider("Tốc độ x", 0.25f, 2f) { showInputField = true };
            scrub.RegisterValueChangedCallback(e => { if (lab != null) lab.Seek(e.newValue); });
            speed.RegisterValueChangedCallback(e => { if (lab != null) lab.SetSpeed(e.newValue); });
            body.Add(scrub); body.Add(speed);
            hp = new Label("—"); hp.style.whiteSpace = WhiteSpace.Normal;
            hp.style.marginTop = 7; hp.style.color = new Color(0.79f, 0.86f, 0.83f); body.Add(hp);

            AddSection(body, "TARGET / CAMERA");
            dummyX = new FloatField("Dummy lệch X (m)");
            dummyZ = new FloatField("Dummy lệch Z (m)");
            dummyX.RegisterValueChangedCallback(e => { if (lab != null) lab.SetDummy(e.newValue, lab.DummyZ); });
            dummyZ.RegisterValueChangedCallback(e => { if (lab != null) lab.SetDummy(lab.DummyX, e.newValue); });
            body.Add(dummyX); body.Add(dummyZ);
            body.Add(new Button(() => { if (lab != null) lab.SetDummy(0f, 0f); }) { text = "Dummy về tâm" });
            view = new DropdownField("Góc camera", Views, 0);
            view.RegisterValueChangedCallback(e => { if (lab != null) lab.SetView(view.index); });
            body.Add(view);

            AddSection(body, "STRESS / BUDGET");
            quality = new EnumField("Chi tiết", DetailTier.High);
            stress = new DropdownField("Lượt FX đồng thời", Stresses, 0);
            seed = new IntegerField("Seed");
            showFx = new Toggle("Vẽ FX (tắt để lấy baseline)");
            quality.RegisterValueChangedCallback(e => { if (lab != null) lab.SetTier((DetailTier)e.newValue); });
            stress.RegisterValueChangedCallback(e => { if (lab != null && int.TryParse(e.newValue, out int n)) lab.SetStress(n); });
            seed.RegisterValueChangedCallback(e => { if (lab != null) lab.SetSeed(e.newValue); });
            showFx.RegisterValueChangedCallback(e => { if (lab != null) lab.SetShowFx(e.newValue); });
            body.Add(quality); body.Add(stress); body.Add(seed); body.Add(showFx);
            perf = new Label("—"); perf.style.whiteSpace = WhiteSpace.Normal; perf.style.marginTop = 7;
            body.Add(perf);
            var note = new Label("Đây là máy thử timeline, không phải game HUD. Xem Profiler/Frame Debugger để đo CPU/GPU thật.");
            note.style.color = new Color(0.59f, 0.67f, 0.72f); note.style.whiteSpace = WhiteSpace.Normal; note.style.marginTop = 9;
            body.Add(note);

            populated = false;
            root.schedule.Execute(Refresh).Every(80);
            Refresh();
        }

        static VisualElement Row()
        {
            var item = new VisualElement();
            item.style.flexDirection = FlexDirection.Row;
            item.style.marginTop = 7; item.style.marginBottom = 5;
            return item;
        }

        static void AddSection(VisualElement parent, string title)
        {
            var l = new Label(title);
            l.style.color = new Color(0.70f, 0.82f, 0.87f);
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.marginTop = 12; l.style.marginBottom = 4;
            parent.Add(l);
        }

        void Refresh()
        {
            if (body == null) return;
            if (!EditorApplication.isPlaying)
            {
                lab = null; populated = false;
                status.text = "Mở scene vừa tạo và bấm Play trong Unity.";
                body.SetEnabled(false); return;
            }

            if (lab == null) lab = UnityEngine.Object.FindFirstObjectByType<VfxLab>();
            if (lab == null || !lab.Ready)
            {
                status.text = lab == null ? "Arena không có VfxLab." : "Setup lỗi: " + lab.SetupError;
                body.SetEnabled(false); return;
            }

            body.SetEnabled(true);
            if (!populated)
            {
                var choices = new List<string>();
                foreach (var s in lab.Catalog.spells) choices.Add(s.id + " / " + s.name);
                spell.choices = choices; populated = true;
            }
            spell.SetValueWithoutNotify(spell.choices[lab.SpellIndex]);
            mastery.SetValueWithoutNotify(lab.Spell.masteries[lab.RankIndex].name);
            casterRoot.SetValueWithoutNotify(lab.Root); realm.SetValueWithoutNotify(lab.LuyenKhi);
            scrub.highValue = lab.Duration; scrub.SetValueWithoutNotify(lab.Tick);
            speed.SetValueWithoutNotify(lab.Speed); dummyX.SetValueWithoutNotify(lab.DummyX); dummyZ.SetValueWithoutNotify(lab.DummyZ);
            view.SetValueWithoutNotify(Views[lab.ViewMode]); quality.SetValueWithoutNotify(lab.Tier);
            stress.SetValueWithoutNotify(lab.Stress.ToString()); seed.SetValueWithoutNotify(lab.Seed);
            showFx.SetValueWithoutNotify(lab.ShowFx);
            play.text = lab.Playing ? "Pause" : "Play";
            status.text = lab.Eligible
                ? "READY • chiêu yêu cầu " + lab.Spell.requiredRoot + " / " + lab.Spell.minRealm
                : "BLOCKED • sai linh căn hoặc cảnh giới. Không thi triển.";
            status.style.color = lab.Eligible ? new Color(0.62f, 0.88f, 0.76f) : new Color(1f, 0.63f, 0.35f);
            hp.text = $"DUMMY HP {lab.Result.HP}/{lab.Catalog.startingHP} | TRÚNG {lab.Result.Applied} / TRƯỢT {lab.Result.Missed}\n" +
                $"{lab.Spell.energy}: {lab.RemainingEnergy}/{lab.Catalog.startingEnergy} | t={lab.Tick}/{lab.Duration}";
            bool failed = lab.WarningDrop > 0 || lab.CoreDrop > 0;
            perf.text = $"WARNING {lab.WarningVertices}/{VfxLab.WarningBudget} v | bỏ {lab.WarningDrop}\n" +
                $"CORE {lab.CoreVertices}/{VfxLab.CoreBudget} v | bỏ {lab.CoreDrop}\n" +
                $"DETAIL {lab.DetailVertices}/{lab.DetailBudget} v | bỏ {lab.DetailDrop}\n" +
                (failed ? "FAIL — WARNING/CORE bị cắt" : "Budget buffer: không cắt warning/core");
            perf.style.color = failed ? new Color(1f, 0.51f, 0.37f) : new Color(0.75f, 0.86f, 0.77f);
        }
    }
}
#endif
