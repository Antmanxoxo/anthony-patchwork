using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The bigger toybox's new ground:
    //   Landing Meadow (south-east) - your Pod lands here; a stepping-stone path and a trail of
    //                                 bubbles lead north to the bridge into town
    //   The Bouncy Castle (north)    - an inflatable castle: the whole floor bounces; bounce up
    //                                 the corner towers to the keep for the crown
    //   Tilting Rings (east)         - ride a tall updraft up as Wind and glide through eight
    //                                 felt hoops against the clock
    public static partial class Level1Builder
    {
        // ---------------------------------------------------------------- Landing Meadow

        static void LandingMeadow(LevelKit kit)
        {
            var pod = LandedPod.Build(kit, PodLanding, 0f);
            ClearGrass(PodLanding, 11f);
            kit.AddCheckpoint(SpawnPoint, 0f);
            // Walk back up to the hatch to fly home.
            var home = kit.Volume<UseSpot>(pod.DoorStep + new Vector3(0f, 0.4f, 0.4f), new Vector3(2.8f, 3f, 2.4f), "PodHome");
            home.Label = "Head back to the Pod";
            home.PromptPoint = pod.DoorStep + Vector3.up * 2.6f;
            home.Used = p =>
            {
                var g = p.Game;
                g.Ask("Head back to the Pod?", "Fly home to your Pod. Everything you've found is saved.", () =>
                {
                    Sfx.Play(SfxId.PodRocket, 0.7f);
                    g.CameraRig.Kick(0.3f);
                    Haptics.Pulse(0.25f, 0.15f, 0.5f);
                    g.LoadScene(HubBuilder.SceneName);
                });
            };
            kit.Hint(SpawnPoint + new Vector3(0f, 1.5f, 2f), new Vector3(8f, 4f, 6f), "Landing Meadow",
                "The Pod came down with a bit of a bump! That's Toybox Town up the road. Follow the King's Road over the river to the Toybox Gate. Walk back up to the hatch any time to fly home.");

            // Patch hops out of the Pod's door when you arrive.
            var go = new GameObject("PodArrival");
            go.transform.SetParent(kit.Root, false);
            var arrive = go.AddComponent<PodLaunch>();
            arrive.Inside = pod.Inside;
            arrive.Mouth = pod.DoorStep;
            arrive.Land = SpawnPoint;
            arrive.Apex = 0.9f;
            arrive.Duration = 0.85f;
            arrive.Door = pod.Door;
            arrive.Gentle = true;
            arrive.CameraFrom = SpawnPoint + new Vector3(-6f, 3.4f, 7f);
            arrive.CameraAt = PodLanding + new Vector3(0f, 2.2f, 0f);

            // A few stepping stones from the Pod to the start of the King's Road (and a trail of
            // bubbles up the road itself, see Approach).
            var stones = new[] { PatchworkAssets.Felt(new Color(0.98f, 0.93f, 0.85f)), PatchworkAssets.Felt(new Color(0.98f, 0.75f, 0.8f)), PatchworkAssets.Felt(new Color(0.85f, 0.9f, 1f)) };
            for (int i = 0; i < 3; i++)
            {
                var p = SpawnPoint + new Vector3(Mathf.Sin(i * 1.3f) * 0.6f, 0f, -1.2f - i * 2.2f);
                kit.Deco(PrimitiveType.Cylinder, p + Vector3.up * 0.02f, new Vector3(1.5f, 0.02f, 1.2f), stones[i % stones.Length], new Vector3(0f, i * 37f, 0f));
            }
            {
                var road = RoadIn;
                float run = 0f, next = 6f;
                for (int i = 1; i < road.Length; i++)
                {
                    run += Vector2.Distance(road[i - 1], road[i]);
                    if (run < next || run > 70f) continue;
                    next = run + 5.5f;
                    ScoreBubbles.Place(kit, new Vector3(road[i].x, 1.2f, road[i].y), 10);
                }
            }

            // A welcome arch of flowers where the road starts, and meadow flowers all round.
            {
                // (Over the road where it sets off west from the meadow.)
                var road = RoadIn;
                Vector2 a = road[2], b = road[4], d = (b - a).normalized;
                TownKit.FlowerArch(kit, new Vector3(a.x, 0f, a.y), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 5.6f);
            }
            var rng = new System.Random(21);
            for (int i = 0; i < 70; i++)
            {
                Vector3 p = PodLanding + new Vector3(((float)rng.NextDouble() - 0.5f) * 40f, 0f, ((float)rng.NextDouble() - 0.5f) * 22f);
                if ((p - PodLanding).sqrMagnitude < 13f * 13f) continue;
                if (p.x > PodLanding.x + 8f && p.x < PodLanding.x + 32f && Mathf.Abs(p.z - PodLanding.z) < 3f) continue;   // the skid trench
                float t;
                if (PathDistance(new Vector2(p.x, p.z), RoadIn, out t) < 4f) continue;   // keep the road clear
                if (Mathf.Abs(p.x) > Half - 1.5f || Mathf.Abs(p.z) > Half - 1.5f || RiverEdgeDistance(p) < 1.5f) continue;
                kit.Flower(p, FlowerColors[i % FlowerColors.Length]);
            }
            for (int i = 0; i < 6; i++)
                kit.YarnTree(PodLanding + new Vector3(-22f + i * 7f + (i % 2) * 3f, 0f, -8.5f + (i % 2) * 1.2f), 5f + (i % 3), FlowerColors[i % FlowerColors.Length]);
            // A picnic blanket with a basket, for the view up the road.
            Vector3 picnic = SpawnPoint + new Vector3(7.5f, 0f, 4.5f);
            kit.Deco(PrimitiveType.Cube, picnic + new Vector3(0f, 0.02f, 0f), new Vector3(4f, 0.02f, 3f), PatchworkAssets.Print(PatchworkAssets.PrintKind.Gingham, new Color(0.99f, 0.96f, 0.9f), new Color(0.9f, 0.3f, 0.35f)), new Vector3(0f, 15f, 0f));
            kit.Deco(PrimitiveType.Cube, picnic + new Vector3(0.5f, 0.35f, -0.2f), new Vector3(1f, 0.6f, 0.7f), PatchworkAssets.Wood(new Color(0.8f, 0.6f, 0.4f)), new Vector3(0f, 15f, 0f));
        }

        // ---------------------------------------------------------------- The Bouncy Castle

        static void BouncyCastle(LevelKit kit)
        {
            Vector3 c = new Vector3(20f, 0f, 102f);
            Color pink = new Color(1f, 0.55f, 0.72f), yellow = new Color(1f, 0.85f, 0.35f), blue = new Color(0.4f, 0.7f, 1f), cream = new Color(0.99f, 0.96f, 0.9f);
            var baseMat = PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, pink, cream);
            var puff = PatchworkAssets.Plain(yellow, 0.6f);
            var tower = PatchworkAssets.Print(PatchworkAssets.PrintKind.Polka, blue, cream);
            // The inflatable base and its two puffy steps.
            kit.Block(c + Vector3.up * 0.6f, new Vector3(18f, 1.2f, 14f), Color.white, "CastleBase", baseMat);
            kit.Block(c + new Vector3(0f, 0.2f, -7.6f), new Vector3(6f, 0.4f, 1.2f), Color.white, "CastleStep", PatchworkAssets.Plain(yellow, 0.6f));
            kit.Block(c + new Vector3(0f, 0.6f, -7.2f), new Vector3(6f, 0.4f, 0.5f), Color.white, "CastleStep", PatchworkAssets.Plain(yellow, 0.6f));
            // The whole floor bounces.
            var floor = kit.Volume<BouncePad>(c + new Vector3(0f, 1.6f, -0.5f), new Vector3(14.5f, 0.8f, 11f), "CastleFloor");
            floor.LaunchSpeed = 12f;
            // Puffy walls round three sides.
            for (int s = -1; s <= 1; s += 2)
            {
                var w = kit.Deco(PrimitiveType.Capsule, c + new Vector3(s * 8.6f, 1.8f, 0f), new Vector3(1.2f, 6.4f, 1.2f), puff, new Vector3(90f, 0f, 0f));
                w.name = "PuffWall";
                kit.Block(c + new Vector3(s * 8.6f, 1.8f, 0f), new Vector3(1f, 1.2f, 12.8f), Color.white, "PuffWallSolid").GetComponent<Renderer>().enabled = false;
            }
            kit.Deco(PrimitiveType.Capsule, c + new Vector3(0f, 1.8f, 6.6f), new Vector3(1.2f, 8.4f, 1.2f), puff, new Vector3(0f, 0f, 90f));
            kit.Block(c + new Vector3(0f, 1.8f, 6.6f), new Vector3(16.8f, 1.2f, 1f), Color.white, "PuffWallSolid").GetComponent<Renderer>().enabled = false;

            // Four corner towers with bouncy tops, and the tall keep at the back.
            Vector3[] corners = { new Vector3(-7f, 0f, -5f), new Vector3(7f, 0f, -5f), new Vector3(-7f, 0f, 5f), new Vector3(7f, 0f, 5f) };
            foreach (var k in corners)
            {
                Vector3 b = c + k;
                kit.Block(b + Vector3.up * 1.8f, new Vector3(2.6f, 3.6f, 2.6f), Color.white, "CastleTower").GetComponent<Renderer>().enabled = false;
                kit.Deco(PrimitiveType.Cylinder, b + Vector3.up * 1.8f, new Vector3(3f, 1.8f, 3f), tower);
                for (int m = 0; m < 6; m++)
                {
                    float a = m * Mathf.PI / 3f;
                    kit.Deco(PrimitiveType.Sphere, b + new Vector3(Mathf.Cos(a) * 1.3f, 3.75f, Mathf.Sin(a) * 1.3f), Vector3.one * 0.7f, puff);
                }
                var top = kit.Volume<BouncePad>(b + Vector3.up * 4.1f, new Vector3(2.2f, 0.8f, 2.2f), "TowerBounce");
                top.LaunchSpeed = 17f;
                kit.Deco(PrimitiveType.Cylinder, b + Vector3.up * 3.62f, new Vector3(2.2f, 0.04f, 2.2f), PatchworkAssets.Plain(pink, 0.5f));
            }
            Vector3 keep = c + new Vector3(0f, 0f, 3.2f);
            kit.Block(keep + Vector3.up * 4.25f, new Vector3(3.2f, 8.5f, 3.2f), Color.white, "Keep").GetComponent<Renderer>().enabled = false;
            kit.Deco(PrimitiveType.Cylinder, keep + Vector3.up * 4.25f, new Vector3(3.8f, 4.25f, 3.8f), PatchworkAssets.Print(PatchworkAssets.PrintKind.Zigzag, pink, yellow));
            for (int m = 0; m < 8; m++)
            {
                float a = m * Mathf.PI / 4f;
                kit.Deco(PrimitiveType.Sphere, keep + new Vector3(Mathf.Cos(a) * 1.7f, 8.7f, Mathf.Sin(a) * 1.7f), Vector3.one * 0.8f, puff);
            }
            kit.Deco(PrimitiveType.Cylinder, keep + Vector3.up * 10f, new Vector3(0.12f, 1.4f, 0.12f), PatchworkAssets.Plain(yellow, 0.7f));
            var flag = kit.Group("CastleFlag", keep + Vector3.up * 11f);
            kit.Deco(PrimitiveType.Cube, new Vector3(0.7f, 0f, 0f), new Vector3(1.4f, 0.7f, 0.04f), PatchworkAssets.Print(PatchworkAssets.PrintKind.Stars, blue, yellow), default(Vector3), flag);
            flag.gameObject.AddComponent<FlagWave>();
            // The crown on top of the keep.
            var crown = kit.Group("CastleCrown", keep + Vector3.up * 9.3f);
            var gold = PatchworkAssets.Glow(new Color(1f, 0.82f, 0.3f), 0.25f);
            kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.9f, 0.14f, 0.9f), gold, default(Vector3), crown);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                kit.Deco(PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * 0.4f, 0.24f, Mathf.Cos(a) * 0.4f), new Vector3(0.18f, 0.34f, 0.18f), gold, default(Vector3), crown);
            }
            var spin = crown.gameObject.AddComponent<Spinner>();
            spin.Speed = 60f;
            spin.BobHeight = 0.12f;
            var top2 = kit.Volume<TouchZone>(keep + Vector3.up * 9.6f, new Vector3(3f, 2f, 3f), "KeepTop");
            top2.Entered = player =>
            {
                if (Merits.Has(Merits.Id.KingOfTheCastle)) return;
                Merits.Earn(Merits.Id.KingOfTheCastle);
                ScoreKeeper.Bonus(1000, keep + Vector3.up * 10f);
                FxBurst.Spawn(FxBurst.Kind.Scraps, keep + Vector3.up * 10f, yellow);
                Sfx.Play(SfxId.PrizeFanfare, 0.6f);
                if (player.Game != null) player.Game.ShowToast("King of the Castle!");
            };
            kit.ThreadLine(c + new Vector3(-4f, 4.5f, -2f), c + new Vector3(4f, 4.5f, -2f), 5);
            kit.Hint(c + new Vector3(0f, 1.5f, -10f), new Vector3(8f, 3f, 4f), "The Tumbling Castle",
                "The whole floor bounces! Bounce onto a corner tower, then bounce from there to the top of the keep.");
            kit.AddCameraZone(c + new Vector3(0f, 6f, 0f), new Vector3(22f, 14f, 18f), 3f, 6f);
        }

        // ---------------------------------------------------------------- Tilting Rings (Sky Hoops)

        // A tall spool tower with a big updraft on the east side. Step on its button, float up
        // as Wind and glide down through eight felt hoops before the clock runs out.
        static void SkyHoops(LevelKit kit)
        {
            Vector3 towerFeet = new Vector3(103f, 0f, -20f);
            Color[] threads = { new Color(1f, 0.55f, 0.72f), new Color(1f, 0.85f, 0.35f), new Color(0.4f, 0.7f, 1f) };
            kit.SpoolTower(towerFeet + new Vector3(4.5f, 0f, 0f), 14f, threads);
            kit.Updraft(towerFeet, 22f, LevelKit.UpdraftStyle.Vent);
            var game = kit.Volume<SkyHoopChallenge>(towerFeet + new Vector3(-3.5f, 1f, -1f), new Vector3(1.8f, 2f, 1.8f), "SkyHoops");
            game.Title = "Tilting Rings";
            game.Duration = 50f;
            var btnRoot = kit.Group("SkyHoopsButton", towerFeet + new Vector3(-3.5f, 0f, -1f));
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(1.6f, 0.06f, 1.6f), PatchworkAssets.Felt(new Color(0.99f, 0.95f, 0.88f)), default(Vector3), btnRoot);
            game.Button = kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(1.1f, 0.12f, 1.1f), PatchworkAssets.Plain(new Color(0.4f, 0.7f, 1f), 0.7f), default(Vector3), btnRoot);

            // Eight hoops gliding north, gently descending. Nobody can glide that far in one go,
            // so there are two rest clouds along the way, each with a puff of steam to ride back
            // up: drop onto one, float up again and carry on.
            float[] heights = { 19f, 17f, 15f, 18f, 16f, 14f, 17f, 15f };
            for (int i = 0; i < 8; i++)
            {
                float z = -8f + i * 9f;
                Vector3 p = new Vector3(103f + Mathf.Sin(i * 0.9f) * 6f, heights[i], z);
                var hoop = SkyHoop.Create(kit, p, threads[i % threads.Length], game);
                game.Hoops.Add(hoop);
            }
            foreach (int after in new[] { 2, 5 })
            {
                float z = -8f + (after + 0.5f) * 9f;
                float x = 103f + (Mathf.Sin(after * 0.9f) + Mathf.Sin((after + 1) * 0.9f)) * 3f;
                Vector3 c = new Vector3(x, heights[after] - 4f, z);
                QuestCloud(kit, c, 3.2f);
                kit.Updraft(c, heights[after + 1] - c.y + 4f, LevelKit.UpdraftStyle.Steam);
            }
            kit.Hint(towerFeet + new Vector3(-3.5f, 1.5f, -3.5f), new Vector3(5f, 3f, 3f), "Tilting Rings",
                "A knight's game, played in the sky. Step on the button, then float up the updraft as Wind and glide through all eight rings before time runs out! Too low? Land on a rest cloud and ride its steam back up. Tap {Ability} for a gust if you're dropping too fast.", HintTheme.Wind);
        }
    }

    // The Tilting Rings race: glide through every hoop before the clock runs out.
    public class SkyHoopChallenge : TimedChallenge
    {
        public readonly List<SkyHoop> Hoops = new List<SkyHoop>();

        protected override void OnBegin()
        {
            Total = Hoops.Count;
            foreach (var h in Hoops) h.Lit = false;
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast("Up the updraft as Wind, then glide through the hoops!");
        }

        protected override void OnEnd(bool won)
        {
            if (!won) { foreach (var h in Hoops) h.Lit = false; return; }
            Merits.Earn(Merits.Id.SkyGlider);
            ScoreKeeper.Bonus(1500, transform.position + Vector3.up * 2f);
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast("Every hoop! What a glide!");
        }

        public void Through(SkyHoop h)
        {
            if (Running != this || h.Lit) return;
            h.Lit = true;
            Sfx.PlayPitched(SfxId.Chime, 0.6f, 1f + Got * 0.08f);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, h.transform.position, new Color(1f, 0.9f, 0.5f));
            ScoreKeeper.Bonus(100, h.transform.position);
            Count();
        }
    }

    // One felt hoop hanging in the sky. Glows gold once you've flown through it.
    public class SkyHoop : PlayerVolume
    {
        public SkyHoopChallenge Game;
        readonly List<Renderer> beads = new List<Renderer>();
        Material off, on;
        bool lit;
        public bool Lit
        {
            get { return lit; }
            set { lit = value; foreach (var r in beads) r.sharedMaterial = lit ? on : off; }
        }

        public static SkyHoop Create(LevelKit kit, Vector3 pos, Color col, SkyHoopChallenge game)
        {
            var h = kit.Volume<SkyHoop>(pos, new Vector3(3.6f, 3.6f, 1.6f), "SkyHoop");
            h.Game = game;
            // (A tilting ring: dull iron until you pass through, then gold.)
            h.off = PatchworkAssets.Plain(Color.Lerp(new Color(0.35f, 0.34f, 0.4f), col, 0.25f), 0.6f);
            h.on = PatchworkAssets.Glow(new Color(1f, 0.85f, 0.35f), 1.2f);
            for (int k = 0; k < 18; k++)
            {
                float a = k * Mathf.PI * 2f / 18f;
                var b = kit.Deco(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.62f, h.off, default(Vector3), h.transform);
                b.localPosition = new Vector3(Mathf.Cos(a) * 2.1f, Mathf.Sin(a) * 2.1f, 0f);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                h.beads.Add(b.GetComponent<Renderer>());
            }
            // Two ribbons in the ring's colour, streaming from the bottom.
            var ribbon = PatchworkAssets.Felt(col);
            for (int s = -1; s <= 1; s += 2)
            {
                var rb = kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.35f, -2.9f, 0f), new Vector3(0.22f, 1.5f, 0.03f), ribbon, new Vector3(0f, 0f, s * 8f), h.transform);
                rb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var bob = h.gameObject.AddComponent<Spinner>();
            bob.Speed = 0f;
            bob.BobHeight = 0.25f;
            bob.BobSpeed = 0.8f;
            return h;
        }

        protected override void OnPlayerEnter(PatchworkPlayer player) { if (Game != null) Game.Through(this); }
    }
}
