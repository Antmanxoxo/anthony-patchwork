using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The way in. The Pod now comes down well outside town, in a meadow in the south-east corner
    // of the (bigger) toybox, so the first thing you see is Toybox Town across the fields: the
    // wall and its towers, the keep and the chapel spire over the roofs. The King's Road winds
    // up to it, over the River Weft on a stone bridge, past a little hamlet of cottages and
    // stalls that has grown up outside the walls, to the Toybox Gate.
    //
    // Also here: the new land the bigger box opened up all round the old one (more fields to the
    // east, more wood to the west and south-west, meadow and orchard trees to the north).
    public static partial class Level1Builder
    {
        static Vector2[] roadIn;

        // From the Pod to the Toybox Gate.
        public static Vector2[] RoadIn
        {
            get
            {
                if (roadIn == null)
                    roadIn = Smooth(new[]
                    {
                        // West from the Landing Meadow along the river's south bank...
                        new Vector2(SpawnPoint.x, SpawnPoint.z + 3.5f), new Vector2(110f, -131.5f), new Vector2(100f, -133.5f), new Vector2(90f, -137f),
                        new Vector2(82f, -140f), new Vector2(77.5f, -140f),
                        // ...north over the Weft Bridge (kept straight for the bridge)...
                        new Vector2(76.6f, -134f), new Vector2(76.2f, -127f), new Vector2(75.8f, -120f), new Vector2(75.3f, -112f),
                        // ...and up through the meadows and Gate Hamlet to the Toybox Gate.
                        new Vector2(74.5f, -103f), new Vector2(71.5f, -91f), new Vector2(66.5f, -81f), new Vector2(61.5f, -74f), new Vector2(MainGate.x, MainGate.z + 1.5f),
                    }, 3);
                return roadIn;
            }
        }

        // ---------------------------------------------------------------- Flat ribbons (roads, streets)

        // A strip of ground following a path, a few centimetres proud of the grass, solid (so
        // nothing grows through it). Its ends can be skipped where something else (a bridge)
        // takes over.
        static Transform Ribbon(LevelKit kit, Transform parent, string name, Vector2[] path, float width, float y, Material mat, System.Func<Vector2, bool> skip = null)
        {
            if (width >= 1.8f) laidRoads.Add(new LaidRoad { Path = path, Half = width * 0.5f });
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            bool open = false;
            for (int i = 0; i < path.Length; i++)
            {
                Vector2 p = path[i];
                if (skip != null && skip(p)) { open = false; continue; }
                Vector2 dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 n = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                Vector2 l = p + n, r = p - n;
                verts.Add(new Vector3(l.x, y, l.y)); verts.Add(new Vector3(r.x, y, r.y));
                uvs.Add(l / 2.5f); uvs.Add(r / 2.5f);
                int k = verts.Count - 2;
                if (open)
                {
                    tris.Add(k - 2); tris.Add(k); tris.Add(k - 1);
                    tris.Add(k - 1); tris.Add(k); tris.Add(k + 1);
                }
                open = true;
            }
            if (tris.Count == 0) return null;
            var root = parent != null ? parent : kit.Root;
            HillPiece(root, name, verts, uvs, tris, mat, false);
            return root.Find(name);
        }

        // ---------------------------------------------------------------- The approach

        static void Approach(LevelKit kit)
        {
            Physics.SyncTransforms();
            var root = kit.Group("KingsRoad", Vector3.zero);
            var earth = PatchworkAssets.Felt(new Color(0.84f, 0.72f, 0.52f));
            var verge = PatchworkAssets.Felt(new Color(0.72f, 0.6f, 0.42f));
            var road = RoadIn;

            // Where the road crosses the river.
            int cross = 0;
            float best = float.MaxValue;
            for (int i = 1; i < road.Length - 1; i++)
            {
                float t, d = PathDistance(road[i], RiverSouth, out t);
                if (d < best) { best = d; cross = i; }
            }
            Vector2 bc = road[cross];
            Vector2 bdir = (road[cross + 1] - road[cross - 1]).normalized;
            const float span = 23f;
            System.Func<Vector2, bool> onBridge = p => Vector2.Distance(p, bc) < span * 0.5f - 1.6f;   // (it tucks in under the foot of the bridge)
            Ribbon(kit, root, "RoadVerge", road, 6.6f, 0.025f, verge, onBridge);
            Ribbon(kit, root, "Road", road, 5f, 0.045f, earth, onBridge);
            StoneBridge(kit, root, new Vector3(bc.x, 0f, bc.y), Mathf.Atan2(bdir.x, bdir.y) * Mathf.Rad2Deg, span, 5.6f, 1.7f);
            kit.Info.MapPins.Add(new MapPin("Weft Bridge", new Vector3(bc.x, 0f, bc.y)));

            // Lantern posts and milestones along the way, on alternate sides.
            float run = 0f, next = 10f, along;
            int side = 1;
            for (int i = 1; i < road.Length; i++)
            {
                run += Vector2.Distance(road[i - 1], road[i]);
                if (run < next) continue;
                next = run + 15f;
                if (Vector2.Distance(road[i], bc) < span * 0.5f + 2f) continue;
                Vector2 dir = (road[Mathf.Min(i + 1, road.Length - 1)] - road[i - 1]).normalized;
                Vector2 q = road[i] + new Vector2(-dir.y, dir.x) * side * 3.9f;
                if (RiverEdgeDistance(new Vector3(q.x, 0f, q.y)) < 3f || PathDistance(q, CountryLanes[0], out along) < 3.6f) continue;
                LanternPost(kit, new Vector3(q.x, 0f, q.y));
                side = -side;
            }
            // A signpost where you land, and another by the bridge.
            Signpost(kit, new Vector3(SpawnPoint.x - 3.5f, 0f, SpawnPoint.z + 6f), new[] { -38f, 70f }, new[] { LevelKit.Palette.Rose, LevelKit.Palette.Sky });
            Vector2 sb = bc - bdir * (span * 0.5f + 3f) + new Vector2(-bdir.y, bdir.x) * 4.2f;
            Signpost(kit, new Vector3(sb.x, 0f, sb.y), new[] { -30f, 150f }, new[] { LevelKit.Palette.Butter, LevelKit.Palette.Sage });

            Hamlet(kit, root, road);
            ApproachLife(kit, road, bc, bdir);
            GateTracks(kit, root, earth, verge);
            Countryside(kit);
            Fields(kit);
            NewLand(kit);
        }

        // Dirt tracks out of the East and North Gates, so every gate leads somewhere: east to the
        // Wildflower Meadow, north up through the orchard. (Fields and trees keep off them.)
        static readonly List<Vector2[]> tracks = new List<Vector2[]>();

        static void GateTracks(LevelKit kit, Transform root, Material earth, Material verge)
        {
            tracks.Clear();
            tracks.Add(Smooth(new[] { new Vector2(EastGateAt.x - 0.1f, EastGateAt.z), new Vector2(98f, 8f), new Vector2(104f, 8f), new Vector2(109f, 13f), new Vector2(111f, 19f) }, 3));
            tracks.Add(Smooth(new[] { new Vector2(NorthGateAt.x, NorthGateAt.z - 0.55f), new Vector2(8f, 124f), new Vector2(9f, 130f), new Vector2(12.5f, 138f), new Vector2(15f, 146f) }, 3));
            int gateTracks = tracks.Count;
            // The country lanes, in the same earth (see Level1Countryways).
            foreach (var lane in CountryLanes) tracks.Add(Smooth(lane, 3));
            for (int i = 0; i < tracks.Count; i++)
            {
                var t = tracks[i];
                Ribbon(kit, root, "TrackVerge", t, 4.4f, 0.025f, verge);
                Ribbon(kit, root, "Track", t, 3.2f, 0.045f, earth);
                if (i >= gateTracks) continue;   // (the lanes' fingerposts are at their junctions)
                // A signpost at the end: on into the fields (wheat), back to town (red), in the
                // same colours as the fingerposts.
                Vector2 end = t[t.Length - 1], d = (end - t[t.Length - 2]).normalized;
                Vector2 sp = end + new Vector2(-d.y, d.x) * 2.6f;
                Signpost(kit, new Vector3(sp.x, 0f, sp.y), new[] { Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg }, new[] { WayFields, WayTown });
            }
        }

        static bool OnTrack(Vector3 p, float pad)
        {
            foreach (var t in tracks)
            {
                float a;
                if (PathDistance(new Vector2(p.x, p.z), t, out a) < 2.2f + pad) return true;
            }
            return false;
        }

        // A humpbacked stone bridge: a deck that rises and falls, parapets with a coping and
        // little pillars at the ends, a stone arch over the water and cutwater piers.
        static void StoneBridge(LevelKit kit, Transform parent, Vector3 centre, float yaw, float length, float width, float rise)
        {
            var stone = PatchworkAssets.Cobble(new Color(0.8f, 0.77f, 0.72f));
            var coping = PatchworkAssets.Cobble(new Color(0.9f, 0.87f, 0.8f));
            var dark = PatchworkAssets.Cobble(new Color(0.58f, 0.55f, 0.52f));
            var rot = Quaternion.Euler(0f, yaw, 0f);
            const int segs = 14;
            for (int i = 0; i < segs; i++)
            {
                float t0 = -1f + 2f * i / segs, t1 = -1f + 2f * (i + 1) / segs;
                Vector3 p0 = centre + rot * new Vector3(0f, rise * (1f - t0 * t0), t0 * length * 0.5f);
                Vector3 p1 = centre + rot * new Vector3(0f, rise * (1f - t1 * t1), t1 * length * 0.5f);
                Vector3 mid = (p0 + p1) * 0.5f;
                float seg = Vector3.Distance(p0, p1) + 0.06f;
                var look = Quaternion.LookRotation((p1 - p0).normalized, Vector3.up);
                var deck = kit.Block(mid + look * new Vector3(0f, -0.25f, 0f), new Vector3(width, 0.5f, seg), TownKit.Stone, "BridgeDeck", stone);
                deck.rotation = look;
                deck.localScale = new Vector3(width, 0.5f, seg);
                for (int s = -1; s <= 1; s += 2)
                {
                    var wall = kit.Block(mid + look * new Vector3(s * (width * 0.5f + 0.25f), 0.45f, 0f), new Vector3(0.5f, 1.4f, seg), TownKit.Stone, "Parapet", stone);
                    wall.rotation = look;
                    wall.localScale = new Vector3(0.5f, 1.4f, seg);
                    kit.Deco(PrimitiveType.Cube, mid + look * new Vector3(s * (width * 0.5f + 0.25f), 1.2f, 0f), new Vector3(0.7f, 0.14f, seg), coping, look.eulerAngles, parent);
                }
            }
            // End pillars with stone balls.
            for (int e = -1; e <= 1; e += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = centre + rot * new Vector3(s * (width * 0.5f + 0.3f), 0f, e * (length * 0.5f + 0.2f));
                    kit.Block(p + Vector3.up * 0.75f, new Vector3(0.9f, 1.5f, 0.9f), TownKit.Stone, "BridgePillar", coping);
                    kit.Deco(PrimitiveType.Sphere, p + Vector3.up * 1.75f, Vector3.one * 0.6f, coping, default(Vector3), parent);
                }
            // The arch and its spandrels, seen from the river.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 face = centre + rot * new Vector3(s * (width * 0.5f + 0.22f), 0f, 0f);
                kit.Deco(PrimitiveType.Cylinder, face + Vector3.up * (rise - 4.6f), new Vector3(9.6f, 0.05f, length * 0.5f), dark, (rot * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, parent);
            }
            var under = kit.Deco(PrimitiveType.Cube, centre + Vector3.up * (rise * 0.5f - 2.4f), new Vector3(width + 0.3f, rise + 2.6f, length * 0.62f), stone, new Vector3(0f, yaw, 0f), parent);
            under.name = "BridgeBody";
            // Cutwaters: pointed piers either side of the arch where it meets the water.
            for (int e = -1; e <= 1; e += 2)
            {
                Vector3 p = centre + rot * new Vector3(0f, 0f, e * length * 0.3f);
                for (int s = -1; s <= 1; s += 2)
                    kit.Deco(PrimitiveType.Cube, p + rot * new Vector3(s * (width * 0.5f + 0.5f), CanalSurface - 0.4f, 0f), new Vector3(1.1f, 2.6f, 1.1f), dark, new Vector3(0f, yaw + 45f, 0f), parent);
            }
            ClearGrass(centre, length * 0.55f);
        }

        // Cottages, a smithy's lean-to, market stalls and a well, outside the gate along the road.
        static void Hamlet(LevelKit kit, Transform root, Vector2[] road)
        {
            var rng = new System.Random(404);
            System.Func<float> R = () => (float)rng.NextDouble();
            Color thatch = new Color(0.86f, 0.72f, 0.42f);
            Color[] stripes = { LevelKit.Palette.Rose, LevelKit.Palette.Sky, LevelKit.Palette.Butter, LevelKit.Palette.Sage };
            int mask = ~(1 << 2);
            int built = 0, stalls = 0;
            float total = 0f;
            for (int i = 0; i < road.Length - 1; i++) total += Vector2.Distance(road[i], road[i + 1]);
            // The market green first (it has the pick of the spots), then cottages along the road
            // either side of it, but none of them crowding the gate: the last stretch before the
            // wall is kept open, the way a town keeps the ground in front of its gate clear.
            MarketGreen(kit, road, total);
            float run = 0f, next = total * 0.5f;
            for (int i = 1; i < road.Length - 1 && run < total * 0.8f; i++)
            {
                run += Vector2.Distance(road[i - 1], road[i]);
                if (run < next) continue;
                next = run + 7.5f;
                Vector2 dir = (road[i + 1] - road[i - 1]).normalized, n = new Vector2(-dir.y, dir.x);
                for (int s = -1; s <= 1; s += 2)
                {
                    bool stall = (built + s) % 3 == 0;
                    Vector2 q = road[i] + n * s * (stall ? 5.2f : 8.6f + R() * 1.5f);
                    var at = new Vector3(q.x, 0f, q.y);
                    // Face the road (snapped to the nearest quarter-turn, as the houses are built square).
                    Vector2 face = -n * s;
                    float yaw = Mathf.Round(Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg / 90f) * 90f;
                    float r = stall ? 2.2f : 4.4f;
                    if (Vector3.Distance(at, MainGate) < 28f || OuterWallDistance(at) < 14f) continue;
                    // (Nor up against the windmill, whose sails sweep low, nor the market green.)
                    if (Flat(at - WindmillAt) < 13f + r || (HamletWell.HasValue && Flat(at - HamletWell.Value) < 10.5f + r)) continue;
                    if (Physics.CheckBox(at + Vector3.up * 1.6f, new Vector3(r, 1.3f, r), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (Taken(at, r) || RiverEdgeDistance(at) < r + 2f) continue;
                    Take(at, r);
                    if (stall)
                    {
                        MarketStall(kit, at, Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg, stripes[stalls % stripes.Length], stalls % 4);
                        stalls++;
                        continue;
                    }
                    var size = new Vector3(5.6f + R() * 1.4f, 3.2f + (R() < 0.4f ? 3f : 0f), 4.8f + R());
                    TownKit.MakeHouse(kit, at, size, yaw, Walls[rng.Next(Walls.Length)], thatch, 300 + built, rng.Next(3) - 1, 0f);
                    // A little garden: a picket of flowers and a crate or a barrel.
                    var rot = Quaternion.Euler(0f, yaw, 0f);
                    for (int f = 0; f < 4; f++)
                        kit.Flower(at + rot * new Vector3(-size.x * 0.5f + 0.6f + f * 1.2f, 0f, size.z * 0.5f + 0.9f), FlowerColors[(built + f) % FlowerColors.Length]);
                    TownKit.Crate(kit, at + rot * new Vector3(size.x * 0.5f + 0.9f, 0f, size.z * 0.5f - 0.6f), 0.9f, yaw + 12f);
                    built++;
                }
            }
            Vector2 pin, pd;
            RoadAt(road, 0.68f, out pin, out pd);
            kit.Info.MapPins.Add(new MapPin("Gate Hamlet", new Vector3(pin.x, 0f, pin.y), MapPin.Kind.Area));
        }

        // A point a fraction of the way along a path (by distance), and the way it's heading there.
        static void RoadAt(Vector2[] path, float frac, out Vector2 at, out Vector2 dir)
        {
            float total = 0f;
            for (int i = 0; i < path.Length - 1; i++) total += Vector2.Distance(path[i], path[i + 1]);
            float want = total * Mathf.Clamp01(frac), run = 0f;
            for (int i = 0; i < path.Length - 1; i++)
            {
                float seg = Vector2.Distance(path[i], path[i + 1]);
                if (run + seg >= want || i == path.Length - 2)
                {
                    dir = (path[i + 1] - path[i]).normalized;
                    at = Vector2.Lerp(path[i], path[i + 1], seg > 0f ? Mathf.Clamp01((want - run) / seg) : 0f);
                    return;
                }
                run += seg;
            }
            at = path[0];
            dir = Vector2.up;
        }

        // Where Gate Hamlet's well ended up (the Wishing Well goes down it), if it was built.
        internal static Vector3? HamletWell;

        // Gate Hamlet's market green: a patch of trodden grass beside the road, well back from the
        // town wall, with the well in the middle, stalls round it facing in, bunting between their
        // poles and a bench or two. (It used to be a few stalls squeezed in by the gate.)
        static void MarketGreen(LevelKit kit, Vector2[] road, float total)
        {
            HamletWell = null;
            Vector2 p, d;
            RoadAt(road, 0.64f, out p, out d);
            Vector2 n = new Vector2(-d.y, d.x);
            int mask = ~(1 << 2);
            // The side of the road with room (the green wants about 15 m across).
            Vector3 c = Vector3.zero;
            bool ok = false;
            foreach (int s in new[] { 1, -1 })
            {
                Vector2 q = p + n * s * 14f;
                var at = new Vector3(q.x, 0f, q.y);
                if (Physics.CheckBox(at + Vector3.up * 1.6f, new Vector3(9f, 1.3f, 9f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) continue;
                if (Taken(at, 9f) || RiverEdgeDistance(at) < 12f || OuterWallDistance(at) < 16f || Flat(at - WindmillAt) < 18f) continue;
                c = at;
                ok = true;
                break;
            }
            if (!ok) { Debug.Log("[Level1] No room for Gate Hamlet's market green."); return; }
            Take(c, 9.5f);
            kit.Deco(PrimitiveType.Cylinder, c + Vector3.up * 0.03f, new Vector3(19f, 0.02f, 19f), PatchworkAssets.Felt(new Color(0.78f, 0.74f, 0.52f)));
            ClearGrass(c, 9f);
            TownWell(kit, c);
            HamletWell = c;
            Color[] stripes = { LevelKit.Palette.Rose, LevelKit.Palette.Sky, LevelKit.Palette.Butter, LevelKit.Palette.Sage, LevelKit.Palette.Lavender };
            // Four stalls round the far side, with room to walk between them; the side facing the
            // road stays open.
            Vector3 toRoad = new Vector3(p.x - c.x, 0f, p.y - c.z).normalized;
            float baseYaw = Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg;
            var poles = new List<Vector3>();
            for (int k = 0; k < 4; k++)
            {
                float a = baseYaw + 180f + (k - 1.5f) * 52f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Vector3 at = c + dir * 7.4f;
                MarketStall(kit, at, a + 180f, stripes[k % stripes.Length], k % 4);
                poles.Add(at + Vector3.up * 2.6f);
            }
            for (int k = 0; k < poles.Count - 1; k++) kit.Bunting(poles[k], poles[k + 1], stripes);
            // Benches facing the well, either side of the way in.
            for (int s = -1; s <= 1; s += 2)
            {
                float a = baseYaw + s * 60f;
                Vector3 at = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 4.8f;
                TownKit.Bench(kit, at, a + 180f);
            }
            kit.Info.MapPins.Add(new MapPin("Market Green", c));
        }

        // Hedged fields either side of the road and along the toybox's east side: soil with rows
        // of crops (cabbages, wheat, pumpkins) and a scarecrow keeping an eye on things.
        static void Fields(LevelKit kit)
        {
            var soil = PatchworkAssets.Felt(new Color(0.6f, 0.44f, 0.32f));
            var rng = new System.Random(515);
            var crops = new[] { new MeshBatch(), new MeshBatch(), new MeshBatch(), new MeshBatch() };
            Material[] cropMats =
            {
                PatchworkAssets.Felt(new Color(0.55f, 0.78f, 0.45f)),   // cabbages
                PatchworkAssets.Felt(new Color(0.95f, 0.82f, 0.45f)),   // wheat
                PatchworkAssets.Felt(new Color(0.98f, 0.6f, 0.28f)),    // pumpkins
                PatchworkAssets.Felt(new Color(0.4f, 0.62f, 0.34f)),    // leaves
            };
            // (x0, z0, x1, z1): kept clear of the road, the river and the town wall.
            // (Big, proper fields now: each is tried at full size and, if something's in the way,
            // drawn in a couple of metres at a time until it fits.)
            var plots = new[]
            {
                new Vector4(110f, -105f, 146f, -80f), new Vector4(114f, -61f, 146f, -32f),
                new Vector4(122f, -28f, 146f, -3f), new Vector4(119f, 2f, 146f, 28f), new Vector4(72f, 116f, 106f, 146f),
                new Vector4(110f, 110f, 146f, 146f),
            };
            int field = 0;
            BuiltFields.Clear();
            BuiltFieldKinds.Clear();
            foreach (var full in plots)
            {
                Vector4 f = full;
                bool blocked = true;
                for (int inset = 0; inset <= 6 && blocked; inset++)
                {
                    f = new Vector4(full.x + inset * 2f, full.y + inset * 2f, full.z - inset * 2f, full.w - inset * 2f);
                    if (f.z - f.x < 14f || f.w - f.y < 12f) break;
                    blocked = FieldBlocked(f);
                }
                if (blocked) continue;
                var c = new Vector3((f.x + f.z) * 0.5f, 0f, (f.y + f.w) * 0.5f);
                var size = new Vector2(f.z - f.x, f.w - f.y);
                kit.Block(c + Vector3.up * 0.02f, new Vector3(size.x, 0.1f, size.y), new Color(0.6f, 0.44f, 0.32f), "FieldSoil", soil);
                // Hedges round three sides, a gap in the fourth.
                Hedge(kit, new Vector3(f.x, 0f, f.y), new Vector3(f.z, 0f, f.y));
                Hedge(kit, new Vector3(f.x, 0f, f.w), new Vector3(f.z, 0f, f.w));
                Hedge(kit, new Vector3(f.x, 0f, f.y), new Vector3(f.x, 0f, f.w - 4f));
                int kind = field % 3;
                BuiltFields.Add(f);
                BuiltFieldKinds.Add(kind);
                for (float z = f.y + 1.5f; z < f.w - 1f; z += 2.2f)
                    for (float x = f.x + 1.2f; x < f.z - 1f; x += kind == 1 ? 0.7f : 1.6f)
                    {
                        Vector3 p = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.3f, 0.07f, z);
                        if (kind == 0) crops[0].Ball(p + Vector3.up * 0.25f, new Vector3(0.7f, 0.5f, 0.7f), 3, 6);
                        else if (kind == 1) crops[1].Blade(p, 0.7f + (float)rng.NextDouble() * 0.3f, 0.12f, new Vector3(0.05f, 0f, 0.02f), (float)rng.NextDouble() * 360f);
                        else if (rng.NextDouble() < 0.4) { crops[2].Ball(p + Vector3.up * 0.3f, new Vector3(0.75f, 0.55f, 0.75f), 3, 7); crops[3].Ball(p + new Vector3(0.5f, 0.12f, 0.2f), new Vector3(0.5f, 0.15f, 0.4f), 2, 6); }
                        else crops[3].Ball(p + Vector3.up * 0.1f, new Vector3(0.45f, 0.18f, 0.4f), 2, 6);
                    }
                if (field % 2 == 0) Scarecrow(kit, c + new Vector3(size.x * 0.2f, 0.07f, 0f), 180f + field * 20f);
                field++;
            }
            var g = kit.Group("FieldCrops", Vector3.zero);
            for (int i = 0; i < crops.Length; i++) crops[i].Build(g, "Crops", cropMats[i], i != 1);
        }

        // Is p in (or within pad of) one of the fields?
        static bool InField(Vector3 p, float pad)
        {
            foreach (var f in BuiltFields)
                if (p.x > f.x - pad && p.x < f.z + pad && p.z > f.y - pad && p.z < f.w + pad) return true;
            return false;
        }

        // Is anything in the way of a field here: the river, the road, a lane or track, or
        // anything solid?
        static bool FieldBlocked(Vector4 f)
        {
            for (float x = f.x; x <= f.z; x += 3f)
                for (float z = f.y; z <= f.w; z += 3f)
                {
                    var p = new Vector3(x, 0f, z);
                    if (RiverEdgeDistance(p) < 3f) return true;
                    float t;
                    if (PathDistance(new Vector2(x, z), RoadIn, out t) < 5f || OnTrack(p, 1f) || NearLane(p, 0.5f)) return true;
                }
            var c = new Vector3((f.x + f.z) * 0.5f, 0f, (f.y + f.w) * 0.5f);
            return Physics.CheckBox(c + Vector3.up * 1.6f, new Vector3((f.z - f.x) * 0.5f, 1.3f, (f.w - f.y) * 0.5f), Quaternion.identity, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        // The land the bigger toybox opened up all round the old one.
        static void NewLand(LevelKit kit)
        {
            var rng = new System.Random(616);
            System.Func<float> R = () => (float)rng.NextDouble();
            int mask = ~(1 << 2);
            System.Func<Vector3, float, bool> clear = (p, r) =>
                !Physics.CheckSphere(p + Vector3.up * (r + 0.3f), r, mask, QueryTriggerInteraction.Ignore) && !Taken(p, r) && RiverEdgeDistance(p) > r + 2f && !OnTrack(p, r) && !NearLane(p, r) && !InField(p, r);
            Color[] greens = { new Color(0.34f, 0.52f, 0.3f), new Color(0.4f, 0.58f, 0.32f), new Color(0.3f, 0.48f, 0.34f) };
            // The wood carries on west and south-west, right up to the toybox walls.
            for (int i = 0; i < 240; i++)
            {
                Vector3 p = R() < 0.55f ? new Vector3(-Half + 6f + R() * 31f, 0f, -Half + 6f + R() * (Half * 2f - 12f))
                                         : new Vector3(-Half + 6f + R() * (Half - 43f), 0f, -Half + 6f + R() * 30f);
                if (p.x > RavineWest - 4f || !clear(p, 2.2f)) continue;
                PomTree(kit, p, 6f + R() * 4f, greens[i % greens.Length]);
            }
            // Orchard rows north of town, and a scatter of blossom trees along the north wall.
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 9; k++)
                {
                    Vector3 p = new Vector3(-30f + k * 7f + (row % 2) * 3.5f, 0f, 125f + row * 6f);
                    if (!clear(p, 1.6f)) continue;
                    kit.YarnTree(p, 4.5f + R() * 1.5f, FlowerColors[(row + k) % FlowerColors.Length]);
                }
            // Wildflowers and the odd tree on the east side, between the fields.
            for (int i = 0; i < 160; i++)
            {
                Vector3 p = new Vector3(Half - 36f + R() * 30f, 0f, -Half + 6f + R() * (Half * 2f - 12f));
                if (RiverEdgeDistance(p) < 2f) continue;
                if (i % 8 == 0) { if (clear(p, 2f)) PomTree(kit, p, 5f + R() * 3f, greens[i % greens.Length]); }
                else if (!InField(p, 0.5f) && !Physics.CheckSphere(p + Vector3.up * 0.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) kit.Flower(p, FlowerColors[i % FlowerColors.Length]);
            }
        }
    }
}
