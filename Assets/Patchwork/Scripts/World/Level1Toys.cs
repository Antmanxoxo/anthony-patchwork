using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Things to play with in the quiet stretches of country between places:
    //   - rope rides (RopeRide) from the tops of the tall things you can climb, so getting to the
    //     top is the start of something: the Lookout Oak over the river to Gate Hamlet, the Old
    //     Watchtower, Spindle Hill and the Old Abbey's tower
    //   - the blanket toss (BlanketToss), on the green outside the Toybox Gate
    //   - ninepins (SkittleAlley), on the meadow between the Lists and the orchard
    // Runs after everything else in the country is up. Each one looks for ground that's really
    // free, and a rope is only strung where there's a clear run all the way down.
    public static partial class Level1Builder
    {
        static readonly Color[] RopeCols = { new Color(0.95f, 0.55f, 0.28f), new Color(0.36f, 0.56f, 0.82f), new Color(0.72f, 0.5f, 0.85f), new Color(0.88f, 0.35f, 0.38f), new Color(0.4f, 0.68f, 0.45f) };

        static void Toys(LevelKit kit)
        {
            RoomBegin(kit);
            int ropes = 0;
            var oak = kit.Root.Find("OakDeck");
            if (oak != null)
            {
                Vector3 d = oak.position + Vector3.up * 0.125f;
                if (RopeWay(kit, "oak", new[] { d + new Vector3(0.2f, 0f, 2.2f) }, new Vector3(0f, 0f, 1f), new Vector3(86f, 0f, -103f), 8, 0)) ropes++;
            }
            Vector3 top;
            if (Topmost(kit, "TowerTop", new Vector3(-134f, 0f, 42f), out top)
                && RopeWay(kit, "watchtower", new[] { top + Ang(0f) * 2f }, Ang(0f), new Vector3(-100f, 0f, 38f), 7, 1)) ropes++;
            var brow = new List<Vector3>();
            for (int k = 0; k < 9; k++)
            {
                Vector3 p = HillCentre + Ang(-106f + (k % 2 == 0 ? k : -k) * 5f) * 6.2f;
                p.y = HillHeight(p.x, p.z);
                brow.Add(p);
            }
            if (RopeWay(kit, "hill", brow.ToArray(), Vector3.zero, new Vector3(-84f, 0f, -12f), 9, 2, 0.9f)) ropes++;
            if (Topmost(kit, "TowerTop", new Vector3(-118f, 0f, 121f), out top)
                && RopeWay(kit, "abbey", new[] { top + Ang(-22.5f) * 2.1f, top + Ang(-67.5f) * 2.1f, top + Ang(22.5f) * 2.1f }, Vector3.zero, new Vector3(-74f, 0f, 104f), 9, 3)) ropes++;
            var board = kit.Root.Find("DivingBoard");
            if (board != null && RopeWay(kit, "keep", new[] { board.position + new Vector3(0f, 0.08f, -0.9f) }, Vector3.back, new Vector3(-9f, 0f, 63f), 8, 4))
            {
                ropes++;
                // The board's only a plank wide, so the posts get a bit of staging to stand on.
                kit.Block(board.position + new Vector3(0f, 0.02f, -0.9f), new Vector3(2.5f, 0.14f, 1.3f), new Color(0.74f, 0.57f, 0.4f), "RopeStage", PatchworkAssets.Planks(new Color(0.74f, 0.57f, 0.4f)));
            }
            Debug.Log("[Level1] " + ropes + " rope rides strung.");
            Vector3 at;
            if (RoomFor(new Vector3(60f, 0f, -88f), 5.6f, out at, 0.6f, 1.5f, 5)) Blanket(kit, at);
            else Debug.Log("[Level1] No room for the blanket toss.");
            if (LaneFor(new Vector3(-10f, 0f, -118f), -90f, 10.4f, 3f, out at)) Ninepins(kit, at, -90f);
            else Debug.Log("[Level1] No room for the ninepins.");
        }

        // Free ground for something long and thin (half this long and wide), pointing this way.
        // Looks out from `near` in rings. Only at what's really there: nothing solid, nothing
        // visible, none of the ways.
        static bool LaneFor(Vector3 near, float yaw, float halfLong, float halfWide, out Vector3 at)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            for (int ring = 0; ring <= 8; ring++)
            {
                int steps = ring == 0 ? 1 : 8 + ring * 2;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps;
                    Vector3 p = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * 1.5f;
                    if (Physics.CheckBox(p + Vector3.up * 1.6f, new Vector3(halfWide, 1.4f, halfLong), rot, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    bool clear = true;
                    for (float along = -halfLong + halfWide; along <= halfLong - halfWide + 0.01f && clear; along += halfWide * 0.8f)
                    {
                        Vector3 q = p + rot * new Vector3(0f, 0f, along);
                        clear = !RoomBusy(q, halfWide + 0.4f) && !NearLane(q, halfWide * 0.8f) && RiverEdgeDistance(q) > halfWide + 2f
                            && Physics.Raycast(q + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 8f, ~(1 << 2), QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y) < 0.1f;
                    }
                    if (!clear) continue;
                    at = p;
                    return true;
                }
            }
            at = near;
            return false;
        }

        // ---------------------------------------------------------------- The blanket toss

        static void Blanket(LevelKit kit, Vector3 c)
        {
            const float half = BlanketToss.Half, top = BlanketToss.Top;
            ClearGrass(c, half + 1.4f);
            var g = kit.Group("BlanketTossDressing", c);
            var toss = kit.Volume<BlanketToss>(c + Vector3.up * 9f, new Vector3(8f, 18f, 8f), "BlanketToss");
            var wood = PatchworkAssets.Wood(TownKit.DarkWood);
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            var red = PatchworkAssets.Felt(new Color(0.88f, 0.35f, 0.38f));
            var cream = PatchworkAssets.Felt(new Color(0.98f, 0.94f, 0.86f));

            // The blanket: four by four big patches on a finer grid, so it can sag.
            const int cells = 12;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var parts = new List<int>[4];
            for (int i = 0; i < 4; i++) parts[i] = new List<int>();
            for (int z = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++)
                {
                    float px = Mathf.Lerp(-half, half, x / (float)cells), pz = Mathf.Lerp(-half, half, z / (float)cells);
                    float hold = (1f - Mathf.Pow(Mathf.Abs(px) / half, 3f)) * (1f - Mathf.Pow(Mathf.Abs(pz) / half, 3f));
                    verts.Add(new Vector3(px, -BlanketToss.Slack * hold, pz));
                    uvs.Add(new Vector2(px, pz) * 0.6f);
                }
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    int v = z * (cells + 1) + x, up = v + cells + 1;
                    parts[(x / 3 + z / 3 * 2) % 4].AddRange(new[] { v, up, up + 1, v, up + 1, v + 1 });
                }
            var mesh = new Mesh { name = "TossBlanket" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 4;
            for (int i = 0; i < 4; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var cloth = new GameObject("TossBlanket");
            cloth.transform.SetParent(kit.Root, false);
            cloth.transform.position = c + Vector3.up * top;
            toss.Cloth = cloth.AddComponent<MeshFilter>();
            toss.Cloth.sharedMesh = mesh;
            cloth.AddComponent<OwnedMesh>().Mesh = mesh;
            cloth.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                red, PatchworkAssets.Print(PatchworkAssets.PrintKind.Gingham, new Color(0.99f, 0.96f, 0.9f), new Color(0.36f, 0.56f, 0.82f)),
                PatchworkAssets.Felt(LevelKit.Palette.Butter), PatchworkAssets.Print(PatchworkAssets.PrintKind.Polka, new Color(0.45f, 0.68f, 0.5f), new Color(0.98f, 0.95f, 0.86f))
            };
            // Its rolled hem, and something solid underneath so nobody walks in under it.
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(kit, new Vector3(-half, top, s * half), new Vector3(half, top, s * half), cream, 0.12f, g);
                Rod(kit, new Vector3(s * half, top, -half), new Vector3(s * half, top, half), cream, 0.12f, g);
            }
            Solid(kit, c + Vector3.up * 0.25f, new Vector3(half * 2f - 0.1f, 0.5f, half * 2f - 0.1f));

            // Six townsfolk: one at each corner, one in the middle of two sides. (Not the side
            // facing the road, which is the way in.)
            Vector3[] spots = { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f) };
            Color[] coats = { new Color(0.36f, 0.56f, 0.82f), new Color(0.93f, 0.72f, 0.32f), new Color(0.72f, 0.5f, 0.8f), new Color(0.45f, 0.66f, 0.45f), new Color(0.85f, 0.45f, 0.4f), new Color(0.62f, 0.46f, 0.34f) };
            toss.Folk = new Transform[spots.Length];
            toss.Arms = new Transform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                Transform arm;
                Vector3 p = c + spots[i] * (half + 0.42f);
                var folk = PegFolk(kit, p, coats[i], i % 2 == 0 ? StrawCol : new Color(0.9f, 0.86f, 0.78f), i % 3, out arm);
                folk.name = "BlanketFolk";
                folk.rotation = Quaternion.LookRotation(c - p);
                arm.localRotation = Quaternion.Euler(-70f, 0f, 0f);
                toss.Folk[i] = folk;
                toss.Arms[i] = arm;
                Solid(kit, p + Vector3.up * 0.7f, new Vector3(0.5f, 1.4f, 0.5f));
            }

            // The bell, hung from a tall striped pole on the side away from the road.
            Vector3 pole = c + new Vector3(-half - 1.7f, 0f, 0f);
            const int bands = 10;
            const float high = 16.4f;
            for (int i = 0; i < bands; i++)
                kit.Deco(PrimitiveType.Cylinder, pole + Vector3.up * (high / bands) * (i + 0.5f), new Vector3(0.34f - i * 0.012f, high / bands * 0.5f, 0.34f - i * 0.012f), i % 2 == 0 ? red : cream);
            kit.Deco(PrimitiveType.Sphere, pole + Vector3.up * (high + 0.2f), Vector3.one * 0.6f, gold);
            Solid(kit, pole + Vector3.up * 3f, new Vector3(0.4f, 6f, 0.4f));
            Rod(kit, pole + Vector3.up * (high - 0.4f), c + new Vector3(0.3f, high - 0.4f, 0f), wood, 0.2f);
            Rod(kit, pole + Vector3.up * (high - 2.2f), c + new Vector3(-half + 0.2f, high - 0.45f, 0f), wood, 0.14f);
            var bell = kit.Group("BlanketBell", c + Vector3.up * (high - 0.5f));
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, -0.35f, 0f), new Vector3(0.06f, 0.35f, 0.06f), wood, default(Vector3), bell);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -1.1f, 0f), new Vector3(1.1f, 1.2f, 1.1f), gold, default(Vector3), bell);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, -1.6f, 0f), new Vector3(1.35f, 0.07f, 1.35f), gold, default(Vector3), bell);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -1.75f, 0f), Vector3.one * 0.26f, wood, default(Vector3), bell);
            toss.Bell = bell;
            var pennant = kit.Group("TossPennant", pole + Vector3.up * (high - 0.1f));
            kit.Deco(PrimitiveType.Cube, new Vector3(-0.8f, 0f, 0f), new Vector3(1.5f, 0.7f, 0.04f), PatchworkAssets.Felt(new Color(0.36f, 0.56f, 0.82f)), default(Vector3), pennant);
            pennant.gameObject.AddComponent<FlagWave>();

            // Rungs of coins marking how high each heave goes.
            ScoreBubbles.BeginSet(kit);
            for (int i = 1; i < BlanketToss.Heights.Length; i++)
                ScoreBubbles.Place(kit, c + Vector3.up * (top + 0.7f + BlanketToss.Heights[i] - 0.6f), i < 3 ? 10 : 50);
            ScoreBubbles.EndSet();
            kit.Hint(c + Vector3.up * 1.5f, new Vector3(half * 2f + 5f, 4f, half * 2f + 5f), "The Blanket Toss",
                "Hop on, and press {Jump} just as you land. They'll throw you higher!");
        }

        // ---------------------------------------------------------------- Ninepins

        static void Ninepins(LevelKit kit, Vector3 mid, float yaw)
        {
            const float len = SkittleAlley.Length, wide = SkittleAlley.HalfWidth;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            // The ball's spot is a few metres in from the near end, with room to run up.
            Vector3 origin = mid - rot * Vector3.forward * (len * 0.5f - 1.2f);
            var lane = kit.Group("NinepinsLane", origin);
            lane.rotation = rot;
            var game = lane.gameObject.AddComponent<SkittleAlley>();
            game.Lane = lane;
            ClearGrassUnder(mid, wide * 2f + 1.6f, 20f, yaw);
            Take(mid, 6f);
            for (int s = -1; s <= 1; s++) Mark(mid + rot * Vector3.forward * s * 6.5f, 3f);
            var boards = PatchworkAssets.Planks(new Color(0.86f, 0.68f, 0.46f));
            var dark = PatchworkAssets.Wood(TownKit.DarkWood);
            var cream = PatchworkAssets.Felt(new Color(0.98f, 0.94f, 0.86f));
            var red = PatchworkAssets.Felt(new Color(0.88f, 0.35f, 0.38f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            System.Func<PrimitiveType, float, float, float, Vector3, Material, Transform> put = (shape, x, y, z, size, mat) => kit.Deco(shape, new Vector3(x, y, z), size, mat, default(Vector3), lane);

            // The lane, its line, and the ball's spot. Low boards down the sides that you can step over.
            float near = -1.6f, far = len + 0.3f;
            put(PrimitiveType.Cube, 0f, 0.02f, (near + far) * 0.5f, new Vector3(wide * 2f, 0.04f, far - near), boards);
            put(PrimitiveType.Cube, 0f, 0.042f, SkittleAlley.Foul, new Vector3(wide * 2f, 0.012f, 0.12f), red);
            put(PrimitiveType.Cylinder, 0f, 0.045f, 0f, new Vector3(0.9f, 0.008f, 0.9f), red);
            put(PrimitiveType.Cylinder, 0f, 0.05f, 0f, new Vector3(0.6f, 0.008f, 0.6f), cream);
            for (int k = 0; k < 3; k++)
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.044f, 4f + k * 1.2f), new Vector3(0.5f, 0.012f, 0.5f), cream, new Vector3(0f, 45f, 0f), lane);
            for (int s = -1; s <= 1; s += 2)
            {
                put(PrimitiveType.Cube, s * (wide + 0.09f), 0.14f, (near + far) * 0.5f, new Vector3(0.18f, 0.28f, far - near), dark);
                Solid(kit, lane.TransformPoint(new Vector3(s * (wide + 0.09f), 0.12f, (near + far) * 0.5f)), new Vector3(0.18f, 0.24f, far - near), yaw);
            }
            // Hay bales to stop the ball, with a striped awning's worth of cheer over them.
            var hay = PatchworkAssets.Felt(StrawCol);
            var twine = PatchworkAssets.Yarn(new Color(0.75f, 0.52f, 0.3f));
            for (int k = 0; k < 4; k++)
            {
                float x = k < 3 ? (k - 1) * 1.3f : 0.1f, y = k < 3 ? 0.42f : 1.18f;
                put(PrimitiveType.Cube, x, y, far + 0.45f, new Vector3(1.26f, k < 3 ? 0.84f : 0.68f, 0.86f), hay);
                for (int s = -1; s <= 1; s += 2) put(PrimitiveType.Cube, x + s * 0.32f, y, far + 0.45f, new Vector3(0.06f, k < 3 ? 0.87f : 0.71f, 0.89f), twine);
            }
            Solid(kit, lane.TransformPoint(new Vector3(0f, 0.6f, far + 0.45f)), new Vector3(3.9f, 1.2f, 0.86f), yaw);

            // The ball: a big ball of yarn.
            var ball = new GameObject("NinepinsBall").transform;
            ball.SetParent(lane, false);
            ball.localPosition = new Vector3(0f, SkittleAlley.BallR, 0f);
            var roller = new GameObject("Roller").transform;
            roller.SetParent(ball, false);
            var pink = PatchworkAssets.Yarn(new Color(0.36f, 0.56f, 0.82f));
            var pale = PatchworkAssets.Yarn(new Color(0.62f, 0.78f, 0.95f));
            kit.Deco(PrimitiveType.Sphere, Vector3.zero, Vector3.one * SkittleAlley.BallR * 2f, pink, default(Vector3), roller);
            for (int k = 0; k < 5; k++)
                kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.03f, 0.045f, 1.03f), k % 2 == 0 ? pale : pink, new Vector3(k * 37f, k * 71f, k * 53f), roller);
            game.Ball = ball;
            game.Roller = roller;
            game.BallSolid = ball.gameObject.AddComponent<SphereCollider>();
            ((SphereCollider)game.BallSolid).radius = SkittleAlley.BallR;

            // Nine wooden soldiers, and their captain in gold.
            game.Pins = new Transform[9];
            var blue = PatchworkAssets.Plain(KnightBlue, 0.45f);
            var scarlet = PatchworkAssets.Plain(KnightRed, 0.45f);
            var skin = PatchworkAssets.Wood(SkinCol);
            var ink = PatchworkAssets.Plain(new Color(0.12f, 0.1f, 0.14f), 0.4f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 h = SkittleAlley.HomeOf(i);
                var pin = new GameObject("NinepinsSoldier").transform;
                pin.SetParent(lane, false);
                pin.localPosition = new Vector3(h.x, 0f, h.y);
                bool king = i == 4;
                var coat = king ? gold : i % 2 == 0 ? scarlet : blue;
                var body = new MeshBatch();
                body.Cylinder(new Vector3(0f, 0.04f, 0f), 0.17f, 0.12f, 10);
                body.Ball(new Vector3(0f, 0.42f, 0f), new Vector3(0.42f, 0.66f, 0.42f), 8, 12);
                body.Ball(new Vector3(0f, 1.08f, 0f), new Vector3(0.3f, king ? 0.2f : 0.34f, 0.3f), 6, 10);   // (the hat)
                body.Build(pin, "Coat", coat, true);
                var face = new MeshBatch();
                face.Ball(new Vector3(0f, 0.88f, 0f), new Vector3(0.3f, 0.32f, 0.3f), 7, 10);
                face.Build(pin, "Face", skin, true);
                var dots = new MeshBatch();
                for (int s = -1; s <= 1; s += 2) dots.Ball(new Vector3(s * 0.06f, 0.9f, -0.14f), Vector3.one * 0.045f, 3, 6);
                for (int k = 0; k < 3; k++) dots.Ball(new Vector3(0f, 0.3f + k * 0.13f, -0.205f), Vector3.one * 0.05f, 3, 6);
                dots.Build(pin, "Dots", ink);
                if (king)
                {
                    var crown = new MeshBatch();
                    for (int k = 0; k < 5; k++) crown.Ball(new Vector3(Mathf.Cos(k * 72f * Mathf.Deg2Rad) * 0.12f, 1.22f, Mathf.Sin(k * 72f * Mathf.Deg2Rad) * 0.12f), new Vector3(0.07f, 0.16f, 0.07f), 4, 6);
                    crown.Build(pin, "Crown", gold);
                }
                game.Pins[i] = pin;
            }

            // The tally: three poles by the soldiers, a pennant run up each for a rack cleared.
            game.Pennants = new Transform[3];
            Color[] cloth = { new Color(0.88f, 0.35f, 0.38f), new Color(0.93f, 0.72f, 0.32f), new Color(0.36f, 0.56f, 0.82f) };
            for (int k = 0; k < 3; k++)
            {
                float z = 7.4f + k * 1.5f, x = wide + 0.75f;
                put(PrimitiveType.Cylinder, x, 1.5f, z, new Vector3(0.09f, 1.5f, 0.09f), dark);
                put(PrimitiveType.Sphere, x, 3.05f, z, Vector3.one * 0.18f, gold);
                var flag = new GameObject("NinepinsPennant").transform;
                flag.SetParent(lane, false);
                flag.localPosition = new Vector3(x, game.PennantLow, z);
                kit.Deco(PrimitiveType.Cube, new Vector3(0.36f, 0f, 0f), new Vector3(0.64f, 0.42f, 0.03f), PatchworkAssets.Felt(cloth[k]), default(Vector3), flag);
                kit.Deco(PrimitiveType.Cube, new Vector3(0.36f, 0f, 0f), new Vector3(0.26f, 0.26f, 0.05f), cream, new Vector3(0f, 0f, 45f), flag);
                game.Pennants[k] = flag;
            }
            // Someone to mind it, who throws the ball back.
            Transform arm;
            var minder = PegFolk(kit, lane.TransformPoint(new Vector3(-wide - 1f, 0f, 10.6f)), new Color(0.45f, 0.66f, 0.45f), StrawCol, 0, out arm);
            minder.name = "NinepinsMinder";
            minder.rotation = Quaternion.LookRotation(lane.TransformDirection(new Vector3(0.7f, 0f, -1f)));
            Working(arm, 18f, 2f);
            kit.Hint(lane.TransformPoint(new Vector3(0f, 1.5f, -1f)), new Vector3(7f, 4f, 7f), "Ninepins",
                "Hit the ball and knock down all nine! Your third hit in a row sends it hardest.");
        }

        static Vector3 Ang(float deg) { return new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad)); }

        // The top of the block with this name nearest to here.
        static bool Topmost(LevelKit kit, string name, Vector3 near, out Vector3 top)
        {
            top = near;
            float best = 40f * 40f;
            for (int i = 0; i < kit.Root.childCount; i++)
            {
                var t = kit.Root.GetChild(i);
                if (t.name != name || !t.gameObject.activeSelf) continue;
                Vector3 d = t.position - near;
                d.y = 0f;
                if (d.sqrMagnitude >= best) continue;
                best = d.sqrMagnitude;
                top = t.position + Vector3.up * t.localScale.y * 0.5f;
            }
            return best < 40f * 40f;
        }

        // Strings a rope ride from one of `starts` (where he stands, right at an edge, heading
        // off towards `outward`, or straight at the bottom if that's zero) down to some free
        // ground near `near`. False if there's no clear run. `box`: how high a box to stand on
        // (where the ground carries on past the edge, and he needs the height to clear it).
        static bool RopeWay(LevelKit kit, string id, Vector3[] starts, Vector3 outward, Vector3 near, int coins, int col, float box = 0f)
        {
            const float foot = 0.55f;     // how far off the ground his feet are at the bottom
            for (int ring = 0; ring <= 7; ring++)
            {
                int steps = ring == 0 ? 1 : 6 + ring * 3;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps + ring * 0.5f;
                    Vector3 end = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * 2.5f;
                    if (Mathf.Abs(end.x) > BoxHalf - 6f || Mathf.Abs(end.z) > BoxHalf - 6f) continue;
                    if (RiverEdgeDistance(end) < 3f || Taken(end, 1.2f) || RoomBusy(end, 2f) || NearLane(end, 0.6f)) continue;
                    if (!Physics.Raycast(end + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 8f, ~(1 << 2), QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 0.1f) continue;
                    foreach (var ground in starts)
                    {
                        Vector3 stand = ground + Vector3.up * box;
                        Vector3 flat = end - stand;
                        flat.y = 0f;
                        if (flat.magnitude < 14f) continue;
                        flat.Normalize();
                        Vector3 off = outward.sqrMagnitude > 0.01f ? outward : flat;
                        Vector3 from = stand + off * 1f + Vector3.up * (RopeRide.Hang + 0.3f);
                        Vector3 to = end + Vector3.up * (RopeRide.Hang + foot);
                        float sag = Vector3.Distance(from, to) * 0.022f;
                        if (!ClearRun(from, to, sag)) continue;
                        // Room for the post beyond the bottom, too.
                        if (RoomBusy(end + flat * 1.7f, 0.5f)) continue;
                        if (box > 0f)
                        {
                            // The box, and a step up to it.
                            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                            var planks = PatchworkAssets.Planks(new Color(0.72f, 0.55f, 0.38f));
                            kit.Block(ground + Vector3.up * (box * 0.5f - 0.2f), new Vector3(2.4f, box + 0.4f, 1.9f), new Color(0.72f, 0.55f, 0.38f), "RopeBox", planks).rotation = Quaternion.Euler(0f, yaw, 0f);
                            kit.Block(ground - flat * 1.35f + Vector3.up * (box * 0.25f - 0.2f), new Vector3(1.6f, box * 0.5f + 0.4f, 0.8f), new Color(0.72f, 0.55f, 0.38f), "RopeBoxStep", planks).rotation = Quaternion.Euler(0f, yaw, 0f);
                        }
                        BuildRope(kit, id, stand, from, to, sag, coins, RopeCols[col % RopeCols.Length]);
                        return true;
                    }
                }
            }
            Debug.Log("[Level1] No clear run for the rope ride from the " + id + ".");
            return false;
        }

        // Nothing solid, and nothing to see, anywhere he could swing on the way down.
        static bool ClearRun(Vector3 from, Vector3 to, float sag)
        {
            float len = Vector3.Distance(from, to);
            var rot = Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.z - from.z).normalized);
            int n = Mathf.CeilToInt(len / 0.8f);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, d = u * len;
                if (d < 1.2f) continue;
                Vector3 c = Vector3.Lerp(from, to, u) + Vector3.down * (4f * sag * u * (1f - u) + 1.05f);
                // (Narrower to begin with, squeezing out between the battlements.)
                float wide = Mathf.Lerp(0.5f, 1.9f, Mathf.Clamp01((d - 1f) / 5f));
                var half = new Vector3(wide, Mathf.Min(1.25f, c.y - 0.2f), 0.5f);
                if (Physics.CheckBox(c, half, rot, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
                if (d > 3.5f && SeenIn(c, new Vector3(wide * 0.8f, half.y - 0.1f, wide * 0.8f))) return false;
            }
            return true;
        }

        // Is anything visible inside this box (by the bounds RoomBegin gathered)?
        static bool SeenIn(Vector3 c, Vector3 half)
        {
            List<Bounds> list;
            var box = new Bounds(c, half * 2f);
            for (int x = Mathf.FloorToInt((c.x - half.x) / RoomCell); x <= Mathf.FloorToInt((c.x + half.x) / RoomCell); x++)
                for (int z = Mathf.FloorToInt((c.z - half.z) / RoomCell); z <= Mathf.FloorToInt((c.z + half.z) / RoomCell); z++)
                    if (roomGrid.TryGetValue(((long)x << 32) ^ (uint)z, out list))
                        foreach (var b in list) if (b.Intersects(box)) return true;
            return false;
        }

        static void BuildRope(LevelKit kit, string id, Vector3 stand, Vector3 from, Vector3 to, float sag, int coins, Color col)
        {
            var g = kit.Group("RopeWay_" + id, Vector3.zero);
            var wood = PatchworkAssets.Wood(TownKit.DarkWood);
            var pale = PatchworkAssets.Wood(new Color(0.86f, 0.68f, 0.46f));
            var yarn = PatchworkAssets.Yarn(col);
            var trim = PatchworkAssets.Felt(new Color(0.98f, 0.94f, 0.86f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            Vector3 flat = new Vector3(to.x - from.x, 0f, to.z - from.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;

            var ride = kit.Volume<RopeRide>(from + Vector3.down * 1.1f, new Vector3(1.9f, 2f, 1.9f), "RopeRide_" + id);
            ride.From = from;
            ride.To = to;
            ride.Sag = sag;
            ride.DoneKey = "L1_rope_" + id;

            // The top: two posts at the edge, one each side of him, with a beam over that the rope's
            // tied to. The bottom: one stout striped post with a bell on it, and a mat to land on.
            Vector3 gate = new Vector3(from.x, stand.y, from.z) - flat * 0.95f;
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cylinder, gate + right * s * 0.95f + Vector3.up * 1.35f, new Vector3(0.16f, 1.45f, 0.16f), wood, default(Vector3), g);
                kit.Deco(PrimitiveType.Sphere, gate + right * s * 0.95f + Vector3.up * 2.88f, Vector3.one * 0.24f, gold, default(Vector3), g);
                kit.Deco(PrimitiveType.Cylinder, gate + right * s * 0.95f + Vector3.up * 1.9f, new Vector3(0.21f, 0.12f, 0.21f), yarn, default(Vector3), g);
            }
            kit.Deco(PrimitiveType.Cube, gate + Vector3.up * 2.62f, new Vector3(2.2f, 0.16f, 0.16f), wood, new Vector3(0f, yaw, 0f), g);
            Vector3 post = new Vector3(to.x, 0f, to.z) + flat * 1.7f, knot = post + Vector3.up * (to.y - 0.05f);
            for (int i = 0; i < 6; i++)
                kit.Deco(PrimitiveType.Cylinder, post + Vector3.up * (0.27f + i * 0.54f), new Vector3(0.24f, 0.272f, 0.24f), i % 2 == 0 ? yarn : trim, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, post + Vector3.up * 3.34f, Vector3.one * 0.34f, gold, default(Vector3), g);
            Solid(kit, post + Vector3.up * 1.6f, new Vector3(0.3f, 3.2f, 0.3f), yaw);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(to.x, 0.03f, to.z) - flat * 0.3f, new Vector3(2.8f, 0.02f, 2.8f), yarn, default(Vector3), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(to.x, 0.045f, to.z) - flat * 0.3f, new Vector3(2.2f, 0.02f, 2.2f), trim, default(Vector3), g);
            ClearGrass(new Vector3(to.x, 0f, to.z), 2f);
            Take(new Vector3(to.x, 0f, to.z), 2.6f);
            Mark(new Vector3(to.x, 0f, to.z), 1.6f);
            var arm = kit.Group("RopeBell", post + right * 0.42f + Vector3.up * 2.9f);
            kit.Deco(PrimitiveType.Cube, post + right * 0.24f + Vector3.up * 2.95f, new Vector3(0.6f, 0.08f, 0.08f), wood, new Vector3(0f, yaw, 0f), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -0.24f, 0f), new Vector3(0.36f, 0.38f, 0.36f), gold, default(Vector3), arm);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 0f), new Vector3(0.44f, 0.03f, 0.44f), gold, default(Vector3), arm);
            ride.Bell = arm;

            // The rope, dipping in the middle, with a pennant every so often so it shows from afar.
            const int bits = 14;
            var line = PatchworkAssets.Yarn(new Color(0.98f, 0.9f, 0.72f));
            Vector3 last = gate + Vector3.up * 2.55f;
            Rod(kit, last, from, line, 0.07f, g);
            last = from;
            for (int i = 1; i <= bits; i++)
            {
                Vector3 p = ride.At(i / (float)bits);
                Rod(kit, last, p, line, 0.07f, g);
                last = p;
            }
            Rod(kit, last, knot, line, 0.07f, g);
            int flags = Mathf.RoundToInt(Vector3.Distance(from, to) / 3.4f);
            for (int i = 1; i < flags; i++)
            {
                Vector3 p = ride.At(i / (float)flags);
                kit.Deco(PrimitiveType.Cube, p + Vector3.up * 0.2f, new Vector3(0.03f, 0.3f, 0.34f), i % 2 == 0 ? yarn : trim, new Vector3(45f, yaw, 0f), g);
            }

            // The bobbin: a reel that runs on the rope, two cords, and a bar to hang on to.
            var bob = kit.Group("RopeBobbin", from);
            ride.Handle = bob;
            var reel = new GameObject("Reel").transform;
            reel.SetParent(bob, false);
            kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.2f, 0.1f, 0.2f), yarn, new Vector3(0f, 0f, 90f), reel);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.12f, 0f, 0f), new Vector3(0.34f, 0.03f, 0.34f), pale, new Vector3(0f, 0f, 90f), reel);
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.17f, 0f, 0f), new Vector3(0.02f, 0.22f, 0.05f), wood, default(Vector3), reel);
                kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.2f, -0.3f, 0f), new Vector3(0.03f, 0.3f, 0.03f), line, default(Vector3), bob);
            }
            kit.Deco(PrimitiveType.Capsule, new Vector3(0f, -0.6f, 0f), new Vector3(0.1f, 0.34f, 0.1f), pale, new Vector3(0f, 0f, 90f), bob);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Sphere, new Vector3(s * 0.34f, -0.6f, 0f), Vector3.one * 0.15f, gold, default(Vector3), bob);
            ride.Wheel = reel;

            var spot = kit.Volume<UseSpot>(stand + Vector3.up * 0.9f, new Vector3(2.4f, 1.8f, 2.4f), "RopeSpot_" + id);
            spot.Label = "Ride the rope";
            spot.PromptPoint = from + Vector3.up * 0.7f;
            ride.Spot = spot;

            // Coins hung out to either side, so there's a reason to lean.
            ScoreBubbles.BeginSet(kit);
            for (int i = 0; i < coins; i++)
            {
                float u = Mathf.Lerp(0.14f, 0.92f, i / (float)(coins - 1));
                float side = i == coins - 1 ? 0f : i % 2 == 0 ? 1.7f : -1.7f;
                ScoreBubbles.Place(kit, ride.At(u) + right * side + Vector3.down * 1.1f, i == coins - 1 ? 50 : 10);
            }
            ScoreBubbles.EndSet();
        }
    }
}
