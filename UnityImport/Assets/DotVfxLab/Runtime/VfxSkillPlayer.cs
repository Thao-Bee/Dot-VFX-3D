using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DotVfxLab
{
    /// <summary>
    /// Reusable single-cast VFX source for a generated prefab or a game test scene.
    /// SampleAt uses the source data and explicit tick/seed. It never applies damage or spends resources.
    /// Reuse instances; for dense multiplayer, use spatially pooled/shared batches instead of one per actor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VfxSkillPlayer : MonoBehaviour
    {
        [SerializeField] Shader energyShader;
        [SerializeField] TextAsset catalogFile;
        [SerializeField] string spellId = "TCL";
        [SerializeField, Range(0, 2)] int masteryIndex;
        [SerializeField] DetailTier detailTier = DetailTier.High;
        [SerializeField] bool autoPlayOnEnable;
        [SerializeField] bool drawWarning = true;
        [SerializeField] int seed = 31415;
        [SerializeField] Camera targetCamera;

        VfxMeshBatch warning, core, details;
        Material alphaMaterial, additiveMaterial;
        LabCatalog catalog;
        Spell spell;
        Mastery mastery;
        int tick = -1;
        double accumulator;
        bool playing;
        bool hasFrame;
        bool ready;
        Vector3 lastCameraForward;

        public int DurationTicks => mastery?.durationTicks ?? 0;
        public int WarningDrops => warning?.Dropped ?? 0;
        public int CoreDrops => core?.Dropped ?? 0;
        public bool Ready => ready;

        public void Configure(Shader shader, TextAsset data, string id, int rank, bool autoPlay)
        {
            // Set serialized data on an uninstantiated prefab only.
            energyShader = shader; catalogFile = data; spellId = id;
            masteryIndex = Mathf.Clamp(rank, 0, 2); autoPlayOnEnable = autoPlay;
        }

        void Awake()
        {
            try
            {
                if (energyShader == null || !energyShader.isSupported || catalogFile == null)
                    throw new InvalidOperationException("Missing VFX shader/catalog or unsupported render pipeline.");
                catalog = LabCatalog.Parse(catalogFile.text);
                foreach (var item in catalog.spells)
                    if (item.id == spellId) { spell = item; break; }
                if (spell == null) throw new InvalidOperationException("Unknown spell ID: " + spellId);
                mastery = spell.masteries[Mathf.Clamp(masteryIndex, 0, 2)];
                alphaMaterial = new Material(energyShader) { name = "Cast warning", renderQueue = 3000 };
                alphaMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                additiveMaterial = new Material(energyShader) { name = "Cast energy", renderQueue = 3001 };
                additiveMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
                warning = new VfxMeshBatch("Warning", transform, alphaMaterial, 1024);
                core = new VfxMeshBatch("Core", transform, additiveMaterial, 2048);
                details = new VfxMeshBatch("Details", transform, additiveMaterial, 4096);
                ready = true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[Dot VFX Skill] " + ex.Message, this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            if (ready && autoPlayOnEnable) Play(seed);
        }

        void OnDisable()
        {
            playing = false; hasFrame = false; tick = -1;
            Clear();
        }

        public void Play(int castSeed)
        {
            if (!ready) return;
            seed = castSeed; tick = 0; accumulator = 0; playing = true; hasFrame = true;
            Draw();
        }

        public void SampleAt(int simulationTick, int castSeed)
        {
            if (!ready) return;
            playing = false; accumulator = 0; seed = castSeed;
            tick = Mathf.Clamp(simulationTick, 0, DurationTicks);
            hasFrame = true; Draw();
        }

        public void SetQuality(DetailTier tier)
        {
            detailTier = tier;
            if (ready && hasFrame) Draw();
        }

        public void Cancel()
        {
            playing = false; tick = -1; hasFrame = false;
            Clear();
        }

        void Update()
        {
            if (!ready || !playing) return;
            accumulator += Time.unscaledDeltaTime * LabCatalog.TickRate;
            int steps = (int)accumulator;
            if (steps <= 0) return;
            accumulator -= steps;
            tick = Mathf.Min(DurationTicks, tick + steps);
            if (tick >= DurationTicks) playing = false;
            Draw();
        }

        Camera CameraForEffect() => targetCamera != null ? targetCamera : Camera.main;

        Vector3 LocalCameraDirection()
        {
            var cam = CameraForEffect();
            return cam != null ? transform.InverseTransformDirection(cam.transform.forward).normalized : Vector3.forward;
        }

        // Keep billboard ribbons oriented while inspecting a paused sampled frame.
        void LateUpdate()
        {
            if (!ready || !hasFrame || tick >= DurationTicks) return;
            Vector3 direction = LocalCameraDirection();
            if ((direction - lastCameraForward).sqrMagnitude > 0.00001f) Draw();
        }

        void Clear()
        {
            if (!ready) return;
            warning.Begin(1024); warning.Flush();
            core.Begin(2048); core.Flush();
            details.Begin(4096); details.Flush();
        }

        void Draw()
        {
            lastCameraForward = LocalCameraDirection();
            warning.Begin(1024); core.Begin(2048);
            details.Begin(detailTier == DetailTier.Low ? 768 : detailTier == DetailTier.Medium ? 2048 : 4096);
            if (tick >= 0 && tick < DurationTicks)
            {
                Color color = VfxRecipes.ElementColor(spell.requiredRoot);
                for (int i = 0; i < mastery.hits.Length; i++)
                {
                    var hit = mastery.hits[i];
                    if (drawWarning) VfxRecipes.Warning(warning, hit, catalog.aimDistance, tick, Vector3.zero, color);
                    VfxRecipes.Energy(core, details, hit, catalog.aimDistance, tick, unchecked(seed + i * 1999),
                        Vector3.zero, lastCameraForward, detailTier);
                }
            }
            warning.Flush(); core.Flush(); details.Flush();
        }

        void OnDestroy()
        {
            warning?.Dispose(); core?.Dispose(); details?.Dispose();
            if (alphaMaterial != null) Destroy(alphaMaterial);
            if (additiveMaterial != null) Destroy(additiveMaterial);
        }
    }
}
