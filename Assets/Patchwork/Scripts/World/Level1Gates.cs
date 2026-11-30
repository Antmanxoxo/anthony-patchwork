using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Real gates for every way into Toybox Town (see GateWorks for how they open):
    //   - every gatehouse and postern gets a pair of oak doors, banded with iron, that swing in
    //     to stand against the sides of the passage; the Toybox Gate also gets its portcullis,
    //     down until the Gatewarden lifts it
    //   - the water gates get grilles that drop into the canal
    //   - the open stretch of the west wall over Thread Ravine (the ravine is the town's moat)
    //     is walled up, with a West Gate and a drawbridge over the ravine to the hill country
    // And the Barred Gate itself: the Gatewarden outside the Toybox Gate, Dame Bobbin on Gate
    // Hamlet's market green, and her three lost ribbons, blown up onto things round the hamlet.
    public static partial class Level1Builder
    {
        static readonly Color OakCol = new Color(0.46f, 0.31f, 0.21f);

        // A pair of doors (and, if asked, a portcullis) across a passage. face's z points out of
        // town and x along the wall; the doors sit doorZ along z and open inwards.
        static GateWorks GateDoors(LevelKit kit, Transform parent, Vector3 centre, Quaternion face, float way, float height, float doorZ, bool lockable, bool portcullis, float grilleZ, string name, float grilleRise = 3.3f)
        {
            var oak = PatchworkAssets.Planks(OakCol);
            var iron = PatchworkAssets.Plain(TownKit.Iron, 0.5f);
            var g = kit.Group(name.Replace(" ", "") + "Works", centre);
            g.SetParent(parent != null ? parent : kit.Root, true);
            g.rotation = face;
            var works = g.gameObject.AddComponent<GateWorks>();
            works.Lockable = lockable;
            float half = way * 0.5f, h = height * 0.96f;
            var leaves = new List<Transform>();
            var yaws = new List<float>();
            for (int s = -1; s <= 1; s += 2)
            {
                var pivot = kit.Group("GateLeaf", centre);
                pivot.SetParent(g, false);
                pivot.localPosition = new Vector3(s * half, 0f, doorZ);
                pivot.localRotation = Quaternion.identity;
                float w = half - 0.04f;
                Vector3 mid = new Vector3(-s * w * 0.5f, h * 0.5f, 0f);
                kit.Deco(PrimitiveType.Cube, mid, new Vector3(w, h, 0.24f), oak, default(Vector3), pivot);
                // Planks, iron bands and studs, and a ring to pull it by.
                for (int k = 1; k < 4; k++)
                    kit.Deco(PrimitiveType.Cube, new Vector3(-s * w * k / 4f, h * 0.5f, 0.13f), new Vector3(0.05f, h * 0.98f, 0.03f), PatchworkAssets.Wood(new Color(0.36f, 0.24f, 0.16f)), default(Vector3), pivot);
                foreach (float y in new[] { 0.18f, 0.5f, 0.82f })
                {
                    kit.Deco(PrimitiveType.Cube, new Vector3(-s * w * 0.5f, h * y, 0.14f), new Vector3(w * 0.96f, 0.16f, 0.04f), iron, default(Vector3), pivot);
                    kit.Deco(PrimitiveType.Cube, new Vector3(-s * w * 0.5f, h * y, -0.14f), new Vector3(w * 0.96f, 0.16f, 0.04f), iron, default(Vector3), pivot);
                }
                kit.Deco(PrimitiveType.Cylinder, new Vector3(-s * (w - 0.35f), h * 0.42f, 0.18f), new Vector3(0.3f, 0.03f, 0.3f), iron, new Vector3(90f, 0f, 0f), pivot);
                leaves.Add(pivot);
                yaws.Add(s < 0 ? 92f : -92f);
            }
            works.Leaves = leaves.ToArray();
            works.OpenYaw = yaws.ToArray();
            var blockers = new List<Collider>();
            blockers.Add(Blocker(g, new Vector3(0f, height * 0.5f, doorZ), new Vector3(way, height, 0.5f)));
            if (portcullis)
            {
                var grille = kit.Group("Portcullis", centre);
                grille.SetParent(g, false);
                grille.localPosition = new Vector3(0f, 0f, grilleZ);
                grille.localRotation = Quaternion.identity;
                for (float u = -half + 0.3f; u < half - 0.2f; u += 0.62f)
                {
                    kit.Deco(PrimitiveType.Cube, new Vector3(u, height * 0.5f, 0f), new Vector3(0.14f, height, 0.14f), iron, default(Vector3), grille);
                    kit.Deco(PrimitiveType.Cube, new Vector3(u, 0.12f, 0f), new Vector3(0.2f, 0.26f, 0.2f), iron, default(Vector3), grille);
                }
                for (float y = 0.9f; y < height; y += 1.1f)
                    kit.Deco(PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(way, 0.12f, 0.12f), iron, default(Vector3), grille);
                works.Grille = grille;
                works.GrilleRise = grilleRise;
                blockers.Add(Blocker(g, new Vector3(0f, height * 0.5f, grilleZ), new Vector3(way, height, 0.4f)));
            }
            works.Blockers = blockers.ToArray();
            return works;
        }

        static Collider Blocker(Transform parent, Vector3 local, Vector3 size)
        {
            var go = new GameObject("GateBlocker");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.identity;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        // A grille that drops into the water under a water gate.
        static void WaterGrille(LevelKit kit, Transform root, Vector3 centre, float yaw, float len, float top)
        {
            var iron = PatchworkAssets.Plain(TownKit.Iron, 0.5f);
            var face = Quaternion.Euler(0f, yaw + 90f, 0f);   // (x along the wall)
            var g = kit.Group("WaterGrilleWorks", centre);
            g.SetParent(root, true);
            g.rotation = face;
            var works = g.gameObject.AddComponent<GateWorks>();
            var grille = kit.Group("WaterGrille", centre);
            grille.SetParent(g, false);
            grille.localPosition = Vector3.zero;
            grille.localRotation = Quaternion.identity;
            float bottom = -5f, h = top - bottom;
            for (float u = -len * 0.5f + 0.3f; u < len * 0.5f - 0.2f; u += 0.55f)
                kit.Deco(PrimitiveType.Cube, new Vector3(u, bottom + h * 0.5f, 0f), new Vector3(0.12f, h, 0.12f), iron, default(Vector3), grille);
            for (float y = bottom + 0.8f; y < top; y += 1f)
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(len, 0.1f, 0.1f), iron, default(Vector3), grille);
            works.Grille = grille;
            works.GrilleRise = 3.2f;   // (into the arch: its foot stays under the water)
            works.Blockers = new[] { Blocker(g, new Vector3(0f, bottom + h * 0.5f, 0f), new Vector3(len, h, 0.5f)) };
        }

        // The West Gate: the open stretch of the old west wall over Thread Ravine walled up, with
        // a little gatehouse at the end of the west street and a drawbridge over the ravine (the
        // clothesline swing still runs overhead).
        static void WestGate(LevelKit kit, Transform root)
        {
            float W = WallWest, z0 = -1.9f, z1 = 4.9f;   // the gate's opening (the clothesline is at z 1.5)
            WallRun(kit, root, new Vector3(W, 0f, 18.5f), new Vector3(W, 0f, z1 + 1f));
            WallRun(kit, root, new Vector3(W, 0f, z0 - 1f), new Vector3(W, 0f, -22.5f));
            WallTower(kit, root, new Vector3(W, 0f, z1 + 0.6f), 1.3f, 6.4f, true);
            WallTower(kit, root, new Vector3(W, 0f, z0 - 0.6f), 1.3f, 6.4f, false);
            float zc = (z0 + z1) * 0.5f, way = z1 - z0 - 1.4f;
            Vector3 centre = new Vector3(W, 0f, zc);
            // (No arch over it: the clothesline's post stands just inside, and the swing goes
            // out over the drawbridge.)
            // The drawbridge: hinged at the town's edge of the ravine, raised while the gates are
            // barred, then lowered across to the far side.
            var face = Quaternion.LookRotation(Vector3.left, Vector3.up);   // (z out of town, to the west)
            var works = kit.Group("WestGateWorks", centre).gameObject.AddComponent<GateWorks>();
            works.transform.SetParent(root, true);
            works.transform.rotation = face;
            float span = (RavineEast - RavineWest) - 0.6f;
            var pivot = kit.Group("Drawbridge", centre);
            pivot.SetParent(works.transform, false);
            pivot.localPosition = new Vector3(0f, 0f, (W - RavineEast) + 0.35f);   // (W is a little inside the ravine's edge)
            pivot.localRotation = Quaternion.identity;
            var deckMat = PatchworkAssets.Planks(new Color(0.6f, 0.44f, 0.3f));
            for (int i = 0; i < 6; i++)
            {
                var plank = kit.Block(Vector3.zero, new Vector3(way, 0.3f, span / 6f), new Color(0.6f, 0.44f, 0.3f), "DrawbridgeDeck", deckMat);
                plank.SetParent(pivot, false);
                plank.localPosition = new Vector3(0f, -0.15f, span * (i + 0.5f) / 6f);
                plank.localRotation = Quaternion.identity;
                plank.localScale = new Vector3(way, 0.3f, span / 6f - 0.04f);
            }
            var iron = PatchworkAssets.Plain(TownKit.Iron, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cube, new Vector3(s * (way * 0.5f - 0.1f), 0.12f, span * 0.5f), new Vector3(0.22f, 0.24f, span), PatchworkAssets.Wood(TownKit.DarkWood), default(Vector3), pivot);
                kit.Deco(PrimitiveType.Cylinder, new Vector3(s * (way * 0.5f - 0.1f), 0.2f, span - 0.4f), new Vector3(0.3f, 0.08f, 0.3f), iron, new Vector3(0f, 0f, 90f), pivot);
            }
            works.Bridge = pivot;
            works.BridgeUpAngle = -86f;
            works.Leaves = new Transform[0];
            // (The raised bridge is the door; it blocks the swing too, until it's down.)
            works.Blockers = new[] { Blocker(works.transform, new Vector3(0f, 3f, 0.2f), new Vector3(way, 6f, 0.5f)) };
            kit.Info.MapPins.Add(new MapPin("West Gate", centre, MapPin.Kind.Area));
        }

        // A postern with doors in a gap of the old wall (no lintel: a low gate between towers).
        static void PosternDoors(LevelKit kit, Transform root, Vector3 centre, bool alongX, float way, string name)
        {
            Vector3 outward = alongX ? (InTown(centre + Vector3.forward * 3f) ? Vector3.back : Vector3.forward)
                                     : (InTown(centre + Vector3.right * 3f) ? Vector3.left : Vector3.right);
            GateDoors(kit, root, centre, Quaternion.LookRotation(outward, Vector3.up), way, 3.6f, 0f, true, false, 0f, name);
            var trim = PatchworkAssets.Wood(new Color(0.36f, 0.24f, 0.16f));
            Vector3 across = alongX ? Vector3.right : Vector3.forward;
            kit.Deco(PrimitiveType.Cube, centre + Vector3.up * 3.75f, alongX ? new Vector3(way + 0.4f, 0.3f, 0.5f) : new Vector3(0.5f, 0.3f, way + 0.4f), trim);
            foreach (int s in new[] { -1, 1 })
                kit.Deco(PrimitiveType.Cube, centre + across * s * (way * 0.5f + 0.1f) + Vector3.up * 1.95f, new Vector3(0.3f, 3.9f, 0.3f), trim);
        }

        // ---------------------------------------------------------------- The Barred Gate

        static void BarredGate(LevelKit kit)
        {
            var go = new GameObject("GateQuest");
            go.transform.SetParent(kit.Root, false);
            var quest = go.AddComponent<GateQuest>();
            // The Gatewarden, on the road just outside the Toybox Gate, to one side of the way in.
            float yaw = WallYawAt(MainGate);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 along = rot * Vector3.forward, outward = rot * Vector3.right;
            if (InTown(MainGate + outward * 4f)) outward = -outward;
            Vector3 wardAt = MainGate + outward * 7f + along * 4.4f;
            float wardYaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            quest.Warden = Toy(kit, wardAt, wardYaw, ToyNpc.Kind.TinSoldier, "Gatewarden Bolt", new Color(0.72f, 0.2f, 0.22f), LevelKit.Palette.Gold, ToyNpc.Instrument.None, 0.7f, new Color(0.6f, 0.15f, 0.18f));
            // A sentry box beside him, and a second watchman with a halberd on the other side.
            SentryBox(kit, MainGate + outward * 6.5f + along * 7f, wardYaw);
            var mate = Toy(kit, MainGate + outward * 7f - along * 4.4f, wardYaw, ToyNpc.Kind.TinSoldier, "Watchman Rivet", new Color(0.3f, 0.35f, 0.65f), LevelKit.Palette.Gold, ToyNpc.Instrument.None, 0.85f, new Color(0.25f, 0.3f, 0.55f));
            mate.Lines = () => GateLock.Open
                ? new[] { "Gates are open! First time since breakfast. My arms are ever so tired from all the holding." }
                : new[] { "Don't look at me. I just hold the halberd. Bolt does the talking.", "Between you and me, he's been waiting all morning for somebody to say no to." };
            mate.Bark = () => GateLock.Open ? "In you go!" : "Halt. Probably.";

            // Dame Bobbin, at her empty stall on the market green.
            Vector3 green = HamletWell.HasValue ? HamletWell.Value : MainGate + outward * 40f;
            Vector2 rp, rd;
            RoadAt(RoadIn, 0.64f, out rp, out rd);
            Vector3 toRoad = new Vector3(rp.x - green.x, 0f, rp.y - green.z).normalized;
            Vector3 dameAt = green - toRoad * 3.4f + Vector3.Cross(Vector3.up, toRoad) * 1.2f;
            quest.Dame = Toy(kit, dameAt, Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg, ToyNpc.Kind.RagDoll, "Dame Bobbin", new Color(0.92f, 0.55f, 0.7f), LevelKit.Palette.Cream, ToyNpc.Instrument.None, 1.15f, new Color(0.85f, 0.45f, 0.6f));

            // Her ribbons, blown up onto things round the hamlet: a haystack, a hay wagon and the
            // old pear tree, each with a way up.
            var ribbons = new List<RibbonPickup>();
            Vector3 side = Vector3.Cross(Vector3.up, toRoad);
            Vector3 p;
            if (ClearArea(green + side * 14f - toRoad * 4f, 2.6f, out p))
            {
                Haystack(kit, p, 1.6f);
                for (int k = 0; k < 2; k++) TownKit.Crate(kit, p + side * (-2.6f + k * 0.2f) - toRoad * (k * 0.9f) + Vector3.up * (k * 0.9f), 0.9f, 15f * k);
                ribbons.Add(LostRibbon(kit, p + Vector3.up * 3.4f, ribbons.Count));
            }
            if (ClearArea(green - side * 14f - toRoad * 3f, 2.4f, out p))
            {
                HayWagon(kit, p, Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg);
                ribbons.Add(LostRibbon(kit, p + Vector3.up * 2.9f, ribbons.Count));
            }
            if (ClearArea(green - toRoad * 13f, 3f, out p))
            {
                PearTree(kit, p);
                ribbons.Add(LostRibbon(kit, p + new Vector3(0.6f, 5.3f, 0.4f), ribbons.Count));
            }
            // (Anywhere one couldn't go, it's caught in the bunting over the green, low enough to jump to.)
            while (ribbons.Count < GateQuest.RibbonCount)
                ribbons.Add(LostRibbon(kit, green + Quaternion.Euler(0f, ribbons.Count * 120f, 0f) * toRoad * 4f + Vector3.up * 2.1f, ribbons.Count));
            quest.Ribbons = ribbons.ToArray();
            kit.Hint(wardAt + Vector3.up * 1.5f - outward * 1f, new Vector3(10f, 4f, 8f), "The Barred Gate",
                "The watch has barred the gates while the Fray's about. Wedding guests only! Talk to the Gatewarden.");
        }

        static RibbonPickup LostRibbon(LevelKit kit, Vector3 at, int index)
        {
            var go = new GameObject("LostRibbon");
            go.transform.SetParent(kit.Root, false);
            go.transform.position = at;
            var r = go.AddComponent<RibbonPickup>();
            r.Index = index;
            r.Size = new Vector3(1.6f, 1.8f, 1.6f);
            var pink = PatchworkAssets.Felt(new Color(1f, 0.55f, 0.72f));
            var bow = kit.Group("Bow", at);
            bow.SetParent(go.transform, true);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Sphere, new Vector3(s * 0.32f, 0f, 0f), new Vector3(0.55f, 0.36f, 0.14f), pink, new Vector3(0f, 0f, s * 20f), bow);
            kit.Deco(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.2f, 0.22f, 0.18f), PatchworkAssets.Felt(new Color(0.95f, 0.4f, 0.6f)), default(Vector3), bow);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.12f, -0.4f, 0f), new Vector3(0.12f, 0.6f, 0.03f), pink, new Vector3(0f, 0f, s * 12f), bow);
            kit.Deco(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.1f, PatchworkAssets.Glow(new Color(1f, 0.75f, 0.85f), 0.25f), default(Vector3), bow);
            go.AddComponent<RibbonKnock>().Ribbon = r;
            return r;
        }

        // A little striped sentry box.
        static void SentryBox(LevelKit kit, Vector3 feet, float yaw)
        {
            Vector3 p;
            if (!ClearArea(feet, 1.2f, out p)) return;
            var g = kit.Group("SentryBox", p);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var red = PatchworkAssets.Felt(new Color(0.82f, 0.3f, 0.3f));
            var white = PatchworkAssets.Felt(new Color(0.97f, 0.94f, 0.88f));
            for (int i = 0; i < 5; i++)
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.25f + i * 0.5f, -0.3f), new Vector3(1.4f, 0.5f, 0.1f), i % 2 == 0 ? red : white, default(Vector3), g);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.7f, 1.25f, 0.2f), new Vector3(0.1f, 2.5f, 1.1f), PatchworkAssets.Planks(new Color(0.9f, 0.85f, 0.75f)), default(Vector3), g);
            TownKit.GableRoof(kit, p + Vector3.up * 2.5f, 1.7f, 1.4f, 0.7f, yaw, red, white);
            Solid(kit, p + Vector3.up * 1.25f, new Vector3(1.4f, 2.5f, 1.2f), yaw);
        }

        // A hay wagon left on the green, with bales stacked on it to climb.
        static void HayWagon(LevelKit kit, Vector3 feet, float yaw)
        {
            var g = kit.Group("HayWagon", feet);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = PatchworkAssets.Planks(new Color(0.62f, 0.45f, 0.3f));
            var straw = PatchworkAssets.Felt(StrawCol);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(2f, 0.2f, 3.4f), wood, default(Vector3), g);
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2)
                    kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 1.05f, 0.55f, e * 1.1f), new Vector3(1.1f, 0.06f, 1.1f), PatchworkAssets.Wood(TownKit.DarkWood), new Vector3(0f, 0f, 90f), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 2.3f), new Vector3(0.08f, 0.8f, 0.08f), wood, new Vector3(80f, 0f, 0f), g);
            // Bales: one on the ground to step on, one on the wagon, one on top of that.
            Vector3 rotF = g.rotation * Vector3.forward;
            Vector3[] bales = { new Vector3(0f, 0.35f, -2.4f), new Vector3(0f, 1.25f, -0.9f), new Vector3(0f, 1.25f, 0.6f), new Vector3(0f, 2.05f, 0.4f) };
            foreach (var b in bales)
            {
                kit.Deco(PrimitiveType.Cube, b, new Vector3(1.6f, 0.7f, 1.2f), straw, default(Vector3), g);
                Solid(kit, feet + g.rotation * b, new Vector3(1.6f, 0.7f, 1.2f), yaw);
            }
            Solid(kit, feet + Vector3.up * 0.8f, new Vector3(2f, 0.3f, 3.4f), yaw);
        }

        // An old pear tree with plank steps nailed round its trunk.
        static void PearTree(LevelKit kit, Vector3 feet)
        {
            var bark = PatchworkAssets.Wood(new Color(0.5f, 0.36f, 0.26f));
            var planks = PatchworkAssets.Planks(new Color(0.66f, 0.5f, 0.34f));
            kit.Deco(PrimitiveType.Cylinder, feet + Vector3.up * 2.6f, new Vector3(1f, 2.6f, 1f), bark);
            kit.Block(feet + Vector3.up * 2.6f, new Vector3(0.9f, 5.2f, 0.9f), new Color(0.5f, 0.36f, 0.26f), "PearTrunk", bark).GetComponent<Renderer>().enabled = false;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 70f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var step = kit.Block(feet + dir * 1.05f + Vector3.up * (0.75f + i * 0.75f), new Vector3(1.1f, 0.18f, 0.7f), new Color(0.66f, 0.5f, 0.34f), "PearStep", planks);
                step.rotation = Quaternion.Euler(0f, a, 0f);
            }
            kit.Block(feet + new Vector3(0.6f, 4.75f, 0.4f), new Vector3(1.6f, 0.2f, 1.6f), new Color(0.66f, 0.5f, 0.34f), "PearPerch", planks);
            var leaf = PatchworkAssets.Felt(new Color(0.45f, 0.66f, 0.36f));
            kit.Deco(PrimitiveType.Sphere, feet + Vector3.up * 7.6f, new Vector3(5.6f, 3.2f, 5.6f), leaf);
            for (int k = 0; k < 6; k++)
                kit.Deco(PrimitiveType.Sphere, feet + Quaternion.Euler(0f, k * 60f, 0f) * new Vector3(0f, 6.4f, 2.4f), new Vector3(0.35f, 0.45f, 0.35f), PatchworkAssets.Felt(new Color(0.85f, 0.85f, 0.4f)));
        }
    }
}
