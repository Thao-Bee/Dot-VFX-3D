using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DotVfxLab
{
    // One bounded, reusable mesh per visual layer. No per-particle GameObjects or material instances.
    // This is a first lab backend, not a claim of optimal wide-world renderer.
    internal sealed class VfxMeshBatch
    {
        readonly Mesh mesh;
        readonly GameObject owner;
        readonly List<Vector3> vertices;
        readonly List<Vector2> uv;
        readonly List<Color> colors;
        readonly List<int> indices;
        readonly int storageLimit;
        int limit;

        public int Count => vertices.Count;
        public int Dropped { get; private set; }

        public VfxMeshBatch(string name, Transform parent, Material material, int maxVertices)
        {
            storageLimit = limit = maxVertices;
            owner = new GameObject(name);
            owner.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
            mesh.MarkDynamic();
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            vertices = new List<Vector3>(maxVertices);
            uv = new List<Vector2>(maxVertices);
            colors = new List<Color>(maxVertices);
            indices = new List<int>(maxVertices * 3);
        }

        public void Begin(int frameLimit)
        {
            limit = Mathf.Min(storageLimit, frameLimit);
            vertices.Clear(); uv.Clear(); colors.Clear(); indices.Clear();
            Dropped = 0;
        }

        bool Reserve(int count)
        {
            if (vertices.Count + count <= limit) return true;
            Dropped++;
            return false;
        }

        void Vert(Vector3 v, Color c, float u, float across)
        {
            vertices.Add(v); uv.Add(new Vector2(u, across)); colors.Add(c);
        }

        void QuadTriangles(int i)
        {
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 1);
            indices.Add(i + 1); indices.Add(i + 2); indices.Add(i + 3);
        }

        // A ring/crescent is one atomic primitive (not half a warning when budget runs out).
        public void Arc(Vector3 center, float radius, float width, float startDeg, float sweepDeg,
            int segments, Color color, float rise = 0f, float taper = 0f)
        {
            if (radius <= 0.001f || width <= 0.001f || Mathf.Abs(sweepDeg) <= 0.001f || color.a <= 0.001f) return;
            segments = Mathf.Max(3, segments);
            if (!Reserve((segments + 1) * 2)) return;
            int start = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float a = (startDeg + sweepDeg * t) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float pointed = Mathf.Lerp(1f, Mathf.Max(0.035f, Mathf.Sin(Mathf.PI * t)), taper);
                Vector3 lift = Vector3.up * (rise * Mathf.Sin(t * Mathf.PI));
                float half = width * 0.5f * pointed;
                Vert(center + lift + direction * Mathf.Max(0.001f, radius - half), color, t, 0f);
                Vert(center + lift + direction * (radius + half), color, t, 1f);
                if (i != segments) QuadTriangles(start + 2 * i);
            }
        }

        // Cross-section faces the camera for a visible line from any angle, including top views.
        public void Segment(Vector3 from, Vector3 to, float widthFrom, float widthTo, Color cFrom, Color cTo, Vector3 cameraForward)
        {
            Vector3 direction = to - from;
            if (direction.sqrMagnitude < 0.000001f || Mathf.Max(widthFrom, widthTo) <= 0.001f ||
                Mathf.Max(cFrom.a, cTo.a) <= 0.001f) return;
            if (!Reserve(4)) return;
            Vector3 side = Vector3.Cross(direction, cameraForward);
            if (side.sqrMagnitude < 0.000001f) side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < 0.000001f) side = Vector3.Cross(direction, Vector3.right);
            side.Normalize();
            int i = vertices.Count;
            Vert(from - side * (widthFrom * 0.5f), cFrom, 0f, 0f);
            Vert(from + side * (widthFrom * 0.5f), cFrom, 0f, 1f);
            Vert(to - side * (widthTo * 0.5f), cTo, 1f, 0f);
            Vert(to + side * (widthTo * 0.5f), cTo, 1f, 1f);
            QuadTriangles(i);
        }

        public void Flush()
        {
            mesh.Clear(false);
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            // Whole lab is within ±35m. No per-frame bounds allocation; production should bin by area.
            mesh.bounds = new Bounds(new Vector3(0f, 5f, 0f), new Vector3(100f, 40f, 100f));
        }

        public void Dispose()
        {
            if (owner != null) Object.Destroy(owner);
            if (mesh != null) Object.Destroy(mesh);
        }
    }
}
