using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The edges of things in Toybox Town, done properly:
    //   - GateArchTrim: a real curved stone arch with a wooden band, over a gateway
    //   - SandyShore: a smooth strip of sand along both banks of a river
    public static partial class Level1Builder
    {
        // Triangles that each know which way they should face.
        class FacedMesh
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 facing, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                uv.Add(ua); uv.Add(ub); uv.Add(uc);
                bool right = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) >= 0f;
                t.Add(k); t.Add(right ? k + 1 : k + 2); t.Add(right ? k + 2 : k + 1);
            }

            // Upright faces: the texture runs across (x) and up (y), or along the depth (z).
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, float scale)
            {
                System.Func<Vector3, Vector2> m = p => (Mathf.Abs(facing.z) > 0.7f ? new Vector2(p.x, p.y) : new Vector2(p.z, p.x + p.y)) / scale;
                Tri(a, b, c, facing, m(a), m(b), m(c));
                Tri(a, c, d, facing, m(a), m(c), m(d));
            }

            public Transform Build(Transform parent, string name, Material mat, bool shadows)
            {
                if (t.Count == 0) return null;
                var mesh = new Mesh { name = name };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                if (!shadows) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<OwnedMesh>().Mesh = mesh;
                return go.transform;
            }
        }

        // ---------------------------------------------------------------- Arches

        // The curve of an arch over a gateway: stone filling the corners under the lintel, and a
        // wooden band following the curve. `top` is the middle of the lintel's bottom edge, on
        // the face you look at; `facing` is the way that face looks.
        static void GateArchTrim(LevelKit kit, Transform parent, Vector3 top, Vector3 facing, float width, float rise, float depth, float band)
        {
            var g = kit.Group("GateArchTrim", top);
            g.SetParent(parent, true);
            g.rotation = Quaternion.LookRotation(facing, Vector3.up);
            var stone = new FacedMesh();
            var wood = new FacedMesh();
            const int segs = 24;
            const float face = 0.03f, proud = 0.14f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                Vector3 p0 = new Vector3(-Mathf.Cos(a0) * width * 0.5f, rise * (Mathf.Sin(a0) - 1f), 0f);
                Vector3 p1 = new Vector3(-Mathf.Cos(a1) * width * 0.5f, rise * (Mathf.Sin(a1) - 1f), 0f);
                Vector3 n0 = new Vector3(-Mathf.Cos(a0) * rise, Mathf.Sin(a0) * width * 0.5f, 0f).normalized;
                Vector3 n1 = new Vector3(-Mathf.Cos(a1) * rise, Mathf.Sin(a1) * width * 0.5f, 0f).normalized;
                Vector3 mid = (n0 + n1).normalized;
                Vector3 zf = Vector3.forward * face, zb = Vector3.back * depth, zp = Vector3.forward * proud;
                // The stone corner, front and back, and its curved underside.
                Vector3 t0 = new Vector3(p0.x, 0.02f, 0f), t1 = new Vector3(p1.x, 0.02f, 0f);
                stone.Quad(p0 + zf, t0 + zf, t1 + zf, p1 + zf, Vector3.forward, 2.5f);
                stone.Quad(p0 + zb, t0 + zb, t1 + zb, p1 + zb, Vector3.back, 2.5f);
                stone.Quad(p0 + zf, p1 + zf, p1 + zb, p0 + zb, -mid, 2.5f);
                // The band.
                Vector3 o0 = p0 + n0 * band, o1 = p1 + n1 * band, i0 = p0 - n0 * 0.03f, i1 = p1 - n1 * 0.03f;
                wood.Quad(i0 + zp, o0 + zp, o1 + zp, i1 + zp, Vector3.forward, 1.6f);
                wood.Quad(o0 + zp, o1 + zp, o1, o0, mid, 1.6f);
                wood.Quad(i0 + zp, i1 + zp, i1 + Vector3.back * 0.12f, i0 + Vector3.back * 0.12f, -mid, 1.6f);
                if (i == 0) wood.Quad(i0 + zp, o0 + zp, o0, i0, Vector3.down, 1.6f);
                if (i == segs - 1) wood.Quad(i1 + zp, o1 + zp, o1, i1, Vector3.down, 1.6f);
            }
            stone.Build(g, "ArchStone", wallStone, true);
            wood.Build(g, "ArchBand", wallTrim, true);
        }

        // ---------------------------------------------------------------- The river's shore

        // Sand along both banks: from just under the water up onto the grass, lying on the ground
        // mesh (x0,z0)-(x1,z1) made with HeightField at the same step.
        static void SandyShore(Transform parent, Vector2[] path, Material sand, float x0, float z0, float x1, float z1, float step)
        {
            float total = 0f;
            for (int i = 0; i < path.Length - 1; i++) total += Vector2.Distance(path[i], path[i + 1]);
            const int across = 6;
            var mesh = new FacedMesh();
            for (int s = -1; s <= 1; s += 2)
            {
                float run = 0f;
                var last = new Vector3[across + 1];
                for (int i = 0; i < path.Length; i++)
                {
                    if (i > 0) run += Vector2.Distance(path[i - 1], path[i]);
                    Vector2 dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    Vector2 side = new Vector2(-dir.y, dir.x) * s;
                    float half = RiverHalfWidth(total > 0f ? run / total : 0f);
                    // (The top edge of the sand wanders a little.)
                    float top = 1.65f + 0.3f * Mathf.Sin(run * 0.45f + s) + 0.15f * Mathf.Sin(run * 1.1f);
                    var row = new Vector3[across + 1];
                    for (int k = 0; k <= across; k++)
                    {
                        Vector2 p = path[i] + side * (half + Mathf.Lerp(-0.9f, top, k / (float)across));
                        p.x = Mathf.Clamp(p.x, x0, x1);
                        p.y = Mathf.Clamp(p.y, z0, z1);
                        row[k] = new Vector3(p.x, GroundMeshHeight(p.x, p.y, x0, z0, x1, z1, step) + 0.04f, p.y);
                    }
                    if (i > 0)
                        for (int k = 0; k < across; k++)
                        {
                            Vector3 a = last[k], b = row[k], c = row[k + 1], d = last[k + 1];
                            mesh.Tri(a, b, c, Vector3.up, Flat2(a) / 2.5f, Flat2(b) / 2.5f, Flat2(c) / 2.5f);
                            mesh.Tri(a, c, d, Vector3.up, Flat2(a) / 2.5f, Flat2(c) / 2.5f, Flat2(d) / 2.5f);
                        }
                    last = row;
                }
            }
            mesh.Build(parent, "SandyShore", sand, false);
        }

        // How high HeightField's meadow mesh is at a point (it's flat between its grid points, so
        // this isn't quite MeadowHeight).
        static float GroundMeshHeight(float x, float z, float x0, float z0, float x1, float z1, float step)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            int i = Mathf.Clamp(Mathf.FloorToInt((x - x0) / sx), 0, nx - 1), j = Mathf.Clamp(Mathf.FloorToInt((z - z0) / sz), 0, nz - 1);
            float u = (x - x0) / sx - i, w = (z - z0) / sz - j;
            float gx = x0 + i * sx, gz = z0 + j * sz;
            float b = MeadowHeight(gx, gz + sz), c = MeadowHeight(gx + sx, gz);
            if (u + w <= 1f)
            {
                float a = MeadowHeight(gx, gz);
                return a + u * (c - a) + w * (b - a);
            }
            float d = MeadowHeight(gx + sx, gz + sz);
            return d + (1f - u) * (b - d) + (1f - w) * (c - d);
        }
    }
}
