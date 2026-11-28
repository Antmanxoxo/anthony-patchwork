using UnityEngine;

namespace Patchwork
{
    // Each world dresses its collectibles to suit it. Golden buttons and Heartstrings are the
    // same everywhere (Heartstrings get a little something of the world's own); the rest change:
    //   - points: score bubbles on the Pod, coins in Toybox Town (copper pennies, silver groats,
    //     gold crowns), pearls in the Oceanic Museum (white, pink and golden)
    //   - the secret in each world: glass marbles on the Pod, crown jewels in Toybox Town,
    //     messages in bottles in the museum
    //   - threads stay threads, but come wound on a bobbin with a pennant in Toybox Town and
    //     round a little scallop shell in the museum
    // PatchworkGame.Init picks the theme for the level before it's built.
    public enum PointsLook { Bubbles, Coins, Pearls }
    public enum SecretLook { Marble, Jewel, Bottle }
    public enum ThreadLook { Spool, Bobbin, Shell }
    public enum HeartLook { Plain, Crowned, Pearled }

    public class CollectibleTheme
    {
        public PointsLook Points;
        public SecretLook Secret;
        public ThreadLook Threads;
        public HeartLook Heart;
        public string SecretName;      // "Secret Marble"
        public string SecretPlural;    // "Secret Marbles"
        public string SecretSummary;   // for the quest log
        public string SecretAppeared;  // the toast when a hidden one shows itself
        public Color[] PointTints;     // small, big, gold

        // The sound of picking one up.
        public SfxId PointSound { get { return Points == PointsLook.Coins ? SfxId.CoinClink : Points == PointsLook.Pearls ? SfxId.PearlPlink : SfxId.ScoreBubble; } }

        public static readonly CollectibleTheme Classic = new CollectibleTheme
        {
            Points = PointsLook.Bubbles,
            Secret = SecretLook.Marble,
            Threads = ThreadLook.Spool,
            Heart = HeartLook.Plain,
            SecretName = "Secret Marble",
            SecretPlural = "Secret Marbles",
            SecretSummary = "Glass marbles hidden in the places people don't usually look.",
            SecretAppeared = "A secret marble appeared!",
            PointTints = new[] { new Color(0.6f, 0.85f, 1f), new Color(1f, 0.62f, 0.78f), new Color(1f, 0.82f, 0.3f) },
        };

        public static readonly CollectibleTheme Toybox = new CollectibleTheme
        {
            Points = PointsLook.Coins,
            Secret = SecretLook.Jewel,
            Threads = ThreadLook.Bobbin,
            Heart = HeartLook.Crowned,
            SecretName = "Crown Jewel",
            SecretPlural = "Crown Jewels",
            SecretSummary = "Jewels from the town's old crown, scattered when the Fray came, hidden where nobody thinks to look.",
            SecretAppeared = "A crown jewel appeared!",
            PointTints = new[] { new Color(0.88f, 0.55f, 0.32f), new Color(0.86f, 0.89f, 0.95f), new Color(1f, 0.82f, 0.3f) },
        };

        public static readonly CollectibleTheme Museum = new CollectibleTheme
        {
            Points = PointsLook.Pearls,
            Secret = SecretLook.Bottle,
            Threads = ThreadLook.Shell,
            Heart = HeartLook.Pearled,
            SecretName = "Message in a Bottle",
            SecretPlural = "Bottled Messages",
            SecretSummary = "Bottles washed in from the sea, each with a rolled-up note inside, tucked away round the museum.",
            SecretAppeared = "A message in a bottle appeared!",
            PointTints = new[] { new Color(0.96f, 0.95f, 0.92f), new Color(1f, 0.76f, 0.84f), new Color(1f, 0.84f, 0.45f) },
        };

        // The theme the level being played uses.
        public static CollectibleTheme Current = Classic;

        public static CollectibleTheme For(LevelId level)
        {
            return level == LevelId.Level1 ? Toybox : level == LevelId.Level2 ? Museum : Classic;
        }

        public static void Use(LevelId level) { Current = For(level); }

        // The tint for a points pickup worth this much (10 small, 50 big, 100 gold).
        public Color PointTint(int value)
        {
            return value >= 100 ? PointTints[2] : value >= 50 ? PointTints[1] : PointTints[0];
        }

        public static void ResetStatics() { Current = Classic; }

        // The flat icon for this world's secret, for the HUD, the quest log and the map.
        public void DrawSecretIcon(Vector2 c, float d, float spin)
        {
            switch (Secret)
            {
                case SecretLook.Jewel:
                {
                    // A cut gem in a gold setting.
                    UIKit.Circle(c, d * 0.98f, new Color(1f, 0.82f, 0.32f));
                    UIKit.Circle(c, d * 0.84f, new Color(0.98f, 0.92f, 0.7f));
                    float g = d * 0.6f;
                    float tilt = Mathf.Sin(spin * 2f) * 6f;
                    UIKit.IconTransformed(new Rect(c.x - g * 0.5f, c.y - g * 0.5f, g, g), Texture2D.whiteTexture, new Color(0.85f, 0.2f, 0.35f), 45f + tilt, 1f);
                    UIKit.IconTransformed(new Rect(c.x - g * 0.32f, c.y - g * 0.38f, g * 0.64f, g * 0.64f), Texture2D.whiteTexture, new Color(1f, 0.45f, 0.55f), 45f + tilt, 1f);
                    UIKit.IconTransformed(new Rect(c.x - g * 0.14f, c.y - g * 0.3f, g * 0.28f, g * 0.28f), Texture2D.whiteTexture, new Color(1f, 0.85f, 0.88f), 45f + tilt, 1f);
                    UIKit.Circle(c + new Vector2(-d * 0.16f, -d * 0.18f), d * 0.12f, new Color(1f, 1f, 1f, 0.9f));
                    break;
                }
                case SecretLook.Bottle:
                {
                    // A green glass bottle, corked, with a rolled note inside.
                    float w = d * 0.5f, h = d * 0.6f;
                    var body = new Rect(c.x - w * 0.5f, c.y - h * 0.3f, w, h);
                    UIKit.Fill(body, new Color(0.55f, 0.82f, 0.72f), w * 0.3f);
                    UIKit.Fill(new Rect(c.x - w * 0.17f, body.y - d * 0.2f, w * 0.34f, d * 0.24f), new Color(0.55f, 0.82f, 0.72f), w * 0.08f);
                    UIKit.Fill(new Rect(c.x - w * 0.15f, body.y - d * 0.3f, w * 0.3f, d * 0.12f), new Color(0.72f, 0.52f, 0.34f), w * 0.05f);
                    float roll = Mathf.Sin(spin * 2f) * d * 0.02f;
                    UIKit.Fill(new Rect(c.x - w * 0.2f + roll, body.y + h * 0.18f, w * 0.4f, h * 0.6f), new Color(0.98f, 0.94f, 0.82f), w * 0.1f);
                    UIKit.Fill(new Rect(c.x - w * 0.22f + roll, body.y + h * 0.44f, w * 0.44f, h * 0.08f), new Color(0.9f, 0.35f, 0.4f));
                    UIKit.Fill(new Rect(body.x + w * 0.12f, body.y + h * 0.12f, w * 0.12f, h * 0.5f), new Color(1f, 1f, 1f, 0.6f), w * 0.06f);
                    break;
                }
                default:
                {
                    // A glass marble with a swirl.
                    UIKit.Circle(c, d, new Color(0.75f, 0.88f, 1f));
                    UIKit.Circle(c + new Vector2(Mathf.Cos(spin * 3f) * d * 0.12f, Mathf.Sin(spin * 3f) * d * 0.12f), d * 0.55f, new Color(1f, 0.55f, 0.7f, 0.9f));
                    UIKit.Circle(c - new Vector2(Mathf.Cos(spin * 3f) * d * 0.14f, Mathf.Sin(spin * 3f) * d * 0.14f), d * 0.35f, new Color(0.45f, 0.8f, 1f, 0.9f));
                    UIKit.Circle(c + new Vector2(-d * 0.2f, -d * 0.22f), d * 0.2f, new Color(1f, 1f, 1f, 0.85f));
                    UIKit.CircleOutline(c, d, new Color(1f, 1f, 1f, 0.7f), 3f);
                    break;
                }
            }
        }
    }
}
