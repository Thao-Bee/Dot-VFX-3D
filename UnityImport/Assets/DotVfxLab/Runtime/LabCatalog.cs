using System;
using System.Collections.Generic;
using UnityEngine;

namespace DotVfxLab
{
    // Data owns the gameplay timing. A renderer may skip decoration, never an event.
    [Serializable] public sealed class HitBeat
    {
        public int warningTick, impactTick, recoveryTick, damage;
        public float radius, offsetX, offsetZ;
        public string style;
        public Vector3 Center(float aim) => new Vector3(offsetX, 0.035f, aim + offsetZ);
    }

    [Serializable] public sealed class Mastery
    {
        public string name;
        public int cost, durationTicks;
        public HitBeat[] hits;
    }

    [Serializable] public sealed class Spell
    {
        public string id, name, requiredRoot, energy, minRealm, technique;
        public Mastery[] masteries;
    }

    public enum DetailTier { Low, Medium, High }

    [Serializable] public sealed class LabCatalog
    {
        public const int TickRate = 60;
        public int version, tickRate, startingHP, startingEnergy;
        public float aimDistance;
        public Spell[] spells;

        public static LabCatalog Parse(string text)
        {
            var data = JsonUtility.FromJson<LabCatalog>(text);
            if (data == null) throw new InvalidOperationException("Empty catalog");
            data.Validate();
            return data;
        }

        public void Validate()
        {
            Need(version == 1 && tickRate == TickRate, "Catalog version/tick rate");
            Need(startingHP > 0 && startingEnergy > 0 && aimDistance > 0 && aimDistance < 20f, "Lab parameters");
            Need(spells != null && spells.Length > 0, "Empty spells");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in spells)
            {
                Need(s != null && !string.IsNullOrEmpty(s.id) && ids.Add(s.id), "Spell ID");
                Need(!string.IsNullOrEmpty(s.name), "Spell name");
                Need(s.requiredRoot == "Any" || s.requiredRoot == "Kim" ||
                    s.requiredRoot == "Hoa" || s.requiredRoot == "Loi", s.id + " root");
                Need((s.requiredRoot == "Any" && s.energy == "NguyenKhi" && s.minRealm == "Pham") ||
                     (s.requiredRoot != "Any" && s.energy == "LinhLuc" && s.minRealm == "LuyenKhi"),
                     s.id + " invalid energy/realm (v0)");
                Need(s.masteries != null && s.masteries.Length == 3, s.id + " mastery count");
                int lastCost = -1;
                for (int rank = 0; rank < 3; rank++)
                {
                    var m = s.masteries[rank];
                    Need(m != null && m.durationTicks > 0 && m.durationTicks <= 600, s.id + " duration");
                    Need(m.cost > lastCost && m.cost <= startingEnergy, s.id + " cost");
                    lastCost = m.cost;
                    Need(m.hits != null && m.hits.Length == rank + 1, s.id + " mastery beat count");
                    int lastRecovery = -1;
                    foreach (var h in m.hits)
                    {
                        Need(h != null && h.warningTick > lastRecovery && h.warningTick >= 0 &&
                             h.impactTick > h.warningTick && h.recoveryTick > h.impactTick &&
                             h.recoveryTick < m.durationTicks, s.id + " timeline");
                        Need(h.radius >= 0.1f && h.radius <= 5f && h.damage > 0 &&
                             Mathf.Abs(h.offsetX) <= 3f && Mathf.Abs(h.offsetZ) <= 3f, s.id + " hit geometry");
                        Need(ValidStyle(s.requiredRoot, h.style), s.id + " style");
                        lastRecovery = h.recoveryTick;
                    }
                }
            }
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static bool ValidStyle(string root, string style)
        {
            switch (root)
            {
                case "Any": return style == "Body" || style == "BodyHeavy";
                case "Kim": return style == "SlashRight" || style == "SlashLeft" || style == "SlashHeavy";
                case "Hoa": return style == "Fire" || style == "FireHeavy";
                case "Loi": return style == "Lightning" || style == "LightningHeavy";
                default: return false;
            }
        }

        public static bool Eligible(Spell s, string root, bool luyenKhi) =>
            (s.requiredRoot == "Any" || s.requiredRoot == root) &&
            (s.minRealm == "Pham" || luyenKhi);
    }

    public readonly struct HitResult
    {
        public readonly int HP, Applied, Missed, LastHitTick;
        public HitResult(int hp, int applied, int missed, int lastHitTick)
        { HP = hp; Applied = applied; Missed = missed; LastHitTick = lastHitTick; }
    }

    public static class LabCombat
    {
        // Immutable origin/aim and one stationary dummy. VFX tier, seed, playback FPS do not enter here.
        public static HitResult AtTick(LabCatalog data, Mastery mastery, int tick, Vector3 dummy)
        {
            int hp = data.startingHP, applied = 0, missed = 0, lastHit = -1000;
            foreach (var h in mastery.hits)
            {
                if (tick < h.impactTick) break;
                Vector3 center = h.Center(data.aimDistance);
                float dx = center.x - dummy.x, dz = center.z - dummy.z;
                if (dx * dx + dz * dz <= h.radius * h.radius + 1e-5f)
                {
                    hp = Mathf.Max(0, hp - h.damage);
                    applied++;
                    lastHit = h.impactTick;
                }
                else missed++;
            }
            return new HitResult(hp, applied, missed, lastHit);
        }

        public static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        public static float Decay(float ticks, float duration) =>
            1f - Smooth(ticks / Mathf.Max(1f, duration));

        // A stable integer hash: no UnityEngine.Random state, no dependence on sampled frames.
        public static float Noise(int seed, int index)
        {
            unchecked
            {
                uint h = (uint)seed ^ ((uint)index * 0x9E3779B9u);
                h ^= h >> 16; h *= 0x7FEB352Du;
                h ^= h >> 15; h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }
    }
}
