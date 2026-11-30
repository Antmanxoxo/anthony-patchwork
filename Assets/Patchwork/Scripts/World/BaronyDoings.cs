using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Trouble round the Barony. Every few minutes of play something goes wrong somewhere: a hayrick
    // catches a spark, the hens get out, the windmill's becalmed, the smithy's forge goes cold, the
    // pigs' wallow dries up, the washing blows off the line. A bell and a word from the town say
    // what and where (it goes in the quest menu too, so the pointer can take you there), and it's up
    // to Patch to sort it out, with the right form for the job:
    //   - Water puts out fires and makes mud (but splashing a forge only makes it worse).
    //   - Wind works the windmill's sails and the forge like a bellows (but fans a fire up).
    //   - Any form can shoo hens home or knock the washing down, but Wind's gust and Water's long
    //     squirt reach a lot further, and Yarn's lash is quick.
    // Nothing goes badly wrong if you leave it: someone else sees to it in the end. Lend a hand and
    // there's a score bonus, a burst of bubbles, and every kind sorted out earns Good Neighbour.

    // Anything in the world that reacts to Patch's strikes and Wind's gust (PatchStrike and
    // WindAbility tell them all).
    public abstract class FormChore : MonoBehaviour
    {
        static readonly List<FormChore> all = new List<FormChore>();
        static readonly List<FormChore> scratch = new List<FormChore>();

        protected virtual void OnEnable() { all.Add(this); }
        protected virtual void OnDisable() { all.Remove(this); }

        public static void Struck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            scratch.Clear();
            scratch.AddRange(all);
            for (int i = 0; i < scratch.Count; i++)
                if (scratch[i] != null && scratch[i].isActiveAndEnabled) scratch[i].OnStruck(form, move, at, aim);
        }

        public static void Gusted(Vector3 at, Vector3 dir)
        {
            scratch.Clear();
            scratch.AddRange(all);
            for (int i = 0; i < scratch.Count; i++)
                if (scratch[i] != null && scratch[i].isActiveAndEnabled) scratch[i].OnGust(at, dir);
        }

        protected virtual void OnStruck(FormType form, int move, Vector3 at, Vector3 aim) { }
        protected virtual void OnGust(Vector3 at, Vector3 dir) { }

        // Does this strike reach something this big here? Water's squirt (the second hit) goes a
        // long way in a line; everything else reaches round Patch (the third hits furthest).
        // Height counts for half, so things a little above or below are easy to hit.
        public static bool Reaches(FormType form, int move, Vector3 at, Vector3 aim, Vector3 target, float radius)
        {
            Vector3 d = target - at;
            if (form == FormType.Water && move == 1)
            {
                Vector3 flat = new Vector3(aim.x, 0f, aim.z).normalized;
                float along = Vector3.Dot(new Vector3(d.x, 0f, d.z), flat);
                if (along < -0.5f || along > 7f) return false;
                Vector3 off = d - flat * along;
                off.y *= 0.5f;
                return off.magnitude <= radius + 1.2f;
            }
            float reach = move == 2 ? 3.6f : form == FormType.Wind ? 3.8f : 3f;
            d.y *= 0.5f;
            return d.magnitude <= reach + radius;
        }

        // Does Wind's gust (a short dash, shoving the air ahead) reach it?
        public static bool GustReaches(Vector3 at, Vector3 dir, Vector3 target, float radius)
        {
            Vector3 d = target - at;
            d.y *= 0.4f;
            float along = Vector3.Dot(d, dir);
            if (along < -1f || along > 6.5f + radius) return false;
            return (d - dir * along).magnitude < 2.5f + radius;
        }
    }

    // One kind of trouble, at one place. BaronyDoings starts it; it finishes itself when Patch has
    // sorted it out, or lapses (someone else sees to it) if he's far away and it's been a while.
    public abstract class Doing : FormChore
    {
        public string Id, Title, Place, Announce, Advice, Thanks, LapseText;
        public float Timeout = 180f;
        public bool Active { get; private set; }
        protected float Age { get; private set; }
        float nudgeTimer;

        public virtual Vector3 Where { get { return transform.position; } }

        public void Begin()
        {
            Active = true;
            Age = 0f;
            OnBegin();
        }

        protected abstract void OnBegin();
        protected virtual void Tick(float dt) { }
        protected virtual void PutRight() { }   // back how it was (done, or lapsed)

        protected void Finish()
        {
            if (!Active) return;
            Active = false;
            PutRight();
            BaronyDoings.Sorted(this);
        }

        protected virtual void Update()
        {
            nudgeTimer -= Time.deltaTime;
            if (!Active) return;
            var game = PatchworkGame.Instance;
            if (game == null || game.Mode != UIMode.Gameplay) return;
            Age += Time.deltaTime;
            Tick(Time.deltaTime);
            if (!Active) return;
            // Somebody else sees to it in the end, but not while Patch is on his way or at it.
            float d = game.Player != null ? Vector3.Distance(game.Player.transform.position, Where) : 999f;
            if ((Age > Timeout && d > 45f) || Age > Timeout * 2.5f)
            {
                Active = false;
                PutRight();
                BaronyDoings.Lapsed(this);
            }
        }

        // A word of advice when Patch tries the wrong thing (not too often).
        protected void Nudge(string text)
        {
            if (nudgeTimer > 0f) return;
            nudgeTimer = 5f;
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast(text);
        }

        protected static PatchworkPlayer Player
        {
            get { var g = PatchworkGame.Instance; return g != null ? g.Player : null; }
        }

        protected static bool PlayerIs(FormType form)
        {
            var p = Player;
            return p != null && p.Forms != null && p.Forms.Current == form;
        }

        protected static float PlayerDistance(Vector3 to)
        {
            var p = Player;
            if (p == null) return 999f;
            Vector3 d = p.Motor.Center - to;
            d.y *= 0.5f;
            return d.magnitude;
        }
    }

    // Starts a doing every few minutes (one at a time, somewhere you aren't standing), keeps the
    // tally, and puts what's going on in the quest menu.
    public class BaronyDoings : MonoBehaviour
    {
        public static BaronyDoings Instance { get; private set; }
        public const int Bonus = 250;
        const string CountKey = "L1_doings_", KindKey = "L1_doing_kind_";

        public readonly List<Doing> All = new List<Doing>();
        public Doing Current { get; private set; }
        float timer = 110f;
        Doing last;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Mode != UIMode.Gameplay || game.Player == null) return;
            if (Current != null) { if (!Current.Active) Current = null; return; }
            if (ThreadRace.Running != null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            // Somewhere Patch isn't, and not the same thing twice running.
            var pick = new List<Doing>();
            Vector3 p = game.Player.transform.position;
            foreach (var d in All)
                if (d != null && d != last && Vector3.Distance(d.Where, p) > 22f) pick.Add(d);
            if (pick.Count == 0) { timer = 20f; return; }
            // The kinds he's never helped with come up first.
            var fresh = pick.FindAll(x => !GameState.IsHintSeen(KindKey + x.Id));
            if (fresh.Count > 0 && Random.value < 0.7f) pick = fresh;
            Current = pick[Random.Range(0, pick.Count)];
            last = Current;
            Current.Begin();
            Sfx.PlayPitched(SfxId.BigBell, 0.3f, 1.25f);
            Sfx.PlayPitched(SfxId.Chime, 0.25f, 0.9f);
            game.ShowToast(Current.Announce + "  " + Current.Advice);
            // The very first time, the Storyteller explains.
            if (!GameState.IsHintSeen("L1_say_trouble"))
            {
                GameState.SetHintSeen("L1_say_trouble");
                Narrator.Say("Hear that bell? Something has gone wrong somewhere in the Barony. It usually has. Every form has its uses, Patch.");
            }
        }

        // Start one now (for testing, or for a story beat).
        public void StartNow(string id)
        {
            foreach (var d in All)
                if (d != null && d.Id == id && !d.Active)
                {
                    if (Current != null && Current.Active) return;
                    Current = d;
                    last = d;
                    d.Begin();
                    var game = PatchworkGame.Instance;
                    if (game != null) game.ShowToast(d.Announce + "  " + d.Advice);
                    return;
                }
        }

        public static int Count()
        {
            int n = 0;
            while (n < 999 && GameState.IsHintSeen(CountKey + (n + 1))) n++;
            return n;
        }

        public static bool KindDone(Doing d) { return d != null && GameState.IsHintSeen(KindKey + d.Id); }

        int KindsDone()
        {
            int n = 0;
            foreach (var d in All) if (KindDone(d)) n++;
            return n;
        }

        public static void Sorted(Doing d)
        {
            var self = Instance;
            Vector3 at = d.Where + Vector3.up * 1.8f;
            ScoreKeeper.Bonus(Bonus, at);
            ScoreBubbles.BurstAt(at, 8, 10);
            FxBurst.Spawn(FxBurst.Kind.Pompoms, at, new Color(1f, 0.85f, 0.4f));
            Sfx.Play(SfxId.PrizeFanfare, 0.45f);
            GameState.SetHintSeen(CountKey + (Count() + 1));
            GameState.SetHintSeen(KindKey + d.Id);
            string msg = d.Thanks;
            if (self != null)
            {
                int kinds = self.KindsDone();
                if (kinds >= self.All.Count && self.All.Count > 0)
                {
                    if (!GameState.IsHintSeen("L1_say_neighbour"))
                    {
                        GameState.SetHintSeen("L1_say_neighbour");
                        Narrator.Say("Every sort of trouble in the Barony, sorted at least once. The Baron will hear of this. Eventually.");
                    }
                    Merits.Earn(Merits.Id.GoodNeighbour);
                    msg += "  Every kind of trouble in the Barony sorted out at least once. What a neighbour!";
                }
                self.Current = null;
                self.timer = Random.Range(150f, 220f);
            }
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast(msg);
            GameState.Save();
        }

        public static void Lapsed(Doing d)
        {
            var self = Instance;
            if (self != null)
            {
                self.Current = null;
                self.timer = Random.Range(120f, 180f);
            }
            var game = PatchworkGame.Instance;
            if (game != null && game.Player != null && Vector3.Distance(game.Player.transform.position, d.Where) < 120f && !string.IsNullOrEmpty(d.LapseText))
                game.ShowToast(d.LapseText);
        }

        // The quest menu entry: what's going on now (the pointer can follow it), and the tally.
        public static void Log(List<QuestEntry> log)
        {
            var self = Instance;
            if (self == null || self.All.Count == 0) return;
            int kinds = self.KindsDone(), count = Count();
            var cur = self.Current != null && self.Current.Active ? self.Current : null;
            if (cur == null && count == 0) return;   // not till the first bell
            var e = new QuestEntry
            {
                Id = "doings", Type = QuestEntry.Kind.Collection, Title = "Trouble in the Barony", Giver = "The townsfolk",
                Summary = "Now and then something goes wrong round the Barony, and the bell rings. Lend a hand, with the right form for the job. Every form has its uses.",
                Done = kinds >= self.All.Count,
            };
            if (cur != null) e.Step("Now: " + cur.Title + ", " + cur.Place + ". " + cur.Advice, false);
            foreach (var d in self.All) e.Step(d.Title, KindDone(d));
            e.Step(count + " times lent a hand", kinds >= self.All.Count);
            e.Target = () => { var s = Instance; return s != null && s.Current != null && s.Current.Active ? s.Current.Where : (Vector3?)null; };
            e.TargetLabel = cur != null ? cur.Title : "";
            log.Add(e);
        }
    }

    // ---------------------------------------------------------------- A hayrick fire (Water)

    public class HayFire : Doing
    {
        public Transform Flames;
        public Light Glow;
        public int Needed = 4;
        int douses, needed;
        float smoke, soak;

        protected override void OnBegin()
        {
            douses = 0;
            needed = Needed;
            if (Flames != null) Flames.gameObject.SetActive(true);
            if (Glow != null) Glow.enabled = true;
        }

        protected override void Tick(float dt)
        {
            float k = 1f - douses / (float)Mathf.Max(1, needed);
            if (Flames != null)
            {
                Flames.localScale = Vector3.one * Mathf.Max(0.25f, k) * (1f + Mathf.Sin(Time.time * 13f) * 0.08f + Mathf.PerlinNoise(Time.time * 4f, 0.3f) * 0.12f);
                Flames.Rotate(0f, 90f * dt, 0f, Space.World);
            }
            if (Glow != null) Glow.intensity = (1.2f + Mathf.PerlinNoise(Time.time * 6f, 1.7f)) * Mathf.Max(0.25f, k);
            smoke -= dt;
            if (smoke <= 0f)
            {
                smoke = 0.5f;
                FxBurst.Spawn(FxBurst.Kind.Puff, Where + Vector3.up * 3f, new Color(0.55f, 0.53f, 0.52f), Vector3.up);
                Sfx.PlayNear(SfxId.Rustle, Where, 0.18f, 22f);
            }
            // Water Form standing right in it soaks it too.
            if (PlayerIs(FormType.Water) && PlayerDistance(Where + Vector3.up) < 2.2f)
            {
                soak += dt;
                if (soak > 0.7f) { soak = 0f; Douse(); }
            }
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active || !Reaches(form, move, at, aim, Where + Vector3.up * 1.2f, 1.6f)) return;
            if (form == FormType.Water) { Douse(); if (move == 2) Douse(); }
            else if (form == FormType.Wind) Fan();
            else Nudge("Bopping a fire won't put it out. It wants Water!");
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (Active && GustReaches(at, dir, Where + Vector3.up, 1.6f)) Fan();
        }

        void Fan()
        {
            needed = Mathf.Min(needed + 1, Needed + 3);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Where + Vector3.up * 2f, new Color(1f, 0.55f, 0.2f));
            Sfx.PlayPitched(SfxId.Whoosh, 0.35f, 0.7f);
            Nudge("Whoosh! Puffing at it only fans the flames. Water would put it out.");
        }

        void Douse()
        {
            douses++;
            FxBurst.Spawn(FxBurst.Kind.Steam, Where + Vector3.up * 1.8f, Color.white, Vector3.up);
            Sfx.Play(SfxId.Steam, 0.45f);
            if (douses >= needed) Finish();
        }

        protected override void PutRight()
        {
            if (Flames != null) Flames.gameObject.SetActive(false);
            if (Glow != null) Glow.enabled = false;
            FxBurst.Spawn(FxBurst.Kind.Steam, Where + Vector3.up * 2f, Color.white, Vector3.up);
        }
    }

    // ---------------------------------------------------------------- The hens are out (any form)

    public class LooseHens : Doing
    {
        public LooseHen[] Hens;
        public GameObject PenHens;   // the hens in the run (hidden while they're out)
        public float Spread = 11f;

        protected override void OnBegin()
        {
            if (PenHens != null) PenHens.SetActive(false);
            for (int i = 0; i < Hens.Length; i++)
            {
                float a = (i / (float)Hens.Length + Random.Range(-0.05f, 0.05f)) * Mathf.PI * 2f;
                Hens[i].Escape(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(Spread * 0.55f, Spread), this);
            }
        }

        protected override void Tick(float dt)
        {
            foreach (var h in Hens) if (h != null && !h.Home) return;
            Finish();
        }

        public int Out()
        {
            int n = 0;
            foreach (var h in Hens) if (h != null && !h.Home) n++;
            return n;
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active) return;
            foreach (var h in Hens)
                if (h != null && !h.Home && Reaches(form, move, at, aim, h.transform.position + Vector3.up * 0.3f, 0.5f)) h.Shoo();
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (!Active) return;
            foreach (var h in Hens)
                if (h != null && !h.Home && GustReaches(at, dir, h.transform.position, 0.6f)) h.Shoo();
        }

        public override Vector3 Where
        {
            get
            {
                // The pointer goes to the nearest hen still out.
                var p = Player;
                if (!Active || p == null) return transform.position;
                LooseHen best = null;
                float bd = 1e9f;
                foreach (var h in Hens)
                {
                    if (h == null || h.Home) continue;
                    float d = (h.transform.position - p.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = h; }
                }
                return best != null ? best.transform.position : transform.position;
            }
        }

        protected override void PutRight()
        {
            foreach (var h in Hens) if (h != null) h.GoHome(true);
            if (PenHens != null) PenHens.SetActive(true);
        }

        public void HenHome(LooseHen h)
        {
            int left = Out();
            ScoreKeeper.Bonus(25, h.transform.position + Vector3.up);
            if (left > 0)
            {
                var game = PatchworkGame.Instance;
                if (game != null) game.ShowToast("In you go! " + left + (left == 1 ? " hen" : " hens") + " still out.");
            }
        }
    }

    // One runaway hen: pecks about, scuttles off if Patch comes close, and once he catches up with
    // her (or a strike or a gust gets her) she hurries home and flutters over the fence.
    public class LooseHen : MonoBehaviour
    {
        enum State { Penned, Loose, Going }
        State state = State.Penned;
        LooseHens flock;
        Vector3 pen, wanderTo;
        float wanderTimer, hop, squawk;
        public bool Home { get { return state == State.Penned; } }

        public void Escape(Vector3 to, LooseHens owner)
        {
            flock = owner;
            pen = owner.transform.position;
            transform.position = Ground(to);
            gameObject.SetActive(true);
            state = State.Loose;
            wanderTo = transform.position;
        }

        public void Shoo()
        {
            if (state != State.Loose) return;
            state = State.Going;
            Sfx.PlayNear(SfxId.Critter, transform.position, 0.4f, 20f);
            FxBurst.Spawn(FxBurst.Kind.Scraps, transform.position + Vector3.up * 0.4f, new Color(0.95f, 0.92f, 0.85f));
        }

        public void GoHome(bool quietly)
        {
            state = State.Penned;
            gameObject.SetActive(false);
        }

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Mode != UIMode.Gameplay) return;
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            var player = game.Player;
            Vector3 toPatch = player != null ? player.transform.position - p : Vector3.one * 99f;
            float patchD = new Vector2(toPatch.x, toPatch.z).magnitude;
            Vector3 move = Vector3.zero;
            float speed = 0f;
            if (state == State.Loose)
            {
                if (patchD < 1f && Mathf.Abs(toPatch.y) < 1.6f) { Shoo(); return; }
                if (patchD < 4f)
                {
                    // Scuttle away from Patch (but never too far from the farm).
                    move = new Vector3(-toPatch.x, 0f, -toPatch.z).normalized;
                    Vector3 fromPen = p - pen;
                    fromPen.y = 0f;
                    if (fromPen.magnitude > flock.Spread * 1.5f) move = (move - fromPen.normalized * 1.2f).normalized;
                    speed = 2.6f;
                    squawk -= dt;
                    if (squawk <= 0f) { squawk = Random.Range(1.2f, 2.2f); Sfx.PlayNear(SfxId.Critter, p, 0.25f, 16f); }
                }
                else
                {
                    wanderTimer -= dt;
                    if (wanderTimer <= 0f)
                    {
                        wanderTimer = Random.Range(1.5f, 3.5f);
                        Vector2 r = Random.insideUnitCircle * 2.5f;
                        wanderTo = p + new Vector3(r.x, 0f, r.y);
                    }
                    Vector3 w = wanderTo - p;
                    w.y = 0f;
                    if (w.magnitude > 0.2f) { move = w.normalized; speed = 0.8f; }
                }
                // Turn back from walls rather than walk through them.
                if (speed > 0f && Physics.Raycast(p + Vector3.up * 0.3f, move, 0.7f, ~0, QueryTriggerInteraction.Ignore))
                {
                    move = Quaternion.Euler(0f, Random.value < 0.5f ? 120f : -120f, 0f) * move;
                    wanderTo = p + move * 2f;
                }
                p += move * speed * dt;
                p = Ground(p);
            }
            else if (state == State.Going)
            {
                Vector3 home = pen - p;
                home.y = 0f;
                if (home.magnitude < 0.6f)
                {
                    state = State.Penned;
                    gameObject.SetActive(false);
                    Sfx.PlayNear(SfxId.Critter, p, 0.3f, 18f);
                    if (flock != null) flock.HenHome(this);
                    return;
                }
                move = home.normalized;
                p += move * 4.5f * dt;
                hop += dt * 11f;
                // Flutter up over the fence as she gets near the run.
                float lift = Mathf.Clamp01((4.5f - home.magnitude) / 2f) * 1.1f;
                p = Ground(p) + Vector3.up * (Mathf.Abs(Mathf.Sin(hop)) * 0.25f + lift);
            }
            if (move.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move, Vector3.up), dt * 10f);
            transform.position = p;
        }

        static Vector3 Ground(Vector3 p)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<CharacterController>() == null)
                return new Vector3(p.x, hit.point.y, p.z);
            return new Vector3(p.x, 0.07f, p.z);
        }
    }

    // ---------------------------------------------------------------- The windmill's becalmed (Wind)

    public class Becalmed : Doing
    {
        public Spinner Sails;
        public Transform Hub;
        public int Needed = 3;
        float normal = 22f, kick;
        int puffs;

        protected override void OnBegin()
        {
            if (Sails != null) normal = Mathf.Max(normal, Sails.Speed);
            puffs = 0;
            kick = 0f;
        }

        protected override void Tick(float dt)
        {
            kick = Mathf.MoveTowards(kick, 0f, dt * 25f);
            if (Sails != null) Sails.Speed = Mathf.MoveTowards(Sails.Speed, kick, dt * 30f);
        }

        Vector3 HubAt { get { return Hub != null ? Hub.position : transform.position + Vector3.up * 11f; } }

        bool Near(Vector3 at, float r)
        {
            Vector3 d = HubAt - at;
            d.y = 0f;
            return d.magnitude < r;
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active || !Near(at, 10f)) return;
            if (form == FormType.Wind) Puff(at);
            else Nudge("The sails want wind. Wind Form could puff them round.");
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (!Active) return;
            Vector3 d = HubAt - at;
            d.y = 0f;
            if (d.magnitude < 13f && Vector3.Dot(d.normalized, dir) > 0.1f) Puff(at);
        }

        void Puff(Vector3 from)
        {
            puffs++;
            kick = 40f + puffs * 25f;
            if (Sails != null) Sails.Speed = Mathf.Max(Sails.Speed, kick);
            FxBurst.Spawn(FxBurst.Kind.Puff, HubAt, Color.white, (HubAt - from).normalized);
            Sfx.PlayNear(SfxId.Whoosh, HubAt, 0.5f, 30f);
            Sfx.PlayNear(SfxId.Rustle, HubAt, 0.35f, 30f);
            if (puffs >= Needed) Finish();
        }

        protected override void PutRight()
        {
            if (Sails != null) Sails.Speed = normal;
            FxBurst.Spawn(FxBurst.Kind.Puff, transform.position + Vector3.up * 1f, new Color(0.98f, 0.96f, 0.9f), Vector3.up);
        }
    }

    // ---------------------------------------------------------------- The forge has gone cold (Wind)

    public class ColdForge : Doing
    {
        public GameObject HotCoals, ColdCoals;
        public Light ForgeLight;
        public SmithHammer Hammer;
        public int Needed = 3;
        float lit = 1.6f;
        int puffs;

        protected override void OnBegin()
        {
            puffs = 0;
            if (ForgeLight != null) lit = Mathf.Max(lit, ForgeLight.intensity);
            SetHot(false);
            if (Hammer != null) Hammer.enabled = false;
        }

        void SetHot(bool hot)
        {
            if (HotCoals != null) HotCoals.SetActive(hot);
            if (ColdCoals != null) ColdCoals.SetActive(!hot);
            if (ForgeLight != null) ForgeLight.intensity = hot ? lit : 0.15f;
        }

        protected override void Tick(float dt)
        {
            if (ForgeLight != null) ForgeLight.intensity = Mathf.MoveTowards(ForgeLight.intensity, 0.15f + puffs * 0.35f, dt * 2f);
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active || !Reaches(form, move, at, aim, Where, 1.4f)) return;
            if (form == FormType.Wind) Puff();
            else if (form == FormType.Water)
            {
                puffs = Mathf.Max(0, puffs - 1);
                FxBurst.Spawn(FxBurst.Kind.Steam, Where + Vector3.up * 0.5f, Color.white, Vector3.up);
                Sfx.Play(SfxId.Steam, 0.4f);
                Nudge("Hssss! Not water, the forge wants to be hot! Wind Form could work it like a bellows.");
            }
            else Nudge("The coals need air blown on them. Wind Form could do it.");
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (Active && GustReaches(at, dir, Where, 1.4f)) Puff();
        }

        void Puff()
        {
            puffs++;
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Where + Vector3.up * 0.4f, new Color(1f, 0.55f, 0.2f));
            if (ForgeLight != null) ForgeLight.intensity = lit * 1.6f;
            Sfx.PlayNear(SfxId.Whoosh, Where, 0.4f, 20f);
            if (puffs >= Needed) Finish();
        }

        protected override void PutRight()
        {
            SetHot(true);
            if (Hammer != null) Hammer.enabled = true;
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Where + Vector3.up * 0.6f, new Color(1f, 0.7f, 0.3f));
        }
    }

    // ---------------------------------------------------------------- The pigs' wallow (Water)

    public class PigWallow : Doing
    {
        public Transform Mud;
        public Rocker[] Pigs;
        public int Needed = 4;
        int soaks;
        float squeal, stand;
        Vector3 fullMud = Vector3.one;

        void Start() { if (Mud != null) fullMud = Mud.localScale; }

        protected override void OnBegin()
        {
            soaks = 0;
            if (Mud != null) Mud.localScale = new Vector3(fullMud.x * 0.25f, fullMud.y, fullMud.z * 0.25f);
            foreach (var p in Pigs) if (p != null) { p.Speed = 3.5f; p.Amount = 40f; }
        }

        protected override void Tick(float dt)
        {
            squeal -= dt;
            if (squeal <= 0f)
            {
                squeal = Random.Range(1.2f, 2.4f);
                Sfx.PlayNear(SfxId.Squeak, Where, 0.35f, 24f);
            }
            if (PlayerIs(FormType.Water) && PlayerDistance(Where) < 2f)
            {
                stand += dt;
                if (stand > 1f) { stand = 0f; Soak(); }
            }
        }

        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active || !Reaches(form, move, at, aim, Where, 1.8f)) return;
            if (form == FormType.Water) { Soak(); if (move == 2) Soak(); }
            else if (form == FormType.Wind) Nudge("That's just blowing dust about. Pigs want mud, and mud wants Water.");
            else Nudge("The pigs want a wallow. A good splash of Water would make one.");
        }

        void Soak()
        {
            soaks++;
            float k = Mathf.Lerp(0.25f, 1f, soaks / (float)Needed);
            if (Mud != null) Mud.localScale = new Vector3(fullMud.x * k, fullMud.y, fullMud.z * k);
            FxBurst.Spawn(FxBurst.Kind.Splash, Where + Vector3.up * 0.2f, new Color(0.55f, 0.42f, 0.32f));
            Sfx.PlayNear(SfxId.Soak, Where, 0.45f, 20f);
            if (soaks >= Needed) Finish();
        }

        protected override void PutRight()
        {
            if (Mud != null) Mud.localScale = fullMud;
            foreach (var p in Pigs) if (p != null) { p.Speed = 0.9f; p.Amount = 20f; }
            Sfx.PlayNear(SfxId.Squeak, Where, 0.4f, 24f);
        }
    }

    // ---------------------------------------------------------------- The washing's blown away (any form)

    public class BlownWashing : Doing
    {
        public GameObject OnTheLine;
        public WashingPiece[] Pieces;
        public Vector3[] Perches;

        protected override void OnBegin()
        {
            if (OnTheLine != null) OnTheLine.SetActive(false);
            var spots = new List<Vector3>(Perches);
            for (int i = 0; i < Pieces.Length; i++)
            {
                int k = spots.Count > 0 ? Random.Range(0, spots.Count) : -1;
                Vector3 to = k >= 0 ? spots[k] : transform.position + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 7f + Vector3.up * 2f;
                if (k >= 0) spots.RemoveAt(k);
                Pieces[i].Fly(transform.position + Vector3.up * 1.9f, to, this);
            }
            FxBurst.Spawn(FxBurst.Kind.Puff, transform.position + Vector3.up * 2f, Color.white);
            Sfx.PlayNear(SfxId.Whoosh, transform.position, 0.5f, 30f);
        }

        protected override void Tick(float dt)
        {
            foreach (var p in Pieces) if (p != null && p.gameObject.activeSelf) return;
            Finish();
        }

        public override Vector3 Where
        {
            get
            {
                var pl = Player;
                if (!Active || pl == null) return transform.position;
                WashingPiece best = null;
                float bd = 1e9f;
                foreach (var w in Pieces)
                {
                    if (w == null || !w.gameObject.activeSelf) continue;
                    float d = (w.transform.position - pl.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = w; }
                }
                return best != null ? best.transform.position : transform.position;
            }
        }

        // A strike or a gust that reaches a sheet up on a roof knocks it down where anyone can get it.
        protected override void OnStruck(FormType form, int move, Vector3 at, Vector3 aim)
        {
            if (!Active) return;
            foreach (var w in Pieces)
                if (w != null && w.gameObject.activeSelf && Reaches(form, move, at, aim, w.transform.position, 1f)) w.KnockDown();
        }

        protected override void OnGust(Vector3 at, Vector3 dir)
        {
            if (!Active) return;
            foreach (var w in Pieces)
                if (w != null && w.gameObject.activeSelf && GustReaches(at, dir, w.transform.position, 1f)) w.KnockDown();
        }

        public void Gathered(WashingPiece w)
        {
            int left = 0;
            foreach (var p in Pieces) if (p != null && p.gameObject.activeSelf) left++;
            ScoreKeeper.Bonus(25, w.transform.position + Vector3.up);
            if (left > 0)
            {
                var game = PatchworkGame.Instance;
                if (game != null) game.ShowToast("Got one! " + left + " more to find.");
            }
        }

        protected override void PutRight()
        {
            foreach (var p in Pieces) if (p != null) p.gameObject.SetActive(false);
            if (OnTheLine != null) OnTheLine.SetActive(true);
        }
    }

    // One sheet off the line: it sails off to a rooftop or a hedge top and flaps there till Patch
    // touches it (or knocks it down).
    public class WashingPiece : PlayerVolume
    {
        BlownWashing owner;
        Vector3 from, to;
        float t = 1f, flyTime = 1.4f, fall;
        bool falling;

        public void Fly(Vector3 start, Vector3 end, BlownWashing w)
        {
            owner = w;
            from = start;
            to = end;
            t = 0f;
            falling = false;
            transform.position = start;
            gameObject.SetActive(true);
        }

        public void KnockDown()
        {
            if (falling || t < 1f) return;
            RaycastHit hit;
            Vector3 p = transform.position;
            float y = 0.5f;
            // Off whatever it's on, to the ground just beside it.
            Vector3 beside = p + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
            if (Physics.Raycast(beside + Vector3.up * 1f, Vector3.down, out hit, 12f, ~0, QueryTriggerInteraction.Ignore)) y = hit.point.y + 0.5f;
            from = p;
            to = new Vector3(beside.x, Mathf.Min(y, p.y), beside.z);
            t = 0f;
            flyTime = 0.8f;
            falling = true;
            FxBurst.Spawn(FxBurst.Kind.Threads, p, new Color(0.95f, 0.95f, 0.9f));
        }

        void Update()
        {
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / flyTime);
                Vector3 p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                p.y += Mathf.Sin(t * Mathf.PI) * (falling ? 0.4f : 3f);
                transform.position = p;
                if (t >= 1f) falling = false;
            }
            fall += Time.deltaTime;
            transform.rotation = Quaternion.Euler(Mathf.Sin(fall * 2.3f) * 18f, fall * 25f, Mathf.Sin(fall * 1.7f) * 12f);
        }

        protected override void OnPlayerEnter(PatchworkPlayer player)
        {
            if (t < 0.6f) return;
            Sfx.Play(SfxId.Collect, 0.5f);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, transform.position, new Color(0.9f, 0.95f, 1f));
            gameObject.SetActive(false);
            if (owner != null) owner.Gathered(this);
        }
    }
}
