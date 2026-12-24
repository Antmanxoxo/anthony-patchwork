using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Trees that are grown rather than put together from balls and sticks.
    //   - The branches: a crown is filled with invisible dots, and the tree grows towards
    //     whichever dots are nearest until it has reached them all ("space colonization"), so it
    //     forks and bends the way real branches do. Thick limbs come from how many twigs they
    //     carry, and the trunk spreads into roots.
    //   - The crown: soft knitted puffs at the ends of the branches, covered in cut-out felt
    //     leaves. Pastel trees are in blossom, with a few petals fallen underneath.
    // Growing one takes a moment, so a handful are grown once and shared, turned and scaled.
    public static class CraftTree
    {
        class Shape { public Mesh Wood, Puffs, Leaves, Extra, Petals; }

        const int Kinds = 6;
        static readonly Shape[] leafy = new Shape[Kinds], blossom = new Shape[Kinds];
        static Mesh petal;

        public static void ResetStatics()
        {
            for (int i = 0; i < Kinds; i++) leafy[i] = blossom[i] = null;
            petal = clumpPuff = clumpLeaves = null;
        }

        // Grows a tree into a group whose origin is at its foot. `pick` chooses which shape.
        public static void Grow(Transform parent, float height, Color leaves, Color bark, int pick, bool petalsOnGround = true)
        {
            pick = pick & 0x7fffffff;
            float hue, sat, val;
            Color.RGBToHSV(leaves, out hue, out sat, out val);
            // Pale trees that aren't green are in blossom.
            bool bloom = val > 0.8f && sat < 0.55f && !(hue > 0.17f && hue < 0.48f);
            var set = bloom ? blossom : leafy;
            int k = pick % Kinds;
            if (set[k] == null || set[k].Wood == null) set[k] = Make(k * 7919 + 17, bloom);
            var s = set[k];
            var turn = Quaternion.Euler(0f, (pick * 67) % 360, 0f);
            Part(parent, "TreeWood", s.Wood, PatchworkAssets.Wood(bark), height, turn);
            Part(parent, "TreePuffs", s.Puffs, PatchworkAssets.Knit(Color.Lerp(leaves, new Color(0.12f, 0.14f, 0.2f), bloom ? 0.16f : 0.24f)), height, turn);
            Part(parent, "TreeLeaves", s.Leaves, PatchworkAssets.Leaf(leaves), height, turn);
            Part(parent, "TreeExtra", s.Extra, PatchworkAssets.Leaf(bloom ? Color.Lerp(leaves, Color.white, 0.62f) : Color.Lerp(leaves, new Color(1f, 0.97f, 0.7f), 0.3f)), height, turn);
            if (bloom && petalsOnGround)
            {
                var p = Part(parent, "TreePetals", s.Petals, PatchworkAssets.Leaf(Color.Lerp(leaves, Color.white, 0.35f)), height, turn);
                p.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material mat, float scale, Quaternion turn)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        // One petal, a little cupped (for the ones drifting on the breeze), about a unit long.
        public static Mesh Petal()
        {
            if (petal != null) return petal;
            var b = new Builder();
            b.Leaf(new Vector3(0f, 0f, -0.5f), Vector3.forward, Vector3.up, Vector3.up, 1f, 0.7f, 0.2f);
            petal = b.Make("Petal");
            return petal;
        }

        // ---------------------------------------------------------------- A coat of leaves

        public struct Puff
        {
            public Vector3 At, Size;     // Size: across, up, across (like a sphere's scale)
            public Puff(Vector3 at, Vector3 size) { At = at; Size = size; }
        }

        // Felt leaves all over a set of soft balls (the crown of a special tree that's built by
        // hand). `count` is how many, `length` how long each is in metres.
        public static void Coat(Transform parent, IList<Puff> puffs, int count, float length, Color colour, int seed)
        {
            var rng = new System.Random(seed);
            var main = new Builder();
            var light = new Builder();
            Vector3 mid = Vector3.zero;
            foreach (var p in puffs) mid += p.At / puffs.Count;
            Scatter(rng, puffs, mid, count, length, (i, at, axis, side, n) => (i % 4 == 0 ? light : main).Leaf(at, axis, side, n, length * (0.8f + (float)rng.NextDouble() * 0.5f), 0.6f, 0.12f));
            Own(parent, main, "CoatLeaves", PatchworkAssets.Leaf(colour));
            Own(parent, light, "CoatLight", PatchworkAssets.Leaf(Color.Lerp(colour, new Color(1f, 0.97f, 0.7f), 0.22f)));
        }

        static Transform Own(Transform parent, Builder b, string name, Material mat)
        {
            var mesh = b.Make(name);
            var r = Part(parent, name, mesh, mat, 1f, Quaternion.identity);
            r.gameObject.AddComponent<OwnedMesh>().Mesh = mesh;
            return r.transform;
        }

        // Points spread over the outside of the balls (never inside another one), each with the
        // way a leaf there should lie: along the surface, hanging a bit, its tip lifted clear.
        static void Scatter(System.Random rng, IList<Puff> puffs, Vector3 mid, int count, float length, System.Action<int, Vector3, Vector3, Vector3, Vector3> put)
        {
            float total = 0f;
            foreach (var p in puffs) total += p.Size.x * p.Size.y;
            var taken = new List<Vector3>(count);
            for (int made = 0; made < count;)
            {
                // Three goes at each leaf, keeping the one furthest from the rest: no bald patches.
                int best = -1;
                float room = -1f;
                Vector3 at = Vector3.zero, d = Vector3.up;
                for (int go = 0; go < 9 && (go < 3 || best < 0); go++)
                {
                    float pick = (float)rng.NextDouble() * total;
                    int j = 0;
                    while (j < puffs.Count - 1 && pick > puffs[j].Size.x * puffs[j].Size.y) { pick -= puffs[j].Size.x * puffs[j].Size.y; j++; }
                    Vector3 dir = OnBall(rng), q = puffs[j].At + Vector3.Scale(dir, puffs[j].Size * 0.5f);
                    bool hidden = false;
                    for (int o = 0; o < puffs.Count && !hidden; o++)
                    {
                        if (o == j) continue;
                        Vector3 e = q - puffs[o].At, h = puffs[o].Size * 0.47f;
                        hidden = new Vector3(e.x / h.x, e.y / h.y, e.z / h.z).sqrMagnitude < 1f;
                    }
                    if (hidden) continue;
                    float near = 1e9f;
                    for (int i = 0; i < taken.Count; i++) { float m = (taken[i] - q).sqrMagnitude; if (m < near) near = m; }
                    if (near <= room) continue;
                    room = near; best = j; at = q; d = dir;
                }
                if (best < 0) { count--; continue; }
                taken.Add(at);
                Vector3 half = puffs[best].Size * 0.5f;
                Vector3 outward = new Vector3(d.x / half.x, d.y / half.y, d.z / half.z).normalized;
                Vector3 along = OnBall(rng) + Vector3.down * 0.7f;
                along = (along - outward * Vector3.Dot(along, outward)).normalized;
                Vector3 axis = (along + outward * 0.45f).normalized;
                Vector3 side = Vector3.Cross(outward, axis).normalized;
                // The light falls on a leaf as it would on the whole crown, not on each scrap by
                // itself, so the tree reads as one soft shape and not as confetti.
                Vector3 n = (outward * 0.65f + (at - mid).normalized * 0.45f).normalized;
                put(made++, at - outward * length * 0.06f, axis, side, n);
            }
        }

        static Vector3 OnBall(System.Random rng)
        {
            float y = (float)rng.NextDouble() * 2f - 1f, a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        // Leaves lying about on the ground, gathered into one mesh per colour.
        public class Litter
        {
            readonly Builder b = new Builder();
            public void Add(Vector3 at, Vector3 up, float yaw, float length)
            {
                var turn = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, yaw, 0f);
                b.Leaf(at + up * 0.012f, turn * Vector3.forward, turn * Vector3.right, up, length, 0.62f, 0.08f);
            }
            public void Build(Transform parent, string name, Color colour)
            {
                Own(parent, b, name, PatchworkAssets.Leaf(colour)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // One small clump of leaves at the end of a twig, `size` across. (One shape, shared.)
        static Mesh clumpPuff, clumpLeaves;

        public static void Clump(Transform parent, Vector3 at, Vector3 size, Color colour, int pick)
        {
            if (clumpPuff == null)
            {
                var one = new List<Puff> { new Puff(Vector3.zero, Vector3.one) };
                var ball = new Builder();
                ball.Ball(one[0], one, Vector3.zero);
                clumpPuff = ball.Make("ClumpPuff");
                var rng = new System.Random(3);
                var b = new Builder();
                Scatter(rng, one, Vector3.zero, 64, 0.34f, (i, p, axis, side, n) => b.Leaf(p, axis, side, n, 0.28f + (float)rng.NextDouble() * 0.14f, 0.7f, 0.12f));
                clumpLeaves = b.Make("ClumpLeaves");
            }
            var turn = Quaternion.Euler(0f, pick * 71f, 0f);
            foreach (bool leaves in new[] { false, true })
            {
                var r = Part(parent, leaves ? "ClumpLeaves" : "ClumpPuff", leaves ? clumpLeaves : clumpPuff,
                    leaves ? PatchworkAssets.Leaf(colour) : PatchworkAssets.Felt(Color.Lerp(colour, new Color(0.2f, 0.22f, 0.12f), 0.3f)), 1f, turn);
                r.transform.localPosition = at;
                r.transform.localScale = size;
            }
        }

        // ---------------------------------------------------------------- Growing one

        // (All in a tree one unit high.)
        static Shape Make(int seed, bool bloom)
        {
            var rng = new System.Random(seed);
            System.Func<float> R = () => (float)rng.NextDouble();
            var crown = new Vector3(0f, 0.7f, 0f);
            var reach = new Vector3(0.27f + R() * 0.03f, 0.19f + R() * 0.03f, 0.27f + R() * 0.03f);

            // The dots to grow towards, more of them near the outside.
            var dots = new List<Vector3>();
            for (int i = 0; i < 100; i++) dots.Add(crown + Vector3.Scale(OnBall(rng) * Mathf.Pow(R(), 0.35f), reach));

            // A trunk with a slight bend, then branches.
            var at = new List<Vector3>();
            var from = new List<int>();
            float bend = R() * 6f;
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                at.Add(new Vector3(Mathf.Sin(t * 2.6f + bend) - Mathf.Sin(bend), 0f, Mathf.Cos(t * 2.2f + bend) - Mathf.Cos(bend)) * 0.028f + Vector3.up * (t * 0.44f - 0.03f));
                from.Add(i - 1);
            }
            const float step = 0.05f;
            for (int round = 0; round < 40 && dots.Count > 0; round++)
            {
                var pull = new Vector3[at.Count];
                foreach (var p in dots)
                {
                    int near = -1;
                    float best = float.MaxValue;
                    for (int i = 5; i < at.Count; i++) { float d = (at[i] - p).sqrMagnitude; if (d < best) { best = d; near = i; } }
                    if (near >= 0) pull[near] += (p - at[near]).normalized;
                }
                int had = at.Count;
                for (int i = 5; i < had; i++)
                {
                    if (pull[i].sqrMagnitude < 0.01f) continue;
                    Vector3 way = (pull[i].normalized + OnBall(rng) * 0.22f + Vector3.up * 0.08f).normalized;
                    Vector3 next = at[i] + way * step;
                    bool crowded = false;
                    for (int j = 0; j < at.Count && !crowded; j++) crowded = (at[j] - next).sqrMagnitude < step * step * 0.3f;
                    if (crowded) continue;
                    at.Add(next);
                    from.Add(i);
                }
                dots.RemoveAll(p => { foreach (var q in at) if ((q - p).sqrMagnitude < 0.0064f) return true; return false; });
                if (at.Count == had) break;
            }

            // How thick each piece is: as thick as everything it carries.
            var thick = new float[at.Count];
            var tips = new List<int>();
            for (int i = at.Count - 1; i >= 0; i--)
            {
                if (thick[i] == 0f) { thick[i] = Mathf.Pow(0.0052f, 2.2f); tips.Add(i); }
                if (from[i] >= 0) thick[from[i]] += thick[i];
            }
            for (int i = 0; i < thick.Length; i++) thick[i] = Mathf.Pow(thick[i], 1f / 2.2f);
            float fat = 0.034f / thick[0];
            for (int i = 0; i < thick.Length; i++)
            {
                thick[i] *= fat;
                if (at[i].y < 0.12f) thick[i] *= 1f + 0.9f * Mathf.Pow(1f - Mathf.Clamp01(at[i].y / 0.12f), 2f);
            }
            var wood = new Builder();
            // Each piece carries straight on into the thickest one after it, so limbs are smooth.
            var next1 = new int[at.Count];
            for (int i = 1; i < at.Count; i++) if (next1[from[i]] == 0 || thick[i] > thick[next1[from[i]]]) next1[from[i]] = i;
            var aim = new Vector3[at.Count];
            var across = new Vector3[at.Count];
            for (int i = 0; i < at.Count; i++)
            {
                Vector3 into = i > 0 ? (at[i] - at[from[i]]).normalized : Vector3.up;
                aim[i] = next1[i] > 0 ? (into + (at[next1[i]] - at[i]).normalized).normalized : into;
            }
            across[0] = Vector3.right;
            for (int i = 1; i < at.Count; i++)
            {
                int a = from[i];
                bool on = next1[a] == i;
                across[i] = (across[a] - aim[i] * Vector3.Dot(across[a], aim[i]));
                across[i] = across[i].sqrMagnitude > 0.01f ? across[i].normalized : Vector3.Cross(aim[i], Vector3.forward).normalized;
                if (thick[i] < 0.0062f && next1[i] == 0 && i % 2 == 0) continue;   // (the finest twigs are lost in the leaves)
                Vector3 d = (at[i] - at[a]).normalized;
                wood.Tube(at[a], at[i], on ? aim[a] : d, aim[i], on ? thick[a] : Mathf.Min(thick[a], thick[i] * 1.4f), thick[i], thick[i] > 0.01f ? 8 : 4, across[a], across[i]);
            }
            for (int k = 0; k < 5; k++)
            {
                float a = (k + R() * 0.5f) * Mathf.PI * 0.4f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p0 = o * 0.02f + Vector3.up * 0.05f, p1 = o * 0.065f + Vector3.up * 0.016f, p2 = o * (0.11f + R() * 0.03f) + Vector3.down * 0.012f;
                Vector3 d0 = (p1 - p0).normalized, d1 = (p2 - p1).normalized;
                wood.Tube(p0, p1, d0, (d0 + d1).normalized, 0.022f, 0.015f, 6);
                wood.Tube(p1, p2, (d0 + d1).normalized, d1, 0.015f, 0.006f, 6);
            }

            // A puff at the end of the branches that are furthest apart.
            var puffs = new List<Puff>();
            var left = new List<Vector3>();
            foreach (int i in tips) if (at[i].y > 0.5f) left.Add(at[i]);
            if (left.Count == 0) left.Add(crown);
            left.Sort((p, q) => q.y.CompareTo(p.y));
            var chosen = new List<Vector3> { left[0] };
            while (chosen.Count < 9 && chosen.Count < left.Count)
            {
                Vector3 best = left[0];
                float far = -1f;
                foreach (var p in left)
                {
                    float d = float.MaxValue;
                    foreach (var q in chosen) d = Mathf.Min(d, (p - q).sqrMagnitude);
                    if (d > far) { far = d; best = p; }
                }
                chosen.Add(best);
            }
            foreach (var p in chosen)
            {
                float d = 0.21f + R() * 0.06f;
                puffs.Add(new Puff(Vector3.Lerp(p, crown, 0.12f), new Vector3(d, d * 0.82f, d)));
            }
            puffs.Add(new Puff(crown + Vector3.up * 0.01f, new Vector3(0.36f, 0.26f, 0.36f)));
            var ball = new Builder();
            foreach (var p in puffs) ball.Ball(p, puffs, crown);

            // The leaves, and a second colour among them: lighter leaves, or blossom.
            var leaves = new Builder();
            var extra = new Builder();
            Scatter(rng, puffs, crown, bloom ? 300 : 340, 0.07f, (i, p, axis, side, n) =>
            {
                if (!bloom && i % 4 == 0) extra.Leaf(p, axis, side, n, 0.062f + R() * 0.03f, 0.6f, 0.12f);
                else leaves.Leaf(p, axis, side, n, 0.062f + R() * 0.03f, bloom ? 0.75f : 0.6f, 0.12f);
            });
            var fallen = new Builder();
            if (bloom)
            {
                Scatter(rng, puffs, crown, 85, 0.05f, (i, p, axis, side, n) => extra.Flower(p + n * 0.016f, n, 0.03f + R() * 0.012f, R() * 6f));
                for (int i = 0; i < 26; i++)
                {
                    float a = R() * Mathf.PI * 2f, d = 0.08f + Mathf.Sqrt(R()) * 0.42f, b = R() * Mathf.PI * 2f;
                    var way = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    fallen.Leaf(new Vector3(Mathf.Cos(a) * d, 0.007f, Mathf.Sin(a) * d), way, Vector3.Cross(Vector3.up, way), Vector3.up, 0.026f + R() * 0.014f, 0.75f, 0.1f);
                }
            }
            return new Shape
            {
                Wood = wood.Make("TreeWood"), Puffs = ball.Make("TreePuffs"), Leaves = leaves.Make("TreeLeaves"),
                Extra = extra.Make("TreeExtra"), Petals = bloom ? fallen.Make("TreePetals") : null
            };
        }

        // ---------------------------------------------------------------- Ivy

        // Ivy climbing a wall: stems that wander up from the foot, with felt leaves either side,
        // thinning out as they go. `foot` is the middle of the wall's bottom edge, `along` runs
        // along the wall and `face` points out of it.
        public static void Ivy(Transform parent, Vector3 foot, Vector3 along, Vector3 face, float width, float height, int seed, Color colour)
        {
            var rng = new System.Random(seed * 31 + 7);
            System.Func<float> R = () => (float)rng.NextDouble();
            var stems = new Builder();
            var main = new Builder();
            var light = new Builder();
            int runs = Mathf.Clamp(Mathf.RoundToInt(width * 0.9f), 3, 6);
            float home = (R() - 0.5f) * width * 0.35f;
            int n = 0;
            for (int s = 0; s < runs; s++)
            {
                float x = home + (s - (runs - 1) * 0.5f) * width * 0.09f, y = 0.05f, lean = (s - (runs - 1) * 0.5f) * 0.28f + (R() - 0.5f) * 0.3f;
                float top = height * (0.5f + R() * 0.45f);
                Vector2 was = new Vector2(x, y);
                while (y < top)
                {
                    lean = Mathf.Clamp(lean + (R() - 0.5f) * 0.55f, -0.95f, 0.95f);
                    if (Mathf.Abs(x) > width * 0.42f) lean = -Mathf.Sign(x) * 0.5f;
                    x += lean * 0.2f;
                    y += 0.2f;
                    var now = new Vector2(x, y);
                    Vector3 a = foot + along * was.x + Vector3.up * was.y + face * 0.03f, b = foot + along * now.x + Vector3.up * now.y + face * 0.03f;
                    Vector3 d = (b - a).normalized;
                    float r = Mathf.Lerp(0.045f, 0.015f, y / height);
                    stems.Tube(a, b, d, d, r, r * 0.95f, 4);
                    was = now;
                    // Leaves: thick near the foot, sparse near the top.
                    int bunch = R() < Mathf.Lerp(1.3f, 0.35f, y / top) ? 2 : 1;
                    for (int i = 0; i < bunch; i++)
                    {
                        float side = (n % 2 == 0 ? 1f : -1f), out0 = R() * 0.24f;
                        Vector3 p = b + along * side * (0.05f + out0) + Vector3.up * (R() - 0.5f) * 0.22f + face * (0.03f + R() * 0.07f);
                        Vector3 way = (along * side * (0.5f + R() * 0.5f) + Vector3.down * (0.35f + R() * 0.5f) + face * 0.28f).normalized;
                        Vector3 across = Vector3.Cross(face, way).normalized;
                        (n % 3 == 0 ? light : main).Leaf(p, way, across, (face + Vector3.up * 0.35f + along * side * 0.2f).normalized, 0.2f + R() * 0.14f, 0.85f, 0.14f);
                        n++;
                    }
                }
            }
            Own(parent, stems, "IvyStems", PatchworkAssets.Wood(new Color(0.42f, 0.32f, 0.24f)));
            Own(parent, main, "IvyLeaves", PatchworkAssets.Leaf(colour));
            Own(parent, light, "IvyLight", PatchworkAssets.Leaf(Color.Lerp(colour, new Color(0.85f, 0.95f, 0.55f), 0.35f)));
        }

        // ---------------------------------------------------------------- Making meshes

        class Builder
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            int Add(Vector3 p, Vector3 normal, float a, float b)
            {
                v.Add(p); n.Add(normal); uv.Add(new Vector2(a, b));
                return v.Count - 1;
            }

            // A cut-out felt leaf: six corners, folded a little down the middle.
            public void Leaf(Vector3 at, Vector3 axis, Vector3 side, Vector3 normal, float length, float width, float fold)
            {
                float w = length * width * 0.5f;
                Vector3 up = Vector3.Cross(axis, side).normalized;
                if (Vector3.Dot(up, normal) < 0f) up = -up;
                Vector3 lift = up * length * fold;
                float u0 = at.x * 3f + at.z * 2f, v0 = at.y * 3f;
                int b = Add(at, normal, u0, v0);
                int r1 = Add(at + axis * length * 0.32f + side * w + lift, (normal + side * 0.2f).normalized, u0 + 0.1f, v0 + 0.06f);
                int r2 = Add(at + axis * length * 0.7f + side * w * 0.72f + lift * 0.6f, (normal + side * 0.2f).normalized, u0 + 0.08f, v0 + 0.14f);
                int tip = Add(at + axis * length, normal, u0, v0 + 0.2f);
                int l2 = Add(at + axis * length * 0.7f - side * w * 0.72f + lift * 0.6f, (normal - side * 0.2f).normalized, u0 - 0.08f, v0 + 0.14f);
                int l1 = Add(at + axis * length * 0.32f - side * w + lift, (normal - side * 0.2f).normalized, u0 - 0.1f, v0 + 0.06f);
                Tri(b, r1, r2); Tri(b, r2, tip); Tri(b, tip, l2); Tri(b, l2, l1);
            }

            // Five little petals, open flat.
            public void Flower(Vector3 at, Vector3 normal, float r, float turn)
            {
                Vector3 x = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(normal, x);
                for (int k = 0; k < 5; k++)
                {
                    float a = turn + k * Mathf.PI * 0.4f;
                    System.Func<float, float, Vector3> p = (ang, d) => at + (x * Mathf.Cos(ang) + y * Mathf.Sin(ang)) * d * r + normal * d * d * r * 0.25f;
                    int c = Add(at, normal, 0.5f, 0.5f), l = Add(p(a - 0.52f, 0.72f), normal, 0.4f, 0.6f), t0 = Add(p(a, 1f), normal, 0.5f, 0.7f), q = Add(p(a + 0.52f, 0.72f), normal, 0.6f, 0.6f);
                    Tri(c, l, t0); Tri(c, t0, q);
                }
            }

            void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }

            // A round length of branch, each end square to its own direction so bends join up.
            // (The last two say which way is "across" at either end, so the sides line up too.)
            public void Tube(Vector3 a, Vector3 b, Vector3 da, Vector3 db, float ra, float rb, int sides, Vector3 crossA = default(Vector3), Vector3 crossB = default(Vector3))
            {
                Vector3 hint = Mathf.Abs(da.y) < 0.95f ? Vector3.up : Vector3.right;
                Vector3 xa = crossA - da * Vector3.Dot(crossA, da);
                xa = xa.sqrMagnitude > 0.01f ? xa.normalized : Vector3.Cross(da, hint).normalized;
                if (crossB == default(Vector3)) crossB = xa;
                Vector3 xb = (crossB - db * Vector3.Dot(crossB, db)).normalized;
                Vector3 ya = Vector3.Cross(da, xa), yb = Vector3.Cross(db, xb);
                int first = v.Count;
                float len = (b - a).magnitude;
                for (int i = 0; i <= sides; i++)
                {
                    float s = i / (float)sides, ang = s * Mathf.PI * 2f, c = Mathf.Cos(ang), d = Mathf.Sin(ang);
                    Vector3 na = xa * c + ya * d, nb = xb * c + yb * d;
                    Add(a + na * ra, na, s, a.y * 3f);
                    Add(b + nb * rb, nb, s, a.y * 3f + len * 3f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int k = first + i * 2;
                    Facing(k, k + 1, k + 3);
                    Facing(k, k + 3, k + 2);
                }
            }

            // A triangle turned so it faces the way its corners' normals point.
            void Facing(int a, int b, int c)
            {
                bool right = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) >= 0f;
                t.Add(a); t.Add(right ? b : c); t.Add(right ? c : b);
            }

            // A soft ball, leaving out the parts buried in the other balls.
            public void Ball(Puff p, List<Puff> all, Vector3 mid)
            {
                const int Round = 12, Up = 8;
                int first = v.Count;
                var buried = new List<bool>();
                for (int j = 0; j <= Up; j++)
                    for (int i = 0; i <= Round; i++)
                    {
                        float a = i / (float)Round * Mathf.PI * 2f, b = j / (float)Up * Mathf.PI;
                        var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                        Vector3 q = p.At + Vector3.Scale(d, p.Size * 0.5f);
                        Add(q, (d * 0.75f + (q - mid).normalized * 0.35f).normalized, i / (float)Round * 2f, j / (float)Up);
                        bool under = false;
                        foreach (var o in all)
                        {
                            if (o.At == p.At) continue;
                            Vector3 e = q - o.At, h = o.Size * 0.46f;
                            if (new Vector3(e.x / h.x, e.y / h.y, e.z / h.z).sqrMagnitude < 1f) { under = true; break; }
                        }
                        buried.Add(under);
                    }
                for (int j = 0; j < Up; j++)
                    for (int i = 0; i < Round; i++)
                    {
                        int k = j * (Round + 1) + i, m = k + Round + 1;
                        if (j > 0 && !(buried[k] && buried[k + 1] && buried[m + 1])) Facing(first + k, first + k + 1, first + m + 1);
                        if (j < Up - 1 && !(buried[k] && buried[m + 1] && buried[m])) Facing(first + k, first + m + 1, first + m);
                    }
            }

            public Mesh Make(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }
    }
}
