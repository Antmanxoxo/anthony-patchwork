using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Toybox Town as the seat of a barony: the keep is the Baron's (he's away at court in the
    // Wardrobe), the town keeps itself, and the country round it is shared out in fiefs, each kept
    // by a reeve or a forester or a miller who pays the keep its tithe. This is the everyday life
    // of the place, going on whether Patch is watching or not:
    //   - Fief stones where the ways cross into each fief, painted in the fief's colour, that say
    //     whose land it is and what it owes: Furrowfield (the farmland east), Westwood (the forest
    //     west), Weftmere (the river lands south) and the Baron's own Demesne (north).
    //   - Work in the fields: a ploughman and his ox, folk hoeing the rows, sheaves stooked up and
    //     a haystack in the wheat, a handcart of cabbages or pumpkins at the gate.
    //   - An ox-cart plodding up and down the King's Road between the Pod's meadow and the gate,
    //     and a toll house on the way with a toll-keeper who lets toys on foot go free.
    //   - Gate Hamlet's smithy, with the hammer going and sparks flying (the keep has its own
    //     forge in the bailey; this is the village's, with its smith at work).
    //   - Wayside shrines where the ways meet; beehives, a hen run and a pigsty by the farm; a
    //     charcoal burner's mound smoking in Westwood; washing drying by the river at Weftmere.
    //   - Porters and townsfolk going about their business in town, along the quay, Chimney Lane
    //     and the High Street.
    //   - The town clock striking the hours as you play, and the farmyard's noises (BaronyLife).
    // Everything is put down only where there's room (ClearArea), clear of the ways.
    public static partial class Level1Builder
    {
        // The fields Approach planted (x0, z0, x1, z1) and what's in each (0 cabbages, 1 wheat,
        // 2 pumpkins).
        internal static readonly List<Vector4> BuiltFields = new List<Vector4>();
        internal static readonly List<int> BuiltFieldKinds = new List<int>();

        static readonly Color StrawCol = new Color(0.93f, 0.8f, 0.45f), SkinCol = new Color(0.95f, 0.83f, 0.66f);

        // Where the Barony's troubles happen (Level1Troubles), noted down as it's built.
        static Vector3? HayAt, PenAt, StyAt, WashAt, ForgeAt, SmithyChimney, CharcoalAt;
        static Transform PenHens, StyMud, WashLine, OxCart;
        static readonly List<Rocker> StyPigs = new List<Rocker>();
        static GameObject ForgeCoals;
        static Light ForgeLight;
        static SmithHammer ForgeHammer;

        static void Barony(LevelKit kit)
        {
            Physics.SyncTransforms();   // (after the tidy-up moved things about)
            baronyKit = kit;
            HayAt = PenAt = StyAt = WashAt = ForgeAt = SmithyChimney = CharcoalAt = null;
            PenHens = StyMud = WashLine = OxCart = null;
            StyPigs.Clear();
            ForgeCoals = null;
            ForgeLight = null;
            ForgeHammer = null;
            int made = 0;
            made += FiefStones(kit);
            made += FieldWork(kit);
            made += KingsRoadLife(kit);
            made += HamletSmithy(kit);
            made += Shrines(kit);
            made += Farmyard(kit);
            made += CharcoalMound(kit);
            made += WashingLine(kit);
            made += TownFolk(kit);
            kit.Root.gameObject.AddComponent<TownBells>();
            made += Troubles(kit);
            BaronyRemarks();
            Debug.Log("[Level1] The barony: " + made + " bits of everyday life put down.");
        }

        // ---------------------------------------------------------------- The Storyteller

        // What the Storyteller has to say the first time Patch comes into each part of the Barony.
        static LevelKit baronyKit;
        static void BaronyRemarks()
        {
            var kit = baronyKit;
            if (kit == null) return;
            if (ForgeAt.HasValue) Remark(kit, "hamlet", new Vector3(ForgeAt.Value.x, 2f, ForgeAt.Value.z), 22f, "Gate Hamlet. A smithy, a toll house, and a great many opinions about both.");
            Remark(kit, "furrowfield", new Vector3(110f, 2f, -46f), 20f, "Furrowfield. One cabbage in every ten goes up to the keep. Nobody has asked the cabbages.");
            Remark(kit, "westwood", new Vector3(-70f, 2f, 6.5f), 18f, "Westwood, the Baron's forest. Two trees planted for every one felled, and Woodcutter Burl counts.");
            Remark(kit, "weftmere", new Vector3(40f, 2f, -133f), 20f, "Weftmere, where the river does the washing and the mill does the grinding.");
            Remark(kit, "demesne", new Vector3(5.5f, 2f, 132f), 20f, "The Baron's own orchards. He is away at court in the Wardrobe, so the apples are on their honour.");
        }

        // ---------------------------------------------------------------- Fief stones

        static int FiefStones(LevelKit kit)
        {
            int n = 0;
            n += FiefStone(kit, new Vector3(100.5f, 0f, -46f), "Furrowfield", new Color(0.93f, 0.8f, 0.42f),
                "Furrowfield, a fief of the Barony: the farmland east of town, kept by Farmer Furrow, reeve. Its tithe to the keep: one cabbage in ten, and the best pumpkin of the harvest.");
            n += FiefStone(kit, new Vector3(-63f, 0f, 6.5f), "Westwood", new Color(0.33f, 0.52f, 0.32f),
                "Westwood, the Baron's forest, kept by Woodcutter Burl, forester. No tree felled without two planted. Its tithe: firewood for the keep all winter.");
            n += FiefStone(kit, new Vector3(39.5f, 0f, -128f), "Weftmere", new Color(0.3f, 0.62f, 0.66f),
                "Weftmere, the river lands south of town, held by Miller Grist. Its tithe: one sack of flour in ten, ground fine.");
            n += FiefStone(kit, new Vector3(5.5f, 0f, 127f), "The Baron's Demesne", new Color(0.82f, 0.3f, 0.3f),
                "The Baron's Demesne: his own orchards and fields, worked by the town in turns. The Baron is away at court in the Wardrobe, and has been since spring.");
            return n;
        }

        // A waist-high stone with its top painted in the fief's colour, a band carved round it and a
        // little pennant on a rod.
        static int FiefStone(LevelKit kit, Vector3 near, string fief, Color col, string lore)
        {
            Vector3 p;
            if (!ClearArea(near, 0.9f, out p)) return 0;
            var g = kit.Group("FiefStone", p);
            g.rotation = Quaternion.Euler(0f, (p.x * 7f + p.z * 3f) % 360f, 0f);
            var stone = PatchworkAssets.Cobble(new Color(0.76f, 0.73f, 0.68f));
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 1.1f, 0.4f), stone, default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), new Vector3(0.62f, 0.14f, 0.42f), PatchworkAssets.Felt(col), default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(0.63f, 0.06f, 0.43f), PatchworkAssets.Cobble(new Color(0.6f, 0.57f, 0.53f)), default(Vector3), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0.22f, 1.55f, 0f), new Vector3(0.03f, 0.35f, 0.03f), PatchworkAssets.Wood(TownKit.DarkWood), default(Vector3), g);
            var flag = kit.Group("Pennant", p);
            flag.SetParent(g, false);
            flag.localPosition = new Vector3(0.22f, 1.75f, 0f);
            kit.Deco(PrimitiveType.Cube, new Vector3(0.2f, 0f, 0f), new Vector3(0.4f, 0.18f, 0.02f), PatchworkAssets.Felt(col), default(Vector3), flag);
            flag.gameObject.AddComponent<FlagWave>();
            Solid(kit, p + Vector3.up * 0.55f, new Vector3(0.6f, 1.1f, 0.4f));
            kit.Hint(p + Vector3.up * 1.5f, new Vector3(4f, 3f, 4f), fief, lore);
            return 1;
        }

        // ---------------------------------------------------------------- Folk

        // A little peg-doll villager: a felt smock, a wooden head, a hat (0 straw, 1 hood, 2 cap)
        // and one arm on a pivot to hold a tool. No collider: they're busy, and step round you.
        static Transform PegFolk(LevelKit kit, Vector3 feet, Color coat, Color hatCol, int hat, out Transform arm)
        {
            var g = kit.Group("Villager", feet);
            var cloth = PatchworkAssets.Felt(coat);
            var skin = PatchworkAssets.Wood(SkinCol);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f), new Vector3(0.52f, 0.42f, 0.52f), cloth, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.86f, 0f), new Vector3(0.5f, 0.3f, 0.5f), cloth, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.18f, 0f), Vector3.one * 0.42f, skin, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(-0.08f, 1.22f, 0.19f), Vector3.one * 0.05f, PatchworkAssets.Plain(UIKit.Ink, 0.3f), default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0.08f, 1.22f, 0.19f), Vector3.one * 0.05f, PatchworkAssets.Plain(UIKit.Ink, 0.3f), default(Vector3), g);
            var hm = PatchworkAssets.Felt(hatCol);
            if (hat == 0)
            {
                kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 1.36f, 0f), new Vector3(0.7f, 0.02f, 0.7f), hm, default(Vector3), g);
                kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 1.44f, 0f), new Vector3(0.3f, 0.08f, 0.3f), hm, default(Vector3), g);
            }
            else if (hat == 1) kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.26f, -0.04f), new Vector3(0.5f, 0.46f, 0.52f), hm, default(Vector3), g);
            else kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.34f, 0f), new Vector3(0.44f, 0.2f, 0.44f), hm, default(Vector3), g);
            arm = kit.Group("Arm", feet);
            arm.SetParent(g, false);
            arm.localPosition = new Vector3(0.27f, 0.85f, 0.05f);
            arm.localRotation = Quaternion.identity;
            kit.Deco(PrimitiveType.Capsule, new Vector3(0f, -0.15f, 0.08f), new Vector3(0.12f, 0.2f, 0.12f), cloth, new Vector3(30f, 0f, 0f), arm);
            return g;
        }

        // A long-handled tool in the hand: 0 hoe, 1 scythe, 2 rake, 3 broom.
        static void Tool(LevelKit kit, Transform arm, int kind)
        {
            var wood = PatchworkAssets.Wood(new Color(0.62f, 0.45f, 0.3f));
            var iron = PatchworkAssets.Plain(new Color(0.55f, 0.56f, 0.6f), 0.6f);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, -0.1f, 0.42f), new Vector3(0.04f, 0.6f, 0.04f), wood, new Vector3(70f, 0f, 0f), arm);
            Vector3 head = new Vector3(0f, -0.3f, 0.98f);
            if (kind == 0) kit.Deco(PrimitiveType.Cube, head, new Vector3(0.22f, 0.04f, 0.14f), iron, new Vector3(20f, 0f, 0f), arm);
            else if (kind == 1) kit.Deco(PrimitiveType.Cube, head + new Vector3(-0.2f, 0f, 0f), new Vector3(0.5f, 0.03f, 0.08f), iron, new Vector3(0f, 25f, 0f), arm);
            else if (kind == 2) kit.Deco(PrimitiveType.Cube, head, new Vector3(0.4f, 0.04f, 0.05f), wood, default(Vector3), arm);
            else kit.Deco(PrimitiveType.Cylinder, head, new Vector3(0.18f, 0.12f, 0.18f), PatchworkAssets.Felt(StrawCol), new Vector3(70f, 0f, 0f), arm);
        }

        // Walks back and forth along the points (then back the same way), working as it goes.
        static void Wander(Transform g, Vector3[] pts, float speed, float startAt)
        {
            var loop = new List<Vector3>(pts);
            for (int i = pts.Length - 2; i >= 1; i--) loop.Add(pts[i]);
            var m = g.gameObject.AddComponent<PathMover>();
            m.BobHeight = 0.04f;
            m.BobSpeed = 7f;
            m.Setup(loop.ToArray(), speed, startAt);
        }

        static void Working(Transform arm, float amount, float speed)
        {
            var r = arm.gameObject.AddComponent<Rocker>();
            r.Axis = Vector3.right;
            r.Amount = amount;
            r.Speed = speed;
        }

        // ---------------------------------------------------------------- The fields

        static int FieldWork(LevelKit kit)
        {
            int n = 0;
            Color[] smocks = { new Color(0.62f, 0.52f, 0.38f), new Color(0.5f, 0.58f, 0.42f), new Color(0.72f, 0.42f, 0.36f), new Color(0.45f, 0.5f, 0.62f) };
            for (int i = 0; i < BuiltFields.Count; i++)
            {
                var f = BuiltFields[i];
                int kind = BuiltFieldKinds[i];
                float midZ = (f.y + f.w) * 0.5f;
                // Somebody working down a furrow, back and forth.
                Transform arm;
                var folk = PegFolk(kit, new Vector3(f.x + 2f, 0.07f, midZ + 1.1f), smocks[i % smocks.Length], kind == 1 ? StrawCol : new Color(0.55f, 0.4f, 0.3f), kind == 1 ? 0 : 1, out arm);
                Tool(kit, arm, kind == 1 ? 1 : kind == 0 ? 0 : 2);
                Working(arm, kind == 1 ? 35f : 22f, kind == 1 ? 3f : 4.5f);
                Wander(folk, new[] { new Vector3(f.x + 2f, 0.07f, midZ + 1.1f), new Vector3(f.z - 2f, 0.07f, midZ + 1.1f) }, 0.55f, i * 3f);
                n++;
                if (kind == 1)
                {
                    // The wheat: a haystack in the corner and a row of stooks drying.
                    Haystack(kit, new Vector3(f.z - 3f, 0.07f, f.w - 3f), 1.4f);
                    if (HayAt == null) HayAt = new Vector3(f.z - 3f, 0.07f, f.w - 3f);
                    for (int s = 0; s < 6; s++) Stook(kit, new Vector3(f.x + 3f + s * 2.4f, 0.07f, f.y + 2.2f), s * 37f);
                    n++;
                }
                // A handcart of the crop at the gap in the hedge.
                Handcart(kit, new Vector3(f.x - 1.8f, 0f, f.w - 2f), 90f, kind);
                n++;
            }
            // The ploughman and his ox, turning the first field over.
            if (BuiltFields.Count > 0)
            {
                var f = BuiltFields[0];
                var team = kit.Group("PloughTeam", new Vector3(f.x + 2f, 0.07f, f.y + 1.2f));
                Ox(kit, team, new Vector3(0f, 0f, 1.6f));
                var wood = PatchworkAssets.Wood(new Color(0.55f, 0.4f, 0.28f));
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.2f), new Vector3(0.08f, 0.08f, 1.6f), wood, new Vector3(-12f, 0f, 0f), team);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.2f, -0.6f), new Vector3(0.12f, 0.35f, 0.5f), PatchworkAssets.Plain(new Color(0.5f, 0.5f, 0.55f), 0.5f), new Vector3(30f, 0f, 0f), team);
                Transform arm;
                var man = PegFolk(kit, Vector3.zero, new Color(0.55f, 0.45f, 0.35f), StrawCol, 0, out arm);
                man.SetParent(team, false);
                man.localPosition = new Vector3(0f, 0f, -1.4f);
                Working(arm, 6f, 2f);
                Wander(team, new[] { new Vector3(f.x + 2f, 0.07f, f.y + 1.2f), new Vector3(f.z - 2f, 0.07f, f.y + 1.2f) }, 0.7f, 0f);
                var moo = team.gameObject.AddComponent<AmbientCalls>();
                moo.Sound = SfxId.Neigh; moo.MinPitch = 0.42f; moo.MaxPitch = 0.5f; moo.MinGap = 9f; moo.MaxGap = 18f; moo.Volume = 0.25f;
                n++;
            }
            return n;
        }

        // A toy ox: a big felt body, a head with two horns, a yoke, legs that don't need to move
        // much at an ox's pace.
        static void Ox(LevelKit kit, Transform parent, Vector3 at)
        {
            var hide = PatchworkAssets.Felt(new Color(0.75f, 0.6f, 0.45f));
            var dark = PatchworkAssets.Felt(new Color(0.45f, 0.33f, 0.25f));
            var horn = PatchworkAssets.Plain(new Color(0.95f, 0.92f, 0.82f), 0.5f);
            kit.Deco(PrimitiveType.Capsule, at + new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.7f, 0.8f), hide, new Vector3(90f, 0f, 0f), parent);
            kit.Deco(PrimitiveType.Sphere, at + new Vector3(0f, 0.95f, 0.85f), new Vector3(0.5f, 0.5f, 0.55f), hide, default(Vector3), parent);
            kit.Deco(PrimitiveType.Sphere, at + new Vector3(0f, 0.85f, 1.08f), new Vector3(0.36f, 0.26f, 0.2f), dark, default(Vector3), parent);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Capsule, at + new Vector3(s * 0.3f, 1.2f, 0.85f), new Vector3(0.08f, 0.16f, 0.08f), horn, new Vector3(0f, 0f, s * -60f), parent);
                for (int e = -1; e <= 1; e += 2)
                    kit.Deco(PrimitiveType.Cylinder, at + new Vector3(s * 0.25f, 0.22f, e * 0.45f), new Vector3(0.14f, 0.22f, 0.14f), dark, default(Vector3), parent);
            }
            kit.Deco(PrimitiveType.Cube, at + new Vector3(0f, 1.15f, 0.55f), new Vector3(0.9f, 0.08f, 0.1f), PatchworkAssets.Wood(new Color(0.55f, 0.4f, 0.28f)), default(Vector3), parent);
        }

        static void Haystack(LevelKit kit, Vector3 feet, float r)
        {
            var straw = PatchworkAssets.Felt(StrawCol);
            kit.Deco(PrimitiveType.Cylinder, feet + Vector3.up * r * 0.5f, new Vector3(r * 2f, r * 0.5f, r * 2f), straw);
            kit.Deco(PrimitiveType.Sphere, feet + Vector3.up * r, new Vector3(r * 2f, r * 1.6f, r * 2f), straw);
            kit.Deco(PrimitiveType.Sphere, feet + Vector3.up * r * 1.75f, new Vector3(r * 0.5f, r * 0.4f, r * 0.5f), PatchworkAssets.Felt(new Color(0.85f, 0.7f, 0.38f)));
            Solid(kit, feet + Vector3.up * r * 0.9f, new Vector3(r * 1.7f, r * 1.8f, r * 1.7f));
        }

        // Sheaves of wheat leaned together to dry.
        static void Stook(LevelKit kit, Vector3 feet, float yaw)
        {
            var g = kit.Group("Stook", feet);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var straw = PatchworkAssets.Felt(StrawCol);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                var s = kit.Deco(PrimitiveType.Cylinder, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.45f, 0.14f), new Vector3(0.22f, 0.45f, 0.22f), straw, new Vector3(-14f, a, 0f), g);
                s.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-14f, 0f, 0f);
            }
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0f), new Vector3(0.3f, 0.03f, 0.3f), PatchworkAssets.Felt(new Color(0.72f, 0.55f, 0.32f)), default(Vector3), g);
        }

        // A two-wheeled handcart heaped with the field's crop.
        static void Handcart(LevelKit kit, Vector3 near, float yaw, int crop)
        {
            Vector3 p;
            if (!ClearArea(near, 1.4f, out p)) return;
            var g = kit.Group("Handcart", p);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = PatchworkAssets.Planks(new Color(0.62f, 0.45f, 0.3f));
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.62f, 0f), new Vector3(1.1f, 0.35f, 1.5f), wood, default(Vector3), g);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.62f, 0.42f, 0.1f), new Vector3(0.8f, 0.04f, 0.8f), PatchworkAssets.Wood(TownKit.DarkWood), new Vector3(0f, 0f, 90f), g);
                kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.38f, 0.55f, -1.15f), new Vector3(0.05f, 0.45f, 0.05f), wood, new Vector3(80f, 0f, 0f), g);
            }
            Color[] cropCols = { new Color(0.55f, 0.78f, 0.45f), new Color(0.95f, 0.82f, 0.45f), new Color(0.98f, 0.6f, 0.28f) };
            var cm = PatchworkAssets.Felt(cropCols[Mathf.Clamp(crop, 0, 2)]);
            for (int i = 0; i < 6; i++)
                kit.Deco(PrimitiveType.Sphere, new Vector3((i % 2) * 0.4f - 0.2f, 0.9f + (i / 4) * 0.2f, (i / 2) * 0.42f - 0.42f), Vector3.one * (crop == 1 ? 0.3f : 0.42f), cm, default(Vector3), g);
            Solid(kit, p + Vector3.up * 0.6f, new Vector3(1.2f, 1.2f, 1.6f), yaw);
        }

        // ---------------------------------------------------------------- The King's Road

        static int KingsRoadLife(LevelKit kit)
        {
            int n = 0;
            var road = RoadIn;
            if (road.Length < 10) return 0;
            // An ox-cart up one side of the road and back down the other, stopping short of the gate.
            var there = new List<Vector3>();
            var back = new List<Vector3>();
            for (int i = 2; i < road.Length - 14; i++)   // (turning back well short of the gate)
            {
                Vector2 d = (road[i + 1] - road[i - 1]).normalized, side = new Vector2(d.y, -d.x);
                there.Add(new Vector3(road[i].x + side.x * 1.1f, 0.05f, road[i].y + side.y * 1.1f));
                back.Insert(0, new Vector3(road[i].x - side.x * 1.1f, 0.05f, road[i].y - side.y * 1.1f));
            }
            there.AddRange(back);
            // (Up and over the bridge's hump, not through it.)
            for (int i = 0; i < there.Count; i++)
            {
                RaycastHit hit;
                Vector3 q = there[i];
                if (Physics.Raycast(new Vector3(q.x, 6f, q.z), Vector3.down, out hit, 8f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.point.y > 0.1f && hit.point.y < 2.2f)
                    there[i] = new Vector3(q.x, hit.point.y + 0.03f, q.z);
            }
            var cart = kit.Group("OxCart", there[0]);
            OxCart = cart;
            Ox(kit, cart, new Vector3(0f, 0f, 2.2f));
            var planks = PatchworkAssets.Planks(new Color(0.6f, 0.44f, 0.3f));
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.85f, -0.4f), new Vector3(1.5f, 0.12f, 2.2f), planks, default(Vector3), cart);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.72f, 1.1f, -0.4f), new Vector3(0.06f, 0.4f, 2.2f), planks, default(Vector3), cart);
                var wheel = kit.Group("Wheel", there[0]);
                wheel.SetParent(cart, false);
                wheel.localPosition = new Vector3(s * 0.85f, 0.55f, -0.4f);
                kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.1f, 0.05f, 1.1f), PatchworkAssets.Wood(TownKit.DarkWood), new Vector3(0f, 0f, 90f), wheel);
                kit.Deco(PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 1f, 0.08f), planks, default(Vector3), wheel);
                kit.Deco(PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.08f, 1f), planks, default(Vector3), wheel);
                var spin = wheel.gameObject.AddComponent<Spinner>();
                spin.Axis = Vector3.right;
                spin.Speed = 110f;
            }
            // A load of sacks and a barrel, and the carter up front.
            var sack = PatchworkAssets.Felt(new Color(0.88f, 0.8f, 0.62f));
            for (int i = 0; i < 4; i++)
                kit.Deco(PrimitiveType.Sphere, new Vector3((i % 2) * 0.6f - 0.3f, 1.15f, -0.9f + (i / 2) * 0.6f), new Vector3(0.55f, 0.42f, 0.5f), sack, default(Vector3), cart);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0.25f), new Vector3(0.45f, 0.3f, 0.45f), PatchworkAssets.Wood(new Color(0.55f, 0.38f, 0.25f)), default(Vector3), cart);
            Transform arm;
            var carter = PegFolk(kit, Vector3.zero, new Color(0.4f, 0.48f, 0.62f), new Color(0.5f, 0.32f, 0.25f), 2, out arm);
            carter.SetParent(cart, false);
            carter.localPosition = new Vector3(-0.4f, 0.9f, 0.55f);
            carter.localScale = Vector3.one * 0.85f;
            Working(arm, 14f, 1.4f);
            var mover = cart.gameObject.AddComponent<PathMover>();
            mover.Sway = 1.5f;
            mover.Setup(there.ToArray(), 1.5f, 30f);
            var creak = cart.gameObject.AddComponent<AmbientCalls>();
            creak.Sound = SfxId.Clack; creak.MinPitch = 0.45f; creak.MaxPitch = 0.6f; creak.MinGap = 1.6f; creak.MaxGap = 3.2f; creak.Volume = 0.15f; creak.Hearing = 16f;
            n++;

            // The toll house, half-way along: a striped bar (up, for the day of the wedding), a
            // little booth, and the toll-keeper.
            int ti = Mathf.RoundToInt(road.Length * 0.45f);
            Vector2 td = (road[ti + 1] - road[ti - 1]).normalized, tside = new Vector2(-td.y, td.x);
            Vector3 booth;
            if (ClearArea(new Vector3(road[ti].x + tside.x * 6.5f, 0f, road[ti].y + tside.y * 6.5f), 2f, out booth))
            {
                float yaw = Mathf.Atan2(-tside.x, -tside.y) * Mathf.Rad2Deg;
                var g = kit.Group("TollHouse", booth);
                g.rotation = Quaternion.Euler(0f, yaw, 0f);
                var red = PatchworkAssets.Felt(new Color(0.82f, 0.3f, 0.3f));
                var white = PatchworkAssets.Felt(new Color(0.97f, 0.94f, 0.88f));
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 2.2f, 1.6f), PatchworkAssets.Planks(new Color(0.85f, 0.75f, 0.58f)), default(Vector3), g);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 2.35f, 0f), new Vector3(2.2f, 0.3f, 2f), red, default(Vector3), g);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.35f, 0.81f), new Vector3(0.9f, 0.6f, 0.03f), PatchworkAssets.Plain(new Color(0.12f, 0.1f, 0.12f), 0.2f), default(Vector3), g);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.02f, 0.95f), new Vector3(1f, 0.08f, 0.3f), PatchworkAssets.Wood(TownKit.DarkWood), default(Vector3), g);
                // The bar, pivoted on a post at the road's edge, up.
                kit.Deco(PrimitiveType.Cylinder, new Vector3(1.4f, 0.6f, 2.2f), new Vector3(0.18f, 0.6f, 0.18f), PatchworkAssets.Wood(TownKit.DarkWood), default(Vector3), g);
                var bar = kit.Group("TollBar", booth);
                bar.SetParent(g, false);
                bar.localPosition = new Vector3(1.4f, 1.2f, 2.2f);
                bar.localRotation = Quaternion.Euler(0f, 0f, 72f);
                for (int s = 0; s < 6; s++)
                    kit.Deco(PrimitiveType.Cylinder, new Vector3(-0.3f - s * 0.6f, 0f, 0f), new Vector3(0.1f, 0.3f, 0.1f), s % 2 == 0 ? red : white, new Vector3(0f, 0f, 90f), bar);
                Solid(kit, booth + Vector3.up * 1.1f, new Vector3(1.8f, 2.2f, 1.6f), yaw);
                var keeper = Toy(kit, booth + g.rotation * new Vector3(0.9f, 0.05f, 1.6f), yaw + 30f, ToyNpc.Kind.Nutcracker, "Tollkeeper Tuppence",
                    new Color(0.35f, 0.4f, 0.6f), LevelKit.Palette.Gold, ToyNpc.Instrument.None, 0.8f, new Color(0.3f, 0.35f, 0.55f));
                keeper.Lines = () => new[]
                {
                    "Halt, in the name of the Baron! A button a wheel, a thread a hoof, and a ribbon for every cart of cabbages.",
                    "Toys on foot go free, mind. And patchwork heroes. I'm not daft.",
                    "The bar's up all day today, by order of the Mayor. Wedding guests don't pay. Nobody's paid since breakfast. I'm ruined.",
                    "Everything that goes into town comes past me: flour from Weftmere, timber from Westwood, cabbages from Furrowfield. And once, a goose. Nobody knows whose.",
                    "Legs tired? Hop up on the back of the carter's cart. He never notices. He never notices anything. He's been carting the same sacks since Tuesday.",
                };
                keeper.Bark = () => "Toll! Toll! ...Oh, go on.";
                kit.Info.MapPins.Add(new MapPin("Toll House", booth));
                n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- Gate Hamlet's smithy

        static int HamletSmithy(LevelKit kit)
        {
            var road = RoadIn;
            int si = Mathf.RoundToInt(road.Length * 0.7f);
            Vector2 sd = (road[si + 1] - road[si - 1]).normalized, sside = new Vector2(sd.y, -sd.x);
            Vector3 c;
            if (!ClearArea(new Vector3(road[si].x + sside.x * 10f, 0f, road[si].y + sside.y * 10f), 3.2f, out c))
            {
                Debug.Log("[Level1] No room in Gate Hamlet for the smithy.");
                return 0;
            }
            Vector2 toRoad = road[si] - new Vector2(c.x, c.z);
            float yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg;
            ClearGrass(c, 3.4f);
            var g = kit.Group("Smithy", c);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = PatchworkAssets.Wood(new Color(0.5f, 0.35f, 0.24f));
            var stone = PatchworkAssets.Cobble(new Color(0.62f, 0.58f, 0.54f));
            var iron = PatchworkAssets.Plain(new Color(0.22f, 0.22f, 0.26f), 0.5f);
            // An open shed: four posts and a thatched roof.
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    kit.Deco(PrimitiveType.Cube, new Vector3(sx * 2.4f, 1.4f, sz * 1.9f), new Vector3(0.22f, 2.8f, 0.22f), wood, default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 3f, 0f), new Vector3(5.6f, 0.4f, 4.6f), PatchworkAssets.Felt(new Color(0.8f, 0.66f, 0.38f)), new Vector3(8f, 0f, 0f), g);
            // The forge at the back, coals glowing, with a chimney.
            kit.Deco(PrimitiveType.Cube, new Vector3(-1.2f, 0.55f, -1.4f), new Vector3(1.8f, 1.1f, 1.2f), stone, default(Vector3), g);
            ForgeCoals = kit.Deco(PrimitiveType.Cube, new Vector3(-1.2f, 1.13f, -1.4f), new Vector3(1.3f, 0.08f, 0.8f), PatchworkAssets.Glow(new Color(1f, 0.45f, 0.15f), 1.6f), default(Vector3), g).gameObject;
            ForgeAt = c + g.rotation * new Vector3(-1.2f, 1.2f, -1.4f);
            SmithyChimney = c + g.rotation * new Vector3(-1.2f, 0f, -1.6f);
            kit.Deco(PrimitiveType.Cube, new Vector3(-1.2f, 2.6f, -1.6f), new Vector3(0.7f, 3f, 0.7f), stone, default(Vector3), g);
            ChimneySmoke.Add(kit, c + g.rotation * new Vector3(-1.2f, 4.2f, -1.6f));
            var glow = new GameObject("ForgeGlow").AddComponent<Light>();
            glow.transform.SetParent(g, false);
            glow.transform.localPosition = new Vector3(-1.2f, 1.6f, -1.1f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.25f);
            glow.range = 5f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
            ForgeLight = glow;
            // The anvil on its stump, the smith beside it, and the hammer going.
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0.9f, 0.35f, -0.2f), new Vector3(0.6f, 0.35f, 0.6f), wood, default(Vector3), g);
            var anvil = kit.Deco(PrimitiveType.Cube, new Vector3(0.9f, 0.82f, -0.2f), new Vector3(0.75f, 0.24f, 0.32f), iron, default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(1.3f, 0.86f, -0.2f), new Vector3(0.25f, 0.12f, 0.16f), iron, default(Vector3), g);
            var smith = Toy(kit, c + g.rotation * new Vector3(0.9f, 0.05f, 0.75f), yaw + 180f, ToyNpc.Kind.Teddy, "Smith Ironsides",
                new Color(0.55f, 0.4f, 0.3f), new Color(0.3f, 0.26f, 0.24f), ToyNpc.Instrument.None, 0.7f, new Color(0.45f, 0.32f, 0.25f));
            smith.LookAtPatch = false;
            var pivot = kit.Group("Hammer", c);
            pivot.SetParent(g, false);
            pivot.localPosition = new Vector3(0.9f, 1.15f, 0.55f);
            pivot.localRotation = Quaternion.identity;
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, -0.1f, -0.35f), new Vector3(0.05f, 0.32f, 0.05f), wood, new Vector3(80f, 0f, 0f), pivot);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.68f), new Vector3(0.16f, 0.22f, 0.12f), iron, default(Vector3), pivot);
            var hammer = pivot.gameObject.AddComponent<SmithHammer>();
            hammer.Anvil = anvil;
            ForgeHammer = hammer;
            smith.Lines = () => new[]
            {
                "Ironsides, smith to the Barony! Horseshoes, hinges, helmets, and the odd thimble when the knights get peckish for a fight.",
                "The keep's portcullis? Mine. The weathervane on Chimney Lane? Mine. That squeak in the Mayor's carriage? Not mine. I'd never.",
                "Every nail in the town wall came off this anvil. The Fray can't eat iron, you know. Too chewy.",
            };
            smith.Bark = () => "Clang! Mind the sparks!";
            Solid(kit, c + g.rotation * new Vector3(-1.2f, 0.55f, -1.4f), new Vector3(1.8f, 1.1f, 1.2f), yaw);
            Solid(kit, c + g.rotation * new Vector3(0.9f, 0.5f, -0.2f), new Vector3(0.8f, 1f, 0.6f), yaw);
            kit.Info.MapPins.Add(new MapPin("Smithy", c));
            return 1;
        }

        // ---------------------------------------------------------------- Wayside shrines

        static int Shrines(LevelKit kit)
        {
            int n = 0;
            var road = RoadIn;
            int ri = Mathf.RoundToInt(road.Length * 0.15f);
            n += Shrine(kit, new Vector3(road[ri].x - 5f, 0f, road[ri].y + 1f));
            n += Shrine(kit, new Vector3(-3.5f, 0f, -94f));
            n += Shrine(kit, new Vector3(-58f, 0f, -3f));
            n += Shrine(kit, new Vector3(24f, 0f, 145f));
            n += Shrine(kit, new Vector3(103f, 0f, 40f));
            return n;
        }

        // A little roofed shrine on a post, a candle glowing in it, and flowers left at its foot.
        static int Shrine(LevelKit kit, Vector3 near)
        {
            Vector3 p;
            if (!ClearArea(near, 0.9f, out p)) return 0;
            var g = kit.Group("WaysideShrine", p);
            g.rotation = Quaternion.Euler(0f, (p.x * 13f + p.z * 5f) % 360f, 0f);
            var wood = PatchworkAssets.Wood(new Color(0.55f, 0.4f, 0.28f));
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(0.18f, 1.5f, 0.18f), wood, default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.65f, 0f), new Vector3(0.6f, 0.55f, 0.4f), PatchworkAssets.Planks(new Color(0.9f, 0.85f, 0.75f)), default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.62f, 0.15f), new Vector3(0.44f, 0.42f, 0.12f), PatchworkAssets.Felt(new Color(0.35f, 0.45f, 0.7f)), default(Vector3), g);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.2f, 2.05f, 0f), new Vector3(0.48f, 0.05f, 0.56f), PatchworkAssets.Felt(new Color(0.6f, 0.28f, 0.25f)), new Vector3(0f, 0f, s * -38f), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 1.5f, 0.17f), new Vector3(0.05f, 0.08f, 0.05f), PatchworkAssets.Felt(new Color(0.98f, 0.96f, 0.9f)), default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0.17f), new Vector3(0.05f, 0.08f, 0.05f), PatchworkAssets.Glow(new Color(1f, 0.78f, 0.35f), 1.8f), default(Vector3), g);
            for (int f = 0; f < 3; f++) kit.Flower(p + g.rotation * new Vector3(-0.3f + f * 0.3f, 0f, 0.35f), FlowerColors[f % FlowerColors.Length]);
            Solid(kit, p + Vector3.up * 0.9f, new Vector3(0.4f, 1.8f, 0.4f));
            return 1;
        }

        // ---------------------------------------------------------------- The farmyard

        static int Farmyard(LevelKit kit)
        {
            int n = 0;
            // Beehives (straw skeps) on a bench, bees going round them.
            Vector3 hives;
            if (ClearArea(new Vector3(108f, 0f, 109f), 2.2f, out hives))
            {
                ClearGrass(hives, 2f);
                var wood = PatchworkAssets.Wood(new Color(0.55f, 0.4f, 0.28f));
                kit.Deco(PrimitiveType.Cube, hives + new Vector3(0f, 0.4f, 0f), new Vector3(2.8f, 0.12f, 0.8f), wood);
                for (int s = -1; s <= 1; s += 2) kit.Deco(PrimitiveType.Cube, hives + new Vector3(s * 1.2f, 0.2f, 0f), new Vector3(0.12f, 0.4f, 0.7f), wood);
                for (int h = -1; h <= 1; h++)
                {
                    Vector3 sk = hives + new Vector3(h * 0.9f, 0.46f, 0f);
                    for (int r = 0; r < 4; r++)
                        kit.Deco(PrimitiveType.Cylinder, sk + Vector3.up * (0.12f + r * 0.16f), new Vector3(0.7f - r * 0.14f, 0.08f, 0.7f - r * 0.14f), PatchworkAssets.Felt(r % 2 == 0 ? StrawCol : new Color(0.85f, 0.7f, 0.38f)));
                    kit.Deco(PrimitiveType.Sphere, sk + new Vector3(0f, 0.12f, 0.33f), new Vector3(0.12f, 0.1f, 0.05f), PatchworkAssets.Plain(UIKit.Ink, 0.2f));
                    for (int b = 0; b < 3; b++)
                    {
                        var bee = kit.Deco(PrimitiveType.Sphere, sk, new Vector3(0.09f, 0.07f, 0.12f), PatchworkAssets.Felt(new Color(0.98f, 0.8f, 0.2f)));
                        var o = bee.gameObject.AddComponent<Orbiter>();
                        o.Center = sk + Vector3.up * (0.6f + b * 0.15f);
                        o.Radius = 0.6f + b * 0.25f;
                        o.RadiusZ = 0.5f + b * 0.2f;
                        o.Speed = 140f + b * 40f;
                        o.Angle = b * 120f + h * 50f;
                        o.Bob = 0.15f;
                    }
                }
                Solid(kit, hives + Vector3.up * 0.6f, new Vector3(2.8f, 1.2f, 0.8f));
                var keeper = Toy(kit, hives + new Vector3(0f, 0.05f, 1.6f), 180f, ToyNpc.Kind.RagDoll, "Goodwife Honeycomb",
                    new Color(0.95f, 0.85f, 0.55f), new Color(0.55f, 0.45f, 0.3f), ToyNpc.Instrument.None, 1.1f, new Color(0.85f, 0.7f, 0.35f));
                keeper.Lines = () => new[]
                {
                    "Mind the bees, dear. They're felt, so the stings are only a tickle. But they do it with feeling.",
                    "Honey for the wedding cake, wax for the chapel candles, and the Baron's tithe: a pot in ten, sealed with his button.",
                    "The bees go all the way to the Wildflower Meadow and back. They know every flower in the Barony by name.",
                };
                var buzz = new GameObject("Buzz").AddComponent<AmbientCalls>();
                buzz.transform.position = hives;
                buzz.transform.SetParent(kit.Root, true);
                buzz.Sound = SfxId.Warble; buzz.MinPitch = 1.8f; buzz.MaxPitch = 2.2f; buzz.MinGap = 2.5f; buzz.MaxGap = 5f; buzz.Volume = 0.08f; buzz.Hearing = 10f;
                n++;
            }
            // A hen run: a low wattle fence and hens pecking about.
            Vector3 run;
            if (ClearArea(new Vector3(84f, 0f, 108f), 3f, out run))
            {
                ClearGrass(run, 2.6f);
                Wattle(kit, run, 2.6f);
                PenAt = run;
                PenHens = kit.Group("PenHens", run);
                Color[] hens = { new Color(0.95f, 0.92f, 0.85f), new Color(0.75f, 0.5f, 0.3f), new Color(0.3f, 0.28f, 0.3f) };
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.3f;
                    var hen = Hen(kit, run + new Vector3(Mathf.Cos(a) * 1.2f, 0f, Mathf.Sin(a) * 1.2f), hens[i % 3]);
                    hen.SetParent(PenHens, true);
                    Wander(hen, new[] { run + new Vector3(Mathf.Cos(a) * 1.5f, 0.02f, Mathf.Sin(a) * 1.5f), run + new Vector3(Mathf.Cos(a + 2.2f) * 1.1f, 0.02f, Mathf.Sin(a + 2.2f) * 1.1f) }, 0.35f + i * 0.04f, i);
                }
                var cluck = new GameObject("Hens").AddComponent<AmbientCalls>();
                cluck.transform.position = run;
                cluck.transform.SetParent(kit.Root, true);
                cluck.Sound = SfxId.Critter; cluck.MinPitch = 1.3f; cluck.MaxPitch = 1.6f; cluck.MinGap = 1.5f; cluck.MaxGap = 4f; cluck.Volume = 0.25f; cluck.Hearing = 18f;
                n++;
            }
            // A pigsty: a pen, a trough and two pigs snuffling.
            Vector3 sty;
            if (ClearArea(new Vector3(116f, 0f, 104f), 2.8f, out sty))
            {
                ClearGrass(sty, 2.3f);
                Wattle(kit, sty, 2.3f);
                kit.Deco(PrimitiveType.Cube, sty + new Vector3(0f, 0.2f, -1.4f), new Vector3(1.4f, 0.3f, 0.4f), PatchworkAssets.Wood(new Color(0.5f, 0.36f, 0.26f)));
                StyAt = sty;
                StyMud = kit.Deco(PrimitiveType.Cylinder, sty + new Vector3(0f, 0.04f, 0.3f), new Vector3(3f, 0.02f, 2.4f), PatchworkAssets.Felt(new Color(0.42f, 0.32f, 0.24f)));
                for (int i = 0; i < 2; i++)
                {
                    var pig = Pig(kit, sty + new Vector3(i * 1.2f - 0.6f, 0f, 0.3f), i * 140f);
                    var r = pig.gameObject.AddComponent<Rocker>();
                    r.Axis = Vector3.up; r.Amount = 20f; r.Speed = 0.8f + i * 0.3f;
                    StyPigs.Add(r);
                }
                var oink = new GameObject("Pigs").AddComponent<AmbientCalls>();
                oink.transform.position = sty;
                oink.transform.SetParent(kit.Root, true);
                oink.Sound = SfxId.Squeak; oink.MinPitch = 0.45f; oink.MaxPitch = 0.6f; oink.MinGap = 3f; oink.MaxGap = 7f; oink.Volume = 0.2f; oink.Hearing = 16f;
                n++;
            }
            return n;
        }

        // A low ring of woven fence round a pen (solid, but low enough to hop).
        static void Wattle(LevelKit kit, Vector3 c, float r)
        {
            var wood = PatchworkAssets.Wood(new Color(0.6f, 0.46f, 0.32f));
            int posts = Mathf.RoundToInt(r * 5f);
            for (int i = 0; i < posts; i++)
            {
                float a = i / (float)posts * Mathf.PI * 2f, b = (i + 1) / (float)posts * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), q = c + new Vector3(Mathf.Cos(b) * r, 0f, Mathf.Sin(b) * r);
                kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 0.35f, new Vector3(0.08f, 0.35f, 0.08f), wood);
                Vector3 mid = (p + q) * 0.5f;
                float yaw = Mathf.Atan2(q.x - p.x, q.z - p.z) * Mathf.Rad2Deg;
                kit.Deco(PrimitiveType.Cube, mid + Vector3.up * 0.4f, new Vector3(0.05f, 0.3f, Vector3.Distance(p, q)), wood, new Vector3(0f, yaw, 0f));
                Solid(kit, mid + Vector3.up * 0.35f, new Vector3(0.12f, 0.7f, Vector3.Distance(p, q)), yaw);
            }
        }

        internal static readonly Color[] Cloths = { new Color(0.95f, 0.95f, 0.9f), new Color(0.75f, 0.85f, 0.95f), new Color(0.95f, 0.75f, 0.78f), new Color(0.85f, 0.9f, 0.7f) };

        static Transform Hen(LevelKit kit, Vector3 feet, Color col)
        {
            var g = kit.Group("Hen", feet);
            var felt = PatchworkAssets.Felt(col);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.28f, 0.4f), felt, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.28f, -0.2f), new Vector3(0.18f, 0.26f, 0.12f), felt, new Vector3(-30f, 0f, 0f), g);
            var head = kit.Group("Head", feet);
            head.SetParent(g, false);
            head.localPosition = new Vector3(0f, 0.38f, 0.16f);
            kit.Deco(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.16f, felt, default(Vector3), head);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.08f, 0f), new Vector3(0.04f, 0.08f, 0.08f), PatchworkAssets.Felt(new Color(0.9f, 0.2f, 0.2f)), default(Vector3), head);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, -0.01f, 0.09f), new Vector3(0.04f, 0.03f, 0.06f), PatchworkAssets.Felt(new Color(0.98f, 0.75f, 0.25f)), default(Vector3), head);
            var peck = head.gameObject.AddComponent<Rocker>();
            peck.Axis = Vector3.right; peck.Amount = 35f; peck.Speed = 5f;
            return g;
        }

        static Transform Pig(LevelKit kit, Vector3 feet, float yaw)
        {
            var g = kit.Group("Pig", feet);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var pink = PatchworkAssets.Felt(new Color(0.98f, 0.72f, 0.75f));
            kit.Deco(PrimitiveType.Capsule, new Vector3(0f, 0.38f, 0f), new Vector3(0.55f, 0.45f, 0.55f), pink, new Vector3(90f, 0f, 0f), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.4f, 0.48f), new Vector3(0.24f, 0.05f, 0.24f), PatchworkAssets.Felt(new Color(0.95f, 0.58f, 0.62f)), new Vector3(90f, 0f, 0f), g);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Sphere, new Vector3(s * 0.15f, 0.65f, 0.3f), new Vector3(0.12f, 0.16f, 0.05f), pink, new Vector3(0f, 0f, s * 30f), g);
                for (int e = -1; e <= 1; e += 2)
                    kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.15f, 0.1f, e * 0.25f), new Vector3(0.1f, 0.1f, 0.1f), pink, default(Vector3), g);
            }
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.5f, -0.5f), new Vector3(0.08f, 0.08f, 0.08f), pink, default(Vector3), g);
            return g;
        }

        // ---------------------------------------------------------------- Westwood's charcoal burner

        static int CharcoalMound(LevelKit kit)
        {
            Vector3 c;
            if (!ClearArea(new Vector3(-110f, 0f, 12f), 3f, out c)) return 0;
            ClearGrass(c, 2.2f);
            var earth = PatchworkAssets.Felt(new Color(0.35f, 0.3f, 0.26f));
            kit.Deco(PrimitiveType.Sphere, c + Vector3.up * 0.4f, new Vector3(3.4f, 1.8f, 3.4f), earth);
            kit.Deco(PrimitiveType.Sphere, c + Vector3.up * 1.25f, new Vector3(0.5f, 0.2f, 0.5f), PatchworkAssets.Glow(new Color(1f, 0.4f, 0.15f), 1.2f));
            ChimneySmoke.Add(kit, c + Vector3.up * 1.3f);
            for (int i = 0; i < 5; i++)
                kit.Deco(PrimitiveType.Cylinder, c + new Vector3(2.4f, 0.12f + i * 0.2f, -1f + (i % 2) * 0.2f), new Vector3(0.18f, 0.6f, 0.18f), PatchworkAssets.Wood(new Color(0.5f, 0.36f, 0.26f)), new Vector3(90f, i * 8f, 0f));
            Solid(kit, c + Vector3.up * 0.6f, new Vector3(2.8f, 1.2f, 2.8f));
            CharcoalAt = c;
            var cobb = Toy(kit, c + new Vector3(-2.2f, 0.05f, 1.2f), 120f, ToyNpc.Kind.Teddy, "Charcoal Cobb", new Color(0.35f, 0.32f, 0.3f), new Color(0.6f, 0.5f, 0.35f),
                ToyNpc.Instrument.None, 0.65f, new Color(0.3f, 0.28f, 0.26f));
            cobb.Lines = () => new[]
            {
                "Cough! Don't mind the smoke. It's the good sort. Wood in, charcoal out, slow as you like.",
                "Every forge in the Barony burns my charcoal. Smith Ironsides says it's the hottest in the toybox. I say he's welcome.",
                "Burl cuts it, I burn it, the smith beats iron with it, and the Baron's tithe gets a sack. Round and round it goes.",
            };
            cobb.Bark = () => "Mind the smoke. Mind the mound. Mind yourself.";
            return 1;
        }

        // ---------------------------------------------------------------- Washing by the river

        static int WashingLine(LevelKit kit)
        {
            Vector3 c;
            if (!ClearArea(new Vector3(70f, 0f, -135f), 2.5f, out c)) return 0;
            var wood = PatchworkAssets.Wood(new Color(0.55f, 0.4f, 0.28f));
            Vector3 a = c + new Vector3(-2.6f, 0f, 0f), b = c + new Vector3(2.6f, 0f, 0f);
            kit.Deco(PrimitiveType.Cylinder, a + Vector3.up * 1f, new Vector3(0.1f, 1f, 0.1f), wood);
            kit.Deco(PrimitiveType.Cylinder, b + Vector3.up * 1f, new Vector3(0.1f, 1f, 0.1f), wood);
            kit.Rope(a + Vector3.up * 1.9f, b + Vector3.up * 1.9f, PatchworkAssets.Felt(LevelKit.Palette.Cream), 0.02f);
            WashAt = c;
            WashLine = kit.Group("WashingOnTheLine", c);
            for (int i = 0; i < 5; i++)
            {
                var hang = kit.Group("Washing", a + new Vector3(0.7f + i * 0.95f, 1.88f, 0f));
                hang.SetParent(WashLine, true);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(0.7f, 0.7f, 0.02f), PatchworkAssets.Felt(Cloths[i % Cloths.Length]), default(Vector3), hang);
                var wave = hang.gameObject.AddComponent<Rocker>();
                wave.Axis = Vector3.right; wave.Amount = 12f; wave.Speed = 1.6f + i * 0.2f;
            }
            kit.Deco(PrimitiveType.Cylinder, c + new Vector3(0f, 0.25f, 1.3f), new Vector3(0.9f, 0.25f, 0.9f), PatchworkAssets.Wood(new Color(0.6f, 0.45f, 0.3f)));
            var mother = Toy(kit, c + new Vector3(1.2f, 0.05f, 1.6f), 200f, ToyNpc.Kind.RagDoll, "Mother Sudsworth", new Color(0.6f, 0.7f, 0.85f), new Color(0.95f, 0.95f, 0.9f),
                ToyNpc.Instrument.None, 1f, new Color(0.5f, 0.6f, 0.75f));
            mother.Lines = () => new[]
            {
                "Wash day! Every day's wash day when the town's having a wedding. Lace, lace, lace.",
                "The Weft's the softest water in the Barony. Comes off the canal under the town wall, and the Mayor's best shirts go in it twice a week.",
                "Don't you go splashing my sheets, now. Unless you're made of Water. Then you can rinse them.",
            };
            Solid(kit, a + Vector3.up * 1f, new Vector3(0.2f, 2f, 0.2f));
            Solid(kit, b + Vector3.up * 1f, new Vector3(0.2f, 2f, 0.2f));
            return 1;
        }

        // ---------------------------------------------------------------- Townsfolk at work

        static int TownFolk(LevelKit kit)
        {
            int n = 0;
            // A porter with a sack, up and down the Old Quay.
            Transform arm;
            var porter = PegFolk(kit, new Vector3(29.3f, 0.03f, -30f), new Color(0.5f, 0.45f, 0.38f), new Color(0.4f, 0.3f, 0.25f), 1, out arm);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.15f, -0.25f), new Vector3(0.55f, 0.4f, 0.4f), PatchworkAssets.Felt(new Color(0.88f, 0.8f, 0.62f)), default(Vector3), porter);
            Wander(porter, new[] { new Vector3(29.3f, 0.03f, -30f), new Vector3(29.3f, 0.03f, 52f) }, 1.1f, 0f);
            n++;
            // A sweeper along Chimney Lane.
            var sweeper = PegFolk(kit, new Vector3(-30f, 0.03f, -39f), new Color(0.6f, 0.4f, 0.45f), new Color(0.85f, 0.85f, 0.8f), 1, out arm);
            Tool(kit, arm, 3);
            Working(arm, 25f, 3.5f);
            Wander(sweeper, new[] { new Vector3(-30f, 0.03f, -39f), new Vector3(-8f, 0.03f, -39f) }, 0.5f, 4f);
            n++;
            // Two folk up and down the High Street (off to market, back from market).
            Vector3[] high = { new Vector3(63f, 0.06f, -58f), new Vector3(70f, 0.06f, -49f), new Vector3(75f, 0.06f, -36f), new Vector3(76.5f, 0.06f, -20f), new Vector3(76.5f, 0.06f, 4f) };
            var a = PegFolk(kit, high[0], new Color(0.45f, 0.55f, 0.7f), new Color(0.3f, 0.35f, 0.5f), 2, out arm);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0.35f, 0.6f, 0.15f), new Vector3(0.4f, 0.15f, 0.4f), PatchworkAssets.Wood(new Color(0.75f, 0.6f, 0.4f)), default(Vector3), a);
            Wander(a, high, 0.9f, 0f);
            var b = PegFolk(kit, high[2], new Color(0.7f, 0.55f, 0.4f), StrawCol, 0, out arm);
            Wander(b, high, 0.8f, 40f);
            n += 2;
            return n;
        }
    }
}
