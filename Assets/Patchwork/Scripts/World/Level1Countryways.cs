using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The country round Toybox Town, joined up the way the town is: every place out there is on
    // a way to somewhere, and every way says where it goes.
    //   - Two kinds of way, as in real country. Lanes (earth tracks with grassy verges, like the
    //     King's Road and the gate tracks) carry you between the gates and the farmland. Footpaths
    //     (stepping stones, mossy in the woods) wander through the wilder land.
    //   - New lanes: the East Lane, outside the east wall from the Pod's meadow path past the
    //     Tilting Rings to the East Gate, and on north past the Wildflower Meadow to the farm.
    //   - New footpaths:
    //       west of the ravine  from the clothesline crossing round the foot of Spindle Hill to
    //                           the Woodcutters' Camp and the old watchtower; north from there to
    //                           Toadstool Dell; south down the ravine's edge into Whispering Wood
    //                           and across to the camp; and along the ravine's edge from the Dell
    //                           past the button stones and the tape-measure bridge
    //       the South Bank      from the orchard down behind the Lists, then along the river's
    //                           south bank past the Weft Mill and round the windmill to the Pod
    //       the Ford Path       from the North Gate track through the orchard, over the Weft Ford
    //                           and round the north fields to the farm
    //   - Fingerposts where the ways meet, each arm painted the colour of where it goes, the same
    //     language as in town: red for town, green for the woods, pink for the hill country and
    //     the Dell, wheat for the fields and the farm, teal for the river and the South Bank, and
    //     cream for the Pod.
    //   - Every stretch of country named on the map.
    // Footpaths and lanes are drawn on before anything out in the country is put down, so trees,
    // fields, critters and corners all keep off them (see Outskirts, NewLand and Fields).
    public static partial class Level1Builder
    {
        static readonly Color WayTown = new Color(0.82f, 0.3f, 0.3f), WayWoods = new Color(0.33f, 0.52f, 0.32f), WayHill = new Color(0.95f, 0.55f, 0.72f),
                              WayFields = new Color(0.93f, 0.8f, 0.42f), WayRiver = new Color(0.3f, 0.62f, 0.66f), WayPod = new Color(0.97f, 0.95f, 0.9f);

        // Footpaths (laid in stepping stones by Trails, with the older trails).
        static readonly Vector3[][] Footpaths =
        {
            // From the clothesline crossing, round the south foot of Spindle Hill to the
            // Woodcutters' Camp and the watchtower.
            new[] { new Vector3(-54f, 0f, 1.5f), new Vector3(-66f, 0f, 3f), new Vector3(-80f, 0f, 4f), new Vector3(-92f, 0f, 10f), new Vector3(-101f, 0f, 22f), new Vector3(-112f, 0f, 28f), new Vector3(-127.5f, 0f, 39.5f) },
            // North from there, well west of the hill and the rocking horse, to Toadstool Dell.
            new[] { new Vector3(-101f, 0f, 22f), new Vector3(-104f, 0f, 44f), new Vector3(-100f, 0f, 62f), new Vector3(-88f, 0f, 70f), new Vector3(-80f, 0f, 80f), new Vector3(-68f, 0f, 92f) },
            // South from the crossing along the ravine's edge into Whispering Wood.
            new[] { new Vector3(-54f, 0f, 1.5f), new Vector3(-53.5f, 0f, -12f), new Vector3(-53f, 0f, -28f) },
            // From the camp in the wood north to the hill path.
            new[] { new Vector3(-96f, 0f, -14f), new Vector3(-103f, 0f, 2f), new Vector3(-101f, 0f, 22f) },
            // Along the ravine's edge from the Dell, past the button stones and the tape-measure
            // bridge, to the north foot of the hill.
            new[] { new Vector3(-60f, 0f, 95f), new Vector3(-52.3f, 0f, 85f), new Vector3(-52.3f, 0f, 62f), new Vector3(-56.5f, 0f, 58f) },
            // The South Bank: the orchard, down behind the Lists' stand, along the river past the
            // Weft Mill and round behind the windmill to the Pod's meadow.
            new[] { new Vector3(0f, 0f, -97.5f), new Vector3(-1f, 0f, -110f), new Vector3(-2f, 0f, -121f), new Vector3(16f, 0f, -121.5f), new Vector3(36f, 0f, -124f),
                    new Vector3(38f, 0f, -138f), new Vector3(46f, 0f, -142f), new Vector3(62f, 0f, -141f), new Vector3(71f, 0f, -141.5f) },
            // The Ford Path: the North Gate track, through the orchard, over the Weft Ford and round
            // the north fields to the farm.
            new[] { new Vector3(12.5f, 0f, 138f), new Vector3(28f, 0f, 142f), new Vector3(40f, 0f, 146f), new Vector3(47f, 0f, 133f), new Vector3(60f, 0f, 128f),
                    new Vector3(76f, 0f, 117f), new Vector3(88f, 0f, 113f) },
        };

        // Lanes (earth tracks, built with the gate tracks; their ends run onto the East Gate's
        // track, in the same earth, so they join without a seam).
        static readonly Vector2[][] CountryLanes =
        {
            // The East Lane, south half: off the King's Road just outside the Toybox Gate, round
            // under the wall, east of the Tilting Rings, to the East Gate's track.
            new[] { new Vector2(67f, -81.5f), new Vector2(73f, -74f), new Vector2(81.5f, -66f), new Vector2(90f, -58f), new Vector2(96.5f, -51f), new Vector2(103f, -40f), new Vector2(110f, -28f), new Vector2(112.5f, -12f), new Vector2(110.5f, 1f), new Vector2(107.5f, 10.5f) },
            // North half: from the end of the East Gate's track past the meadow to the farm.
            new[] { new Vector2(110.6f, 17.5f), new Vector2(110.5f, 32f), new Vector2(107f, 50f), new Vector2(103.5f, 68f), new Vector2(102f, 84f) },
        };

        // The lanes as lines on the ground, so Outskirts keeps things off them.
        static IEnumerable<Vector3[]> CountryLaneLines()
        {
            foreach (var lane in CountryLanes)
            {
                var s = Smooth(lane, 3);
                var line = new Vector3[s.Length];
                for (int i = 0; i < s.Length; i++) line[i] = new Vector3(s[i].x, 0f, s[i].y);
                yield return line;
            }
        }

        static void Countryways(LevelKit kit)
        {
            // ---- Fingerposts where the ways meet.
            Fingerpost(kit, new Vector3(-56.5f, 0f, 4f), new[] { 90f, -83f, 180f }, new[] { WayTown, WayHill, WayWoods });
            Fingerpost(kit, new Vector3(-104f, 0f, 20f), new[] { 0f, 143f, -61f, 186f }, new[] { WayHill, WayTown, WayWoods, WayWoods });
            Fingerpost(kit, new Vector3(-54.6f, 0f, 64.5f), new[] { 90f, 0f, 190f }, new[] { WayTown, WayHill, WayHill });
            Fingerpost(kit, new Vector3(2.5f, 0f, -100f), new[] { 0f, -90f, 90f, 180f }, new[] { WayTown, WayWoods, WayPod, WayRiver });
            Fingerpost(kit, new Vector3(33.5f, 0f, -126.5f), new[] { 172f, -83f }, new[] { WayPod, WayTown });
            Fingerpost(kit, new Vector3(98f, 0f, -55.5f), new[] { 31f, -131f }, new[] { WayFields, WayTown });
            Fingerpost(kit, new Vector3(16.8f, 0f, 134.5f), new[] { 75f, -160f }, new[] { WayRiver, WayTown });
            Fingerpost(kit, new Vector3(86.5f, 0f, 110.5f), new[] { 150f, -58f }, new[] { WayFields, WayRiver });

            // ---- The Roll of Good Turns, in Wedding Square (see Level1Favours).
            RollOfGoodTurns(kit);

            // ---- Every stretch of the country named.
            var pins = kit.Info.MapPins;
            pins.Add(new MapPin("Westwood", new Vector3(-128f, 0f, 5f), MapPin.Kind.Area));
            pins.Add(new MapPin("Furrowfield", new Vector3(134f, 0f, -45f), MapPin.Kind.Area));
            pins.Add(new MapPin("The Baron's Demesne", new Vector3(2f, 0f, 134f), MapPin.Kind.Area));
            pins.Add(new MapPin("Weftmere", new Vector3(40f, 0f, -143f), MapPin.Kind.Area));
            pins.Add(new MapPin("East Lane", new Vector3(111f, 0f, -24f)));
        }
    }
}
