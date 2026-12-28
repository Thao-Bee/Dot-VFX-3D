using UnityEngine;

namespace DotVfxLab
{
    // A deliberately simple humanoid proxy. Limb pivots are correct enough to inspect anticipation and recovery.
    internal sealed class LabPuppet
    {
        public readonly Transform Root;
        readonly Transform hips, chest, armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR;
        readonly GameObject blade;
        readonly Material trim;

        public LabPuppet(string name, Transform stage, Material armor, Material joints, Material trim, bool target)
        {
            this.trim = trim;
            Root = Node(name, stage, Vector3.zero);
            hips = Node("Pelvis", Root, new Vector3(0f, 0.87f, 0f));
            chest = Node("Chest", hips, new Vector3(0f, 0.10f, 0f));
            Shape("Waist", PrimitiveType.Capsule, hips, new Vector3(0f, -0.055f, 0f), new Vector3(0.39f, 0.18f, 0.27f), armor);
            Shape("Torso", PrimitiveType.Capsule, chest, new Vector3(0f, 0.30f, 0f), new Vector3(0.55f, 0.34f, 0.32f), armor);
            Shape("Front plate", PrimitiveType.Cube, chest, new Vector3(0f, 0.32f, 0.18f), new Vector3(0.26f, 0.28f, 0.055f), trim);
            Shape("Head", PrimitiveType.Sphere, chest, new Vector3(0f, 0.82f, 0f), new Vector3(0.36f, 0.40f, 0.34f), joints);
            Shape("Face marker", PrimitiveType.Cube, chest, new Vector3(0f, 0.87f, 0.165f), new Vector3(0.18f, 0.06f, 0.035f), trim);
            armL = Node("Left shoulder", chest, new Vector3(-0.33f, 0.53f, 0f));
            armR = Node("Right shoulder", chest, new Vector3(0.33f, 0.53f, 0f));
            elbowL = BuildArm(armL, armor, joints);
            elbowR = BuildArm(armR, armor, joints);
            legL = Node("Left hip", hips, new Vector3(-0.14f, -0.06f, 0f));
            legR = Node("Right hip", hips, new Vector3(0.14f, -0.06f, 0f));
            kneeL = BuildLeg(legL, armor, joints);
            kneeR = BuildLeg(legR, armor, joints);
            Transform sword = Node("Weapon slot", elbowR, new Vector3(0f, -0.32f, 0f));
            Shape("Grip", PrimitiveType.Cube, sword, new Vector3(0f, -0.08f, 0f), new Vector3(0.075f, 0.20f, 0.075f), joints);
            Shape("Guard", PrimitiveType.Cube, sword, new Vector3(0f, -0.19f, 0f), new Vector3(0.24f, 0.045f, 0.06f), trim);
            Shape("Sword silhouette", PrimitiveType.Cube, sword, new Vector3(0f, -0.72f, 0f), new Vector3(0.10f, 1.03f, 0.038f), trim);
            blade = sword.gameObject; blade.SetActive(!target);
        }

        static Transform Node(string name, Transform parent, Vector3 local)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = local;
            return obj.transform;
        }

        internal static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            var c = obj.GetComponent<Collider>();
            if (c != null) c.enabled = false;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        static Transform BuildArm(Transform joint, Material armor, Material joints)
        {
            Shape("Shoulder", PrimitiveType.Sphere, joint, Vector3.zero, Vector3.one * 0.20f, joints);
            Shape("Upper arm", PrimitiveType.Capsule, joint, new Vector3(0f, -0.18f, 0f), new Vector3(0.15f, 0.19f, 0.15f), armor);
            Transform elbow = Node("Elbow", joint, new Vector3(0f, -0.34f, 0f));
            Shape("Elbow cap", PrimitiveType.Sphere, elbow, Vector3.zero, Vector3.one * 0.16f, joints);
            Shape("Forearm", PrimitiveType.Capsule, elbow, new Vector3(0f, -0.15f, 0f), new Vector3(0.13f, 0.17f, 0.13f), armor);
            Shape("Hand", PrimitiveType.Sphere, elbow, new Vector3(0f, -0.32f, 0f), Vector3.one * 0.15f, joints);
            return elbow;
        }

        static Transform BuildLeg(Transform joint, Material armor, Material joints)
        {
            Shape("Thigh", PrimitiveType.Capsule, joint, new Vector3(0f, -0.19f, 0f), new Vector3(0.20f, 0.20f, 0.20f), armor);
            Transform knee = Node("Knee", joint, new Vector3(0f, -0.35f, 0f));
            Shape("Knee cap", PrimitiveType.Sphere, knee, Vector3.zero, Vector3.one * 0.18f, joints);
            Shape("Shin", PrimitiveType.Capsule, knee, new Vector3(0f, -0.18f, 0f), new Vector3(0.17f, 0.19f, 0.17f), armor);
            Shape("Foot", PrimitiveType.Cube, knee, new Vector3(0f, -0.38f, 0.065f), new Vector3(0.20f, 0.11f, 0.30f), joints);
            return knee;
        }

        public void SetSword(bool isSword) { if (blade.activeSelf != isSword) blade.SetActive(isSword); }

        public void SetTrim(Color color) => trim.SetColor("_BaseColor", color);

        public void CasterPose(Mastery mastery, int tick, bool active, bool sword)
        {
            SetSword(sword);
            HitBeat beat = null;
            if (active)
                foreach (var h in mastery.hits)
                    if (tick >= h.warningTick && tick <= h.recoveryTick) { beat = h; break; }
            float wind = 0f, striking = 0f, lead = 0f, yaw = 0f, pitch = 0f;
            if (beat != null)
            {
                int impact = beat.impactTick;
                float direction = beat.style == "SlashLeft" ? -1f : 1f;
                if (tick < impact)
                {
                    wind = LabCombat.Smooth((float)(tick - beat.warningTick) / (impact - beat.warningTick));
                    yaw = -direction * (sword ? 43f : 22f) * wind;
                    pitch = (sword ? -11f : 9f) * wind;
                }
                else
                {
                    striking = LabCombat.Decay(tick - impact, beat.recoveryTick - impact);
                    lead = striking;
                    yaw = direction * (sword ? 65f : 15f) * striking;
                    pitch = 20f * striking;
                }
            }
            Root.localPosition = new Vector3(0f, 0f, 0.42f * lead - 0.12f * wind);
            Root.localRotation = Quaternion.identity;
            hips.localPosition = new Vector3(0f, 0.87f - 0.10f * wind - 0.05f * striking, 0f);
            chest.localRotation = Quaternion.Euler(pitch, yaw, 5f * striking);
            armR.localRotation = Quaternion.Euler(-18f + 53f * wind - 82f * striking,
                -directionYaw(yaw, sword), -11f - (sword ? 24f * wind + 34f * striking : 7f * wind));
            elbowR.localRotation = Quaternion.Euler(-17f - 60f * wind + 9f * striking, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-20f - 49f * wind + 15f * striking, 9f * wind, 13f);
            elbowL.localRotation = Quaternion.Euler(-25f - 30f * wind, 0f, 0f);
            legL.localRotation = Quaternion.Euler(-8f - 17f * wind - 24f * lead, 0f, -6f);
            legR.localRotation = Quaternion.Euler(7f + 18f * wind + 20f * lead, 0f, 6f);
            kneeL.localRotation = Quaternion.Euler(12f + 25f * wind + 8f * lead, 0f, 0f);
            kneeR.localRotation = Quaternion.Euler(10f + 32f * wind + 6f * lead, 0f, 0f);
        }

        static float directionYaw(float yaw, bool sword) => yaw * (sword ? 0.80f : 0.22f);

        public void DummyPose(Vector3 position, int tick, HitResult result, int startingHP)
        {
            float flinch = LabCombat.Decay(tick - result.LastHitTick, 16f);
            // Visual recoil only; root logical location does not move, preserving hit boundary.
            Root.localPosition = position;
            Root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            hips.localPosition = new Vector3(0f, result.HP <= 0 ? 0.32f : 0.87f - 0.07f * flinch, 0f);
            chest.localRotation = Quaternion.Euler(result.HP <= 0 ? 75f : -20f * flinch, 9f * flinch, 0f);
            armL.localRotation = Quaternion.Euler(-10f + 46f * flinch, 0f, 13f);
            armR.localRotation = Quaternion.Euler(-12f + 52f * flinch, 0f, -13f);
            elbowL.localRotation = elbowR.localRotation = Quaternion.Euler(-20f - 25f * flinch, 0f, 0f);
            legL.localRotation = Quaternion.Euler(-10f * flinch, 0f, -5f);
            legR.localRotation = Quaternion.Euler(10f * flinch, 0f, 5f);
            kneeL.localRotation = kneeR.localRotation = Quaternion.Euler(9f + 24f * flinch, 0f, 0f);
            float hp = Mathf.Clamp01((float)result.HP / startingHP);
            SetTrim(Color.Lerp(new Color(0.48f, 0.13f, 0.08f), new Color(0.21f, 0.65f, 0.51f), hp));
        }
    }
}
