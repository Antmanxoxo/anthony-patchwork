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
        static readonly Vector3 CryptRoom = new Vector3(370f, 0f, -262f);

        static void CornerCountry(LevelKit kit)
        {
            RoomBegin(kit);
            int made = 0;
            Vector3 abbey, stones, fold;
            bool hasAbbey = OldAbbey(kit, new Vector3(-110f, 0f, 112f), out abbey);
            bool hasStones = ThimbleStones(kit, new Vector3(-80f, 0f, 134f), out stones);
            bool hasFold = FleeceFold(kit, new Vector3(-128f, 0f, 80f), out fold);
            made += (hasAbbey ? 1 : 0) + (hasStones ? 1 : 0) + (hasFold ? 1 : 0);
            // The Abbey Way: stepping stones from the end of the Dell path to the abbey, on past
            // the Thimble Stones, and back round to the fold.
            var way = new List<Vector3> { new Vector3(-68f, 0f, 92f) };
            if (hasStones) way.Add(stones);
            if (hasAbbey) way.Add(abbey);
            if (hasFold) way.Add(fold);
            if (way.Count > 1) StoneWay(kit, way.ToArray());
            made += MayFair(kit, new Vector3(128f, 0f, 66f));
            Debug.Log("[Level1] The far corners: " + made + " of 4 places built.");
        }

        // Stepping stones along a line of points (not inside anywhere that's been taken, not up
        // on anything, not over water).
        static void StoneWay(LevelKit kit, Vector3[] pts)
        {
            var stones = new[] { PatchworkAssets.Felt(new Color(0.9f, 0.84f, 0.74f)), PatchworkAssets.Felt(new Color(0.84f, 0.78f, 0.7f)) };
            int n = 0;
            for (int s = 0; s < pts.Length - 1; s++)
            {
                Vector3 a = pts[s], b = pts[s + 1];
                int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 2.3f);
                for (int k = 0; k < steps; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)steps) + new Vector3(Mathf.Sin(n * 1.1f) * 0.35f, 0f, Mathf.Cos(n * 0.8f) * 0.35f);
                    n++;
                    if (Taken(p, 0.6f) || RoomBusy(p, 0.7f)) continue;
                    if (!Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 0.1f) continue;
                    kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 0.025f, new Vector3(1.2f, 0.02f, 0.95f), stones[n % 2], new Vector3(0f, n * 41f, 0f));
                    if (n % 7 == 0) kit.Flower(p + new Vector3(1.1f, 0f, 0.4f), FlowerColors[n % FlowerColors.Length]);
                }
            }
        }

        // Room for one part of a place that's already been given its ground (a tent at the
        // fair, the hut by the fold): clear of everything visible, but not of the place itself.
        static bool PartFor(Vector3 near, float r, out Vector3 at, float gap = 0.8f)
        {
            int mask = ~(1 << 2);
            for (int ring = 0; ring <= 4; ring++)
            {
                int steps = ring == 0 ? 1 : 8;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps + ring * 0.4f;
                    Vector3 p = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * 1.5f;
                    if (Mathf.Abs(p.x) > BoxHalf - r - 1.5f || Mathf.Abs(p.z) > BoxHalf - r - 1.5f) continue;
                    if (RoomBusy(p, r + gap) || NearLane(p, r * 0.8f)) continue;
                    if (Physics.CheckBox(new Vector3(p.x, 1.6f, p.z), new Vector3(r, 1.3f, r), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 0.1f) continue;
                    at = new Vector3(p.x, 0f, p.z);
                    RoomAdd(new Bounds(at + Vector3.up * 2f, new Vector3(r * 2f, 4f, r * 2f)));
                    return true;
                }
            }
            at = near;
            return false;
        }

        // Mark something just built as taken up, so the next part keeps clear of it.
        static void Mark(Vector3 at, float r) { RoomAdd(new Bounds(at + Vector3.up * 2f, new Vector3(r * 2f, 4f, r * 2f))); }

        // ---------------------------------------------------------------- The Old Abbey

        static bool OldAbbey(LevelKit kit, Vector3 near, out Vector3 c)
        {
            if (!RoomFor(near, 15f, out c, 1.5f, 3f, 7)) { Debug.Log("[Level1] No room for the Old Abbey."); return false; }
            ClearGrass(c, 15f);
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
                if (Flat(p - (c + new Vector3(4f, 0f, 0f))) < 3f || p.z - c.z < -6.5f) continue;   // (off the slab and out of the garden)
                var b = kit.Block(p + Vector3.up * sz * 0.4f, new Vector3(sz * 1.4f, sz * 0.8f, sz), new Color(0.78f, 0.75f, 0.7f), "FallenStone", stone);
                b.rotation = Quaternion.Euler(R() * 20f, R() * 360f, R() * 15f);
                // (Not half inside a wall that's still standing.)
                var mine = b.GetComponent<Renderer>().bounds;
                for (int i = 0; i < kit.Root.childCount; i++)
                {
                    var w = kit.Root.GetChild(i);
                    if ((w.name == "AbbeyWall" || w.name == "AbbeyFront") && w.GetComponent<Renderer>().bounds.Intersects(mine)) { b.gameObject.SetActive(false); break; }
                }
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
            hem.Lines = () => GameState.IsHintSeen(AbbeyHatch.Key)
                ? new[]
                {
                    "You rang it! And the old slab's moved. Fifty years I've swept round that slab. Fifty years!",
                    "The undercroft's where the monks kept the first patchwork. Four candles, they lit, one in each corner, before they'd so much as look at it.",
                    "Mind the steps going down. And if you find the quilt, leave it where it is. It likes it down there.",
                }
                : new[]
                {
                    "Peace be with you, little one. You've found the Old Abbey of St. Stitch-the-Elder. It was here before the town. Before the keep. Before the toybox had a lid.",
                    "The monks stitched the first patchwork here, they say: every colour the toybox has, all in one quilt. It's under the floor, if the stories are true. Under that big slab.",
                    "The slab only shifts for the bell, they say. Climb the tower: the steps go round and round, like a good seam. Nobody's rung it in years.",
                    "And if you're out past the stones, light all nine thimbles before the first goes dark. The old monks said it wakes something. Probably just the sheep.",
                };
            hem.Bark = () => GameState.IsHintSeen(AbbeyHatch.Key) ? "The slab's moved! After all these years!" : "Mind the loose stones.";
            AbbeyUndercroft(kit, c, ringer);
            AbbeyGarden(kit, c);
            kit.Hint(c + new Vector3(0f, 1.5f, -6f), new Vector3(10f, 4f, 6f), "The Old Abbey",
                "Climb the bell tower: by the steps, by the beam as Yarn, or on the warm air as Wind.");
            kit.Info.MapPins.Add(new MapPin("Old Abbey", c));
            Remark(kit, "abbey", c + Vector3.up * 2f, 24f, "The Old Abbey. Older than the town, older than the keep, and unimpressed by both.");
            return true;
        }

        // The slab in the nave floor, the steps down under it, and the undercroft (a room out of
        // the box, like the Wishing Well's bottom): four candles to light, one easy and three up
        // high, and the first patchwork on the wall once they're all lit.
        static void AbbeyUndercroft(LevelKit kit, Vector3 c, BellRinger bell)
        {
            Vector3 hatch = c + new Vector3(4f, 0f, 0f);
            var stone = PatchworkAssets.Cobble(new Color(0.78f, 0.75f, 0.7f));
            var dark = PatchworkAssets.Cobble(new Color(0.42f, 0.4f, 0.38f));
            // The steps going down: a dark opening with the tops of stairs in it.
            kit.Deco(PrimitiveType.Cube, hatch + Vector3.up * 0.065f, new Vector3(2.2f, 0.02f, 2.2f), PatchworkAssets.Plain(new Color(0.12f, 0.1f, 0.1f), 0.2f));
            for (int i = 0; i < 3; i++)
                kit.Deco(PrimitiveType.Cube, hatch + new Vector3(-0.6f + i * 0.5f, 0.07f, 0f), new Vector3(0.45f, 0.02f, 2f), dark);
            // The slab over it (it slides aside, east, when the bell rings).
            var slab = kit.Group("AbbeySlab", hatch);
            kit.Block(hatch + Vector3.up * 0.2f, new Vector3(2.6f, 0.3f, 2.6f), new Color(0.72f, 0.7f, 0.66f), "AbbeySlabStone", stone).SetParent(slab, true);
            var carving = PatchworkAssets.Plain(new Color(0.55f, 0.52f, 0.48f), 0.2f);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(0.9f, 0.02f, 0.2f), carving, default(Vector3), slab);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(0.2f, 0.02f, 0.9f), carving, default(Vector3), slab);
            kit.Hint(hatch + Vector3.up * 1.4f, new Vector3(4f, 3f, 4f), "The Sealed Slab",
                "It says: RING, AND I SHALL OPEN.");
            // Into the undercroft.
            Vector3 o = CryptRoom;
            var size = new Vector3(16f, 6.5f, 12f);
            var down = WarpAt(kit, hatch + new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 1.6f, 1.8f), o + new Vector3(-5.2f, 0f, 0f), 90f, true, "Go down the steps");
            var works = new GameObject("AbbeyHatch").AddComponent<AbbeyHatch>();
            works.transform.SetParent(kit.Root, false);
            works.transform.position = hatch;
            works.Slab = slab;
            works.Way = down.gameObject;
            works.Bell = bell;

            Room(kit, o, size, PatchworkAssets.Cobble(new Color(0.55f, 0.53f, 0.5f)), PatchworkAssets.Cobble(new Color(0.66f, 0.63f, 0.58f)),
                PatchworkAssets.Cobble(new Color(0.5f, 0.48f, 0.46f)), "Undercroft");
            var g = kit.Group("Undercroft", o);
            // Squat columns holding up the vault, and the steps back up at the west end.
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 p = o + new Vector3(sx * 3.2f, 0f, sz * 2.6f);
                    kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * size.y * 0.5f, new Vector3(1f, size.y * 0.5f, 1f), stone, default(Vector3));
                    Solid(kit, p + Vector3.up * size.y * 0.5f, new Vector3(0.9f, size.y, 0.9f));
                }
            Vector3 up = o + new Vector3(-size.x * 0.5f + 0.9f, 0f, 0f);
            float wallX = o.x - size.x * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                // (Each step stacked against the west wall, a bit higher and shorter than the last.)
                float w = 1.8f - i * 0.4f, h = (i + 1) * 0.3f;
                kit.Block(new Vector3(wallX + w * 0.5f, h * 0.5f, o.z), new Vector3(w, h, 2.2f), new Color(0.6f, 0.58f, 0.55f), "UndercroftStep", stone);
            }
            WarpAt(kit, up + new Vector3(0f, 1.2f, 0f), new Vector3(1.6f, 2.4f, 2.4f), hatch + new Vector3(-2f, 0f, -1.6f), -90f, true, "Go back up");
            // Old monks' tombs down the middle: stone chests with a toy monk carved lying on each.
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = o + new Vector3(-1.2f + i * 2.4f, 0f, 0f);
                kit.Block(p + Vector3.up * 0.55f, new Vector3(1.4f, 1.1f, 2.4f), new Color(0.7f, 0.67f, 0.62f), "Tomb", stone);
                kit.Deco(PrimitiveType.Capsule, p + new Vector3(0f, 1.3f, 0.15f), new Vector3(0.55f, 0.7f, 0.4f), PatchworkAssets.Cobble(new Color(0.82f, 0.8f, 0.75f)), new Vector3(90f, 0f, 0f));
            }
            // The candles: one on the floor by the steps, one on a tomb, one on a ledge up some
            // crates, and one on a high shelf only a bounce off the pincushion reaches.
            var keeper = new GameObject("CryptCandles").AddComponent<CryptCandles>();
            keeper.transform.SetParent(kit.Root, false);
            keeper.transform.position = o;
            Vector3[] spots =
            {
                o + new Vector3(-5f, 0f, 4.4f),
                o + new Vector3(1.2f, 1.1f, -0.95f),
                o + new Vector3(6.4f, 2.6f, -4.6f),
                o + new Vector3(6.4f, 4.4f, 4.4f),
            };
            kit.Block(spots[2] + Vector3.down * 0.15f, new Vector3(2.4f, 0.3f, 2f), new Color(0.6f, 0.58f, 0.55f), "UndercroftLedge", stone);
            Solid(kit, spots[2] + new Vector3(0f, -1.4f, 0.2f), new Vector3(2.4f, 2.5f, 1.6f));
            kit.Deco(PrimitiveType.Cube, spots[2] + new Vector3(0f, -1.4f, 0.2f), new Vector3(2.4f, 2.5f, 1.6f), stone, default(Vector3));
            TownKit.Crate(kit, o + new Vector3(3.3f, 0f, -4.4f), 1f, 8f);
            TownKit.Crate(kit, o + new Vector3(4.5f, 0f, -4.4f), 1f, -6f);
            TownKit.Crate(kit, o + new Vector3(4.5f, 1f, -4.4f), 0.9f, 14f);
            kit.Block(spots[3] + Vector3.down * 0.15f, new Vector3(2.4f, 0.3f, 2f), new Color(0.6f, 0.58f, 0.55f), "UndercroftShelf", stone);
            kit.AddBouncePad(o + new Vector3(4.2f, 0f, 4.6f), 10.5f);
            var candles = new List<CandleStand>();
            foreach (var at in spots)
            {
                kit.Deco(PrimitiveType.Cylinder, at + Vector3.up * 0.4f, new Vector3(0.5f, 0.4f, 0.5f), PatchworkAssets.Plain(new Color(0.55f, 0.45f, 0.3f), 0.6f), default(Vector3));
                kit.Deco(PrimitiveType.Cylinder, at + Vector3.up * 1f, new Vector3(0.28f, 0.3f, 0.28f), PatchworkAssets.Felt(new Color(0.97f, 0.94f, 0.86f)), default(Vector3));
                var flame = kit.Deco(PrimitiveType.Sphere, at + Vector3.up * 1.45f, new Vector3(0.22f, 0.34f, 0.22f), PatchworkAssets.Glow(new Color(1f, 0.75f, 0.35f), 2f));
                var stand = kit.Volume<CandleStand>(at + Vector3.up * 1f, new Vector3(1.6f, 2.2f, 1.6f), "CandleStand");
                stand.Owner = keeper;
                stand.Flame = flame.gameObject;
                candles.Add(stand);
            }
            keeper.Candles = candles.ToArray();
            // The first patchwork, on the east wall: every colour there is, in squares.
            var quilt = kit.Group("FirstPatchwork", o + new Vector3(size.x * 0.5f - 0.12f, 3.4f, 0f));
            Color[] all = { LevelKit.Palette.Rose, LevelKit.Palette.Sky, LevelKit.Palette.Butter, LevelKit.Palette.Sage, LevelKit.Palette.Lavender, LevelKit.Palette.Peach,
                            new Color(0.82f, 0.3f, 0.3f), new Color(0.3f, 0.45f, 0.72f), new Color(0.95f, 0.75f, 0.3f), LevelKit.Palette.Moss, LevelKit.Palette.Cream };
            for (int x = 0; x < 7; x++)
                for (int y = 0; y < 5; y++)
                    kit.Deco(PrimitiveType.Cube, new Vector3(0f, (y - 2f) * 0.62f, (x - 3f) * 0.62f), new Vector3(0.05f, 0.6f, 0.6f), PatchworkAssets.Felt(all[(x * 3 + y * 5) % all.Length]), default(Vector3), quilt);
            kit.Deco(PrimitiveType.Cube, new Vector3(0.02f, 0f, 0f), new Vector3(0.04f, 3.3f, 4.5f), PatchworkAssets.Felt(LevelKit.Palette.Gold), default(Vector3), quilt);
            keeper.Quilt = quilt.gameObject;
            for (int i = 0; i < 8; i++) ScoreBubbles.Place(kit, o + new Vector3(-4f + i * 1.2f, 1.2f, -3.8f), 10);
            kit.Hint(o + new Vector3(-5f, 1.5f, 0f), new Vector3(4f, 3f, 6f), "The Undercroft",
                "Light all four candles: one low, one on the tomb, one on the ledge, one on the high shelf.");
            kit.AddCameraZone(o + Vector3.up * 3f, size, 0f, 4f);
        }

        // On the south side: the monks' old herb garden, beehives, a sundial, and Brother Hem's
        // hut off to one side.
        static void AbbeyGarden(LevelKit kit, Vector3 c)
        {
            Vector3 g = c + new Vector3(-3f, 0f, -10.5f);
            for (int i = 0; i < 3; i++) TownKit.FlowerBed(kit, g + new Vector3(-4f + i * 4f, 0f, 0f), new Vector2(3f, 2f), 70 + i);
            kit.Deco(PrimitiveType.Cylinder, g + new Vector3(0f, 0.5f, -3f), new Vector3(0.5f, 0.5f, 0.5f), PatchworkAssets.Cobble(new Color(0.78f, 0.75f, 0.7f)));
            kit.Deco(PrimitiveType.Cylinder, g + new Vector3(0f, 1.02f, -3f), new Vector3(0.9f, 0.03f, 0.9f), PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.7f));
            kit.Deco(PrimitiveType.Cube, g + new Vector3(0f, 1.2f, -3f), new Vector3(0.05f, 0.35f, 0.4f), PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.7f), new Vector3(0f, 0f, 30f));
            Solid(kit, g + new Vector3(0f, 0.5f, -3f), new Vector3(0.5f, 1f, 0.5f));
            // Straw bee skeps on a bench, and the bees going about.
            var straw = PatchworkAssets.Felt(StrawCol);
            Vector3 bench = c + new Vector3(8.5f, 0f, -10.5f);
            kit.Deco(PrimitiveType.Cube, bench + Vector3.up * 0.45f, new Vector3(3.4f, 0.12f, 0.8f), PatchworkAssets.Planks(new Color(0.62f, 0.45f, 0.3f)));
            for (int s = -1; s <= 1; s += 2) kit.Deco(PrimitiveType.Cube, bench + new Vector3(s * 1.5f, 0.2f, 0f), new Vector3(0.15f, 0.4f, 0.7f), PatchworkAssets.Planks(new Color(0.62f, 0.45f, 0.3f)));
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = bench + new Vector3(-1.1f + i * 1.1f, 0.5f, 0f);
                for (int k = 0; k < 4; k++) kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * (0.12f + k * 0.2f), new Vector3(0.9f - k * 0.18f, 0.1f, 0.9f - k * 0.18f), straw);
            }
            Solid(kit, bench + Vector3.up * 0.7f, new Vector3(3.4f, 1.4f, 0.9f));
            var hum = new GameObject("BeeHum").AddComponent<AmbientCalls>();
            hum.transform.position = bench + Vector3.up;
            hum.transform.SetParent(kit.Root, true);
            hum.Sound = SfxId.Chime; hum.MinPitch = 2.2f; hum.MaxPitch = 2.6f; hum.MinGap = 0.4f; hum.MaxGap = 1.1f; hum.Volume = 0.05f; hum.Hearing = 10f;
            Mark(g, 7f);
            Mark(bench, 2.2f);
            // Brother Hem's hut.
            Vector3 hut;
            if (PartFor(c + new Vector3(-17f, 0f, -9f), 3.4f, out hut))
            {
                TownKit.MakeHouse(kit, hut, new Vector3(4.4f, 3f, 3.8f), 90f, new Color(0.84f, 0.8f, 0.72f), new Color(0.86f, 0.72f, 0.42f), 402, 1, 0f);
                for (int f = 0; f < 4; f++) kit.Flower(hut + new Vector3(2.9f, 0f, -1.5f + f * 1f), FlowerColors[f % FlowerColors.Length]);
            }
        }

        // ---------------------------------------------------------------- The Thimble Stones

        static bool ThimbleStones(LevelKit kit, Vector3 near, out Vector3 c)
        {
            if (!RoomFor(near, 10.5f, out c, 1.5f, 3f, 6)) { Debug.Log("[Level1] No room for the Thimble Stones."); return false; }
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
                "Touch one and it lights up. Light all nine before the first goes out!");
            kit.Info.MapPins.Add(new MapPin("Thimble Stones", c));
            return true;
        }

        // ---------------------------------------------------------------- Fleece Fold

        static bool FleeceFold(LevelKit kit, Vector3 near, out Vector3 c)
        {
            // (Tries round the abbey's corner first, then further along the back of the box.)
            Vector3[] tries = { near, new Vector3(-132f, 0f, 48f), new Vector3(-56f, 0f, 134f), new Vector3(-134f, 0f, 134f), new Vector3(-96f, 0f, 70f) };
            bool found = false;
            c = near;
            foreach (var t in tries)
                if (RoomFor(t, 8f, out c, 1f, 3f, 10)) { found = true; break; }
            if (!found) { Debug.Log("[Level1] No room for Fleece Fold."); return false; }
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
            if (PartFor(c + new Vector3(11f, 0f, 4f), 2.8f, out hut))
                TownKit.MakeHouse(kit, hut, new Vector3(4f, 3f, 3.6f), 270f, new Color(0.9f, 0.86f, 0.76f), new Color(0.86f, 0.72f, 0.42f), 401, 0, 0f);
            var tod = Toy(kit, c + new Vector3(7.4f, 0.05f, -1.5f), 270f, ToyNpc.Kind.Bunny, "Shepherd Tod", new Color(0.92f, 0.9f, 0.84f), new Color(0.5f, 0.42f, 0.3f), ToyNpc.Instrument.None, 1f, new Color(0.6f, 0.5f, 0.36f));
            tod.Lines = () => new[]
            {
                "Mornin'. These are the Abbey's sheep, by rights, though there's been no abbot since my granny's granny. Wool for the whole Barony comes off these backs.",
                "One for the Baron, one for the town, one for Dame Bobbin's ribbons, and the last one for me. That's the fleece tithe.",
                "Don't mind the black one. She's not lost. She just likes to look lost.",
            };
            tod.Bark = () => "Baa. Sorry. Habit.";
            kit.Info.MapPins.Add(new MapPin("Fleece Fold", c));
            return true;
        }

        // ---------------------------------------------------------------- The May Fair

        static int MayFair(LevelKit kit, Vector3 near)
        {
            Vector3 c;
            if (!RoomFor(near, 9.5f, out c, 1.5f, 3f, 7)) { Debug.Log("[Level1] No room for the May Fair."); return 0; }
            ClearGrass(c, 9f);
            Mark(c, 7.6f);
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
                if (!PartFor(c + Quaternion.Euler(0f, 30f + k * 120f, 0f) * Vector3.forward * 11.5f, 2.6f, out p)) continue;
                var stripe = PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, tentCols[k], new Color(0.97f, 0.94f, 0.88f));
                kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 1.1f, new Vector3(4f, 1.1f, 4f), stripe);
                TowerCone(kit, null, p + Vector3.up * 2.2f, 2.3f, 2.4f, PatchworkAssets.Felt(tentCols[k]));
                Solid(kit, p + Vector3.up * 1.1f, new Vector3(3.6f, 2.2f, 3.6f));
            }
            // The Fray-pot shy: a striped booth with six grey pots on a shelf.
            Vector3 shy;
            if (PartFor(c + new Vector3(-11f, 0f, 4f), 3.2f, out shy))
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
            if (PartFor(c + new Vector3(10f, 0f, -8f), 2.2f, out hs))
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
                Vector3 toGreen = Flat(c - hs) > 0.1f ? (c - hs).normalized : Vector3.forward;
                var barnaby = Toy(kit, hs + toGreen * 2.2f + Vector3.Cross(Vector3.up, toGreen) * 0.9f + Vector3.up * 0.05f, Mathf.Atan2(toGreen.x, toGreen.z) * Mathf.Rad2Deg, ToyNpc.Kind.Teddy, "Big Barnaby", new Color(0.7f, 0.5f, 0.35f), new Color(0.82f, 0.3f, 0.3f), ToyNpc.Instrument.None, 0.6f, new Color(0.6f, 0.4f, 0.28f));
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
            HelterSkelter(kit, c);
            FortuneTent(kit, c);
            kit.Hint(c + new Vector3(0f, 1.5f, -6f), new Vector3(10f, 4f, 5f), "The May Fair",
                "Knock down the Fray-pots, ring Barnaby's bell and climb the helter-skelter!");
            kit.Info.MapPins.Add(new MapPin("May Fair", c));
            Remark(kit, "mayfair", c + Vector3.up * 2f, 22f, "The May Fair. Nobody is quite sure it's May. Nobody has dared to tell the maypole.");
            return 1;
        }

        // The helter-skelter: a striped tower with a slide winding twice round it. Walk up the
        // slide (or bounce off the drum at its foot onto the first turn), ring the bell at the
        // top, and glide back down to the fair as Wind.
        static void HelterSkelter(LevelKit kit, Vector3 fair)
        {
            Vector3 c;
            if (!PartFor(fair + new Vector3(-6f, 0f, -15f), 4.4f, out c, 1f)) { Debug.Log("[Level1] No room for the helter-skelter."); return; }
            const float H = 9.6f, R0 = 1.7f, R1 = 3.5f;
            var red = PatchworkAssets.Felt(new Color(0.82f, 0.3f, 0.3f));
            var stripes = PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, new Color(0.82f, 0.3f, 0.3f), new Color(0.97f, 0.94f, 0.88f));
            var slideMat = PatchworkAssets.Plain(new Color(0.95f, 0.78f, 0.35f), 0.75f);
            var g = kit.Group("HelterSkelter", c);
            kit.Deco(PrimitiveType.Cylinder, c + Vector3.up * H * 0.5f, new Vector3(R0 * 2f, H * 0.5f, R0 * 2f), stripes, default(Vector3));
            Solid(kit, c + Vector3.up * H * 0.5f, new Vector3(R0 * 1.6f, H, R0 * 1.6f));
            TowerCone(kit, null, c + Vector3.up * (H + 1.3f), R0 + 0.5f, 2.4f, red);
            // The top: a round deck with a rail and a bell, under the cone on four posts.
            kit.Block(c + Vector3.up * (H + 0.1f), new Vector3(R0 * 2f + 1.6f, 0.2f, R0 * 2f + 1.6f), new Color(0.95f, 0.85f, 0.65f), "HelterTop", PatchworkAssets.Planks(new Color(0.95f, 0.85f, 0.65f)));
            for (int k = 0; k < 4; k++)
            {
                Vector3 post = c + Quaternion.Euler(0f, 45f + k * 90f, 0f) * Vector3.forward * (R0 + 0.6f);
                kit.Deco(PrimitiveType.Cylinder, post + Vector3.up * (H + 0.7f), new Vector3(0.12f, 0.6f, 0.12f), PatchworkAssets.Wood(new Color(0.97f, 0.95f, 0.9f)), default(Vector3));
            }
            var bell = kit.Group("HelterBell", c + Vector3.up * (H + 1.25f));
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, -0.15f, 0f), new Vector3(0.5f, 0.45f, 0.5f), PatchworkAssets.Plain(new Color(0.85f, 0.7f, 0.35f), 0.8f), default(Vector3), bell);
            var ring = kit.Volume<BellRinger>(c + Vector3.up * (H + 1f), new Vector3(R0 * 2f + 1f, 1.6f, R0 * 2f + 1f), "HelterBellRope");
            ring.Bell = bell;
            // The slide: two turns from the top deck to the ground, in short tilted boards with a
            // lip on the outside.
            const int Boards = 44;
            float turns = 2f;
            for (int i = 0; i < Boards; i++)
            {
                float u0 = i / (float)Boards, u1 = (i + 1) / (float)Boards;
                float a0 = u0 * turns * Mathf.PI * 2f, a1 = u1 * turns * Mathf.PI * 2f;
                float y0 = H - u0 * H, y1 = H - u1 * H;
                float rm = (R0 + R1) * 0.5f;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * rm, y0, Mathf.Sin(a0) * rm), p1 = c + new Vector3(Mathf.Cos(a1) * rm, y1, Mathf.Sin(a1) * rm);
                Vector3 mid = (p0 + p1) * 0.5f, d = p1 - p0;
                var board = new GameObject("HelterSlide");
                board.transform.SetParent(kit.Root, false);
                board.transform.position = mid + Vector3.down * 0.1f;
                board.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                board.AddComponent<BoxCollider>().size = new Vector3(R1 - R0, 0.2f, d.magnitude + 0.25f);
            }
            // What you see is one smooth ribbon over those boards, with a red lip all the way down.
            var ribbon = new FacedMesh();
            var lip = new FacedMesh();
            const int Steps = 112;
            for (int i = 0; i < Steps; i++)
            {
                System.Func<float, float, float, Vector3> at = (u, r, up) =>
                {
                    float a = u * turns * Mathf.PI * 2f;
                    return new Vector3(Mathf.Cos(a) * r, H - u * H + up, Mathf.Sin(a) * r);
                };
                float u0 = i / (float)Steps, u1 = (i + 1) / (float)Steps;
                float am = (u0 + u1) * turns * Mathf.PI;
                Vector3 outward = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                const float In = R0 - 0.05f, Rim = R1 + 0.06f, Edge = R1 - 0.06f;
                ribbon.Quad(at(u0, In, 0.02f), at(u0, R1, 0.02f), at(u1, R1, 0.02f), at(u1, In, 0.02f), Vector3.up, 1f);
                ribbon.Quad(at(u0, In, -0.2f), at(u0, R1, -0.2f), at(u1, R1, -0.2f), at(u1, In, -0.2f), Vector3.down, 1f);
                lip.Quad(at(u0, Rim, -0.24f), at(u0, Rim, 0.42f), at(u1, Rim, 0.42f), at(u1, Rim, -0.24f), outward, 1f);
                lip.Quad(at(u0, Edge, -0.24f), at(u0, Edge, 0.42f), at(u1, Edge, 0.42f), at(u1, Edge, -0.24f), -outward, 1f);
                lip.Quad(at(u0, Edge, 0.42f), at(u0, Rim, 0.42f), at(u1, Rim, 0.42f), at(u1, Edge, 0.42f), Vector3.up, 1f);
                lip.Quad(at(u0, Edge, -0.24f), at(u0, Rim, -0.24f), at(u1, Rim, -0.24f), at(u1, Edge, -0.24f), Vector3.down, 1f);
                if (i > 0 && i < Steps - 1) continue;
                // (The two ends closed off.)
                float ue = i == 0 ? u0 : u1, ae = ue * turns * Mathf.PI * 2f;
                Vector3 along = new Vector3(-Mathf.Sin(ae), 0f, Mathf.Cos(ae)) * (i == 0 ? -1f : 1f);
                ribbon.Quad(at(ue, In, 0.02f), at(ue, R1, 0.02f), at(ue, R1, -0.2f), at(ue, In, -0.2f), along, 1f);
                lip.Quad(at(ue, Edge, -0.24f), at(ue, Rim, -0.24f), at(ue, Rim, 0.42f), at(ue, Edge, 0.42f), along, 1f);
            }
            ribbon.Build(g, "HelterRibbon", slideMat, true);
            lip.Build(g, "HelterLip", red, true);
            // A drum at the foot, to bounce up onto the slide's first turn.
            kit.AddDrumPad(c + new Vector3(R1 + 1.6f, 0f, -1.2f), 13f, new Color(0.3f, 0.45f, 0.72f));
            for (int i = 0; i < 10; i++)
            {
                float u = (i + 0.5f) / 10f, a = u * turns * Mathf.PI * 2f;
                ScoreBubbles.Place(kit, c + new Vector3(Mathf.Cos(a) * (R0 + R1) * 0.5f, H - u * H + 1f, Mathf.Sin(a) * (R0 + R1) * 0.5f), 10);
            }
            for (int i = 0; i < 5; i++) ScoreBubbles.Place(kit, c + new Vector3(Mathf.Cos(i * 1.26f) * 1.2f, H + 0.8f, Mathf.Sin(i * 1.26f) * 1.2f), 25);
            kit.Hint(c + new Vector3(R1 + 1f, 1.5f, 0f), new Vector3(5f, 4f, 6f), "The Helter-Skelter",
                "Walk up the slide, or bounce off the drum. Ring the bell at the top!");
            kit.Info.MapPins.Add(new MapPin("Helter-Skelter", c));
        }

        // Madame Ravel's fortune-telling tent, a little apart from the rest.
        static void FortuneTent(LevelKit kit, Vector3 fair)
        {
            Vector3 p;
            if (!PartFor(fair + new Vector3(13f, 0f, 8f), 2.6f, out p)) return;
            var purple = PatchworkAssets.Print(PatchworkAssets.PrintKind.Stars, new Color(0.45f, 0.32f, 0.62f), new Color(0.98f, 0.85f, 0.45f));
            kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 1.1f, new Vector3(3.6f, 1.1f, 3.6f), purple);
            TowerCone(kit, null, p + Vector3.up * 2.2f, 2.1f, 2.6f, PatchworkAssets.Felt(new Color(0.45f, 0.32f, 0.62f)));
            Solid(kit, p + Vector3.up * 1.1f, new Vector3(3.2f, 2.2f, 3.2f));
            Vector3 toFair = Flat(fair - p) > 0.1f ? (fair - p).normalized : Vector3.forward;
            kit.Deco(PrimitiveType.Sphere, p + toFair * 2.4f + Vector3.up * 1.1f, Vector3.one * 0.5f, PatchworkAssets.Bubble(new Color(0.75f, 0.85f, 1f, 0.55f)));
            kit.Deco(PrimitiveType.Cylinder, p + toFair * 2.4f + Vector3.up * 0.42f, new Vector3(0.8f, 0.42f, 0.8f), PatchworkAssets.Felt(new Color(0.45f, 0.32f, 0.62f)));
            Solid(kit, p + toFair * 2.4f + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 0.8f));
            var ravel = Toy(kit, p + toFair * 3.4f + Vector3.Cross(Vector3.up, toFair) * 0.9f + Vector3.up * 0.05f, Mathf.Atan2(toFair.x, toFair.z) * Mathf.Rad2Deg,
                ToyNpc.Kind.RagDoll, "Madame Ravel", new Color(0.45f, 0.32f, 0.62f), new Color(0.98f, 0.85f, 0.45f), ToyNpc.Instrument.None, 0.95f, new Color(0.4f, 0.28f, 0.55f));
            ravel.Lines = () => new[]
            {
                "Come closer, little patch. Madame Ravel sees all. Madame Ravel sees... a wedding! Yes! Very soon! Also, crumbs on your sleeve.",
                "The threads of fate are all tangled up today. That'll be the Fray. Untangle them and the future looks much tidier.",
                "I see a bell, high up. And a long way down. And someone saying wheee. I think it's you.",
            };
            ravel.Bark = () => "I knew you'd come. I always know.";
        }
    }
}
