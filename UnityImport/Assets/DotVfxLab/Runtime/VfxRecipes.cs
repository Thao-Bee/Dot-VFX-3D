using UnityEngine;

namespace DotVfxLab
{
    internal static class VfxRecipes
    {
        static readonly Color Gold = new Color(0.92f, 0.61f, 0.16f, 1f);
        static readonly Color GoldCore = new Color(1.45f, 1.25f, 0.75f, 1f);
        static readonly Color Red = new Color(1.0f, 0.13f, 0.045f, 1f);
        static readonly Color FlameCore = new Color(1.65f, 0.82f, 0.19f, 1f);
        static readonly Color Violet = new Color(0.42f, 0.19f, 1.0f, 1f);
        static readonly Color LightningCore = new Color(0.97f, 0.92f, 1.5f, 1f);
        static readonly Color Sand = new Color(0.67f, 0.52f, 0.34f, 1f);
        static readonly Color SandCore = new Color(0.91f, 0.80f, 0.63f, 1f);

        static Color Fade(Color c, float alpha)
        { c.a = Mathf.Clamp01(alpha); return c; }

        static int Details(DetailTier tier, int low, int medium, int high)
        { return tier == DetailTier.Low ? low : tier == DetailTier.Medium ? medium : high; }

        static Vector3 Dir(float radians) => new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));

        public static Color ElementColor(string root)
        {
            switch(root)
            {
                case "Kim": return Gold;
                case "Hoa": return Red;
                case "Loi": return Violet;
                default: return Sand;
            }
        }

        public static void Warning(VfxMeshBatch layer, HitBeat beat, float aim, int tick,
            Vector3 origin, Color color)
        {
            if (tick < beat.warningTick || tick >= beat.impactTick) return;
            float p = (float)(tick - beat.warningTick) / (beat.impactTick - beat.warningTick);
            Vector3 center = origin + beat.Center(aim);
            // Shape/radius is identical at every quality: readable, persistent, no chance of missing a warning.
            layer.Arc(center, beat.radius - 0.05f, 0.10f, 0f, 360f, 48, Fade(color, 0.72f));
            // Compressing inner ring plus fixed border. Not a shrinking gameplay damage area.
            layer.Arc(center + Vector3.up * 0.007f, Mathf.Lerp(beat.radius * 0.24f, beat.radius * 0.92f, p),
                0.085f, 0f, 360f, 40, Fade(color, 0.44f));
            // Direction indicators point to the center. Eight dashes stay inside the authoritative area.
            for (int i = 0; i < 8; i++)
                layer.Arc(center + Vector3.up * 0.014f, beat.radius * 0.84f, 0.13f,
                    i * 45f - 7f, 14f, 4, Fade(color, 0.56f));
        }

        public static void Energy(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat, float aim,
            int tick, int seed, Vector3 origin, Vector3 cameraForward, DetailTier tier)
        {
            if (tick < beat.warningTick) return;
            // All tails end in time for the authored duration; the caller also clips at duration.
            float elapsed = tick - beat.impactTick;
            Vector3 center = origin + beat.Center(aim);
            bool heavy = beat.style.EndsWith("Heavy", System.StringComparison.Ordinal);
            if (tick < beat.impactTick)
            {
                float progress = (float)(tick - beat.warningTick) / (beat.impactTick - beat.warningTick);
                // Only cultivators show pre-cast energy. Rootless martial strike shows body anticipation only.
                if (beat.style.StartsWith("Body", System.StringComparison.Ordinal)) return;
                Prep(core, detail, beat, origin, center, progress, seed, cameraForward, tier);
                return;
            }
            if (beat.style.StartsWith("Slash", System.StringComparison.Ordinal))
                Slash(core, detail, beat, origin, center, elapsed, seed, heavy, cameraForward, tier);
            else if (beat.style.StartsWith("Fire", System.StringComparison.Ordinal))
                Fire(core, detail, beat, center, elapsed, seed, heavy, cameraForward, tier);
            else if (beat.style.StartsWith("Lightning", System.StringComparison.Ordinal))
                Lightning(core, detail, beat, center, elapsed, seed, heavy, cameraForward, tier);
            else
                Body(core, detail, beat, center, elapsed, seed, heavy, cameraForward, tier);
        }

        static void Prep(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat, Vector3 origin, Vector3 center,
            float progress, int seed, Vector3 camera, DetailTier quality)
        {
            bool fire = beat.style.StartsWith("Fire", System.StringComparison.Ordinal);
            bool lightning = beat.style.StartsWith("Lightning", System.StringComparison.Ordinal);
            Color c = fire ? Red : lightning ? Violet : Gold;
            float p = LabCombat.Smooth(progress);
            Vector3 hand = origin + new Vector3(0.45f, 1.18f, 0.27f);
            if (!fire)
            {
                // A narrow pre-charge remains at the source; not a premature damage hit.
                core.Arc(hand, Mathf.Lerp(0.44f, 0.15f, p), 0.045f, progress * 145f,
                    240f, 20, Fade(c, 0.22f + 0.50f * p), 0.17f, 0.6f);
            }
            if (fire)
                core.Arc(center + Vector3.up * 0.045f, Mathf.Lerp(beat.radius * 0.72f, 0.28f, p), 0.16f,
                    -progress * 170f, 305f, 26, Fade(FlameCore, 0.13f + p * 0.42f), 0f, 0.55f);
            int n = Details(quality, 3, 7, 12);
            for (int i = 0; i < n; i++)
            {
                float a = LabCombat.Noise(seed, i) * Mathf.PI * 2f + progress * 3f;
                float radius = Mathf.Lerp(fire ? beat.radius : 0.75f, 0.08f, p);
                Vector3 basePoint = (fire ? center + Vector3.up * 0.15f : hand) + Dir(a) * radius;
                Vector3 to = basePoint + Dir(a - 0.45f) * (0.10f + 0.27f * (1f - p));
                detail.Segment(to, basePoint, 0.01f, 0.06f, Fade(c, 0f), Fade(c, p * 0.65f), camera);
            }
        }

        static void Slash(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat,
            Vector3 origin, Vector3 center, float t, int seed, bool heavy, Vector3 camera, DetailTier tier)
        {
            float life = heavy ? 28f : 18f;
            if (t > life + 8f) return;
            float head = LabCombat.Smooth(t / 7f);
            float fade = LabCombat.Decay(t, life);
            float sign = beat.style == "SlashLeft" ? -1f : 1f;
            float extent = heavy ? 205f : 147f;
            float length = Mathf.Lerp(30f, extent, head);
            float start = -sign * extent * 0.5f;
            Vector3 pivot = origin + new Vector3(0f, heavy ? 0.88f : 1.03f, 0.22f);
            float reach = Mathf.Min(4.30f, center.z - origin.z + 0.45f + (heavy ? 0.35f : 0f));
            // Broad, dim outer face + crisp central edge. This is the authored visible sweep, not the hitbox.
            core.Arc(pivot, reach, heavy ? 0.66f : 0.42f, start, sign * length, 40,
                Fade(Gold, 0.62f * fade), heavy ? 0.55f : 0.31f, 0.94f);
            core.Arc(pivot + Vector3.up * 0.025f, reach + 0.12f, 0.105f, start + sign * 5f,
                sign * length, 40, Fade(GoldCore, 0.96f * fade), heavy ? 0.55f : 0.31f, 0.82f);
            core.Arc(center + Vector3.up * 0.018f, Mathf.Lerp(0.26f, beat.radius, LabCombat.Smooth(t / 8f)),
                0.12f, t * sign * 8f, 300f, 36, Fade(GoldCore, 0.47f * LabCombat.Decay(t, 12f)), 0f, 0.60f);
            Sparks(detail, center + Vector3.up * 1.0f, t, 21f, seed, Details(tier, 7, 16, 26),
                heavy ? 4.5f : 3f, 1.25f, sign, GoldCore, camera);
        }

        static void Fire(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat, Vector3 center,
            float t, int seed, bool heavy, Vector3 camera, DetailTier quality)
        {
            float life = heavy ? 42f : 35f;
            if (t > life + 14f) return;
            float u = t / life;
            float fade = LabCombat.Decay(t, life);
            float rise = LabCombat.Smooth(t / 12f);
            float h = Mathf.Lerp(0.25f, heavy ? 5.2f : 3.7f, rise) * Mathf.Lerp(1f, 0.52f, Mathf.Clamp01(u));
            float radius = beat.radius * Mathf.Lerp(0.52f, 0.21f, Mathf.Clamp01(u));
            core.Arc(center, beat.radius * Mathf.Lerp(0.22f, 1f, LabCombat.Smooth(t / 9f)),
                heavy ? 0.30f : 0.24f, 0f, 360f, 48, Fade(Red, 0.92f * fade), 0f);
            core.Arc(center + Vector3.up * 0.035f, beat.radius * Mathf.Lerp(0.18f, 0.89f, LabCombat.Smooth(t / 8f)),
                0.13f, 15f, 330f, 38, Fade(FlameCore, 0.83f * fade), 0f, 0.24f);
            // Three tapered twisting sheets delineate a volumetric column without full-screen opaque quads.
            const int segments = 13;
            for (int ribbon = 0; ribbon < 3; ribbon++)
            {
                Vector3 prev = center;
                float prevWidth = 0.55f;
                for (int s = 0; s <= segments; s++)
                {
                    float k = (float)s / segments;
                    float angle = (ribbon / 3f) * Mathf.PI * 2f + k * 5.6f + t * 0.065f;
                    float r = radius * Mathf.Max(0.05f, Mathf.Sin(Mathf.PI * k) * (1f - 0.48f * k));
                    Vector3 p = center + Vector3.up * (h * k) + Dir(angle) * r;
                    float w = (0.09f + 0.52f * Mathf.Sin(k * Mathf.PI)) * (heavy ? 1.35f : 1f);
                    Color a = Fade(Color.Lerp(FlameCore, Red, k), fade * Mathf.Sin(k * Mathf.PI) * 0.82f);
                    if (s > 0) core.Segment(prev, p, prevWidth, w, a, a, camera);
                    prev = p; prevWidth = w;
                }
            }
            // Sparse tapered embers travel upward rather than exploding forever.
            int n = Details(quality, 10, 22, 40);
            for (int i = 0; i < n; i++)
            {
                float a = LabCombat.Noise(seed, i + 81) * Mathf.PI * 2f;
                float delay = LabCombat.Noise(seed, i + 141) * 9f;
                float age = t - delay;
                if (age < 0f || age > life + 7f) continue;
                float ratio = age / (life + 7f);
                float radial = beat.radius * (0.18f + 0.65f * ratio) * LabCombat.Noise(seed, i + 51);
                float height = (0.15f + 4.2f * ratio) * Mathf.Lerp(0.45f, 1f, LabCombat.Noise(seed, i + 15));
                Vector3 p = center + Dir(a + ratio) * radial + Vector3.up * height;
                Color c = Fade(Color.Lerp(FlameCore, Red, ratio), LabCombat.Decay(age, life + 7f) * 0.72f);
                detail.Segment(p - Vector3.up * 0.23f, p, 0.015f, 0.085f, Fade(c, 0f), c, camera);
            }
        }

        static void Lightning(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat, Vector3 center,
            float t, int seed, bool heavy, Vector3 camera, DetailTier tier)
        {
            if (t > 22f) return;
            float fade = LabCombat.Decay(t, 16f);
            // Keep one stable branching shape during strike. No strobe, no per-frame random.
            int n = 9;
            float height = heavy ? 7.5f : 5.8f;
            Vector3 prev = center + Vector3.up * height;
            for (int i = 1; i <= n; i++)
            {
                float p = (float)i / n;
                float spread = (heavy ? 1.25f : 0.85f) * Mathf.Sin(p * Mathf.PI);
                Vector3 jitter = new Vector3(LabCombat.Noise(seed, i + 91) * 2f - 1f, 0f,
                    LabCombat.Noise(seed, i + 21) * 2f - 1f) * spread;
                Vector3 next = center + Vector3.up * (height * (1f - p)) + jitter;
                core.Segment(prev, next, 0.30f, 0.22f, Fade(Violet, fade * 0.75f), Fade(Violet, fade * 0.75f), camera);
                core.Segment(prev, next, 0.075f, 0.052f, Fade(LightningCore, fade * 0.97f), Fade(LightningCore, fade * 0.97f), camera);
                if (i == 3 || (heavy && i == 5))
                {
                    float a = LabCombat.Noise(seed, i + 410) * Mathf.PI * 2f;
                    Vector3 bend = next + Dir(a) * 1.15f - Vector3.up * 0.55f;
                    Vector3 end = bend + Dir(a + 0.65f) * 0.78f - Vector3.up * 0.62f;
                    core.Segment(next, bend, 0.09f, 0.065f, Fade(Violet, fade), Fade(LightningCore, fade * 0.85f), camera);
                    core.Segment(bend, end, 0.065f, 0.006f, Fade(Violet, fade), Fade(Violet, 0f), camera);
                }
                prev = next;
            }
            core.Arc(center + Vector3.up * 0.03f, Mathf.Lerp(0.24f, beat.radius, LabCombat.Smooth(t / 7f)),
                0.13f, 0f, 360f, 48, Fade(Violet, 0.75f * LabCombat.Decay(t, 13f)));
            int nArcs = Details(tier, 4, 8, 14);
            for (int i = 0; i < nArcs; i++)
            {
                float a = LabCombat.Noise(seed, i + 700) * Mathf.PI * 2f;
                Vector3 start = center + Vector3.up * 0.12f + Dir(a) * beat.radius * 0.24f;
                Vector3 bend = start + Dir(a + 0.35f) * beat.radius * 0.36f + Vector3.up * 0.13f;
                Vector3 end = center + Vector3.up * 0.06f + Dir(a - 0.28f) * beat.radius;
                Color c = Fade(Violet, 0.62f * LabCombat.Decay(t, 18f));
                detail.Segment(start, bend, 0.075f, 0.07f, c, c, camera);
                detail.Segment(bend, end, 0.07f, 0.02f, c, Fade(c, 0f), camera);
            }
        }

        static void Body(VfxMeshBatch core, VfxMeshBatch detail, HitBeat beat, Vector3 center,
            float t, int seed, bool heavy, Vector3 camera, DetailTier tier)
        {
            if (t > 23f) return;
            // Desaturated physical pressure/dust; no elemental aura, no immortal power.
            float expansion = LabCombat.Smooth(t / (heavy ? 9f : 6f));
            float r = Mathf.Lerp(0.30f, beat.radius, expansion);
            core.Arc(center, r, heavy ? 0.22f : 0.11f, 0f, 360f, 36,
                Fade(Sand, 0.56f * LabCombat.Decay(t, 19f)), 0.02f);
            core.Arc(center + Vector3.up * 0.035f, r * 0.72f, 0.055f, 25f, 270f, 24,
                Fade(SandCore, 0.55f * LabCombat.Decay(t, 11f)), 0.04f, 0.22f);
            Sparks(detail, center + Vector3.up * 0.06f, t, 18f, seed, Details(tier, 6, 12, 20),
                heavy ? 3.3f : 2.1f, heavy ? 0.75f : 0.40f, 0f, Sand, camera);
        }

        static void Sparks(VfxMeshBatch detail, Vector3 center, float t, float duration, int seed,
            int count, float speed, float height, float directionBias, Color c, Vector3 camera)
        {
            if (t < 0f || t > duration) return;
            float phase = t / duration;
            float fade = LabCombat.Decay(t, duration);
            for (int i = 0; i < count; i++)
            {
                float a = LabCombat.Noise(seed, i + 501) * 2f * Mathf.PI;
                Vector3 direction = Dir(a) + Vector3.right * (0.43f * directionBias);
                direction.Normalize();
                float variation = Mathf.Lerp(0.40f, 1f, LabCombat.Noise(seed, i + 357));
                Vector3 p = center + direction * (0.10f + speed * phase * variation) +
                    Vector3.up * (Mathf.Sin(phase * Mathf.PI) * height * variation);
                float len = Mathf.Lerp(0.20f, 0.045f, phase) * variation;
                detail.Segment(p - direction * len, p, 0.01f, 0.052f * variation,
                    Fade(c, 0f), Fade(c, fade * 0.80f), camera);
            }
        }
    }
}
