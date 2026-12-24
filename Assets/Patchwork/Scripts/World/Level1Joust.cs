using UnityEngine;

namespace Patchwork
{
    // Everything for the joust at the Lists (the game itself is JoustGame): two horses in their
    // colours, three rivals to sit on the far one, the lances, a crowd in the stand, and the
    // spot to stand on to ride.
    public static partial class Level1Builder
    {
        static void Joust(LevelKit kit, Vector3 c, ToyNpc bodkin, ToyNpc thimble)
        {
            var root = kit.Group("Joust", c);
            var game = root.gameObject.AddComponent<JoustGame>();
            game.Centre = c;
            game.Mine = YarnHorse.Build(kit, c + new Vector3(-23.5f, 0.04f, -1.3f), new Color(0.97f, 0.9f, 0.76f), new Color(0.95f, 0.55f, 0.28f), 90f, true);
            game.Theirs = YarnHorse.Build(kit, c + new Vector3(22f, 0.04f, 1.3f), new Color(0.5f, 0.42f, 0.45f), new Color(0.3f, 0.45f, 0.72f), 270f, true);
            Trappings(kit, game.Mine.Body, new Color(0.95f, 0.55f, 0.28f));
            Trappings(kit, game.Theirs.Body, KnightBlue);

            // The rivals, each a toy knight sat in the far saddle (only one shows at a time).
            string[] names = { "Squire Bodkin", "Dame Bobbin", "Sir Thimble" };
            Color[] coat = { new Color(0.36f, 0.5f, 0.78f), new Color(0.62f, 0.42f, 0.8f), KnightRed };
            for (int i = 0; i < names.Length; i++)
            {
                var toy = Toy(kit, c + new Vector3(22f, 0f, 1.3f), 270f, ToyNpc.Kind.TinSoldier, names[i], coat[i], new Color(0.95f, 0.92f, 0.85f), ToyNpc.Instrument.None, 1f, coat[i], false);
                var k = toy.transform;
                k.name = "Rider_" + names[i];
                // Just the figure: it's sat on a horse, so it mustn't turn to look at Patch or get in the way.
                Object.DestroyImmediate(k.GetComponent<AudioSource>());
                Object.DestroyImmediate(k.GetComponent<CapsuleCollider>());
                Object.DestroyImmediate(toy);
                k.SetParent(game.Theirs.Body, false);
                k.localPosition = new Vector3(0f, 0.86f, -0.05f);
                k.localRotation = Quaternion.identity;
                k.gameObject.SetActive(i == 1);
                game.Knights.Add(k);
            }
            game.Standing.Add(bodkin);
            game.Standing.Add(null);
            game.Standing.Add(thimble);

            // Their shield, on the barrier side.
            var shield = new GameObject("RiderShield").transform;
            shield.SetParent(game.Theirs.Body, false);
            shield.localPosition = new Vector3(-0.28f, 1.85f, 0.5f);
            shield.localRotation = Quaternion.Euler(0f, -18f, 0f);
            var cream = PatchworkAssets.Felt(new Color(0.98f, 0.94f, 0.86f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.86f, 0.04f, 0.86f), cream, new Vector3(90f, 0f, 0f), shield);
            kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.03f), new Vector3(0.56f, 0.03f, 0.56f), PatchworkAssets.Felt(KnightBlue), new Vector3(90f, 0f, 0f), shield);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0f, 0.06f), new Vector3(0.24f, 0.24f, 0.1f), gold, default(Vector3), shield);
            game.Shield = shield;

            game.Lance = JoustLance(kit, root, new Color(0.95f, 0.55f, 0.28f), out game.LanceEnd);
            game.TheirLance = JoustLance(kit, root, KnightBlue, out game.TheirLanceEnd);

            // Stand beside the pale horse to ride.
            Vector3 stand = c + new Vector3(-22.6f, 0f, -3.1f);
            var spot = kit.Volume<UseSpot>(stand + Vector3.up * 1.1f, new Vector3(3.6f, 2.2f, 2.4f), "JoustSpot");
            spot.Label = "Joust!";
            spot.PromptPoint = c + new Vector3(-23f, 3.2f, -1.6f);
            game.Spot = spot;
            // A mounting block with a carrot on it, so it's plain where to stand.
            kit.Deco(PrimitiveType.Cylinder, stand + new Vector3(0f, 0.035f, 0f), new Vector3(2f, 0.012f, 2f), PatchworkAssets.Felt(new Color(0.95f, 0.55f, 0.28f)), default(Vector3));
            kit.Deco(PrimitiveType.Cylinder, stand + new Vector3(0f, 0.045f, 0f), new Vector3(1.6f, 0.012f, 1.6f), cream, default(Vector3));
            kit.Hint(stand + new Vector3(0f, 1.5f, -0.4f), new Vector3(5f, 4f, 3f), "The Joust",
                "Stand by the pale horse and press {Ability} to ride! Spur on in time with the hoofbeats, and keep your lance on their shield.");

            LanceRack(kit, root, new Vector3(-25.6f, 0f, -5.7f));

            // The crowd in the stand: little felt toys who hop and wave when a lance breaks.
            Color[] felt = { new Color(0.95f, 0.72f, 0.4f), new Color(0.62f, 0.78f, 0.95f), new Color(0.98f, 0.65f, 0.72f), new Color(0.72f, 0.85f, 0.55f), new Color(0.8f, 0.68f, 0.92f), new Color(0.97f, 0.9f, 0.75f) };
            int n = 0;
            for (int tier = 0; tier < 3; tier++)
                for (int k = 0; k < 6; k++, n++)
                {
                    float x = -10.6f + k * 3.3f + (tier % 2) * 1.2f + Mathf.Sin(n * 2.3f) * 0.4f;
                    if (tier == 2 && Mathf.Abs(x + 2f) < 1.4f) continue;   // (the herald's place)
                    game.Fans.Add(Fan(kit, root, new Vector3(x, 0.5f * (tier + 1), 8.6f + tier * 1.1f), felt[(n * 5 + tier) % felt.Length], n));
                }
        }

        // A skirt of cloth over the horse's back and chest, with a scalloped hem.
        static void Trappings(LevelKit kit, Transform body, Color col)
        {
            var cloth = PatchworkAssets.Felt(col);
            var trim = PatchworkAssets.Felt(new Color(0.99f, 0.95f, 0.86f));
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 0.44f, 1.02f, 0f), new Vector3(0.035f, 0.62f, 1.5f), cloth, new Vector3(0f, 0f, s * 5f), body);
                for (int k = 0; k < 5; k++)
                    kit.Deco(PrimitiveType.Cylinder, new Vector3(s * 0.465f, 0.72f, -0.6f + k * 0.3f), new Vector3(0.3f, 0.02f, 0.3f), k % 2 == 0 ? trim : cloth, new Vector3(0f, 0f, 90f), body);
            }
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.12f, 0.72f), new Vector3(0.88f, 0.8f, 0.36f), cloth, default(Vector3), body);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 1.1f, 0.89f), new Vector3(0.24f, 0.24f, 0.06f), trim, default(Vector3), body);
        }

        // A striped lance pointing along +z, held at its origin. The far half breaks off.
        static Transform JoustLance(LevelKit kit, Transform root, Color col, out Transform end)
        {
            var lance = new GameObject("Lance").transform;
            lance.SetParent(root, false);
            var paint = PatchworkAssets.Felt(col);
            var white = PatchworkAssets.Felt(new Color(0.99f, 0.96f, 0.9f));
            end = new GameObject("LanceEnd").transform;
            end.SetParent(lance, false);
            for (int k = 0; k < 9; k++)
            {
                float z = -0.6f + k * 0.38f, thick = Mathf.Lerp(0.15f, 0.08f, k / 8f);
                kit.Deco(PrimitiveType.Cylinder, new Vector3(0f, 0f, z), new Vector3(thick, 0.192f, thick), k % 2 == 0 ? paint : white, new Vector3(90f, 0f, 0f), k >= 5 ? end : lance);
            }
            // The guard over the hand, and a little crown on the tip.
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0f, 0.2f), new Vector3(0.36f, 0.36f, 0.22f), PatchworkAssets.Plain(new Color(0.78f, 0.8f, 0.86f), 0.8f), default(Vector3), lance);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0f, 2.65f), Vector3.one * 0.15f, PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f), default(Vector3), end);
            return lance;
        }

        // Spare lances leaning in a rack.
        static void LanceRack(LevelKit kit, Transform root, Vector3 at)
        {
            var wood = PatchworkAssets.Wood(TownKit.DarkWood);
            for (int s = -1; s <= 1; s += 2)
                kit.Deco(PrimitiveType.Cube, at + new Vector3(s * 0.9f, 0.7f, 0f), new Vector3(0.12f, 1.4f, 0.12f), wood, default(Vector3), root);
            kit.Deco(PrimitiveType.Cube, at + new Vector3(0f, 1.3f, 0f), new Vector3(2f, 0.1f, 0.16f), wood, default(Vector3), root);
            Color[] cols = { KnightRed, new Color(0.95f, 0.75f, 0.3f), KnightBlue, new Color(0.62f, 0.42f, 0.8f) };
            for (int k = 0; k < 4; k++)
            {
                Transform end;
                var l = JoustLance(kit, root, cols[k], out end);
                l.localPosition = at + new Vector3(-0.66f + k * 0.44f, 0.62f, 0.32f);
                l.localRotation = Quaternion.LookRotation(new Vector3(0f, 1f, -0.24f), Vector3.right);
            }
        }

        // One of the crowd: a round felt body, a head with ears or a hat, and now and then a flag.
        static Transform Fan(LevelKit kit, Transform root, Vector3 at, Color col, int n)
        {
            var g = new GameObject("Fan").transform;
            g.SetParent(root, false);
            g.localPosition = at;
            g.localRotation = Quaternion.Euler(0f, 180f, 0f);
            float big = 0.9f + (n % 4) * 0.1f;
            g.localScale = Vector3.one * big;
            var felt = PatchworkAssets.Knit(col);
            var dark = PatchworkAssets.Plain(new Color(0.1f, 0.08f, 0.1f), 0.7f);
            var shirt = PatchworkAssets.Felt(n % 2 == 0 ? new Color(0.95f, 0.55f, 0.28f) : KnightBlue);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0f), new Vector3(0.56f, 0.64f, 0.5f), shirt, default(Vector3), g);
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.8f, 0f), new Vector3(0.5f, 0.46f, 0.46f), felt, default(Vector3), g);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Sphere, new Vector3(s * 0.1f, 0.84f, 0.21f), Vector3.one * 0.07f, dark, default(Vector3), g);
                if (n % 3 == 0) kit.Deco(PrimitiveType.Capsule, new Vector3(s * 0.12f, 1.14f, 0f), new Vector3(0.11f, 0.18f, 0.08f), felt, new Vector3(0f, 0f, s * -10f), g);
                else kit.Deco(PrimitiveType.Sphere, new Vector3(s * 0.2f, 0.98f, 0f), new Vector3(0.18f, 0.18f, 0.1f), felt, default(Vector3), g);
                kit.Deco(PrimitiveType.Capsule, new Vector3(s * 0.3f, 0.44f, 0.08f), new Vector3(0.13f, 0.16f, 0.13f), felt, new Vector3(0f, 0f, s * 50f), g);
            }
            if (n % 3 == 1)
            {
                kit.Deco(PrimitiveType.Cylinder, new Vector3(0.42f, 0.86f, 0.1f), new Vector3(0.035f, 0.4f, 0.035f), PatchworkAssets.Wood(TownKit.DarkWood), default(Vector3), g);
                kit.Deco(PrimitiveType.Cube, new Vector3(0.6f, 1.12f, 0.1f), new Vector3(0.36f, 0.24f, 0.02f), shirt, default(Vector3), g);
            }
            return g;
        }
    }
}
