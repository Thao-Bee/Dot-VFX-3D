using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DotVfxLab
{
    [DisallowMultipleComponent]
    public sealed class VfxLab : MonoBehaviour
    {
        [SerializeField] Camera labCamera;
        [SerializeField] Shader energyShader;
        [SerializeField] Shader litShader;
        [SerializeField] TextAsset catalogFile;

        public LabCatalog Catalog { get; private set; }
        public string SetupError { get; private set; }
        public bool Ready => Catalog != null && warning != null && caster != null && string.IsNullOrEmpty(SetupError);
        public int SpellIndex { get; private set; } = 1;
        public int RankIndex { get; private set; } = 0;
        public int Tick { get; private set; }
        public DetailTier Tier { get; private set; } = DetailTier.High;
        public int Seed { get; private set; } = 31415;
        public int Stress { get; private set; } = 1;
        public float Speed { get; private set; } = 1f;
        public float DummyX { get; private set; }
        public float DummyZ { get; private set; }
        public int ViewMode { get; private set; }
        public bool Playing { get; private set; }
        public bool HasCast { get; private set; }
        public bool ShowFx { get; private set; } = true;
        public string Root { get; private set; } = "Kim";
        public bool LuyenKhi { get; private set; } = true;

        public Spell Spell => Catalog.spells[SpellIndex];
        public Mastery Mastery => Spell.masteries[RankIndex];
        public bool Eligible => Ready && LabCatalog.Eligible(Spell, Root, LuyenKhi);
        public int Duration => Ready ? Mastery.durationTicks : 1;
        public int RemainingEnergy => Ready ? Catalog.startingEnergy - (HasCast ? Mastery.cost : 0) : 0;
        public HitResult Result { get; private set; }
        public int WarningVertices => warning?.Count ?? 0;
        public int CoreVertices => core?.Count ?? 0;
        public int DetailVertices => detail?.Count ?? 0;
        public int WarningDrop => warning?.Dropped ?? 0;
        public int CoreDrop => core?.Dropped ?? 0;
        public int DetailDrop => detail?.Dropped ?? 0;
        public int DetailBudget => Tier == DetailTier.Low ? 6144 : Tier == DetailTier.Medium ? 16384 : 32768;
        public const int WarningBudget = 12288;
        public const int CoreBudget = 24576;

        Transform stage;
        LabPuppet caster, dummy;
        VfxMeshBatch warning, core, detail;
        readonly List<Material> materials = new List<Material>();
        Mesh gridMesh;
        bool needsRender = true;
        double fractionalTicks;

        // Used by owner-invoked scene generator only. References are serialized into the new scene.
        public void Configure(Camera camera, Shader fx, Shader lit, TextAsset catalog)
        {
            labCamera = camera; energyShader = fx; litShader = lit; catalogFile = catalog;
        }

        void Awake()
        {
            try
            {
                if (labCamera == null || energyShader == null || litShader == null || catalogFile == null)
                    throw new InvalidOperationException("Generate an arena via Tools > Dot VFX Lab > Create New Arena.");
                if (!energyShader.isSupported || !litShader.isSupported)
                    throw new InvalidOperationException("Shader unsupported. Use the matching URP 3D project and GPU.");
                Catalog = LabCatalog.Parse(catalogFile.text);
                SpellIndex = Mathf.Min(SpellIndex, Catalog.spells.Length - 1);
                Root = Spell.requiredRoot == "Any" ? "Kim" : Spell.requiredRoot;
                stage = new GameObject("Generated Lab Stage").transform;
                stage.SetParent(transform, false);
                var fxAlpha = MakeFx("Telegraph", BlendMode.OneMinusSrcAlpha, 3000);
                var fxCore = MakeFx("Core", BlendMode.One, 3001);
                var fxDetails = MakeFx("Details", BlendMode.One, 3002);
                warning = new VfxMeshBatch("Warning batch", stage, fxAlpha, WarningBudget);
                core = new VfxMeshBatch("Core batch", stage, fxCore, CoreBudget);
                detail = new VfxMeshBatch("Details batch", stage, fxDetails, 32768);
                BuildStage();
                var armor = MakeLit("Caster armor", new Color(0.16f, 0.22f, 0.29f), 0.23f);
                var joint = MakeLit("Joints", new Color(0.37f, 0.42f, 0.45f), 0.20f);
                caster = new LabPuppet("Caster puppet", stage, armor, joint, MakeLit("Root marker", VfxRecipes.ElementColor(Spell.requiredRoot), 0.25f), false);
                dummy = new LabPuppet("Target puppet", stage, MakeLit("Target armor", new Color(0.38f, 0.30f, 0.26f), 0.05f),
                    joint, MakeLit("Target vitality", new Color(0.21f, 0.65f, 0.51f), 0.10f), true);
                ResetPreview();
            }
            catch (Exception e)
            {
                SetupError = e.Message;
                Debug.LogError("[Dot VFX Lab] " + e.Message, this);
            }
        }

        Material MakeFx(string title, BlendMode dst, int queue)
        {
            var m = new Material(energyShader) { name = title, renderQueue = queue };
            m.SetFloat("_DstBlend", (float)dst);
            materials.Add(m); return m;
        }

        Material MakeLit(string title, Color color, float metallic)
        {
            var m = new Material(litShader) { name = title };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", 0.24f);
            materials.Add(m); return m;
        }

        void BuildStage()
        {
            var stone = MakeLit("Dark slate plane", new Color(0.17f, 0.21f, 0.25f), 0f);
            var grid = MakeLit("Meter guide", new Color(0.29f, 0.35f, 0.38f), 0f);
            var pillar = MakeLit("Stone boundary", new Color(0.25f, 0.30f, 0.36f), 0.10f);
            var gold = MakeLit("Boundary cap", new Color(0.34f, 0.28f, 0.19f), 0.35f);
            LabPuppet.Shape("Stone floor", PrimitiveType.Cube, stage, new Vector3(0f, -0.16f, 0f), new Vector3(52f, 0.3f, 52f), stone);
            // Build a single static grid mesh, not a material/renderer per grid line.
            var positions = new List<Vector3>();
            var indices = new List<int>();
            var normals = new List<Vector3>();
            for (int k = -24; k <= 24; k++)
            {
                float half = k % 5 == 0 ? 0.028f : 0.012f;
                GridQuad(positions, normals, indices, k - half, -24f, k + half, 24f);
                GridQuad(positions, normals, indices, -24f, k - half, 24f, k + half);
            }
            gridMesh = new Mesh { name = "Meter grid" };
            gridMesh.SetVertices(positions); gridMesh.SetNormals(normals); gridMesh.SetTriangles(indices, 0, true);
            var gridObj = new GameObject("Meter grid");
            gridObj.transform.SetParent(stage, false);
            gridObj.AddComponent<MeshFilter>().sharedMesh = gridMesh;
            var r = gridObj.AddComponent<MeshRenderer>();
            r.sharedMaterial = grid;
            r.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 22f;
                float z = (i < 2 ? -1f : 1f) * 22f;
                LabPuppet.Shape("Boundary plinth", PrimitiveType.Cube, stage, new Vector3(x, 0.30f, z),
                    new Vector3(1.4f, 0.6f, 1.4f), pillar);
                LabPuppet.Shape("Boundary finial", PrimitiveType.Cube, stage, new Vector3(x, 0.76f, z),
                    new Vector3(0.65f, 0.32f, 0.65f), gold);
            }
        }

        static void GridQuad(List<Vector3> v, List<Vector3> n, List<int> i, float x0, float z0, float x1, float z1)
        {
            int a = v.Count;
            const float y = 0.005f;
            v.Add(new Vector3(x0, y, z0)); v.Add(new Vector3(x0, y, z1));
            v.Add(new Vector3(x1, y, z0)); v.Add(new Vector3(x1, y, z1));
            n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up);
            i.Add(a); i.Add(a + 1); i.Add(a + 2); i.Add(a + 2); i.Add(a + 1); i.Add(a + 3);
        }

        Vector3 DummyPosition => new Vector3(DummyX, 0f, Catalog.aimDistance + DummyZ);

        void Update()
        {
            if (!Ready || !Playing) return;
            fractionalTicks += Time.unscaledDeltaTime * Speed * LabCatalog.TickRate;
            int advance = (int)fractionalTicks;
            if (advance <= 0) return;
            fractionalTicks -= advance;
            Tick = Mathf.Min(Duration, Tick + advance);
            if (Tick >= Duration) { Playing = false; fractionalTicks = 0; }
            needsRender = true;
        }

        void LateUpdate()
        {
            if (!Ready || !needsRender) return;
            needsRender = false;
            RefreshFrame();
        }

        void RefreshFrame()
        {
            // Reconstruct the selected frame instead of integrating FX or damage state frame-by-frame.
            Result = HasCast ? LabCombat.AtTick(Catalog, Mastery, Tick, DummyPosition)
                : new HitResult(Catalog.startingHP, 0, 0, -1000);
            caster.SetTrim(VfxRecipes.ElementColor(Spell.requiredRoot));
            caster.CasterPose(Mastery, Tick, HasCast, Spell.technique == "Sword");
            dummy.DummyPose(DummyPosition, Tick, Result, Catalog.startingHP);
            SetCamera();
            warning.Begin(WarningBudget); core.Begin(CoreBudget); detail.Begin(DetailBudget);
            if (HasCast && ShowFx && Tick < Duration)
            {
                Vector3 forward = labCamera.transform.forward;
                Color element = VfxRecipes.ElementColor(Spell.requiredRoot);
                // All promised warnings first, then energy. Quality never modifies core, radius or timing.
                for (int cast = 0; cast < Stress; cast++)
                {
                    Vector3 offset = CastOrigin(cast);
                    foreach (var beat in Mastery.hits)
                        VfxRecipes.Warning(warning, beat, Catalog.aimDistance, Tick, offset, element);
                }
                for (int cast = 0; cast < Stress; cast++)
                {
                    Vector3 offset = CastOrigin(cast);
                    for (int h = 0; h < Mastery.hits.Length; h++)
                        VfxRecipes.Energy(core, detail, Mastery.hits[h], Catalog.aimDistance, Tick,
                            unchecked(Seed + cast * 727 + h * 1999), offset, forward, Tier);
                }
            }
            warning.Flush(); core.Flush(); detail.Flush();
        }

        static Vector3 CastOrigin(int i)
        {
            if (i == 0) return Vector3.zero;
            // Two rings around the hero; many effects visible without duplicating all puppet GameObjects.
            int slot = i - 1;
            float radius = slot < 6 ? 6.0f : 12.0f;
            float angle = slot < 6 ? (slot * 60f + 30f) : ((slot - 6) * 40f + 10f);
            angle *= Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
        }

        void SetCamera()
        {
            Vector3 look = new Vector3(0f, Stress > 1 ? 1.4f : 1.15f, 1.75f);
            float zoom = Stress == 1 ? 1f : Stress <= 4 ? 1.60f : Stress <= 8 ? 2.15f : 2.70f;
            Vector3 basePos = ViewMode == 1 ? new Vector3(0.1f, 13f, -4f) :
                ViewMode == 2 ? new Vector3(-10f, 4.3f, 3f) : new Vector3(7.4f, 5.3f, -8.3f);
            labCamera.transform.position = transform.TransformPoint(look + basePos * zoom);
            labCamera.transform.LookAt(transform.TransformPoint(look));
            labCamera.fieldOfView = Stress > 1 ? 51f : 44f;
        }

        public void ResetPreview()
        {
            Tick = 0; Playing = false; HasCast = false; fractionalTicks = 0;
            needsRender = true;
        }

        public void SetSpell(int index)
        {
            if (!Ready) return;
            SpellIndex = Mathf.Clamp(index, 0, Catalog.spells.Length - 1);
            Root = Spell.requiredRoot == "Any" ? "Kim" : Spell.requiredRoot;
            LuyenKhi = Spell.minRealm != "Pham";
            ResetPreview();
        }

        public void SetRank(int index) { RankIndex = Mathf.Clamp(index, 0, 2); ResetPreview(); }
        public void SetRoot(string root) { Root = root; ResetPreview(); }
        public void SetRealm(bool luyenKhi) { LuyenKhi = luyenKhi; ResetPreview(); }
        public void SetSeed(int seed) { Seed = seed; needsRender = true; }
        public void SetTier(DetailTier tier) { Tier = tier; needsRender = true; }
        public void SetStress(int count) { Stress = Mathf.Clamp(count, 1, 16); needsRender = true; }
        public void SetSpeed(float speed) { Speed = Mathf.Clamp(speed, 0.25f, 2f); }
        public void SetDummy(float x, float z) { DummyX = Mathf.Clamp(x, -5f, 5f); DummyZ = Mathf.Clamp(z, -5f, 5f); needsRender = true; }
        public void SetView(int mode) { ViewMode = Mathf.Clamp(mode, 0, 2); needsRender = true; }
        public void SetShowFx(bool show) { ShowFx = show; needsRender = true; }

        public void Seek(int tick)
        {
            if (!Eligible) { ResetPreview(); return; }
            Playing = false; fractionalTicks = 0; HasCast = true;
            Tick = Mathf.Clamp(tick, 0, Duration); needsRender = true;
        }

        public void Step(int delta) => Seek(Tick + delta);

        public void PlayPause()
        {
            if (!Eligible) { ResetPreview(); return; }
            if (Playing) { Playing = false; return; }
            if (!HasCast || Tick >= Duration) Seek(0);
            Playing = true;
        }

        void OnDestroy()
        {
            warning?.Dispose(); core?.Dispose(); detail?.Dispose();
            if (gridMesh != null) Destroy(gridMesh);
            foreach (var m in materials) if (m != null) Destroy(m);
            if (stage != null) Destroy(stage.gameObject);
        }
    }
}
