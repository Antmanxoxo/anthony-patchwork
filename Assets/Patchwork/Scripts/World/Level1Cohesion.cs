using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Pulling Toybox Town together, so it reads as one town that grew up over the years and not
    // a heap of things put down in a field.
    //   - Two quarters, each with its own look. The Old Town inside the old walls flies red: warm
    //     red tile roofs, cream and rose plaster, red and green shutters, red and gold bunting.
    //     The Common Quarter across the canal flies blue: blue-grey slate, white and ochre
    //     limewash, blue and teal shutters, blue and cream bunting. The keep's yard is grey slate,
    //     and the cottages out in the country keep their thatch. (The battlements were already
    //     painted red and blue, so the whole town agrees on its colours now.)
    //   - The Old Town's lanes joined up, so every corner of it is somewhere a street goes:
    //       Chimney Lane   along the fronts of the Chimney Lane terraces, out to the south bridge
    //       the Old Quay   down the old town's side of the canal, tying together all four ways
    //                      across it (the south, east and north bridges and the xylophone bridge)
    //       Tower Walk     from the square through the clock tower's arch to the barracks
    //       Postern Lane   from the square's north-west corner, up the inside of the west wall
    //                      and out through the postern to the carousel and the Tournament Green
    //       Domino Lane    a short way in from the quay to the start of the domino run
    //   - Terraces along those lanes, where the old town was still bare grass, so the streets
    //     have walls and the old town fills its walls the way a real one does. Each house is
    //     only built if its plot is clear: small plain things (a crate, a flower pot) are moved
    //     out of the way, but anything that does something, and anything big, keeps the plot
    //     empty (and says so in the log).
    //   - Lamps at a steady pace along the new lanes, bunting across them, and fingerposts at
    //     the junctions whose arms are painted the colour of where they point: red for the old
    //     town's lanes, blue for the Common Quarter, gold for the Wedding Square.
    //   - The two quarters named on the map.
    public static partial class Level1Builder
    {
        // ---------------------------------------------------------------- The quarters' colours

        enum Quarter { OldTown, Common, Castle, Country }

        static readonly Color[] OldTownWalls = { new Color(0.97f, 0.92f, 0.82f), new Color(0.95f, 0.84f, 0.78f), new Color(0.96f, 0.88f, 0.7f), new Color(0.97f, 0.94f, 0.86f) };
        static readonly Color[] OldTownRoofs = { new Color(0.7f, 0.36f, 0.27f), new Color(0.6f, 0.28f, 0.25f), new Color(0.77f, 0.46f, 0.32f) };
        static readonly Color[] OldTownShutters = { new Color(0.72f, 0.29f, 0.27f), new Color(0.34f, 0.5f, 0.37f), new Color(0.62f, 0.24f, 0.25f) };
        static readonly Color[] OldTownDoors = { new Color(0.55f, 0.2f, 0.2f), new Color(0.25f, 0.4f, 0.28f), new Color(0.46f, 0.3f, 0.2f) };
        static readonly Color[] CommonWalls = { new Color(0.96f, 0.95f, 0.91f), new Color(0.93f, 0.84f, 0.63f), new Color(0.9f, 0.87f, 0.78f), new Color(0.95f, 0.91f, 0.83f) };
        static readonly Color[] CommonRoofs = { new Color(0.37f, 0.42f, 0.51f), new Color(0.3f, 0.34f, 0.43f), new Color(0.45f, 0.51f, 0.59f) };
        static readonly Color[] CommonShutters = { new Color(0.3f, 0.45f, 0.66f), new Color(0.28f, 0.54f, 0.55f), new Color(0.4f, 0.46f, 0.58f) };
        static readonly Color[] CommonDoors = { new Color(0.22f, 0.32f, 0.5f), new Color(0.2f, 0.42f, 0.42f), new Color(0.2f, 0.22f, 0.27f) };
        static readonly Color[] CastleRoofs = { new Color(0.42f, 0.43f, 0.48f), new Color(0.35f, 0.37f, 0.42f) };
        static readonly Color[] OldTownBunting = { new Color(0.82f, 0.3f, 0.3f), new Color(0.98f, 0.94f, 0.86f), new Color(0.95f, 0.75f, 0.3f) };
        static readonly Color[] CommonBunting = { new Color(0.3f, 0.45f, 0.72f), new Color(0.98f, 0.94f, 0.86f), new Color(0.55f, 0.72f, 0.9f), new Color(0.95f, 0.75f, 0.3f) };
        static readonly Color SignRed = new Color(0.82f, 0.3f, 0.3f), SignBlue = new Color(0.3f, 0.45f, 0.72f), SignGold = new Color(0.95f, 0.75f, 0.3f);

        // Inside the outer wall (with the old west wall closing it along the ravine)?
        static bool InsideTownWalls(float x, float z)
        {
            var w = OuterWall;
            int n = w.Length + 1;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = i < w.Length ? w[i] : new Vector2(WallWest, WallSouth);
                Vector2 b = j < w.Length ? w[j] : new Vector2(WallWest, WallSouth);
                if ((a.y > z) != (b.y > z) && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        static Quarter QuarterAt(float x, float z)
        {
            if (!InsideTownWalls(x, z)) return Quarter.Country;
            if (x >= CanalWest) return Quarter.Common;
            return z > WallNorth ? Quarter.Castle : Quarter.OldTown;
        }

        static int PickOf(int seed, int n) { return ((seed % n) + n) % n; }

        static Color WallAt(float x, float z, int pick)
        {
            switch (QuarterAt(x, z))
            {
                case Quarter.OldTown: return OldTownWalls[PickOf(pick, OldTownWalls.Length)];
                case Quarter.Common: return CommonWalls[PickOf(pick, CommonWalls.Length)];
                default: return Walls[PickOf(pick, Walls.Length)];
            }
        }

        static Color RoofAt(float x, float z, int pick)
        {
            switch (QuarterAt(x, z))
            {
                case Quarter.OldTown: return OldTownRoofs[PickOf(pick, OldTownRoofs.Length)];
                case Quarter.Common: return CommonRoofs[PickOf(pick, CommonRoofs.Length)];
                case Quarter.Castle: return CastleRoofs[PickOf(pick, CastleRoofs.Length)];
                default: return Roofs[PickOf(pick, Roofs.Length)];
            }
        }

        static Color? ShutterAt(Vector3 p, int seed)
        {
            switch (QuarterAt(p.x, p.z))
            {
                case Quarter.OldTown: return OldTownShutters[PickOf(seed, OldTownShutters.Length)];
                case Quarter.Common: return CommonShutters[PickOf(seed, CommonShutters.Length)];
                default: return null;
            }
        }

        static Color? DoorAt(Vector3 p, int seed)
        {
            switch (QuarterAt(p.x, p.z))
            {
                case Quarter.OldTown: return OldTownDoors[PickOf(seed, OldTownDoors.Length)];
                case Quarter.Common: return CommonDoors[PickOf(seed, CommonDoors.Length)];
                default: return null;
            }
        }

        // ---------------------------------------------------------------- The old town's lanes

        const float ChimneyLaneZ = -39.8f, ChimneyLaneWidth = 4.4f;
        const float QuayX = 30f, QuayWidth = 3f;
        const float PosternX = -27.4f, PosternWidth = 3.6f;
        const float TerraceGap = 0.2f;

        static readonly Vector2[] ChimneyLaneWest = { new Vector2(-34.6f, ChimneyLaneZ), new Vector2(-4.2f, ChimneyLaneZ) };
        static readonly Vector2[] ChimneyLaneEast = { new Vector2(4.2f, ChimneyLaneZ), new Vector2(31.6f, ChimneyLaneZ) };
        static readonly Vector2[] OldQuay = { new Vector2(QuayX, ChimneyLaneZ + ChimneyLaneWidth * 0.5f), new Vector2(QuayX, 62f) };
        static readonly Vector2[] TowerWalk = { new Vector2(0f, 16f), new Vector2(0f, 33.5f) };
        // (It starts under the square and comes out at its north-west corner, between the bakery
        // and the corner tree, then turns up the inside of the west wall to the postern.)
        static readonly Vector2[] PosternLane =
        {
            new Vector2(-11.5f, 13.8f), new Vector2(-16f, 19.2f), new Vector2(-18.2f, 23.6f), new Vector2(-26f, 23.6f),
            new Vector2(PosternX, 25.2f), new Vector2(PosternX, 51f), new Vector2(-30.4f, 55f), new Vector2(-30.4f, 61.5f),
        };
        static readonly Vector2[] DominoLane = { new Vector2(QuayX - QuayWidth * 0.5f, 30.4f), new Vector2(22f, 30.4f) };

        static Transform laneRoot;
        static readonly List<Transform> rootBumps = new List<Transform>();
        static readonly List<Transform> laneClear = new List<Transform>();
        static readonly List<KeyValuePair<Transform, Bounds>> smallPieces = new List<KeyValuePair<Transform, Bounds>>();
        static readonly Dictionary<Transform, Bounds> smallBounds = new Dictionary<Transform, Bounds>();
        static readonly List<Transform> rootLights = new List<Transform>();
        static readonly List<Transform> plotClear = new List<Transform>();
        static readonly Dictionary<Transform, bool> clearableCache = new Dictionary<Transform, bool>();
        static readonly Dictionary<Mesh, Vector3[]> meshVerts = new Dictionary<Mesh, Vector3[]>();
        static Renderer[] plotRenderers;
        static int infillSeed, firstNew;

        static void Cohesion(LevelKit kit)
        {
            laneRoot = kit.Group("OldTownLanes", Vector3.zero);
            clearableCache.Clear();
            meshVerts.Clear();
            infillSeed = 640;
            firstNew = int.MaxValue;
            GatherForPlots(kit);
            var setts = PatchworkAssets.Cobble(new Color(0.78f, 0.7f, 0.62f));
            var flags = PatchworkAssets.Cobble(new Color(0.8f, 0.77f, 0.72f));

            // ---- The lanes: 3 cm proud of the grass, so where they tuck under the old streets
            // and the square (5 and 6 cm) they're hidden, and where they meet each other they
            // butt up edge to edge.
            PaveLane(kit, "ChimneyLane", ChimneyLaneWest, ChimneyLaneWidth, setts, null);
            PaveLane(kit, "ChimneyLane", ChimneyLaneEast, ChimneyLaneWidth, setts, null);
            PaveLane(kit, "OldQuay", OldQuay, QuayWidth, flags, null);
            // (Where Tower Walk and Postern Lane run under the square, nothing on the square is
            // moved: only from its edge on.)
            PaveLane(kit, "TowerWalk", TowerWalk, 3.4f, setts, new Vector2(0f, 19.4f));
            PaveLane(kit, "PosternLane", PosternLane, PosternWidth, setts, new Vector2(-12.5f, 15f));
            PaveLane(kit, "DominoLane", DominoLane, 3f, setts, null);

            // ---- The terraces. Fronts line up along the lane; heights change from house to house
            // (no two neighbours the same, so their roofs never lie in one plane). Everything
            // from here on is new, and doesn't count against the next plot.
            firstNew = kit.Root.childCount;
            float westFront = PosternX - PosternWidth * 0.5f - 0.3f, eastFront = PosternX + PosternWidth * 0.5f + 0.4f;
            // Along the west wall, facing east (round the wall tower at z 38).
            var wallA = Terrace(kit, 90f, westFront, 26.4f, new[] { 4.6f, 4.8f }, new[] { 7.2f, 6.4f }, new[] { 6f, 6f }, null);
            var wallB = Terrace(kit, 90f, westFront, 40.4f, new[] { 5f, 4.6f }, new[] { 6.6f, 7.8f }, new[] { 6f, 6f }, null);
            // Across the lane, backing onto the barracks hedge, facing west.
            var postern = Terrace(kit, -90f, eastFront, 27f, new[] { 5f, 4.4f, 5.2f, 4.6f, 5f, 4f }, new[] { 6.8f, 7.6f, 6.2f, 7f, 8f, 6.4f },
                new[] { 6.4f, 6.2f, 6.4f, 6f, 6.4f, 6.2f }, new[] { TownKit.Sign.None, TownKit.Sign.Spool });
            // The north side of Chimney Lane, facing the old terraces across it.
            float chimneyFront = ChimneyLaneZ + ChimneyLaneWidth * 0.5f + 0.2f;
            var chimneyWest = Terrace(kit, 180f, chimneyFront, -33.3f, new[] { 4.8f, 4.6f, 4.8f }, new[] { 6.6f, 7.4f, 6.2f }, new[] { 6f, 6f, 6f },
                new[] { TownKit.Sign.None, TownKit.Sign.Hat });
            var chimneyEast = Terrace(kit, 180f, chimneyFront, 19f, new[] { 4.6f, 4.4f }, new[] { 7f, 6.4f }, new[] { 6f, 6f }, null);
            Physics.SyncTransforms();

            // ---- Lamps along the lanes, at the lane's edge (their arms reach over the lane, or
            // over the water on the quay).
            Vector3[] lamps =
            {
                new Vector3(-30f, 0f, ChimneyLaneZ + 1.8f), new Vector3(-16f, 0f, ChimneyLaneZ - 1.8f), new Vector3(10.5f, 0f, ChimneyLaneZ + 1.8f), new Vector3(22.4f, 0f, ChimneyLaneZ - 1.8f),
                new Vector3(QuayX + 1.1f, 0f, -28f), new Vector3(QuayX + 1.1f, 0f, -16f), new Vector3(QuayX + 1.1f, 0f, 14f), new Vector3(QuayX + 1.1f, 0f, 27f), new Vector3(QuayX + 1.1f, 0f, 50f),
                new Vector3(PosternX - 1.4f, 0f, 31.1f), new Vector3(PosternX - 1.4f, 0f, 38.2f), new Vector3(PosternX - 1.4f, 0f, 45.5f), new Vector3(-23f, 0f, 25f),
                new Vector3(25f, 0f, 29.3f),
            };
            int lit = 0;
            foreach (var p in lamps)
                if (SpotFree(p, 0.35f)) { TownKit.StreetLamp(kit, new Vector3(p.x, 0.03f, p.z)); lit++; }

            // ---- Bunting across the lanes, where there are houses on both sides to hang it from.
            if (wallA[0] && postern[0]) kit.Bunting(new Vector3(westFront - 0.1f, 5.2f, 29.2f), new Vector3(eastFront + 0.1f, 5.2f, 29.6f), OldTownBunting);
            if (wallB[0] && postern[3]) kit.Bunting(new Vector3(westFront - 0.1f, 5.2f, 43f), new Vector3(eastFront + 0.1f, 5.2f, 43.4f), OldTownBunting);
            if (wallB[1] && postern[4]) kit.Bunting(new Vector3(westFront - 0.1f, 5.2f, 48.2f), new Vector3(eastFront + 0.1f, 5.2f, 48.6f), OldTownBunting);
            float southFronts = ChimneyLaneZ - ChimneyLaneWidth * 0.5f - 0.1f;
            if (chimneyWest[1]) kit.Bunting(new Vector3(-26f, 5.2f, southFronts), new Vector3(-26.2f, 5.2f, chimneyFront + 0.1f), OldTownBunting);
            if (chimneyWest[2]) kit.Bunting(new Vector3(-19.6f, 5.2f, southFronts), new Vector3(-19.8f, 5.2f, chimneyFront + 0.1f), OldTownBunting);
            if (chimneyEast[0]) kit.Bunting(new Vector3(22f, 5.2f, southFronts), new Vector3(21.8f, 5.2f, chimneyFront + 0.1f), OldTownBunting);

            // ---- Fingerposts at the junctions (arms: red the old town's lanes, blue across the
            // canal to the Common Quarter, gold to the Wedding Square).
            Fingerpost(kit, new Vector3(QuayX + 1.1f, 0f, -36.4f), new[] { 0f, -90f, 90f }, new[] { SignGold, SignRed, SignBlue });
            Fingerpost(kit, new Vector3(QuayX + 1.1f, 0f, 6.8f), new[] { 90f, -90f, 0f }, new[] { SignBlue, SignGold, SignRed });
            Fingerpost(kit, new Vector3(QuayX + 1.1f, 0f, 43f), new[] { 90f, 180f, 0f }, new[] { SignBlue, SignGold, SignBlue });
            Fingerpost(kit, new Vector3(6.4f, 0f, ChimneyLaneZ + 2.6f), new[] { 0f, -90f, 90f }, new[] { SignGold, SignRed, SignRed });
            Fingerpost(kit, new Vector3(-19.6f, 0f, 26.2f), new[] { -90f, 135f }, new[] { SignRed, SignGold });

            // ---- The quarters on the map.
            var pins = kit.Info.MapPins;
            pins.Add(new MapPin("Old Town", new Vector3(-22f, 0f, 44f), MapPin.Kind.Area));
            pins.Add(new MapPin("Common Quarter", new Vector3(64f, 0f, 66f), MapPin.Kind.Area));
            pins.Add(new MapPin("Old Quay", new Vector3(QuayX, 0f, 20f)));

            int built = HowMany(wallA) + HowMany(wallB) + HowMany(postern) + HowMany(chimneyWest) + HowMany(chimneyEast);
            Debug.Log("[Level1] Old town: " + built + " of 15 new houses built, " + lit + " lamps lit.");
            plotRenderers = null;
            clearableCache.Clear();
            meshVerts.Clear();
            smallPieces.Clear();
            smallBounds.Clear();
            rootBumps.Clear();
            rootLights.Clear();
        }

        static int HowMany(bool[] built)
        {
            int n = 0;
            foreach (bool b in built) if (b) n++;
            return n;
        }

        // A lane: small plain things standing in its way are moved out of it (from clearFrom on,
        // if given, in place of the first point), then the paving, and no grass grows through.
        static void PaveLane(LevelKit kit, string name, Vector2[] path, float width, Material mat, Vector2? clearFrom)
        {
            var clearPath = (Vector2[])path.Clone();
            if (clearFrom.HasValue) clearPath[0] = clearFrom.Value;
            ClearLane(kit, clearPath, width);
            Ribbon(kit, laneRoot, name, path, width, 0.03f, mat);
            for (int i = 0; i < path.Length - 1; i++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(path[i], path[i + 1]) / 2f));
                for (int k = 0; k <= steps; k++)
                {
                    Vector2 p = Vector2.Lerp(path[i], path[i + 1], k / (float)steps);
                    ClearGrass(new Vector3(p.x, 0f, p.y), width * 0.5f);
                }
            }
        }

        static float LaneDistance(Vector2 p, Vector2[] path)
        {
            float best = float.MaxValue;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 a = path[i], ab = path[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        // Small plain things standing on the ground in a lane: a group (a cart, a signpost) goes if
        // its middle is in the lane; a single piece only if all of it is (so nothing is left half
        // there). Only well inside the lane, so nothing on the front of a house beside it is
        // touched (a door, a window box, a step). Flat things (a puddle, petals) can stay: they lie
        // on the lane.
        static void ClearLane(LevelKit kit, Vector2[] path, float width)
        {
            var root = kit.Root;
            float half = width * 0.5f - 0.5f;
            int removed = 0;
            for (int i = 0; i < root.childCount; i++)
            {
                var t = root.GetChild(i);
                if (!t.gameObject.activeSelf || t == laneRoot || t.name == "Solid") continue;
                Bounds b;
                if (!RendererBounds(t, out b)) continue;
                if (b.max.y < 0.25f || b.min.y > 0.25f) continue;
                if (Mathf.Max(b.size.x, b.size.z) > 4.5f || b.size.y > 4.5f) continue;
                bool inLane;
                if (t.childCount > 0) inLane = LaneDistance(new Vector2(b.center.x, b.center.z), path) < half;
                else inLane = LaneDistance(new Vector2(b.min.x, b.min.z), path) < half && LaneDistance(new Vector2(b.max.x, b.min.z), path) < half
                           && LaneDistance(new Vector2(b.min.x, b.max.z), path) < half && LaneDistance(new Vector2(b.max.x, b.max.z), path) < half;
                if (!inLane || !Plain(t)) continue;
                laneClear.Add(t);
            }
            // (Anything leaning on or standing on something that stays, stays too: a lamp's foot
            // under its post, a crate under another crate.)
            DropAttached(laneClear);
            foreach (var t in laneClear)
            {
                Bounds b;
                if (RendererBounds(t, out b)) PutAway(t, b);
                removed++;
            }
            laneClear.Clear();
            if (removed > 0) Debug.Log("[Level1] Moved " + removed + " small things out of the new lanes.");
        }

        // Takes out of the list anything touching a small piece of the level that isn't in the
        // list (so nothing's left with a bit missing), over and over until nothing changes.
        // Returns the first one taken out, if any.
        static Transform DropAttached(List<Transform> list)
        {
            Transform first = null;
            bool changed = true;
            while (changed && list.Count > 0)
            {
                changed = false;
                foreach (var piece in smallPieces)
                {
                    var o = piece.Key;
                    if (o == null || !o.gameObject.activeSelf || list.Contains(o)) continue;
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        Bounds b;
                        if (!smallBounds.TryGetValue(list[i], out b)) continue;
                        b.Expand(0.05f);
                        if (!b.Intersects(piece.Value)) continue;
                        if (first == null) first = list[i];
                        list.RemoveAt(i);
                        changed = true;
                    }
                }
            }
            return first;
        }

        // Hides a piece of the level, with the invisible bump boxes and lamp lights that went
        // with it.
        static void PutAway(Transform t, Bounds b)
        {
            t.gameObject.SetActive(false);
            var near = b;
            near.Expand(0.6f);
            foreach (var s in rootBumps)
                if (s.gameObject.activeSelf && b.Contains(new Vector3(s.position.x, b.center.y, s.position.z))) s.gameObject.SetActive(false);
            foreach (var l in rootLights)
                if (l.gameObject.activeSelf && near.Contains(l.position)) l.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Terraces

        static void GatherForPlots(LevelKit kit)
        {
            Physics.SyncTransforms();
            var root = kit.Root;
            rootBumps.Clear();
            rootLights.Clear();
            smallPieces.Clear();
            smallBounds.Clear();
            for (int i = 0; i < root.childCount; i++)
            {
                var t = root.GetChild(i);
                if (!t.gameObject.activeSelf) continue;
                Bounds b;
                if (RendererBounds(t, out b))
                {
                    if (Mathf.Max(b.size.x, b.size.z) <= 4.5f && b.size.y <= 4.5f && b.size.y >= 0.12f && !GroundPiece(t, b))
                    {
                        smallPieces.Add(new KeyValuePair<Transform, Bounds>(t, b));
                        smallBounds[t] = b;
                    }
                    continue;
                }
                if (t.childCount > 0) continue;
                // An invisible bump box (a "Solid", a lamp post's pole), or a lamp's light.
                if (t.GetComponent<Collider>() != null && Plain(t)) rootBumps.Add(t);
                else if (t.GetComponent<Light>() != null) rootLights.Add(t);
            }
            plotRenderers = root.GetComponentsInChildren<Renderer>();
        }

        // A row of houses side by side along a lane, each only where its plot is clear. front is
        // the line the fronts stand on (an x for houses facing east or west, a z for north or
        // south); from is where the row starts along the lane. Says which houses got built.
        static bool[] Terrace(LevelKit kit, float yaw, float front, float from, float[] widths, float[] heights, float[] depths, TownKit.Sign[] signs)
        {
            var built = new bool[widths.Length];
            bool alongZ = Mathf.Abs(Mathf.Repeat(yaw, 180f) - 90f) < 1f;
            Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float s = from;
            for (int i = 0; i < widths.Length; i++)
            {
                float w = widths[i], d = depths[i], mid = s + w * 0.5f;
                Vector3 at = alongZ ? new Vector3(front - facing.x * d * 0.5f, 0f, mid) : new Vector3(mid, 0f, front - facing.z * d * 0.5f);
                int chimney = i % 3 == 0 ? 1 : (i % 3 == 1 ? -1 : 0);
                var sign = signs != null && i < signs.Length ? signs[i] : TownKit.Sign.None;
                built[i] = InfillHouse(kit, at, yaw, w, heights[i], d, chimney, sign);
                s += w + TerraceGap;
            }
            return built;
        }

        static bool InfillHouse(LevelKit kit, Vector3 at, float yaw, float w, float h, float d, int chimney, TownKit.Sign sign)
        {
            int seed = infillSeed++;
            bool alongZ = Mathf.Abs(Mathf.Repeat(yaw, 180f) - 90f) < 1f;
            float rise = d * 0.45f;
            // The footprint and a little round it (the eaves and the step), up past the roof.
            float sx = (alongZ ? d : w) + 0.7f, sz = (alongZ ? w : d) + 0.7f, sy = h + rise + 1.4f;
            var plot = new Bounds(new Vector3(at.x, 0.02f + sy * 0.5f, at.z), new Vector3(sx, sy, sz));
            string why;
            if (!PlotClear(kit, plot, out why))
            {
                Debug.Log("[Level1] Left the plot at " + at.ToString("F1") + " empty: " + why + " is there.");
                return false;
            }
            foreach (var t in plotClear)
            {
                Bounds b;
                if (RendererBounds(t, out b)) PutAway(t, b);
                else t.gameObject.SetActive(false);
            }
            TownKit.MakeHouse(kit, at, new Vector3(w, h, d), yaw, WallAt(at.x, at.z, seed), RoofAt(at.x, at.z, seed / 3), seed, chimney,
                (seed % 2 == 0 ? 0.22f : -0.22f) * w, sign);
            ClearGrass(at, Mathf.Max(w, d) * 0.7f);
            Take(at, Mathf.Max(w, d) * 0.6f);
            return true;
        }

        // The top-level piece of the level that t belongs to.
        static Transform TopPiece(Transform root, Transform t)
        {
            while (t.parent != null && t.parent != root) t = t.parent;
            return t;
        }

        static bool GroundPiece(Transform top, Bounds b)
        {
            string n = top.name;
            if (n.Contains("Ground") || n.Contains("Grass")) return true;
            return b.size.x > 80f && b.size.z > 80f;
        }

        // Small enough and plain enough to move out of the way: a group goes whole; a single
        // piece only if it's all inside the plot (so nothing's left half there).
        static bool Clearable(Transform top, Bounds plot)
        {
            if (top == null || top == laneRoot) return false;
            Bounds b;
            if (!RendererBounds(top, out b)) return false;
            if (Mathf.Max(b.size.x, b.size.z) > 4.5f || b.size.y > 4.5f) return false;
            if (top.childCount == 0 && !(plot.Contains(new Vector3(b.min.x, plot.center.y, b.min.z)) && plot.Contains(new Vector3(b.max.x, plot.center.y, b.max.z)))) return false;
            bool plain;
            if (!clearableCache.TryGetValue(top, out plain)) { plain = Plain(top); clearableCache[top] = plain; }
            return plain;
        }

        // Is anything solid really inside this big mesh's part of the plot? (A batch of railings
        // or reeds spreads over half the level; only its own pieces count.)
        static bool MeshReaches(Renderer r, Bounds plot)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;   // (smoke, ropes: nothing to bump into)
            Vector3[] v;
            if (!meshVerts.TryGetValue(mf.sharedMesh, out v))
            {
                v = mf.sharedMesh.vertices;
                meshVerts[mf.sharedMesh] = v;
            }
            var m = r.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++)
                if (plot.Contains(m.MultiplyPoint3x4(v[i]))) return true;
            return false;
        }

        // Can a house go here? Small plain things in the way are noted (in plotClear) to be moved;
        // anything else in the way says no, and why names it.
        static bool PlotClear(LevelKit kit, Bounds plot, out string why)
        {
            plotClear.Clear();
            why = null;
            var root = kit.Root;
            foreach (var r in plotRenderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (!b.Intersects(plot)) continue;
                var top = TopPiece(root, r.transform);
                if (top == laneRoot || !top.gameObject.activeSelf || top.GetSiblingIndex() >= firstNew || GroundPiece(top, b)) continue;
                if (b.size.y < 0.12f && b.max.y < 0.25f && Mathf.Max(b.size.x, b.size.z) < 3f) continue;   // a puddle or petals
                if (Mathf.Max(b.size.x, b.size.z) > 12f)
                {
                    if (r.GetComponent<Collider>() != null) continue;   // (the physics check below looks at it properly)
                    if (!MeshReaches(r, plot)) continue;
                    why = top.name;
                    return false;
                }
                if (Clearable(top, plot)) { if (!plotClear.Contains(top)) plotClear.Add(top); continue; }
                why = top.name;
                return false;
            }
            foreach (var c in Physics.OverlapBox(plot.center, plot.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            {
                if (c == null || !c.enabled) continue;
                var top = TopPiece(root, c.transform);
                if (top == root || top == laneRoot || !top.gameObject.activeSelf || top.GetSiblingIndex() >= firstNew) continue;
                var b = c.bounds;
                if (GroundPiece(top, b)) continue;
                if (c.isTrigger && Mathf.Max(b.size.x, b.size.z) > 14f) continue;   // camera zones, story remarks: no room taken up
                if (rootBumps.Contains(top) && Mathf.Max(b.size.x, b.size.z) < 3f)
                {
                    if (!plotClear.Contains(top)) plotClear.Add(top);
                    continue;
                }
                if (plotClear.Contains(top)) continue;
                if (Clearable(top, plot)) { plotClear.Add(top); continue; }
                why = top.name;
                return false;
            }
            // Nothing moved may be holding up (or be held up by) something that stays.
            var dropped = DropAttached(plotClear);
            if (dropped != null)
            {
                why = dropped.name + " (part of something bigger)";
                return false;
            }
            return true;
        }

        // Nothing solid standing here?
        static bool SpotFree(Vector3 p, float r)
        {
            int mask = ~(1 << 2);
            return !Physics.CheckBox(new Vector3(p.x, 1.5f, p.z), new Vector3(r, 1.3f, r), Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- Fingerposts

        // A wooden fingerpost with an arm for each way (a yaw: 0 points north), each painted the
        // colour of where it goes, with a cream band where a name would be lettered.
        static void Fingerpost(LevelKit kit, Vector3 feet, float[] yaws, Color[] cols)
        {
            if (!SpotFree(feet, 0.4f)) return;
            feet.y = 0.03f;
            var g = kit.Group("Fingerpost", feet);
            var wood = PatchworkAssets.Wood(new Color(0.55f, 0.38f, 0.26f));
            var cream = PatchworkAssets.Felt(LevelKit.Palette.Cream);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 1.45f, 0f), new Vector3(0.16f, 1.45f, 0.16f), wood, default(Vector3), g);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.12f, 0.34f), PatchworkAssets.Cobble(TownKit.Stone), default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 2.95f, 0f), Vector3.one * 0.24f, PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.7f), default(Vector3), g);
            for (int i = 0; i < yaws.Length; i++)
            {
                var arm = kit.Group("Arm", feet);
                arm.SetParent(g, false);
                arm.localPosition = new Vector3(0f, 2.5f - i * 0.42f, 0f);
                arm.localRotation = Quaternion.Euler(0f, yaws[i], 0f);
                var paint = PatchworkAssets.Felt(cols[i % cols.Length]);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0f, 0.62f), new Vector3(0.07f, 0.3f, 1.1f), paint, default(Vector3), arm);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0f, 1.17f), new Vector3(0.07f, 0.21f, 0.21f), paint, new Vector3(45f, 0f, 0f), arm);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0f, 0.58f), new Vector3(0.09f, 0.1f, 0.72f), cream, default(Vector3), arm);
            }
            Solid(kit, feet + Vector3.up * 1.45f, new Vector3(0.3f, 2.9f, 0.3f));
            ClearGrass(feet, 0.5f);
        }
    }
}
