using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The Roll of Good Turns: a wooden board in Wedding Square with a pennant for every side
    // quest. When Patch goes back to whoever asked and they thank him, their pennant is pinned up
    // (see Level1SideQuests). With all fifteen up, a little gold crown goes on top of the board.
    public static partial class Level1Builder
    {
        // Pennants by side quest id, and the crown (hidden until earned; Level1Guide shows them).
        internal static readonly Dictionary<string, GameObject> FavourPennants = new Dictionary<string, GameObject>();
        internal static GameObject FavourCrown;

        // The side quests in the order their pennants hang (the same ids as Level1SideQuests).
        internal static readonly string[] FavourIds =
        {
            "knots", "race", "tangle", "bigtop", "scaffold",
            "cellar", "burrow", "maze", "squire", "sails",
            "woodcutter", "lookout", "well", "lilypad", "harvest",
        };

        static void RollOfGoodTurns(LevelKit kit)
        {
            FavourPennants.Clear();
            FavourCrown = null;
            Vector3 feet;
            if (!FindSpot(new Vector3(12f, 0.06f, -13f), 2f, out feet))
            {
                Debug.Log("[Level1] No room in Wedding Square for the Roll of Good Turns.");
                return;
            }
            Vector3 toSquare = -feet;
            toSquare.y = 0f;
            float yaw = toSquare.sqrMagnitude > 0.01f ? Mathf.Atan2(toSquare.x, toSquare.z) * Mathf.Rad2Deg : 180f;
            var g = kit.Group("RollOfGoodTurns", feet);
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = PatchworkAssets.Wood(new Color(0.5f, 0.34f, 0.24f));
            var board = PatchworkAssets.Planks(new Color(0.78f, 0.6f, 0.42f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Deco(PrimitiveType.Cube, new Vector3(s * 1.75f, 1.45f, 0f), new Vector3(0.18f, 2.9f, 0.18f), wood, default(Vector3), g);
                kit.Deco(PrimitiveType.Sphere, new Vector3(s * 1.75f, 2.98f, 0f), Vector3.one * 0.22f, gold, default(Vector3), g);
            }
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(3.3f, 1.9f, 0.1f), board, default(Vector3), g);
            // A little shingled roof to keep the rain off, and a red title strip.
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 2.86f, -0.12f), new Vector3(3.8f, 0.08f, 0.6f), PatchworkAssets.Felt(new Color(0.6f, 0.28f, 0.25f)), new Vector3(-14f, 0f, 0f), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 2.5f, 0.07f), new Vector3(2.6f, 0.26f, 0.03f), PatchworkAssets.Felt(new Color(0.82f, 0.3f, 0.3f)), default(Vector3), g);
            kit.Deco(PrimitiveType.Cube, new Vector3(0f, 2.5f, 0.09f), new Vector3(2f, 0.06f, 0.01f), PatchworkAssets.Felt(LevelKit.Palette.Cream), default(Vector3), g);
            // Fifteen pennants in three rows, each pinned on with a gold tack. Up when earned.
            Color[] cols = { new Color(0.82f, 0.3f, 0.3f), new Color(0.95f, 0.75f, 0.3f), new Color(0.3f, 0.45f, 0.72f) };
            for (int i = 0; i < FavourIds.Length; i++)
            {
                int row = i / 5, col = i % 5;
                var p = kit.Group("Pennant", feet);
                p.SetParent(g, false);
                p.localPosition = new Vector3(-1.24f + col * 0.62f, 2.12f - row * 0.52f, 0.08f);
                p.localRotation = Quaternion.identity;
                var cloth = PatchworkAssets.Felt(cols[(i + row) % cols.Length]);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.36f, 0.14f, 0.02f), cloth, default(Vector3), p);
                kit.Deco(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(0.18f, 0.18f, 0.02f), cloth, new Vector3(0f, 0f, 45f), p);
                kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0.02f), Vector3.one * 0.06f, gold, default(Vector3), p);
                p.gameObject.SetActive(false);
                FavourPennants[FavourIds[i]] = p.gameObject;
            }
            var crown = kit.Group("FavourCrown", feet);
            crown.SetParent(g, false);
            crown.localPosition = new Vector3(0f, 3.15f, -0.05f);
            crown.localRotation = Quaternion.identity;
            kit.Deco(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.08f, 0.5f), gold, default(Vector3), crown);
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * Mathf.PI * 2f;
                kit.Deco(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.2f, 0.16f, Mathf.Sin(a) * 0.2f), Vector3.one * 0.1f, gold, default(Vector3), crown);
            }
            kit.Deco(PrimitiveType.Sphere, new Vector3(0f, 0.08f, -0.24f), Vector3.one * 0.09f, PatchworkAssets.Glow(new Color(0.9f, 0.2f, 0.3f), 0.8f), default(Vector3), crown);
            crown.gameObject.SetActive(false);
            FavourCrown = crown.gameObject;
            Solid(kit, feet + Vector3.up * 1.45f, new Vector3(3.8f, 2.9f, 0.4f), yaw);
            kit.Hint(feet + g.rotation * new Vector3(0f, 1.5f, 2.2f), new Vector3(4f, 3f, 3f), "The Roll of Good Turns",
                "A pennant for every good turn done in Toybox Town. Help somebody, then go back and tell them: they'll pin yours up.");
            kit.Info.MapPins.Add(new MapPin("Roll of Good Turns", feet));
        }
    }
}
