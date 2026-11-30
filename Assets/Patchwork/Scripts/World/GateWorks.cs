using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Toybox Town's gates. While the Fray is about, the watch has barred them: the portcullis is
    // down on the Toybox Gate, the doors of every other gate and postern are shut, the West
    // Gate's drawbridge is up and the water gates' grilles are down. They open (all at once, with
    // a great deal of creaking) once the Gatewarden lets Patch in as a wedding guest (GateQuest),
    // or once he's somehow got in anyway.
    public static class GateLock
    {
        public const string Key = "L1_gate_open";
        public static bool Open { get { return GameState.IsHintSeen(Key); } }

        public static void Unlock()
        {
            if (Open) return;
            GameState.SetHintSeen(Key);
            GameState.Save();
        }
    }

    // One gate's moving parts: door leaves that swing in, a portcullis or grille that rises, a
    // drawbridge that comes down, and the invisible blockers that stand in the way while it's
    // shut. Gates inside the town (not lockable) stand open from the start.
    public class GateWorks : MonoBehaviour
    {
        public Transform[] Leaves = new Transform[0];
        public float[] OpenYaw = new float[0];
        public Transform Grille;
        public float GrilleRise = 4f;
        public Transform Bridge;
        public float BridgeUpAngle = -86f;
        public Collider[] Blockers = new Collider[0];
        public bool Lockable = true;
        public float Duration = 3.2f;

        Vector3 grilleDown;
        float t = -1f;
        bool opened;

        void Start()
        {
            if (Grille != null) grilleDown = Grille.localPosition;
            opened = !Lockable || GateLock.Open;
            Apply(opened ? 1f : 0f);
        }

        void Update()
        {
            if (t >= 0f)
            {
                t += Time.deltaTime / Duration;
                Apply(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                if (t >= 1f) t = -1f;
                return;
            }
            if (opened || !GateLock.Open) return;
            opened = true;
            t = 0f;
            Sfx.PlayNear(SfxId.GateRumble, transform.position, 0.7f, 70f);
            Sfx.PlayNear(SfxId.Lever, transform.position, 0.5f, 40f);
        }

        void Apply(float k)
        {
            for (int i = 0; i < Leaves.Length; i++)
                if (Leaves[i] != null) Leaves[i].localRotation = Quaternion.Euler(0f, (i < OpenYaw.Length ? OpenYaw[i] : 0f) * k, 0f);
            if (Grille != null) Grille.localPosition = grilleDown + Vector3.up * GrilleRise * k;
            if (Bridge != null) Bridge.localRotation = Quaternion.Euler(BridgeUpAngle * (1f - k), 0f, 0f);
            foreach (var b in Blockers) if (b != null) b.enabled = k < 0.98f;
        }
    }

    // One of Dame Bobbin's lost ribbons: blown up onto something by the Fray. Touch it to take
    // it; a strike or a gust that reaches it knocks it down to the ground.
    public class RibbonPickup : PlayerVolume
    {
        public int Index;
        Vector3 from, to;
        float t = 1f, flap;

        public static string KeyFor(int i) { return "L1_gate_ribbon_" + i; }
        public bool Taken { get { return GameState.IsHintSeen(KeyFor(Index)); } }

        void Start() { if (Taken) gameObject.SetActive(false); }

        public void KnockDown()
        {
            if (t < 1f) return;
            RaycastHit hit;
            Vector3 p = transform.position;
            Vector3 beside = p + new Vector3(Random.Range(-1.6f, 1.6f), 0f, Random.Range(-1.6f, 1.6f));
            float y = 0.6f;
            if (Physics.Raycast(beside + Vector3.up * 0.5f, Vector3.down, out hit, 12f, ~0, QueryTriggerInteraction.Ignore)) y = hit.point.y + 0.6f;
            if (p.y < y + 0.4f) return;
            from = p;
            to = new Vector3(beside.x, y, beside.z);
            t = 0f;
            FxBurst.Spawn(FxBurst.Kind.Threads, p, new Color(1f, 0.6f, 0.75f));
        }

        void Update()
        {
            flap += Time.deltaTime;
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.7f);
                Vector3 p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                p.y += Mathf.Sin(t * Mathf.PI) * 0.4f;
                transform.position = p;
            }
            transform.rotation = Quaternion.Euler(Mathf.Sin(flap * 2.1f) * 15f, flap * 40f, Mathf.Sin(flap * 1.6f) * 10f);
        }

        protected override void OnPlayerEnter(PatchworkPlayer player)
        {
            if (Taken) return;
            GameState.SetHintSeen(KeyFor(Index));
            Sfx.Play(SfxId.Collect, 0.55f);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, transform.position, new Color(1f, 0.7f, 0.8f));
            gameObject.SetActive(false);
            int have = GateQuest.RibbonsFound();
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast(have >= GateQuest.RibbonCount ? "That's all three of Dame Bobbin's ribbons! Take them back to her on the market green." : "One of Dame Bobbin's ribbons! (" + have + " of " + GateQuest.RibbonCount + ")");
            GameState.Save();
        }
    }

    // Lets the ribbons hear Patch's strikes and gusts.
    public class RibbonKnock : FormChore
    {
        public RibbonPickup Ribbon;

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (Ribbon != null && Ribbon.gameObject.activeInHierarchy && Reaches(form, move, at, aim, Ribbon.transform.position, 1f)) Ribbon.KnockDown();
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (Ribbon != null && Ribbon.gameObject.activeInHierarchy && GustReaches(at, dir, Ribbon.transform.position, 1f)) Ribbon.KnockDown();
        }
    }

    // The way into town: the Gatewarden won't lift the portcullis for just anybody on a wedding
    // day with the Fray about. Wedding guests wear a favour; Dame Bobbin on Gate Hamlet's market
    // green stitches them, but the Fray blew her ribbons all over the hamlet. Find three, take
    // them to her, show the Gatewarden your favour, and every gate in town swings open.
    public class GateQuest : MonoBehaviour
    {
        public static GateQuest Instance { get; private set; }
        public const int RibbonCount = 3;
        const string TalkedKey = "L1_gate_talked", FavourKey = "L1_gate_favour", DameKey = "L1_gate_dame";

        public ToyNpc Warden, Dame;
        public RibbonPickup[] Ribbons = new RibbonPickup[0];
        float check;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public static int RibbonsFound()
        {
            int n = 0;
            for (int i = 0; i < RibbonCount; i++) if (GameState.IsHintSeen(RibbonPickup.KeyFor(i))) n++;
            return n;
        }

        static bool Talked { get { return GameState.IsHintSeen(TalkedKey); } }
        static bool Favour { get { return GameState.IsHintSeen(FavourKey); } }
        static bool MetDame { get { return GameState.IsHintSeen(DameKey); } }

        void Start()
        {
            // A game already under way (from before the gates were barred) isn't shut out.
            if (!GateLock.Open && (Level1Director.BandCount() > 0 || Level1Director.GiftCount() > 0 || GameState.IsLevelComplete(Level1Builder.SceneName)))
                GateLock.Unlock();
            if (Warden != null)
            {
                Warden.Lines = WardenLines;
                Warden.TalkEnded = () =>
                {
                    if (GateLock.Open) return;
                    if (Favour) LetIn(false);
                    else GameState.SetHintSeen(TalkedKey);
                };
                Warden.HasNews = () => !GateLock.Open && (!Talked || Favour);
                Warden.Bark = () => GateLock.Open ? "Welcome, guest! Mind the confetti." : Favour ? "Is that a wedding favour? Come here, come here!" : "Halt! The gates are barred. Wedding guests only.";
            }
            if (Dame != null)
            {
                Dame.Lines = DameLines;
                Dame.TalkEnded = () =>
                {
                    GameState.SetHintSeen(DameKey);
                    if (!Favour && RibbonsFound() >= RibbonCount)
                    {
                        GameState.SetHintSeen(FavourKey);
                        GameState.Save();
                        Sfx.Play(SfxId.Collect, 0.6f);
                        Sfx.PlayPitched(SfxId.Chime, 0.4f, 1.3f);
                        var game = PatchworkGame.Instance;
                        if (game != null) game.ShowToast("Dame Bobbin pinned a wedding favour on you. Show it to the Gatewarden at the Toybox Gate!");
                    }
                };
                Dame.HasNews = () => !GateLock.Open && !Favour && (!MetDame ? Talked || RibbonsFound() > 0 : RibbonsFound() >= RibbonCount);
                Dame.Bark = () => Favour || GateLock.Open ? "Wear it with pride, dear." : "My ribbons! All over the hamlet!";
            }
        }

        string[] WardenLines()
        {
            if (GateLock.Open)
                return new[] { "Welcome to Toybox Town, guest! Second gate on the left for the wedding. Well. Every gate's the wedding today.",
                               "I've never let in a sock before. You're a very good sock." };
            if (Favour)
                return new[] { "Is that... a wedding favour? Pinned on proper? Then you're a guest, and guests go in!",
                               "Gatemen! Lift the portcullis! Open every gate in town! Sound the trumpets! ...We haven't got any trumpets. Sound the gatemen!" };
            return new[]
            {
                "Halt! Who goes there? ...A sock. A very small sock, in a hat.",
                "The gates are barred, by order of the Mayor. The Fray's about, and on a wedding day we're letting in wedding guests only.",
                "Wedding guests wear a wedding favour, pinned on proper. Dame Bobbin on the market green stitches them. Come back wearing one and I'll lift the portcullis myself.",
            };
        }

        string[] DameLines()
        {
            int have = RibbonsFound();
            if (Favour || GateLock.Open)
                return new[] { "Wear it with pride, dear. Pink suits you.", "If you see any more of my ribbons up a tree, they're yours. I've given up." };
            if (have >= RibbonCount)
                return new[] { "My ribbons! All three! Hold still, now...",
                               "...a stitch here, a bow there... There! A wedding favour, fit for the Baron himself. Off you go and show the Gatewarden." };
            return new[]
            {
                "Oh, don't look at the stall, dear, there's nothing on it. The Fray came through the green this morning and every last ribbon went flying.",
                "They're all over the hamlet: up on the haystack, on the hay wagon, up the old pear tree. I can't climb in this skirt.",
                "Bring me three and I'll stitch you a wedding favour. Then the Gatewarden has to let you in. It's the rule, and he does love a rule." + (have > 0 ? "  (You've found " + have + " so far.)" : ""),
            };
        }

        void LetIn(bool sneaked)
        {
            if (GateLock.Open) return;
            GateLock.Unlock();
            Sfx.Play(SfxId.PrizeFanfare, 0.55f);
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast(sneaked ? "You slipped into town! The watch shrugs and opens the gates anyway." : "The Gatewarden lets you in! Every gate in Toybox Town swings open.");
            ScoreKeeper.Bonus(300, Warden != null ? Warden.transform.position + Vector3.up * 2f : transform.position);
        }

        void Update()
        {
            if (GateLock.Open) return;
            check -= Time.deltaTime;
            if (check > 0f) return;
            check = 0.5f;
            // Got in some other way (a long glide, a clever swing)? Fair enough.
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null || game.Mode != UIMode.Gameplay) return;
            if (Level1Builder.InTown(game.Player.transform.position)) LetIn(true);
        }

        // ------------------------------------------------------------ The guide

        public string Objective()
        {
            if (Favour) return "Show your wedding favour to the Gatewarden at the Toybox Gate.";
            int have = RibbonsFound();
            if (have >= RibbonCount) return "Take Dame Bobbin's three ribbons back to her on the market green.";
            if (Talked || MetDame) return "Find Dame Bobbin's lost ribbons round Gate Hamlet.  (" + have + " of " + RibbonCount + ")";
            return "Follow the King's Road to the Toybox Gate.";
        }

        public bool Target(out Vector3 at, out string label)
        {
            at = Vector3.zero;
            label = null;
            int have = RibbonsFound();
            if (Favour || (!Talked && !MetDame && have == 0))
            {
                if (Warden == null) return false;
                at = Warden.transform.position;
                label = "The Gatewarden";
                return true;
            }
            if (have >= RibbonCount)
            {
                if (Dame == null) return false;
                at = Dame.transform.position;
                label = "Dame Bobbin";
                return true;
            }
            // The nearest ribbon still lost.
            var game = PatchworkGame.Instance;
            Vector3 p = game != null && game.Player != null ? game.Player.transform.position : transform.position;
            RibbonPickup best = null;
            float bd = float.MaxValue;
            foreach (var r in Ribbons)
            {
                if (r == null || r.Taken || !r.gameObject.activeInHierarchy) continue;
                float d = (r.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = r; }
            }
            if (best == null) return false;
            at = best.transform.position;
            label = "A lost ribbon";
            return true;
        }

        public static void Log(List<QuestEntry> log)
        {
            var self = Instance;
            if (self == null) return;
            int have = RibbonsFound();
            var e = new QuestEntry
            {
                Id = "gate", Type = QuestEntry.Kind.Main, Title = "The Barred Gate", Giver = "The Gatewarden", Done = GateLock.Open,
                Summary = "With the Fray about, the watch has barred every gate in Toybox Town: only wedding guests may come in, and guests wear a wedding favour. Dame Bobbin in Gate Hamlet stitches them, if she can find her ribbons.",
            }
            .Step("Speak to the Gatewarden at the Toybox Gate", Talked || GateLock.Open)
            .Step("Find Dame Bobbin's three lost ribbons (" + Mathf.Min(have, RibbonCount) + " of " + RibbonCount + ")", have >= RibbonCount || GateLock.Open)
            .Step("Take them to Dame Bobbin for a wedding favour", Favour || GateLock.Open)
            .Step("Show the Gatewarden your favour", GateLock.Open);
            e.Target = () => { Vector3 a; string l; return self != null && !GateLock.Open && self.Target(out a, out l) ? a : (Vector3?)null; };
            e.TargetLabel = "The Barred Gate";
            log.Add(e);
        }
    }
}
