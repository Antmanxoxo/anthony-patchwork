using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The edges of things in Toybox Town, done properly:
    //   - GateArchTrim: a real curved stone arch with a wooden band, over a gateway
    //   - GroundPatch: a patch of different-coloured ground with a soft, wavy, stitched edge
    //     (it keeps out of the river and out of town by itself)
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

        // ---------------------------------------------------------------- Ground patches

        // A patch of ground in its own colour between (x0,z0) and (x1,z1), with rounded corners, a
        // gently wavy edge and (if `stitched`) a running stitch just inside it, like a patch sewn
        // onto the grass. `ravineSide` runs its east edge straight along the top of the ravine.
        static void GroundPatch(Transform parent, string name, float x0, float z0, float x1, float z1, float y, Material mat,
            bool stitched, bool ravineSide = false, bool avoidRiver = false, bool avoidTown = false)
        {
            const float step = 1f, corner = 6f;
            float bx1 = ravineSide ? x1 + 10f : x1;
            System.Func<float, float, float> inside = (x, z) =>
            {
                float dx = Mathf.Min(x - x0, bx1 - x), dz = Mathf.Min(z - z0, z1 - z);
                float d = Mathf.Min(dx, dz);
                if (dx < corner && dz < corner) d = corner - new Vector2(corner - dx, corner - dz).magnitude;
                d -= 1.25f + 0.7f * Mathf.Sin(x * 0.31f + z * 0.23f) + 0.5f * Mathf.Sin(x * 0.17f - z * 0.43f + 2f);
                if (avoidRiver) d = Mathf.Min(d, RiverEdgeDistance(new Vector3(x, 0f, z)) - 3.2f);
                if (avoidTown)
                {
                    var p = new Vector3(x, 0f, z);
                    d = Mathf.Min(d, (InTown(p) ? -1f : 1f) * OuterWallDistance(p) - 1.6f);
                }
                return d;
            };
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            var f = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++) f[i, j] = inside(x0 + i * sx, z0 + j * sz);

            var ground = new FacedMesh();
            var poly = new List<Vector3>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    CutCell(f, i, j, 0f, x0, z0, sx, sz, y, poly, null);
                    for (int k = 1; k + 1 < poly.Count; k++)
                        ground.Tri(poly[0], poly[k], poly[k + 1], Vector3.up, Flat2(poly[0]) / 2.5f, Flat2(poly[k]) / 2.5f, Flat2(poly[k + 1]) / 2.5f);
                }
            ground.Build(parent, name, mat, false);
            if (!stitched) return;

            // The stitching: follow the line half a metre in from the edge.
            var at = new Dictionary<long, Vector3>();
            var next = new Dictionary<long, List<long>>();
            var cuts = new List<KeyValuePair<long, Vector3>>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    cuts.Clear();
                    CutCell(f, i, j, 0.55f, x0, z0, sx, sz, y, poly, cuts);
                    if (cuts.Count != 2) continue;
                    foreach (var c in cuts)
                    {
                        at[c.Key] = c.Value;
                        if (!next.ContainsKey(c.Key)) next[c.Key] = new List<long>();
                    }
                    next[cuts[0].Key].Add(cuts[1].Key);
                    next[cuts[1].Key].Add(cuts[0].Key);
                }
            var stitches = new MeshBatch();
            int made = 0;
            var used = new HashSet<long>();
            // Lines with loose ends first (they stop at the ravine), then the closed loops.
            for (int pass = 0; pass < 2; pass++)
                foreach (var start in new List<long>(at.Keys))
                {
                    if (used.Contains(start) || (pass == 0 && next[start].Count != 1)) continue;
                    var line = new List<Vector3>();
                    long here = start;
                    bool more = true;
                    while (more)
                    {
                        used.Add(here);
                        line.Add(at[here]);
                        more = false;
                        foreach (var n in next[here])
                            if (!used.Contains(n)) { here = n; more = true; break; }
                    }
                    made += Stitch(stitches, line);
                }
            if (made > 0) stitches.Build(parent, name + "Stitches", PatchworkAssets.Felt(new Color(0.96f, 0.95f, 0.86f)));
        }

        static Vector2 Flat2(Vector3 p) { return new Vector2(p.x, p.z); }

        // The part of a grid cell where f is over `level`, and where its edge crosses the cell's sides.
        static void CutCell(float[,] f, int i, int j, float level, float x0, float z0, float sx, float sz, float y, List<Vector3> poly, List<KeyValuePair<long, Vector3>> cuts)
        {
            poly.Clear();
            for (int k = 0; k < 4; k++)
            {
                int ai = i + (k == 2 || k == 3 ? 1 : 0), aj = j + (k == 1 || k == 2 ? 1 : 0);
                int m = (k + 1) % 4;
                int bi = i + (m == 2 || m == 3 ? 1 : 0), bj = j + (m == 1 || m == 2 ? 1 : 0);
                float a = f[ai, aj] - level, b = f[bi, bj] - level;
                var pa = new Vector3(x0 + ai * sx, y, z0 + aj * sz);
                if (a > 0f) poly.Add(pa);
                if ((a > 0f) == (b > 0f)) continue;
                var pb = new Vector3(x0 + bi * sx, y, z0 + bj * sz);
                var cut = Vector3.Lerp(pa, pb, a / (a - b));
                poly.Add(cut);
                if (cuts == null) continue;
                // A name for this side that the cell next door gives it too.
                long key = ((long)Mathf.Min(ai, bi) * 4096 + Mathf.Min(aj, bj)) * 2 + (ai == bi ? 1 : 0);
                cuts.Add(new KeyValuePair<long, Vector3>(key, cut));
            }
        }

        // A running stitch along a line: 0.6 m stitches with gaps between.
        static int Stitch(MeshBatch batch, List<Vector3> line)
        {
            const float dash = 0.6f, gap = 0.5f;
            float want = gap;
            bool sewing = false;
            Vector3 from = Vector3.zero;
            int made = 0;
            for (int i = 1; i < line.Count; i++)
            {
                Vector3 a = line[i - 1], b = line[i];
                float len = Vector3.Distance(a, b), done = 0f;
                while (len - done >= want)
                {
                    done += want;
                    Vector3 p = Vector3.Lerp(a, b, done / len);
                    if (sewing)
                    {
                        Vector3 d = p - from;
                        if (d.sqrMagnitude > 0.01f)
                        {
                            batch.Box((p + from) * 0.5f + Vector3.up * 0.012f, new Vector3(0.1f, 0.02f, d.magnitude), Quaternion.LookRotation(d, Vector3.up));
                            made++;
                        }
                    }
                    from = p;
                    sewing = !sewing;
                    want = sewing ? dash : gap;
                }
                want -= len - done;
            }
            return made;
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
