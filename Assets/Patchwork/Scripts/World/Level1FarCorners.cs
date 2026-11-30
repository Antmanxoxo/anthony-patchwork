using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The far corners of the toybox, behind the town as you look at it from the Pod, used to be
    // empty meadow. Now:
    //   North-west, beyond the keep:
    //     - the Old Abbey: the roofless ruin of St. Stitch-the-Elder, older than the town, with
    //       broken walls to clamber over and a bell tower to climb (steps round the outside, a
    //       beam to swing from as Yarn, warm air in the cloister for Wind), a bell to ring at the
    //       top and Brother Hem, the hermit who looks after it
    //     - the Thimble Stones: nine giant thimbles in a ring; light them all before the first
    //       goes out (ThimbleRing)
    //     - Fleece Fold: a sheep pen with a shepherd's hut, sheep and Shepherd Tod
    //   North-east, between the Wildflower Meadow and the farm:
    //     - the May Fair: a maypole with dancers going round it, striped tents and bunting, a
    //       Fray-pot shy to knock down with any form (FrayPotShy) and Big Barnaby's ring-the-bell
    //       (HighStriker)
    // Everything is put down where there's room (ClearArea), clear of the ways.
    public static partial class Level1Builder
    {
        static void CornerCountry(LevelKit kit)
        {
            Physics.SyncTransforms();
            int made = 0;
            made += OldAbbey(kit, new Vector3(-112f, 0f, 114f));
            made += ThimbleStones(kit, new Vector3(-86f, 0f, 137f));
            made += FleeceFold(kit, new Vector3(-128f, 0f, 76f));
            made += MayFair(kit, new Vector3(128f, 0f, 66f));
            Debug.Log("[Level1] The far corners: " + made + " of 4 places built.");
        }

        // ---------------------------------------------------------------- The Old Abbey

        static int OldAbbey(LevelKit kit, Vector3 near)
        {
            Vector3 c;
            if (!ClearArea(near, 11f, out c)) { Debug.Log("[Level1] No room for the Old Abbey."); return 0; }
            ClearGrass(c, 13f);
            var stone = PatchworkAssets.Cobble(new Color(0.78f, 0.75f, 0.7f));
            var dark = PatchworkAssets.Cobble(new Color(0.62f, 0.6f, 0.56f));
            var moss = PatchworkAssets.Felt(new Color(0.42f, 0.58f, 0.34f));
            var rng = new System.Random(717);
            System.Func<float> R = () => (float)rng.NextDouble();
            var g = kit.Group("OldAbbey", c);
            // The nave's floor of old flagstones, 22 by 10.
            kit.Deco(PrimitiveType.Cube, c + Vector3.up * 0.03f, new Vector3(22f, 0.06f, 10f), dark);
            // Its two long walls, broken: tall in places, tumbled in others, with gaps for the
            // windows that were.
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 7; i++)
                {
                    if (i == 2 || i == 5) continue;   // (a gap: a window, or where it fell)
                    float h = 1.2f + R() * 4.8f;
                    Vector3 p = c + new Vector3(-9.4f + i * 3.15f, h * 0.5f, s * 5.2f);
                    kit.Block(p, new Vector3(3.1f, h, 0.9f), new Color(0.78f, 0.75f, 0.7f), "AbbeyWall", stone);
                    kit.Deco(PrimitiveType.Cube, p + Vector3.up * (h * 0.5f + 0.05f), new Vector3(3f, 0.12f, 0.95f), moss);
                }
            // The west front: still standing, with its great window gone.
            for (int s = -1; s <= 1; s += 2)
                kit.Block(c + new Vector3(-11.2f, 4f, s * 3.4f), new Vector3(0.9f, 8f, 3.4f), new Color(0.78f, 0.75f, 0.7f), "AbbeyFront", stone);
            kit.Block(c + new Vector3(-11.2f, 7.4f, 0f), new Vector3(0.9f, 1.2f, 3.4f), new Color(0.78f, 0.75f, 0.7f), "AbbeyFrontArch", stone);
            // The east end: a ring of broken columns where the apse was.
            for (int k = 0; k < 7; k++)
            {
                float a = (-90f + k * 30f) * Mathf.Deg2Rad;
                Vector3 p = c + new Vector3(11f + Mathf.Cos(a) * 4.4f, 0f, Mathf.Sin(a) * 4.4f);
                float h = 1.5f + R() * 4.5f;
                kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * h * 0.5f, new Vector3(0.9f, h * 0.5f, 0.9f), stone);
                Solid(kit, p + Vector3.up * h * 0.5f, new Vector3(0.8f, h, 0.8f));
            }
            // Fallen stones lying about, moss on them.
            for (int k = 0; k < 14; k++)
            {
                Vector3 p = c + new Vector3((R() - 0.5f) * 26f, 0f, (R() - 0.5f) * 16f);
                float sz = 0.6f + R() * 0.9f;
                var b = kit.Block(p + Vector3.up * sz * 0.4f, new Vector3(sz * 1.4f, sz * 0.8f, sz), new Color(0.78f, 0.75f, 0.7f), "FallenStone", stone);
                b.rotation = Quaternion.Euler(R() * 20f, R() * 360f, R() * 15f);
            }
            // The bell tower, at the north-west corner: 13 m, with steps winding up the outside.
            Vector3 t = c + new Vector3(-8f, 0f, 9.2f);
            const float th = 13f, tw = 4.2f;
            kit.Block(t + Vector3.up * th * 0.5f, new Vector3(tw, th, tw), new Color(0.78f, 0.75f, 0.7f), "AbbeyTower", stone);
            for (int i = 0; i < 16; i++)
            {
                // Round the four faces, rising 0.8 a step.
                int face = (i / 4) % 4, along = i % 4;
                float y = 0.8f * (i + 1);
                Vector3 n = face == 0 ? Vector3.back : face == 1 ? Vector3.right : face == 2 ? Vector3.forward : Vector3.left;
                Vector3 a = Vector3.Cross(Vector3.up, n);
                Vector3 p = t + n * (tw * 0.5f + 0.6f) + a * (-1.5f + along * 1f) + Vector3.up * (y - 0.15f);
                kit.Block(p, new Vector3(Mathf.Abs(a.x) > 0.5f ? 1.1f : 1.2f, 0.3f, Mathf.Abs(a.z) > 0.5f ? 1.1f : 1.2f), new Color(0.66f, 0.5f, 0.34f), "TowerStep", PatchworkAssets.Planks(new Color(0.66f, 0.5f, 0.34f)));
            }
            // The top: a platform with battlements, the bell in its frame, and bubbles for the climb.
            kit.Block(t + Vector3.up * (th + 0.1f), new Vector3(tw + 1.2f, 0.2f, tw + 1.2f), new Color(0.62f, 0.6f, 0.56f), "TowerTop", dark);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                kit.Block(t + new Vector3(Mathf.Cos(a) * (tw * 0.5f + 0.4f), th + 0.6f, Mathf.Sin(a) * (tw * 0.5f + 0.4f)), new Vector3(0.7f, 0.8f, 0.7f), new Color(0.78f, 0.75f, 0.7f), "TowerMerlon", stone);
            }
            var wood = PatchworkAssets.Wood(TownKit.DarkWood);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Cube, t + new Vector3(s * 1.1f, th + 1.6f, 0f), new Vector3(0.2f, 3f, 0.2f), wood);
            kit.Deco(PrimitiveType.Cube, t + new Vector3(0f, th + 3.1f, 0f), new Vector3(2.6f, 0.2f, 0.25f), wood);
            var bell = kit.Group("AbbeyBell", t + new Vector3(0f, th + 3f, 0f));
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -0.6f, 0f), new Vector3(1.1f, 1.2f, 1.1f), PatchworkAssets.Plain(new Color(0.85f, 0.7f, 0.35f), 0.8f), default(Vector3), bell);
            var ringer = kit.Volume<BellRinger>(t + new Vector3(0f, th + 1.2f, 0f), new Vector3(2.6f, 2f, 2.6f), "AbbeyBellRope");
            ringer.Bell = bell;
            for (int i = 0; i < 8; i++) ScoreBubbles.Place(kit, t + new Vector3(0f, 1.6f + i * 1.5f, 0f) + Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0f, -(tw * 0.5f + 1.4f)), 10);
            for (int i = 0; i < 6; i++) ScoreBubbles.Place(kit, t + new Vector3(Mathf.Cos(i) * 1.4f, th + 1f, Mathf.Sin(i) * 1.4f), 25);
            // A beam sticking out of the tower to swing from as Yarn, and warm air rising in the
            // cloister for Wind.
            kit.Deco(PrimitiveType.Cube, t + new Vector3(0f, 10.5f, -(tw * 0.5f + 1.6f)), new Vector3(0.3f, 0.3f, 3.2f), wood);
            kit.Anchor(t + new Vector3(0f, 10.2f, -(tw * 0.5f + 3f)), 12f);
            kit.Updraft(c + new Vector3(2f, 0f, 9.5f), 15f);
            // Brother Hem, who keeps the ruin.
            var hem = Toy(kit, c + new Vector3(3f, 0.05f, -7.5f), 180f, ToyNpc.Kind.Teddy, "Brother Hem", new Color(0.55f, 0.45f, 0.35f), new Color(0.4f, 0.32f, 0.26f), ToyNpc.Instrument.None, 0.6f, new Color(0.45f, 0.36f, 0.28f));
            hem.Lines = () => new[]
            {
                "Peace be with you, little one. You've found the Old Abbey of St. Stitch-the-Elder. It was here before the town. Before the keep. Before the toybox had a lid.",
                "The monks stitched the first patchwork here, they say: every colour the toybox has, all in one quilt. The Fray has been after it ever since.",
                "Climb the tower if you like. The steps go round and round, like a good seam. Ring the bell at the top. Nobody's rung it in years.",
                "And if you're out past the stones, light all nine thimbles before the first goes dark. The old monks said it wakes something. Probably just the sheep.",
            };
            hem.Bark = () => "Mind the loose stones.";
            kit.Hint(c + new Vector3(0f, 1.5f, -6f), new Vector3(10f, 4f, 6f), "The Old Abbey",
                "The roofless ruin of St. Stitch-the-Elder. Climb the bell tower: steps go round the outside, there's a beam to swing from as Yarn, and warm air rises in the old cloister for Wind.");
            kit.Info.MapPins.Add(new MapPin("Old Abbey", c));
            Remark(kit, "abbey", c + Vector3.up * 2f, 24f, "The Old Abbey. Older than the town, older than the keep, and unimpressed by both.");
            return 1;
        }

        // ---------------------------------------------------------------- The Thimble Stones

        static int ThimbleStones(LevelKit kit, Vector3 near)
        {
            Vector3 c;
            if (!ClearArea(near, 9f, out c)) { Debug.Log("[Level1] No room for the Thimble Stones."); return 0; }
            ClearGrass(c, 10f);
            var ring = new GameObject("ThimbleStones").AddComponent<ThimbleRing>();
            ring.transform.SetParent(kit.Root, false);
            ring.transform.position = c;
            var stones = new List<ThimbleStone>();
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 8f;
                kit.Thimble(p, 2.4f);
                Solid(kit, p + Vector3.up * 1.2f, new Vector3(1.8f, 2.4f, 1.8f));
                var glow = kit.Deco(PrimitiveType.Sphere, p + Vector3.up * 2.7f, Vector3.one * 0.7f, PatchworkAssets.Glow(new Color(1f, 0.85f, 0.5f), 1.6f));
                var s = kit.Volume<ThimbleStone>(p + Vector3.up * 1.3f, new Vector3(3.2f, 3.4f, 3.2f), "ThimbleStone");
                s.Ring = ring;
                s.Glow = glow.GetComponent<Renderer>();
                stones.Add(s);
            }
            ring.Stones = stones.ToArray();
            kit.Deco(PrimitiveType.Cylinder, c + Vector3.up * 0.3f, new Vector3(2.2f, 0.3f, 2.2f), PatchworkAssets.Cobble(new Color(0.72f, 0.7f, 0.66f)));
            Solid(kit, c + Vector3.up * 0.3f, new Vector3(1.8f, 0.6f, 1.8f));
            kit.Hint(c + Vector3.up * 1.5f, new Vector3(5f, 4f, 5f), "The Thimble Stones",
                "Nine giant thimbles in a ring. Touch one and it lights up. Light all nine before the first one goes out!");
            kit.Info.MapPins.Add(new MapPin("Thimble Stones", c));
            return 1;
        }

        // ---------------------------------------------------------------- Fleece Fold

        static int FleeceFold(LevelKit kit, Vector3 near)
        {
            Vector3 c;
            if (!ClearArea(near, 8f, out c)) { Debug.Log("[Level1] No room for Fleece Fold."); return 0; }
            ClearGrass(c, 7.5f);
            Wattle(kit, c, 6.5f);
            // (The sheep wander about inside, and scatter if Patch hops in among them.)
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f, r = 1.5f + (i % 3) * 1.4f;
                var sheep = ToyCritter.Sheep(kit, c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                sheep.Home = c;
                sheep.Radius = 4.5f;
            }
            // The shepherd's hut, and Shepherd Tod at the hurdle.
            Vector3 hut;
            if (ClearArea(c + new Vector3(10f, 0f, 4f), 3f, out hut))
                TownKit.MakeHouse(kit, hut, new Vector3(4f, 3f, 3.6f), 270f, new Color(0.9f, 0.86f, 0.76f), new Color(0.86f, 0.72f, 0.42f), 401, 0, 0f);
            var tod = Toy(kit, c + new Vector3(7.6f, 0.05f, -1.5f), 270f, ToyNpc.Kind.Bunny, "Shepherd Tod", new Color(0.92f, 0.9f, 0.84f), new Color(0.5f, 0.42f, 0.3f), ToyNpc.Instrument.None, 1f, new Color(0.6f, 0.5f, 0.36f));
            tod.Lines = () => new[]
            {
                "Mornin'. These are the Abbey's sheep, by rights, though there's been no abbot since my granny's granny. Wool for the whole Barony comes off these backs.",
                "One for the Baron, one for the town, one for Dame Bobbin's ribbons, and the last one for me. That's the fleece tithe.",
                "Don't mind the black one. She's not lost. She just likes to look lost.",
            };
            tod.Bark = () => "Baa. Sorry. Habit.";
            kit.Info.MapPins.Add(new MapPin("Fleece Fold", c));
            return 1;
        }

        // ---------------------------------------------------------------- The May Fair

        static int MayFair(LevelKit kit, Vector3 near)
        {
            Vector3 c;
            if (!ClearArea(near, 9f, out c)) { Debug.Log("[Level1] No room for the May Fair."); return 0; }
            ClearGrass(c, 9f);
            kit.Deco(PrimitiveType.Cylinder, c + Vector3.up * 0.03f, new Vector3(14f, 0.02f, 14f), PatchworkAssets.Felt(new Color(0.66f, 0.82f, 0.5f)));
            // The maypole: white, with a wreath at the top and ribbons down to a ring of pegs,
            // and dancers going round it.
            var white = PatchworkAssets.Wood(new Color(0.97f, 0.95f, 0.9f));
            kit.Deco(PrimitiveType.Cylinder, c + Vector3.up * 4.5f, new Vector3(0.35f, 4.5f, 0.35f), white);
            Solid(kit, c + Vector3.up * 4.5f, new Vector3(0.4f, 9f, 0.4f));
            for (int k = 0; k < 10; k++)
                kit.Deco(PrimitiveType.Sphere, c + new Vector3(Mathf.Cos(k * 0.63f) * 0.5f, 9f, Mathf.Sin(k * 0.63f) * 0.5f), Vector3.one * 0.45f, PatchworkAssets.Felt(FlowerColors[k % FlowerColors.Length]));
            Color[] ribbonCols = { LevelKit.Palette.Rose, LevelKit.Palette.Sky, LevelKit.Palette.Butter, LevelKit.Palette.Sage, LevelKit.Palette.Lavender, LevelKit.Palette.Cream };
            for (int k = 0; k < 12; k++)
            {
                float a = k / 12f * Mathf.PI * 2f;
                Vector3 peg = c + new Vector3(Mathf.Cos(a) * 5.5f, 0.3f, Mathf.Sin(a) * 5.5f);
                kit.Rope(c + Vector3.up * 8.8f, peg, PatchworkAssets.Felt(ribbonCols[k % ribbonCols.Length]), 0.06f);
            }
            Color[] smocks = { new Color(0.85f, 0.45f, 0.5f), new Color(0.45f, 0.6f, 0.82f), new Color(0.95f, 0.82f, 0.45f), new Color(0.55f, 0.75f, 0.5f), new Color(0.75f, 0.6f, 0.85f), new Color(0.95f, 0.65f, 0.4f) };
            for (int k = 0; k < 6; k++)
            {
                Transform arm;
                var dancer = PegFolk(kit, c + new Vector3(4f, 0.03f, 0f), smocks[k], StrawCol, k % 3, out arm);
                var o = dancer.gameObject.AddComponent<Orbiter>();
                o.Center = c + Vector3.up * 0.03f;
                o.Radius = 4f;
                o.RadiusZ = 4f;
                o.Speed = k % 2 == 0 ? 40f : -40f;
                o.Angle = k * 60f;
                o.Bob = 0.15f;
                Working(arm, 40f, 3f);
            }
            var tune = new GameObject("MayTune").AddComponent<AmbientCalls>();
            tune.transform.position = c;
            tune.transform.SetParent(kit.Root, true);
            tune.Sound = SfxId.Chime; tune.MinPitch = 1f; tune.MaxPitch = 1.5f; tune.MinGap = 0.6f; tune.MaxGap = 1.4f; tune.Volume = 0.12f; tune.Hearing = 24f;
            // Striped tents round the green.
            Color[] tentCols = { new Color(0.82f, 0.3f, 0.3f), new Color(0.3f, 0.45f, 0.72f), new Color(0.95f, 0.75f, 0.3f) };
            for (int k = 0; k < 3; k++)
            {
                Vector3 p;
                if (!ClearArea(c + Quaternion.Euler(0f, 30f + k * 120f, 0f) * Vector3.forward * 12f, 2.6f, out p)) continue;
                var stripe = PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, tentCols[k], new Color(0.97f, 0.94f, 0.88f));
                kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 1.1f, new Vector3(4f, 1.1f, 4f), stripe);
                TowerCone(kit, null, p + Vector3.up * 2.2f, 2.3f, 2.4f, PatchworkAssets.Felt(tentCols[k]));
                Solid(kit, p + Vector3.up * 1.1f, new Vector3(3.6f, 2.2f, 3.6f));
            }
            // The Fray-pot shy: a striped booth with six grey pots on a shelf.
            Vector3 shy;
            if (ClearArea(c + new Vector3(-11f, 0f, 4f), 2.4f, out shy))
            {
                var g = kit.Group("FrayPotShy", shy);
                g.rotation = Quaternion.LookRotation((c - shy).normalized, Vector3.up);
                var wood = PatchworkAssets.Planks(new Color(0.7f, 0.5f, 0.34f));
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.1f, -0.3f), new Vector3(3.6f, 0.12f, 0.8f), wood, default(Vector3), g);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.25f, -0.75f), new Vector3(3.8f, 2.5f, 0.1f), PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, LevelKit.Palette.Rose, LevelKit.Palette.Cream), default(Vector3), g);
                for (int s = -1; s <= 1; s += 2) kit.Deco(PrimitiveType.Cube, new Vector3(s * 1.8f, 1.25f, -0.3f), new Vector3(0.12f, 2.5f, 0.9f), wood, default(Vector3), g);
                Solid(kit, shy + Vector3.up * 0.55f, new Vector3(3.6f, 1.1f, 1f), g.eulerAngles.y);
                var pots = new List<Transform>();
                var grey = PatchworkAssets.Felt(new Color(0.6f, 0.6f, 0.62f));
                for (int k = 0; k < 6; k++)
                {
                    var pot = kit.Group("FrayPot", shy);
                    pot.position = shy + g.rotation * new Vector3(-1.4f + k * 0.56f, 1.42f, -0.3f);
                    kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.5f, 0.42f), grey, default(Vector3), pot);
                    kit.Deco(PrimitiveType.Sphere, new Vector3(-0.08f, 0.08f, 0.18f), Vector3.one * 0.1f, PatchworkAssets.Plain(UIKit.Ink, 0.3f), default(Vector3), pot);
                    kit.Deco(PrimitiveType.Sphere, new Vector3(0.08f, 0.08f, 0.18f), Vector3.one * 0.1f, PatchworkAssets.Plain(UIKit.Ink, 0.3f), default(Vector3), pot);
                    pots.Add(pot);
                }
                var shyToy = g.gameObject.AddComponent<FrayPotShy>();
                shyToy.Pots = pots.ToArray();
                var tilly = Toy(kit, shy + g.rotation * new Vector3(2.4f, 0.05f, 0.6f), g.eulerAngles.y, ToyNpc.Kind.RagDoll, "Fairwarden Tilly", new Color(0.95f, 0.75f, 0.3f), new Color(0.82f, 0.3f, 0.3f), ToyNpc.Instrument.None, 1.15f, new Color(0.9f, 0.6f, 0.25f));
                tilly.Lines = () => new[]
                {
                    "Roll up, roll up! Knock down all six Fray-pots and win the admiration of the entire May Fair!",
                    "Any way you like, poppet: a good bop, a gust of wind, or a squirt from right back there if you're Water. Water's best. Don't tell the others.",
                    "They're not real Fray, mind. Just pots with faces. Very cross faces.",
                };
                tilly.Bark = () => "Six pots! Any way you like!";
            }
            // Big Barnaby's ring-the-bell.
            Vector3 hs;
            if (ClearArea(c + new Vector3(10f, 0f, -8f), 1.8f, out hs))
            {
                var red = PatchworkAssets.Felt(new Color(0.82f, 0.3f, 0.3f));
                var white2 = PatchworkAssets.Felt(new Color(0.97f, 0.94f, 0.88f));
                for (int k = 0; k < 7; k++)
                    kit.Deco(PrimitiveType.Cube, hs + new Vector3(0f, 0.5f + k, -0.3f), new Vector3(0.5f, 1f, 0.3f), k % 2 == 0 ? red : white2);
                Solid(kit, hs + new Vector3(0f, 3.5f, -0.3f), new Vector3(0.5f, 7f, 0.3f));
                kit.Deco(PrimitiveType.Cylinder, hs + new Vector3(0f, 0.12f, 0.4f), new Vector3(0.9f, 0.12f, 0.9f), PatchworkAssets.Plain(new Color(0.55f, 0.56f, 0.6f), 0.6f));
                var striker = new GameObject("HighStriker").AddComponent<HighStriker>();
                striker.transform.SetParent(kit.Root, false);
                striker.transform.position = hs + new Vector3(0f, 0f, 0.4f);
                var puck = kit.Group("Puck", hs + new Vector3(0f, 0.6f, -0.05f));
                puck.SetParent(striker.transform, true);
                kit.Deco(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.4f, 0.3f, 0.3f), PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.7f), default(Vector3), puck);
                var bell = kit.Group("StrikerBell", hs + new Vector3(0f, 7.3f, -0.1f));
                bell.SetParent(striker.transform, true);
                kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -0.2f, 0f), new Vector3(0.7f, 0.6f, 0.7f), PatchworkAssets.Plain(new Color(0.85f, 0.7f, 0.35f), 0.8f), default(Vector3), bell);
                striker.Puck = puck;
                striker.Bell = bell;
                striker.Height = 6.5f;
                var barnaby = Toy(kit, hs + new Vector3(2.2f, 0.05f, 1.2f), 200f, ToyNpc.Kind.Teddy, "Big Barnaby", new Color(0.7f, 0.5f, 0.35f), new Color(0.82f, 0.3f, 0.3f), ToyNpc.Instrument.None, 0.6f, new Color(0.6f, 0.4f, 0.28f));
                barnaby.Lines = () => new[]
                {
                    "Ring the bell, little 'un! Give the pad a good whack, right there.",
                    "Not just any whack, mind. Your biggest. The third one, when you hit three in a row. That's the one that rings it.",
                    "I've rung it forty times this morning. My paws are tired. Please ring it so I can stop.",
                };
                barnaby.Bark = () => "Ring the bell! Biggest whack wins!";
            }
            // Bunting round the green.
            var poles = new List<Vector3>();
            for (int k = 0; k < 6; k++) poles.Add(c + Quaternion.Euler(0f, k * 60f + 15f, 0f) * Vector3.forward * 7.5f);
            foreach (var p in poles) kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 1.6f, new Vector3(0.12f, 1.6f, 0.12f), white);
            for (int k = 0; k < poles.Count; k++) kit.Bunting(poles[k] + Vector3.up * 3.1f, poles[(k + 1) % poles.Count] + Vector3.up * 3.1f, ribbonCols);
            kit.Hint(c + new Vector3(0f, 1.5f, -6f), new Vector3(10f, 4f, 5f), "The May Fair",
                "Dancing round the maypole, a Fray-pot shy to knock down any way you like, and Big Barnaby's ring-the-bell.");
            kit.Info.MapPins.Add(new MapPin("May Fair", c));
            Remark(kit, "mayfair", c + Vector3.up * 2f, 22f, "The May Fair. Nobody is quite sure it's May. Nobody has dared to tell the maypole.");
            return 1;
        }
    }
}
