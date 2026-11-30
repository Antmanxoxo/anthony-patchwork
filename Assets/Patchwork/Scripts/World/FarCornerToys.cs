using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The toys of the far corners (built in Level1FarCorners).

    // The Thimble Stones: nine giant thimbles in a ring. Touch one and it lights; light all nine
    // before the first one goes out and the ring hums, pays out and stays lit.
    public class ThimbleRing : MonoBehaviour
    {
        public ThimbleStone[] Stones = new ThimbleStone[0];
        public float Window = 24f;
        const string DoneKey = "L1_thimbles_done";
        float clock = -1f;
        bool done;

        void Start()
        {
            done = GameState.IsHintSeen(DoneKey);
            if (done) foreach (var s in Stones) if (s != null) s.SetLit(true);
        }

        public void Touched(ThimbleStone s)
        {
            if (done || s.Lit) return;
            s.SetLit(true);
            if (clock < 0f) clock = Window;
            Sfx.PlayPitched(SfxId.Chime, 0.45f, 0.8f + Lit() * 0.08f);
            int n = Lit();
            if (n >= Stones.Length)
            {
                done = true;
                clock = -1f;
                GameState.SetHintSeen(DoneKey);
                GameState.Save();
                Sfx.Play(SfxId.PrizeFanfare, 0.55f);
                ScoreKeeper.Bonus(500, transform.position + Vector3.up * 3f);
                ScoreBubbles.BurstAt(transform.position + Vector3.up * 3f, 14, 10);
                FxBurst.Spawn(FxBurst.Kind.Sparkle, transform.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.5f));
                var game = PatchworkGame.Instance;
                if (game != null) game.ShowToast("All nine Thimble Stones are lit! The ring hums like a spinning wheel.");
            }
            else if (n == 1)
            {
                var game = PatchworkGame.Instance;
                if (game != null) game.ShowToast("A Thimble Stone lit up! Light all nine before it goes out.");
            }
        }

        int Lit()
        {
            int n = 0;
            foreach (var s in Stones) if (s != null && s.Lit) n++;
            return n;
        }

        void Update()
        {
            if (done || clock < 0f) return;
            clock -= Time.deltaTime;
            if (clock > 0f) return;
            clock = -1f;
            foreach (var s in Stones) if (s != null) s.SetLit(false);
            Sfx.PlayPitched(SfxId.Chime, 0.35f, 0.5f);
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast("The Thimble Stones went dark. Quicker! Wind's dash helps.");
        }
    }

    public class ThimbleStone : PlayerVolume
    {
        public ThimbleRing Ring;
        public Renderer Glow;
        public bool Lit { get; private set; }

        public void SetLit(bool on)
        {
            Lit = on;
            if (Glow != null) Glow.enabled = on;
        }

        void Start() { if (!Lit && Glow != null) Glow.enabled = false; }

        protected override void OnPlayerEnter(PatchworkPlayer player)
        {
            if (Ring != null) Ring.Touched(this);
        }
    }

    // The May Fair's shy: six grey Fray-pots on a shelf. Knock them off any way you like: a
    // strike, a gust, Water's long squirt. All six down pays out, and the stallkeeper sets them
    // up again.
    public class FrayPotShy : FormChore
    {
        public Transform[] Pots = new Transform[0];
        Vector3[] home;
        bool[] down;
        float[] fall;
        float reset = -1f;

        void Start()
        {
            home = new Vector3[Pots.Length];
            down = new bool[Pots.Length];
            fall = new float[Pots.Length];
            for (int i = 0; i < Pots.Length; i++) if (Pots[i] != null) home[i] = Pots[i].position;
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            for (int i = 0; i < Pots.Length; i++)
                if (!down[i] && Pots[i] != null && Reaches(form, move, at, aim, Pots[i].position, 0.4f)) Knock(i);
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            for (int i = 0; i < Pots.Length; i++)
                if (!down[i] && Pots[i] != null && GustReaches(at, dir, Pots[i].position, 0.4f)) Knock(i);
        }

        void Knock(int i)
        {
            down[i] = true;
            fall[i] = 0f;
            FxBurst.Spawn(FxBurst.Kind.Poof, Pots[i].position, new Color(0.6f, 0.6f, 0.62f));
            Sfx.PlayPitched(SfxId.Clack, 0.5f, 0.9f + i * 0.05f);
            foreach (var d in down) if (!d) return;
            reset = 6f;
            ScoreKeeper.Bonus(200, transform.position + Vector3.up * 2f);
            Sfx.Play(SfxId.PrizeFanfare, 0.4f);
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast("All six Fray-pots down! The Fairwarden sets them up again.");
        }

        void Update()
        {
            if (home == null) return;
            for (int i = 0; i < Pots.Length; i++)
            {
                if (Pots[i] == null || !down[i] || fall[i] >= 1f) continue;
                fall[i] = Mathf.Min(1f, fall[i] + Time.deltaTime * 2.5f);
                Pots[i].position = home[i] + new Vector3(0f, -1.1f * fall[i] * fall[i], -0.6f * fall[i]);
                Pots[i].rotation = Quaternion.Euler(-100f * fall[i], 0f, 0f);
            }
            if (reset < 0f) return;
            reset -= Time.deltaTime;
            if (reset > 0f) return;
            reset = -1f;
            for (int i = 0; i < Pots.Length; i++)
            {
                down[i] = false;
                if (Pots[i] == null) continue;
                Pots[i].position = home[i];
                Pots[i].rotation = Quaternion.identity;
            }
        }
    }

    // Ring the bell: the strongman's post. Patch's biggest hit (the third in a row) on the pad
    // sends the puck right up to ring the bell; anything less gets it halfway.
    public class HighStriker : FormChore
    {
        public Transform Puck, Bell;
        public float Height = 6.4f;
        Vector3 puckHome;
        float t = -1f, peak, swing;
        bool rungThisVisit;

        void Start() { if (Puck != null) puckHome = Puck.localPosition; }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (t >= 0f || !Reaches(form, move, at, aim, transform.position + Vector3.up * 0.4f, 0.8f)) return;
            peak = move == 2 ? 1f : move == 1 ? 0.6f : 0.35f;
            t = 0f;
            Sfx.PlayPitched(SfxId.Drum, 0.6f, 0.8f);
        }

        void Update()
        {
            if (Bell != null && swing > 0f)
            {
                swing = Mathf.Max(0f, swing - Time.deltaTime * 0.8f);
                Bell.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 14f) * 25f * swing, 0f, 0f);
            }
            if (t < 0f || Puck == null) return;
            t += Time.deltaTime / 1.6f;
            float k = Mathf.Sin(t * Mathf.PI);   // up and back down
            Puck.localPosition = puckHome + Vector3.up * Height * peak * Mathf.Clamp01(k);
            if (peak >= 1f && t >= 0.5f && t - Time.deltaTime / 1.6f < 0.5f)
            {
                swing = 1f;
                Sfx.Play(SfxId.BigBell, 0.6f);
                FxBurst.Spawn(FxBurst.Kind.Sparkle, Bell != null ? Bell.position : transform.position + Vector3.up * Height, new Color(1f, 0.85f, 0.4f));
                if (!rungThisVisit)
                {
                    rungThisVisit = true;
                    ScoreKeeper.Bonus(150, transform.position + Vector3.up * Height);
                    var game = PatchworkGame.Instance;
                    if (game != null) game.ShowToast("DING! Big Barnaby is lost for words.");
                }
            }
            else if (peak < 1f && t >= 0.5f && t - Time.deltaTime / 1.6f < 0.5f)
            {
                var game = PatchworkGame.Instance;
                if (game != null) game.ShowToast("Not bad! Your biggest hit (the third one in a row) would ring it.");
            }
            if (t >= 1f) { t = -1f; Puck.localPosition = puckHome; }
        }
    }
    // The Old Abbey's undercroft: a stone slab in the nave floor that slides aside when the bell
    // at the top of the tower is rung, uncovering the steps down. Stays open once opened.
    public class AbbeyHatch : MonoBehaviour
    {
        public const string Key = "L1_abbey_crypt";
        public Transform Slab;
        public GameObject Way;          // the way down (a warp), there once the slab's aside
        public BellRinger Bell;
        public Vector3 Slide = new Vector3(2.4f, 0f, 0f);
        Vector3 shut;
        float t;
        bool opening;

        void Start()
        {
            if (Slab != null) shut = Slab.position;
            if (Bell != null) Bell.Rung += OnRung;
            bool open = GameState.IsHintSeen(Key);
            t = open ? 1f : 0f;
            Apply();
            if (Way != null) Way.SetActive(open);
        }

        void OnDestroy() { if (Bell != null) Bell.Rung -= OnRung; }

        void OnRung()
        {
            if (opening || GameState.IsHintSeen(Key)) return;
            GameState.SetHintSeen(Key);
            GameState.Save();
            opening = true;
            Sfx.PlayNear(SfxId.GateRumble, transform.position, 0.8f, 90f);
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast("Far below the bell, something heavy grinds aside in the abbey floor.");
        }

        void Apply() { if (Slab != null) Slab.position = shut + Slide * Mathf.SmoothStep(0f, 1f, t); }

        void Update()
        {
            if (!opening) return;
            t = Mathf.MoveTowards(t, 1f, Time.deltaTime / 2.6f);
            Apply();
            if (t < 1f) return;
            opening = false;
            if (Way != null) Way.SetActive(true);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, transform.position + Vector3.up, new Color(1f, 0.9f, 0.6f));
        }
    }

    // Down in the undercroft: four candle stands, one on the floor and the rest up where they're
    // hard to reach. Light them all and the old monks' quilt shows on the wall, and pays out.
    public class CryptCandles : MonoBehaviour
    {
        const string DoneKey = "L1_crypt_lit";
        public CandleStand[] Candles = new CandleStand[0];
        public GameObject Quilt;
        bool done;

        void Start()
        {
            done = GameState.IsHintSeen(DoneKey);
            foreach (var c in Candles) if (c != null) c.SetLit(done);
            if (Quilt != null) Quilt.SetActive(done);
        }

        public void Touched(CandleStand c)
        {
            if (done || c.Lit) return;
            c.SetLit(true);
            int n = 0;
            foreach (var x in Candles) if (x != null && x.Lit) n++;
            Sfx.PlayPitched(SfxId.Chime, 0.45f, 0.7f + n * 0.12f);
            var game = PatchworkGame.Instance;
            if (n < Candles.Length)
            {
                if (game != null) game.ShowToast(n + " of " + Candles.Length + " candles lit.");
                return;
            }
            done = true;
            GameState.SetHintSeen(DoneKey);
            GameState.Save();
            if (Quilt != null) Quilt.SetActive(true);
            Sfx.Play(SfxId.PrizeFanfare, 0.55f);
            Vector3 at = Quilt != null ? Quilt.transform.position : transform.position + Vector3.up * 2f;
            ScoreKeeper.Bonus(600, at);
            ScoreBubbles.BurstAt(at, 16, 10);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, at, new Color(1f, 0.85f, 0.5f));
            if (game != null) game.ShowToast("The First Patchwork! Every colour in the toybox, stitched by the old monks.");
        }
    }

    public class CandleStand : PlayerVolume
    {
        public CryptCandles Owner;
        public GameObject Flame;
        public bool Lit { get; private set; }

        public void SetLit(bool on)
        {
            Lit = on;
            if (Flame != null) Flame.SetActive(on);
        }

        protected override void OnPlayerEnter(PatchworkPlayer player)
        {
            if (Owner != null) Owner.Touched(this);
        }
    }
}
