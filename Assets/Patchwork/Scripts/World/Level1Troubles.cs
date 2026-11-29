using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The Barony's troubles (BaronyDoings), put where the Barony was built (Level1Barony), and
    // the bits of barony life that are there to play with:
    //   - A hayrick fire in Furrowfield's wheat (Water puts it out; Wind fans it up).
    //   - The hens out all over Patchwork Farm (chase them home, or shoo them from further off
    //     with a gust, a squirt or a lash).
    //   - The windmill becalmed (Wind puffs the sails round).
    //   - The smithy's forge gone cold (Wind works it like a bellows; Water makes it worse).
    //   - The pigs' wallow dried up (Water makes mud).
    //   - The washing blown off the line onto the rooftops and hedges round Weftmere (gather it
    //     up; knock down any that's out of reach).
    //   - Warm air rising over the smithy chimney and the charcoal mound: Wind Form rides it up,
    //     with a ring of bubbles at the top and the whole Barony below to glide across.
    //   - The ox-cart can be ridden: hop up on the back and it carries you along the King's Road.
    public static partial class Level1Builder
    {
        static int Troubles(LevelKit kit)
        {
            var doings = kit.Root.gameObject.AddComponent<BaronyDoings>();
            int n = 0;

            // ---- A hayrick fire.
            if (HayAt.HasValue)
            {
                var fire = Trouble<HayFire>(kit, "HayFire", HayAt.Value);
                var flames = kit.Group("Flames", HayAt.Value + Vector3.up * 2.3f);
                flames.SetParent(fire.transform, true);
                Color[] flame = { new Color(1f, 0.45f, 0.12f), new Color(1f, 0.7f, 0.2f), new Color(1f, 0.85f, 0.4f) };
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 51f * Mathf.Deg2Rad, r = i == 0 ? 0f : 0.75f;
                    float s = i == 0 ? 1.3f : 0.75f;
                    kit.Deco(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * r, i == 0 ? 0.5f : 0.1f + (i % 3) * 0.2f, Mathf.Sin(a) * r), new Vector3(s, s * 1.5f, s),
                        PatchworkAssets.Glow(flame[i % 3], 1.8f), default(Vector3), flames);
                }
                var light = new GameObject("FireGlow").AddComponent<Light>();
                light.transform.SetParent(fire.transform, false);
                light.transform.position = HayAt.Value + Vector3.up * 3f;
                light.type = LightType.Point;
                light.color = new Color(1f, 0.55f, 0.25f);
                light.range = 9f;
                light.shadows = LightShadows.None;
                light.enabled = false;
                fire.Flames = flames;
                fire.Glow = light;
                flames.gameObject.SetActive(false);
                Describe(fire, "hayfire", "A hayrick on fire", "Furrowfield",
                    "Fire! A spark's caught the haystack in Furrowfield!", "Water Form can put it out.",
                    "Fire's out! Farmer Furrow's hay is saved.",
                    "Farmer Furrow put the haystack fire out with his buckets.");
                doings.All.Add(fire);
                n++;
            }

            // ---- The hens are out.
            if (PenAt.HasValue && PenHens != null)
            {
                var flock = Trouble<LooseHens>(kit, "Hens", PenAt.Value);
                flock.PenHens = PenHens.gameObject;
                Color[] cols = { new Color(0.95f, 0.92f, 0.85f), new Color(0.75f, 0.5f, 0.3f), new Color(0.3f, 0.28f, 0.3f) };
                var hens = new LooseHen[6];
                for (int i = 0; i < hens.Length; i++)
                {
                    var h = Hen(kit, PenAt.Value, cols[i % 3]);
                    h.SetParent(flock.transform, true);
                    hens[i] = h.gameObject.AddComponent<LooseHen>();
                    h.gameObject.SetActive(false);
                }
                flock.Hens = hens;
                Describe(flock, "hens", "The hens are out", "Patchwork Farm",
                    "The hens are out! They're all over Patchwork Farm!", "Catch up with them to shoo them home. A gust or a squirt reaches further.",
                    "Every hen home! Goodwife Honeycomb's ever so grateful.",
                    "Goodwife Honeycomb rounded up the hens herself.");
                doings.All.Add(flock);
                n++;
            }

            // ---- The windmill's becalmed.
            if (WindmillSails != null)
            {
                var mill = Trouble<Becalmed>(kit, "Becalmed", WindmillAt);
                mill.Sails = WindmillSails;
                mill.Hub = WindmillSails.transform;
                Describe(mill, "mill", "The windmill's becalmed", "the windmill by the King's Road",
                    "The windmill's stopped! Not a breath of wind to turn the sails.", "Wind Form could puff them round.",
                    "The sails are turning again, and the miller's grinding the wedding flour!",
                    "The breeze came back, and the windmill's turning again.");
                doings.All.Add(mill);
                n++;
            }

            // ---- The forge has gone cold.
            if (ForgeAt.HasValue && ForgeCoals != null)
            {
                var forge = Trouble<ColdForge>(kit, "ColdForge", ForgeAt.Value);
                var cold = kit.Deco(PrimitiveType.Cube, ForgeCoals.transform.position, ForgeCoals.transform.lossyScale, PatchworkAssets.Felt(new Color(0.22f, 0.2f, 0.2f)));
                cold.rotation = ForgeCoals.transform.rotation;
                cold.SetParent(forge.transform, true);
                cold.gameObject.SetActive(false);
                forge.HotCoals = ForgeCoals;
                forge.ColdCoals = cold.gameObject;
                forge.ForgeLight = ForgeLight;
                forge.Hammer = ForgeHammer;
                Describe(forge, "forge", "The forge has gone cold", "Gate Hamlet's smithy",
                    "Smith Ironsides' forge has gone cold, and his bellows are torn!", "Wind Form could blow on the coals.",
                    "The forge is roaring again! Clang, clang!",
                    "Smith Ironsides patched his bellows and got the forge going again.");
                doings.All.Add(forge);
                n++;
            }

            // ---- The pigs' wallow.
            if (StyAt.HasValue && StyMud != null)
            {
                var sty = Trouble<PigWallow>(kit, "PigWallow", StyAt.Value);
                sty.Mud = StyMud;
                sty.Pigs = StyPigs.ToArray();
                Describe(sty, "pigs", "The pigs' wallow's dried up", "Patchwork Farm's pigsty",
                    "The pigs' wallow has dried up in the sun, and they're squealing about it!", "A good splash from Water Form would make mud.",
                    "Lovely mud! The pigs have flopped in it, happy as anything.",
                    "A cloud went over and rained on the sty. The pigs are happy again.");
                doings.All.Add(sty);
                n++;
            }

            // ---- The washing's blown away.
            if (WashAt.HasValue && WashLine != null)
            {
                var wash = Trouble<BlownWashing>(kit, "Washing", WashAt.Value);
                wash.OnTheLine = WashLine.gameObject;
                var pieces = new WashingPiece[5];
                for (int i = 0; i < pieces.Length; i++)
                {
                    var go = new GameObject("BlownSheet");
                    go.transform.SetParent(wash.transform, false);
                    go.transform.position = WashAt.Value + Vector3.up * 1.9f;
                    var piece = go.AddComponent<WashingPiece>();
                    piece.Size = new Vector3(1.8f, 2f, 1.8f);
                    kit.Deco(PrimitiveType.Cube, Vector3.zero, new Vector3(0.9f, 0.8f, 0.03f), PatchworkAssets.Felt(Cloths[i % Cloths.Length]), default(Vector3), go.transform);
                    kit.Deco(PrimitiveType.Cube, new Vector3(0f, 0.38f, 0f), new Vector3(0.92f, 0.06f, 0.05f), PatchworkAssets.Felt(LevelKit.Palette.Rose), default(Vector3), go.transform);
                    go.SetActive(false);
                    pieces[i] = piece;
                }
                wash.Pieces = pieces;
                wash.Perches = PerchesRound(WashAt.Value, 5f, 15f, 10);
                Describe(wash, "washing", "The washing's blown away", "Weftmere",
                    "A gust's taken Mother Sudsworth's washing off the line, all over Weftmere!", "Gather up the sheets, and knock down any stuck up high.",
                    "Every sheet back on the line! Mother Sudsworth says you're a treasure.",
                    "Mother Sudsworth found her washing herself, muttering.");
                doings.All.Add(wash);
                n++;
            }

            // ---- Warm air over the smithy and the charcoal mound, for Wind to ride.
            if (SmithyChimney.HasValue) { Thermal(kit, SmithyChimney.Value, 0f, 16f); n++; }
            if (CharcoalAt.HasValue) { Thermal(kit, CharcoalAt.Value, 0.6f, 14f); n++; }

            // ---- The ox-cart: something to stand on, that carries you along.
            if (OxCart != null)
            {
                Bumper.Add(OxCart, new Vector3(1.6f, 1.5f, 2.4f), new Vector3(0f, 0.75f, -0.4f));
                OxCart.gameObject.AddComponent<Carrier>();
                n++;
            }
            Debug.Log("[Level1] Troubles round the Barony: " + doings.All.Count + " kinds.");
            return n;
        }

        static T Trouble<T>(LevelKit kit, string name, Vector3 at) where T : Doing
        {
            var go = new GameObject("Trouble_" + name);
            go.transform.SetParent(kit.Root, false);
            go.transform.position = at;
            return go.AddComponent<T>();
        }

        static void Describe(Doing d, string id, string title, string place, string announce, string advice, string thanks, string lapse)
        {
            d.Id = id;
            d.Title = title;
            d.Place = place;
            d.Announce = announce;
            d.Advice = advice;
            d.Thanks = thanks;
            d.LapseText = lapse;
        }

        // Tops of things round a spot (a roof, a hedge, a stack of crates) where blown washing can
        // land: 1 to 4.5 m up, and flat enough to sit on.
        static Vector3[] PerchesRound(Vector3 c, float r0, float r1, int max)
        {
            var found = new List<Vector3>();
            for (int ring = 0; ring < 4 && found.Count < max; ring++)
            {
                float r = Mathf.Lerp(r0, r1, ring / 3f);
                for (int k = 0; k < 18 && found.Count < max; k++)
                {
                    float a = (k + ring * 0.5f) / 18f * Mathf.PI * 2f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 9f, Mathf.Sin(a) * r);
                    RaycastHit hit;
                    if (!Physics.Raycast(p, Vector3.down, out hit, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    if (hit.point.y < 1f || hit.point.y > 4.5f || hit.normal.y < 0.6f) continue;
                    Vector3 at = hit.point + Vector3.up * 0.6f;
                    bool close = false;
                    foreach (var f in found) if ((f - at).sqrMagnitude < 9f) close = true;
                    if (!close) found.Add(at);
                }
            }
            // Not enough rooftops: hedge-top height in the open, so a good jump still gets them.
            for (int k = 0; found.Count < 5; k++)
            {
                float a = k * 2.4f;
                found.Add(c + new Vector3(Mathf.Cos(a) * (6f + k), 1.9f, Mathf.Sin(a) * (6f + k)));
            }
            return found.ToArray();
        }

        // A column of warm air rising off something hot: white ribbons going up (the same sign as
        // every updraft in the Toybox), and a ring of bubbles at the top.
        static void Thermal(LevelKit kit, Vector3 feet, float baseY, float height)
        {
            Vector3 bottom = new Vector3(feet.x, feet.y + baseY, feet.z);
            var up = kit.Volume<WindUpdraft>(bottom + Vector3.up * height * 0.5f, new Vector3(2.8f, height, 2.8f), "Thermal");
            up.LiftSpeed = 6f;
            var ribbon = PatchworkAssets.Glow(new Color(1f, 0.93f, 0.85f), 0.35f);
            var ribbons = new Transform[8];
            for (int i = 0; i < ribbons.Length; i++)
                ribbons[i] = kit.Deco(PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.9f, 0.03f), ribbon, default(Vector3), up.transform);
            up.SetupRibbons(ribbons, height);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                ScoreBubbles.Place(kit, bottom + new Vector3(Mathf.Cos(a) * 2.2f, height + 1.2f, Mathf.Sin(a) * 2.2f), 25);
            }
            kit.Hint(bottom + Vector3.up * 1.5f, new Vector3(5f, 3f, 5f), "Warm air",
                "Hot air rises off the fire here. Wind Form can ride it right up, and glide off across the Barony.", HintTheme.Wind);
        }
    }
}
