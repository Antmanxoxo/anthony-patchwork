using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Felt koi that cruise just under the surface of the ponds, the canal and the river, backs
    // showing and tails swinging. (They follow the same lazy ovals as the museum's fish.)
    public static class Koi
    {
        static Mesh body, marks, eyes, tail;

        public static void ResetStatics() { body = marks = eyes = tail = null; }

        // A few circling a pond whose water is `rx` by `rz` metres from middle to edge.
        public static void InPond(LevelKit kit, Vector3 pond, float surface, float rx, float rz, int count)
        {
            var root = kit.Group("Koi", Vector3.zero);
            for (int i = 0; i < count; i++)
            {
                float k = i % 2 == 0 ? 1f : 0.72f;
                Swim(root, pond + Vector3.up * surface, rx * k, rz * k, (i % 2 == 0 ? 1f : -1f) * (13f + i * 1.5f), i * 360f / count, 0.95f + (i % 3) * 0.18f, i);
            }
        }

        // Up one side of the canal and back down the other, a stretch each.
        public static void InCanal(LevelKit kit, float x, float surface, float z0, float z1)
        {
            var root = kit.Group("Koi", Vector3.zero);
            int n = 0;
            for (float z = z0 + 8f; z < z1; z += 17f, n++)
                for (int i = 0; i < 2; i++)
                    Swim(root, new Vector3(x + (i == 0 ? 0.9f : -0.9f), surface, z + i * 4f), 1.5f + i * 0.3f, 6.5f, (n % 2 == 0 ? 1f : -1f) * (9f + i * 2f), n * 77f + i * 160f, 1.15f + (n + i) % 3 * 0.2f, n + i);
        }

        // Little circles here and there along a river.
        public static void InRiver(LevelKit kit, Vector2[] path, float surface)
        {
            var root = kit.Group("Koi", Vector3.zero);
            int n = 0;
            for (int i = 5; i < path.Length - 6; i += 4, n++)
                Swim(root, new Vector3(path[i].x, surface, path[i].y), 2.6f, 2.2f + n % 3 * 0.4f, (n % 2 == 0 ? 1f : -1f) * (16f + n % 3 * 3f), n * 77f, 1.2f + n % 3 * 0.2f, n);
        }

        static void Swim(Transform root, Vector3 water, float rx, float rz, float speed, float angle, float size, int look)
        {
            if (body == null) Make();
            var fish = new GameObject("Koi").transform;
            fish.SetParent(root, false);
            fish.localScale = Vector3.one * size;
            Color cream = new Color(0.99f, 0.95f, 0.88f), orange = new Color(0.97f, 0.45f, 0.2f), gold = new Color(1f, 0.78f, 0.3f), rose = new Color(0.98f, 0.62f, 0.66f), ink = new Color(0.22f, 0.22f, 0.32f);
            Color[] main = { cream, orange, cream, gold }, mark = { orange, cream, ink, rose };
            var skin = PatchworkAssets.Leaf(main[look % 4]);
            Piece(fish, "Body", body, skin);
            Piece(fish, "Marks", marks, PatchworkAssets.Felt(mark[look % 4]));
            Piece(fish, "Eyes", eyes, PatchworkAssets.Plain(new Color(0.08f, 0.07f, 0.1f), 0.6f));
            var t = Piece(fish, "Tail", tail, PatchworkAssets.Leaf(mark[look % 4]));
            t.localPosition = new Vector3(0f, 0f, -0.36f);
            var s = fish.gameObject.AddComponent<FishSwim>();
            // Half in and half out, so the backs show like felt sewn onto the water.
            s.Center = water + Vector3.down * 0.035f * size;
            s.RadiusX = rx; s.RadiusZ = rz;
            s.Speed = speed; s.Angle = angle;
            s.Bob = 0f; s.Bank = 0f;
            s.Wiggle = 7f; s.WiggleSpeed = 3.2f;
            s.Tail = t; s.TailSwing = 26f;
            fish.position = s.Center + new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * rx, 0f, Mathf.Cos(angle * Mathf.Deg2Rad) * rz);
        }

        static Transform Piece(Transform fish, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(fish, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        // How wide the fish is along its length: s runs 0 at the nose to 1 at the tail.
        static float Width(float s) { return 0.15f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(s * 0.93f + 0.02f), 0.62f)), 0.8f); }

        // The thin parts ride higher, so its whole back is level with the top of the water.
        static float Spine(float w) { return 0.055f * (1f - Mathf.Clamp01(w / 0.15f)); }

        // (About a metre long, nose along +z.)
        static void Make()
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            const int Along = 11, Round = 10;
            for (int i = 0; i <= Along; i++)
                for (int k = 0; k < Round; k++)
                {
                    float s = i / (float)Along, a = k / (float)Round * Mathf.PI * 2f, w = Mathf.Max(0.004f, Width(s));
                    v.Add(new Vector3(Mathf.Cos(a) * w, Spine(w) + Mathf.Sin(a) * w * 0.72f, 0.42f - s * 0.82f));
                }
            for (int i = 0; i < Along; i++)
                for (int k = 0; k < Round; k++)
                {
                    int a = i * Round + k, b = i * Round + (k + 1) % Round;
                    t.Add(a); t.Add(a + Round); t.Add(b);
                    t.Add(b); t.Add(a + Round); t.Add(b + Round);
                }
            // Side fins, spread flat, and one along the back.
            for (int s = -1; s <= 1; s += 2)
                Fan(v, t, new Vector3(s * 0.1f, 0.055f, 0.17f), new Vector3(s * 0.3f, 0.05f, 0.1f), new Vector3(s * 0.31f, 0.05f, -0.02f), new Vector3(s * 0.2f, 0.05f, -0.06f), new Vector3(s * 0.1f, 0.055f, 0.04f));
            Fan(v, t, new Vector3(0f, 0.09f, 0.1f), new Vector3(0f, 0.17f, 0.02f), new Vector3(0f, 0.16f, -0.1f), new Vector3(0f, 0.07f, -0.16f));
            body = Done("KoiBody", v, t);

            // Three patches sewn on its back.
            v = new List<Vector3>(); t = new List<int>();
            Patch(v, t, 0.24f, 0.62f, 0.1f);
            Patch(v, t, 0.5f, 0.75f, 0.12f);
            Patch(v, t, 0.76f, 0.8f, 0.07f);
            marks = Done("KoiMarks", v, t);

            v = new List<Vector3>(); t = new List<int>();
            for (int s = -1; s <= 1; s += 2) Bead(v, t, new Vector3(s * 0.082f, 0.075f, 0.3f), 0.024f);
            eyes = Done("KoiEyes", v, t);

            v = new List<Vector3>(); t = new List<int>();
            Fan(v, t, new Vector3(0f, 0.06f, 0.04f), new Vector3(-0.05f, 0.055f, -0.08f), new Vector3(-0.18f, 0.055f, -0.23f), new Vector3(-0.14f, 0.055f, -0.33f), new Vector3(0f, 0.055f, -0.17f), new Vector3(0.14f, 0.055f, -0.33f), new Vector3(0.18f, 0.055f, -0.23f), new Vector3(0.05f, 0.055f, -0.08f));
            tail = Done("KoiTail", v, t);
            var up = new Vector3[v.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
            tail.normals = up;   // (flat felt: lit the same all over)
        }

        static void Fan(List<Vector3> v, List<int> t, params Vector3[] p)
        {
            int f = v.Count;
            v.AddRange(p);
            bool flat = Vector3.Cross(p[1] - p[0], p[2] - p[0]).y >= 0f;
            for (int i = 1; i < p.Length - 1; i++) { t.Add(f); t.Add(flat ? f + i : f + i + 1); t.Add(flat ? f + i + 1 : f + i); }
        }

        // A blob that hugs the back, centred `s` of the way along.
        static void Patch(List<Vector3> v, List<int> t, float s, float wide, float len)
        {
            int f = v.Count;
            System.Func<float, float, Vector3> on = (along, side) =>
            {
                float w = Width(along) + 0.004f, a = Mathf.PI * 0.5f - side * wide * Mathf.PI * 0.5f;
                return new Vector3(Mathf.Cos(a) * w, Spine(Width(along)) + Mathf.Sin(a) * w * 0.72f, 0.42f - along * 0.82f);
            };
            v.Add(on(s, 0f));
            const int N = 10;
            for (int ring = 1; ring <= 2; ring++)
                for (int k = 0; k < N; k++)
                {
                    float a = k / (float)N * Mathf.PI * 2f, r = ring * 0.5f * (1f + 0.14f * Mathf.Sin(a * 3f + s * 20f));
                    v.Add(on(s + Mathf.Cos(a) * len * r, Mathf.Sin(a) * r));
                }
            for (int k = 0; k < N; k++)
            {
                int a = f + 1 + k, b = f + 1 + (k + 1) % N;
                t.Add(f); t.Add(b); t.Add(a);
                t.Add(a); t.Add(b + N); t.Add(a + N);
                t.Add(a); t.Add(b); t.Add(b + N);
            }
        }

        static void Bead(List<Vector3> v, List<int> t, Vector3 c, float r)
        {
            int f = v.Count;
            Vector3[] d = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            foreach (var p in d) v.Add(c + p * r);
            for (int k = 0; k < 4; k++)
            {
                int a = f + 1 + k, b = f + 1 + (k + 1) % 4;
                t.Add(f); t.Add(b); t.Add(a);
                t.Add(f + 5); t.Add(a); t.Add(b);
            }
        }

        static Mesh Done(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            var uv = new List<Vector2>();
            foreach (var p in v) uv.Add(new Vector2(p.x, p.z) * 2f);
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }
}
