using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The colours of the ground outside the walls. Every area's ground runs right up to whatever
    // stops it (the toybox's walls, the ravine, a river, the town wall) and melts into the next
    // one: mossy dark under the wood, straw-gold in the orchard, sun-dried turf round the Lists.
    //
    // Each area is one flat sheet just above the meadow. A "depth" says how far inside the area a
    // spot is, and a list of colours says what it looks like at each depth, starting from plain
    // meadow green, so there's no edge to see. The sheet is cut into thin ribbons of slightly
    // different greens that never overlap (so nothing can flicker).
    public static partial class Level1Builder
    {
        // A colour the ground has reached by the time you're `Depth` metres inside.
        struct Turf
        {
            public float Depth; public Color Col;
            public Turf(float depth, float r, float g, float b) { Depth = depth; Col = new Color(r, g, b); }
        }

        static float SoftStep(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - a) / (b - a))); }

        // Slow wandering, about +-4 m, so the changes never run in straight lines.
        static float Wander(float x, float z)
        {
            return 2.2f * Mathf.Sin(x * 0.11f + z * 0.07f) + 1.4f * Mathf.Sin(x * 0.23f - z * 0.19f + 1.3f) + 0.7f * Mathf.Sin(x * 0.47f + z * 0.41f + 0.6f);
        }

        // Patches of lighter and darker, a dozen metres or so across.
        static float Dapple(float x, float z)
        {
            return Mathf.Sin(x * 0.29f + 1.7f * Mathf.Sin(z * 0.17f)) * Mathf.Sin(z * 0.33f + 1.4f * Mathf.Sin(x * 0.21f + 2f));
        }

        // How far into the Whispering Wood a spot is (0 and less: not in it). The wood fills the
        // whole corner west of the ravine, and thins to a leafy fringe up the west wall.
        public static float WoodDepth(float x, float z)
        {
            if (x > RavineWest) return -10f;
            float wander = Wander(x, z);
            float wood = -8f - z + wander;
            if (wood > 0f) wood += Dapple(x, z) * 7f * Mathf.Clamp01(wood / 25f);
            float hx = x - HollowTree.x, hz = z - HollowTree.z;
            wood += 40f * Mathf.Exp(-(hx * hx + hz * hz) / 700f);
            float fringe = Mathf.Min(8f, (-114f - x + wander) * 0.6f);
            return Mathf.Max(wood, fringe);
        }

        static float DellDepth(float x, float z)
        {
            if (x > RavineWest) return -10f;
            return Mathf.Min(z - 87f, x + 95f) + Wander(x, z) * 0.8f;
        }

        // Quilt patches stay on the plain meadow: on ground with a colour of its own they looked
        // like holes in it.
        static bool OwnGround(float x, float z)
        {
            return WoodDepth(x, z) > -4f || DellDepth(x, z) > -4f || (z < -82f && x > RavineEast) || (x > 60f && !InTown(new Vector3(x, 0f, z)));
        }

        // How dark the grass is here, 0 to 1.
        static float GroundShade(float x, float z)
        {
            return Mathf.Max(SoftStep(2f, 32f, WoodDepth(x, z)), 0.6f * SoftStep(0f, 12f, DellDepth(x, z)));
        }

        // Where the south river runs at this x (east of its first bend).
        static float RiverZ(float x)
        {
            var path = RiverSouth;
            for (int i = 1; i < path.Length; i++)
                if (path[i].x >= x && path[i].y < -100f) return path[i].y;
            return path[path.Length - 1].y;
        }

        static void Grounds(LevelKit kit)
        {
            var g = kit.Group("BiomeGround", Vector3.zero);
            const float y = 0.02f, in1 = Half - 0.05f;
            var meadow = new Turf(0f, GrassCol.r, GrassCol.g, GrassCol.b);

            // The wood: a mossy edge, then darker and darker towards the hollow tree.
            Shade(g, "WoodGround", -in1, -in1, RavineWest - 0.05f, in1, y, WoodDepth, new[]
            {
                meadow, new Turf(11f, 0.42f, 0.6f, 0.4f), new Turf(30f, 0.33f, 0.47f, 0.37f), new Turf(62f, 0.28f, 0.4f, 0.33f), new Turf(105f, 0.23f, 0.33f, 0.29f)
            });
            // Toadstool Dell, deep green and damp, up to the north wall.
            Shade(g, "DellGround", -101f, 82f, RavineWest - 0.05f, in1, y, DellDepth, new[] { meadow, new Turf(10f, 0.4f, 0.63f, 0.42f), new Turf(24f, 0.37f, 0.58f, 0.41f) });

            // South of the walls: the orchard's gold-green, drying out into the Lists' summer turf
            // and on along the south bank of the river.
            System.Func<float, float, float> south = (x, z) =>
            {
                if (x > 38f && z > RiverZ(x)) return -10f;
                float d = -84f - z + Wander(x, z);
                return Mathf.Min(d, (RiverEdgeDistance(new Vector3(x, 0f, z)) - 2.7f) * 2.2f);
            };
            Shade(g, "OrchardGround", RavineEast + 0.05f, -in1, in1, -78f, y, south, new[]
            {
                meadow, new Turf(9f, 0.63f, 0.74f, 0.42f), new Turf(28f, 0.64f, 0.74f, 0.42f), new Turf(42f, 0.72f, 0.76f, 0.46f)
            });

            // Between the river and the town: the hamlet, then the Barony's fields, the wildflower
            // meadow and the farm, all the way to the east wall.
            System.Func<float, float, float> wall = (x, z) =>
            {
                var p = new Vector3(x, 0f, z);
                return (InTown(p) ? -1f : 1f) * OuterWallDistance(p) - 1.8f;
            };
            Shade(g, "HamletGround", 40.5f, -128f, in1, -76f, y, (x, z) =>
            {
                if (z < RiverZ(x)) return -10f;
                float d = Mathf.Min(-80f - z + Wander(x, z), (RiverEdgeDistance(new Vector3(x, 0f, z)) - 2.7f) * 2.2f);
                return d < 0f ? d : Mathf.Min(d, wall(x, z) * 2f);
            }, new[] { meadow, new Turf(10f, 0.57f, 0.78f, 0.45f) });
            Shade(g, "BaronyGround", 50f, -84f, in1, 8f, y, (x, z) =>
            {
                float d = Mathf.Min(z + 78f, 2f - z) + Wander(x, z);
                return d < 0f ? d : Mathf.Min(d, wall(x, z) * 1.5f);
            }, new[] { meadow, new Turf(12f, 0.65f, 0.79f, 0.46f) });
            Shade(g, "MeadowGround", 60f, 0f, in1, 70f, y + 0.0008f, (x, z) =>
            {
                float d = Mathf.Min(z - 6f, 64f - z) + Wander(x, z);
                return d < 0f ? d : Mathf.Min(d, wall(x, z) * 1.5f);
            }, new[] { meadow, new Turf(10f, 0.69f, 0.82f, 0.5f) });
            Shade(g, "FarmGround", 62f, 68f, in1, in1, y + 0.0016f, (x, z) =>
            {
                float d = Mathf.Min(z - 76f, x - 72f) + Wander(x, z);
                return d < 0f ? d : Mathf.Min(d, wall(x, z) * 1.5f);
            }, new[] { meadow, new Turf(10f, 0.63f, 0.75f, 0.42f) });

            // The Lists' lane: turf worn to dust, then raked sand, filling the rails end to end.
            Vector3 c = ListsAt;
            System.Func<float, float, float> lane = (x, z) =>
            {
                float qx = Mathf.Abs(x - c.x) - 24f, qz = Mathf.Abs(z - c.z) - 4.6f;
                float outside = new Vector2(Mathf.Max(0f, qx), Mathf.Max(0f, qz)).magnitude + Mathf.Min(0f, Mathf.Max(qx, qz));
                return 4f - outside + 0.45f * Mathf.Sin(x * 0.9f + z * 0.5f) + 0.25f * Mathf.Sin(x * 2.3f - z * 1.1f);
            };
            Shade(g, "ListsWorn", c.x - 31f, c.z - 10.5f, c.x + 31f, c.z + 11f, y + 0.003f, lane,
                new[] { new Turf(0f, 0.72f, 0.76f, 0.46f), new Turf(1.9f, 0.82f, 0.79f, 0.56f) }, 0.6f);
            Shade(g, "ListsSand", c.x - 31f, c.z - 10.5f, c.x + 31f, c.z + 11f, y + 0.007f, (x, z) => lane(x, z) - 1.75f,
                new[] { new Turf(0f, 0.86f, 0.79f, 0.58f), new Turf(1.6f, 0.91f, 0.83f, 0.63f) }, 0.6f, true);
        }

        // One sheet of ground (see the top of the file). `sand`: smooth felt instead of turf.
        static void Shade(Transform parent, string name, float x0, float z0, float x1, float z1, float y,
            System.Func<float, float, float> depth, Turf[] turf, float step = 1.4f, bool sand = false)
        {
            // Split every change of colour into steps too small to notice.
            var from = new List<float>();
            var cols = new List<Color>();
            for (int k = 0; k + 1 < turf.Length; k++)
            {
                Color a = turf[k].Col, b = turf[k + 1].Col;
                float most = Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));
                int n = Mathf.Max(1, Mathf.CeilToInt(most / 0.018f));
                for (int i = 0; i < n; i++)
                {
                    from.Add(Mathf.Lerp(turf[k].Depth, turf[k + 1].Depth, i / (float)n));
                    cols.Add(Color.Lerp(a, b, (i + (k == 0 && i == 0 ? 0.35f : 0.5f)) / n));
                }
            }
            from.Add(turf[turf.Length - 1].Depth);
            cols.Add(turf[turf.Length - 1].Col);

            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            var f = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++) f[i, j] = depth(x0 + i * sx, z0 + j * sz);
            System.Func<float, int> band = d =>
            {
                int k = -1;
                while (k + 1 < from.Count && d >= from[k + 1]) k++;
                return k;
            };
            System.Func<int, int, Vector3> at = (i, j) => new Vector3(x0 + i * sx, y, z0 + j * sz);
            var sheets = new FacedMesh[cols.Count];
            for (int k = 0; k < sheets.Length; k++) sheets[k] = new FacedMesh();
            var poly = new List<Vector4>();
            for (int j = 0; j < nz; j++)
            {
                int runBand = -1, runFrom = 0;
                for (int i = 0; i <= nx; i++)
                {
                    int lo = -2, hi = -2;
                    if (i < nx)
                    {
                        int a = band(f[i, j]), b = band(f[i + 1, j]), c = band(f[i, j + 1]), d = band(f[i + 1, j + 1]);
                        lo = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d));
                        hi = Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d));
                    }
                    // Squares all of one colour are joined up into long strips.
                    bool plain = lo == hi && lo >= 0;
                    if (runBand >= 0 && (!plain || lo != runBand))
                    {
                        Vector3 p = at(runFrom, j), q = at(runFrom, j + 1), r = at(i, j + 1), s = at(i, j);
                        sheets[runBand].Tri(p, q, r, Vector3.up, Flat2(p) / 2.5f, Flat2(q) / 2.5f, Flat2(r) / 2.5f);
                        sheets[runBand].Tri(p, r, s, Vector3.up, Flat2(p) / 2.5f, Flat2(r) / 2.5f, Flat2(s) / 2.5f);
                        runBand = -1;
                    }
                    if (plain) { if (runBand < 0) { runBand = lo; runFrom = i; } continue; }
                    if (i >= nx || hi < 0) continue;
                    Vector4 v0 = Corner(at(i, j), f[i, j]), v1 = Corner(at(i, j + 1), f[i, j + 1]), v2 = Corner(at(i + 1, j + 1), f[i + 1, j + 1]), v3 = Corner(at(i + 1, j), f[i + 1, j]);
                    for (int k = Mathf.Max(0, lo); k <= hi; k++)
                        for (int half = 0; half < 2; half++)
                        {
                            poly.Clear();
                            poly.Add(v0); poly.Add(half == 0 ? v1 : v2); poly.Add(half == 0 ? v2 : v3);
                            Keep(poly, from[k], 1f);
                            if (k + 1 < from.Count) Keep(poly, from[k + 1], -1f);
                            for (int m = 1; m + 1 < poly.Count; m++)
                            {
                                Vector3 p = new Vector3(poly[0].x, y, poly[0].z), q = new Vector3(poly[m].x, y, poly[m].z), r = new Vector3(poly[m + 1].x, y, poly[m + 1].z);
                                sheets[k].Tri(p, q, r, Vector3.up, Flat2(p) / 2.5f, Flat2(q) / 2.5f, Flat2(r) / 2.5f);
                            }
                        }
                }
            }
            for (int k = 0; k < sheets.Length; k++)
                sheets[k].Build(parent, name, sand ? PatchworkAssets.Felt(cols[k]) : PatchworkAssets.Grass(cols[k]), false);
        }

        static Vector2 Flat2(Vector3 p) { return new Vector2(p.x, p.z); }

        // A corner of a square with its depth tucked in w.
        static Vector4 Corner(Vector3 p, float d) { return new Vector4(p.x, p.y, p.z, d); }

        // Cuts away the part of a shape that's shallower (side 1) or deeper (side -1) than `level`.
        static void Keep(List<Vector4> poly, float level, float side)
        {
            var old = poly.ToArray();
            poly.Clear();
            for (int i = 0; i < old.Length; i++)
            {
                Vector4 a = old[i], b = old[(i + 1) % old.Length];
                float da = (a.w - level) * side, db = (b.w - level) * side;
                if (da >= 0f) poly.Add(a);
                if ((da >= 0f) != (db >= 0f)) poly.Add(Vector4.Lerp(a, b, da / (da - db)));
            }
        }

        // The toybox's own walls and the scenery beyond them don't throw shadows: they made a dark
        // band along the south and east sides that stopped dead in a straight line, as if the
        // ground hadn't been finished.
        static void NoWallShadows(LevelKit kit)
        {
            foreach (var r in kit.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var b = r.bounds;
                bool edge = Mathf.Abs(b.center.x) > Half - 3f || Mathf.Abs(b.center.z) > Half - 3f || b.min.y > 45f;
                if (edge && b.max.y > 7f || b.min.y > 45f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
