using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The joust at the Lists. Hop on the waiting horse and ride three passes against a rival:
    //   - spur on in time with the hoofbeats (Jump): four stamps on the spot to get up steam,
    //     then both horses fly at each other flat out;
    //   - steer the lance (stick, WASD or mouse) onto the target on their shield, which won't
    //     keep still, and keep it there until you meet.
    // Dead centre at full gallop knocks them clean off their horse (3 points), a good hit breaks
    // your lance (2), a scrape is 1. Highest score after three passes wins; a tie means another.
    // Beat Squire Bodkin and Dame Bobbin and you get to face Sir Thimble himself.
    [DefaultExecutionOrder(50)]   // after the game itself, so Escape on a card only closes the card
    public class JoustGame : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        static JoustGame current;
        public static void ResetStatics() { Busy = false; current = null; }

        // A rival: how far and fast their shield wanders, whether they feint, and how well they hit.
        class Rival
        {
            public string Name, Boast, Beaten, Won;
            public Color Col;
            public float Reach, Pace, Aim;   // Aim: 0..1
            public bool Feints;
            public int Points;
        }

        static readonly Rival[] Rivals =
        {
            new Rival { Name = "Squire Bodkin", Col = new Color(0.36f, 0.5f, 0.78f), Reach = 0.12f, Pace = 0.6f, Aim = 0.3f, Points = 500,
                Boast = "First joust for both of us, is it? Oh good. I mean... en garde!", Beaten = "I've still got both boots on! I call that a success.", Won = "I won? I WON! Did anyone see that?" },
            new Rival { Name = "Dame Bobbin", Col = new Color(0.62f, 0.42f, 0.8f), Reach = 0.24f, Pace = 0.88f, Aim = 0.55f, Points = 800,
                Boast = "Sit up, chin down, and do try to stay on. It's tidier.", Beaten = "Nicely ridden. I shall be telling everyone it was the wind.", Won = "A good seat, dear. Now try pointing the lance at me." },
            new Rival { Name = "Sir Thimble", Col = new Color(0.85f, 0.32f, 0.32f), Reach = 0.28f, Pace = 1.02f, Aim = 0.72f, Feints = true, Points = 1200,
                Boast = "Three years champion! Well, two. Watch the shield, little one. It moves.", Beaten = "Unthinkable! ...Would you sign my lance?", Won = "Ha! Champion still. Same time tomorrow?" },
        };

        // Set by the level builder.
        public Vector3 Centre;                       // the middle of the lane
        public YarnHorse Mine, Theirs;
        public Transform Lance, LanceEnd, TheirLance, TheirLanceEnd, Shield;
        public readonly List<Transform> Knights = new List<Transform>();       // one for each rival, on the other horse
        public readonly List<ToyNpc> Standing = new List<ToyNpc>();            // the same rival on foot (or null)
        public readonly List<Transform> Fans = new List<Transform>();
        public UseSpot Spot;

        enum State { Idle, Brief, Ready, Charge, Hit, Final }
        State state;
        const float MyStart = -23.5f, TheirStart = 22f, MyMeet = -1.6f, TheirMeet = 1f, LaneZ = 1.3f, Beat = 0.6f;
        const float WindUp = Beat * 4f;   // stamping on the spot, getting up steam, before they're off
        const float Bull = 0.17f, Good = 0.4f, Scrape = 0.72f;

        float t, myX, theirX, ride, power, speed, slow = 1f, couch, cheer, fanT;
        float beatClock, tapFlash, wobble, feint, star0Turn;
        int beatNow, tappedBeat, counted, pass, mine, theirs, rival, gotMine, gotTheirs;
        Vector2 aim, aimVel, star, starHome, starFrom;
        string tapWord = "", shout = "", subShout = "";
        Color tapCol, shoutCol;
        float shoutAge = 99f;
        bool away, wanted, won, feinted, unhorsed, landed, revealed;
        Vector3 knightHome, thrownFrom;
        readonly List<Vector3> fanHomes = new List<Vector3>();

        // Leaving with Cancel is offered here, so Pause (which is Escape too) waits.
        public static bool OffersLeave { get { return Busy && current != null && (current.state == State.Brief || current.state == State.Final); } }

        static string Flag(int i) { return "joust_beat_" + i; }

        void Start()
        {
            foreach (var f in Fans) fanHomes.Add(f.localPosition);
            if (Knights.Count > 0) knightHome = Knights[0].localPosition;
            rival = NextRival();
            NewPass();
            ShowKnight(1 % Mathf.Max(1, Knights.Count));   // (Dame Bobbin waits in the saddle)
            if (Spot != null) Spot.Used = p => { if (!Busy) wanted = true; };
        }

        void OnDisable()
        {
            if (Busy && current == this) LetGo(false, true);
        }

        int NextRival()
        {
            for (int i = 0; i < Rivals.Length; i++) if (!GameState.IsHintSeen(Flag(i))) return i;
            return Rivals.Length - 1;
        }

        void ShowKnight(int which)
        {
            for (int i = 0; i < Knights.Count; i++)
            {
                Knights[i].gameObject.SetActive(i == which);
                Knights[i].localPosition = knightHome;
                Knights[i].localRotation = Quaternion.identity;
            }
        }

        // ---------------------------------------------------------------- Starting and stopping

        void Begin(PatchworkGame game)
        {
            wanted = false;
            if (Busy) return;
            if (TimedChallenge.Running != null || ThreadRace.Running != null)
            {
                game.ShowToast("Finish your race first, then ride!");
                return;
            }
            if (YarnHorse.Ridden != null) YarnHorse.Ridden.Dismount(false);
            Busy = true;
            current = this;
            Spot.gameObject.SetActive(false);
            var p = game.Player;
            p.Motor.ExternalControl = true;
            p.Motor.Velocity = Vector3.zero;
            p.Visuals.RideHeight = YarnHorse.BackHeight;
            PatchModel.Riding = true;
            PatchModel.RideGrip = Lance;
            Sfx.PlayPitched(SfxId.Neigh, 0.3f, Mine.Pitch);
            FxBurst.Spawn(FxBurst.Kind.Puff, Mine.transform.position + Vector3.up * 0.6f, Color.white);
            NewBout(NextRival());
            game.Player.Motor.Teleport(MySpot(), 90f);
            var cam = game.CameraRig;
            cam.ShowcaseBlendSpeed = 2.5f;
            Film(game);
            cam.Showcase = true;
        }

        void NewBout(int who)
        {
            rival = Mathf.Clamp(who, 0, Rivals.Length - 1);
            for (int i = 0; i < Standing.Count; i++) if (Standing[i] != null) Standing[i].gameObject.SetActive(i != rival);
            pass = 0; mine = 0; theirs = 0;
            shoutAge = 99f;
            NewPass();
            Go(State.Brief);
        }

        void NewPass()
        {
            ride = 0f; power = 0.15f; speed = 0f; slow = 1f; couch = 0f; wobble = 0f;
            myX = MyStart; theirX = TheirStart;
            away = false; unhorsed = false; landed = false; revealed = false; feinted = false; feint = 0f;
            beatClock = 0f; beatNow = 0; tappedBeat = -1; counted = -1;
            tapWord = "";
            aim = new Vector2(Random.Range(-0.7f, 0.7f), Random.value < 0.5f ? -0.75f : 0.75f);
            aimVel = Vector2.zero;
            starHome = starFrom = PickStar();
            star0Turn = Random.value * 10f;
            star = starHome;
            LanceEnd.gameObject.SetActive(true);
            TheirLanceEnd.gameObject.SetActive(true);
            Shield.gameObject.SetActive(true);
            ShowKnight(rival);
            Place(true);
        }

        static Vector2 PickStar()
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.15f, 0.42f);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        void Go(State s) { state = s; t = 0f; }

        // Hands control back. `tidy`: also put Patch down beside the horse.
        // `closing`: the level itself is going, so there's nothing to set out again.
        void LetGo(bool tidy, bool closing = false)
        {
            Busy = false;
            if (current == this) current = null;
            state = State.Idle;
            PatchModel.Riding = false;
            PatchModel.RideSpeed = 0f;
            PatchModel.RideGrip = null;
            foreach (var n in Standing) if (n != null) n.gameObject.SetActive(true);
            var game = PatchworkGame.Instance;
            if (game != null && game.Player != null)
            {
                game.Player.Visuals.RideHeight = 0f;
                game.Player.Motor.ExternalControl = false;
                if (tidy) game.Player.Motor.Teleport(Centre + new Vector3(-22.6f, 0.06f, -3.4f), 60f);
            }
            if (game != null && game.CameraRig != null)
            {
                game.CameraRig.Rumble = 0f;
                Widen(game, 0f);
                game.CameraRig.Showcase = false;
                if (tidy) { game.CameraRig.SnapShowcase(); game.CameraRig.SnapBehind(60f); }
            }
            if (closing) return;
            rival = NextRival();
            NewPass();
            state = State.Idle;
            ShowKnight(1 % Mathf.Max(1, Knights.Count));
            if (Spot != null) Spot.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- Each frame

        Vector3 MySpot() { return Centre + new Vector3(myX, 0.04f, -LaneZ); }
        Vector3 TheirSpot() { return Centre + new Vector3(theirX, 0.04f, LaneZ); }

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Cheering(dt);
            if (!Busy)
            {
                if ((game.Player.transform.position - Centre).sqrMagnitude < 90f * 90f) { Mine.Gallop(0f, dt); Theirs.Gallop(0f, dt); Lances(); }
                if (wanted && game.Mode == UIMode.Gameplay) Begin(game);
                return;
            }
            if (game.Mode == UIMode.Loading) { LetGo(false, true); return; }
            if (game.Mode != UIMode.Gameplay) return;
            // Sent somewhere else from the pause menu: that's the end of the bout.
            if ((game.Player.transform.position - MySpot()).sqrMagnitude > 64f) { LetGo(false); return; }

            t += dt;
            shoutAge += dt;
            tapFlash = Mathf.MoveTowards(tapFlash, 0f, dt * 3f);
            bool tap = game.Input.Jump.WasPressedThisFrame();
            switch (state)
            {
                case State.Brief:
                    if (t > 0.35f && tap) { Sfx.Play(SfxId.MenuConfirm, 0.5f); Go(State.Ready); }
                    else if (t > 0.35f && game.Input.Cancel.WasPressedThisFrame()) { game.Blackout(1f); LetGo(true); return; }
                    break;
                case State.Ready: Ready(); break;
                case State.Charge: Charge(game, tap, dt); break;
                case State.Hit: AfterHit(game, dt); break;
                case State.Final:
                    if (t > 0.8f && tap)
                    {
                        Sfx.Play(SfxId.MenuConfirm, 0.5f);
                        game.Blackout(1f);
                        NewBout(won ? Mathf.Min(rival + 1, Rivals.Length - 1) : rival);
                    }
                    else if (t > 0.8f && game.Input.Cancel.WasPressedThisFrame()) { game.Blackout(1f); LetGo(true); return; }
                    break;
            }

            bool moving = state == State.Charge || state == State.Hit;
            float legs = !moving ? 0f : state == State.Charge && t < WindUp ? 2.5f + power * 6f : speed * slow + 0.3f;
            Mine.Gallop(legs, dt);
            Theirs.Gallop(legs, dt);
            Mine.Carry(game.Player, moving ? speed * slow : 0f);
            Place(false);
            game.Player.Motor.ExternalControl = true;
            game.Player.Motor.Teleport(MySpot(), 90f);
            Film(game);
        }

        // "Three... two... one..." on the drum, at the speed the hooves will go.
        void Ready()
        {
            int n = Mathf.FloorToInt((t - 0.35f) / Beat);
            if (n != counted && n >= 0)
            {
                counted = n;
                if (n < 3)
                {
                    Shout((3 - n).ToString(), "", Color.white);
                    Sfx.PlayPitched(SfxId.Drum, 0.55f, 0.9f + n * 0.08f);
                }
            }
            if (n >= 3)
            {
                Shout("SPUR ON!", "", new Color(1f, 0.82f, 0.3f));
                Sfx.PlayPitched(SfxId.Neigh, 0.3f, Mine.Pitch);
                Sfx.Play(SfxId.PrizeFanfare, 0.25f);
                cheer = Mathf.Max(cheer, 1f);
                Go(State.Charge);
            }
        }

        void Charge(PatchworkGame game, bool tap, float dt)
        {
            var r = Rivals[rival];
            // The hoofbeats. One tap each: bang on is best, early or late costs a little.
            beatClock += dt;
            int near = Mathf.RoundToInt(beatClock / Beat);
            float off = Mathf.Abs(beatClock - near * Beat);
            if (Mathf.FloorToInt(beatClock / Beat) != beatNow)
            {
                beatNow = Mathf.FloorToInt(beatClock / Beat);
                Sfx.PlayPitched(SfxId.Clop, 0.34f, 0.85f + power * 0.35f);
                FxBurst.Spawn(FxBurst.Kind.Puff, MySpot() + new Vector3(-0.7f, 0.15f, 0f), Dust);
                if (tappedBeat < beatNow - 1 && beatNow > 1) power = Mathf.Max(0.1f, power - 0.03f);
            }
            if (tap && near > 0)
            {
                if (near == tappedBeat || off > 0.18f) { Tapped("Steady...", new Color(1f, 0.6f, 0.55f), -0.05f); Sfx.PlayPitched(SfxId.Clack, 0.25f, 0.7f); }
                else if (off < 0.09f) { Tapped("Perfect!", new Color(1f, 0.85f, 0.35f), 0.11f); Sfx.PlayPitched(SfxId.Xylo, 0.4f, 1f + power * 0.8f); }
                else { Tapped("Good", new Color(0.7f, 0.95f, 0.75f), 0.065f); Sfx.PlayPitched(SfxId.Xylo, 0.25f, 0.8f + power * 0.6f); }
                tappedBeat = near;
            }
            power = Mathf.Clamp01(power + dt * 0.02f);
            float run = t - WindUp;
            if (run >= 0f && !away)
            {
                away = true;
                Shout("CHARGE!", "", new Color(1f, 0.82f, 0.3f));
                Sfx.PlayPitched(SfxId.Neigh, 0.35f, Mine.Pitch * 1.1f);
                Sfx.Play(SfxId.Whoosh, 0.6f);
                game.CameraRig.Kick(0.5f);
                Haptics.Pulse(0.5f, 0.6f, 0.2f);
                cheer = Mathf.Max(cheer, 2.5f);
                FxBurst.Spawn(FxBurst.Kind.Puff, MySpot() + new Vector3(-1f, 0.3f, 0f), Dust);
                FxBurst.Spawn(FxBurst.Kind.Puff, TheirSpot() + new Vector3(1f, 0.3f, 0f), Dust);
            }
            // Each of them: so they close at twice this.
            speed = run < 0f ? 0f : Mathf.Lerp(9f, 16f, power) * Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(run / 0.45f));
            ride = Mathf.Min(1f, ride + speed * dt / (MyMeet - MyStart));
            myX = Mathf.Lerp(MyStart, MyMeet, ride);
            theirX = Mathf.Lerp(TheirStart, TheirMeet, ride);
            couch = Mathf.MoveTowards(couch, run > -0.6f ? 1f : 0f, dt * 1.8f);

            // Their shield never quite keeps still (and Sir Thimble's jumps at the last moment).
            if (r.Feints && !feinted && ride > 0.3f)
            {
                feinted = true;
                starFrom = starHome;
                starHome = -starHome.normalized * Random.Range(0.25f, 0.42f);
                feint = 1f;
                Sfx.Play(SfxId.Whoosh, 0.4f);
            }
            feint = Mathf.MoveTowards(feint, 0f, dt * 3f);
            Vector2 home = Vector2.Lerp(starHome, starFrom, Mathf.SmoothStep(0f, 1f, feint));
            float s = t * r.Pace + star0Turn;
            star = home + new Vector2(Mathf.Sin(s * 2.1f), Mathf.Sin(s * 1.6f + 1.2f)) * r.Reach;

            // The lance: heavy, so it drifts, droops a little and jogs with the horse.
            Vector2 push = game.Input.Move.ReadValue<Vector2>() + game.Input.LookStick.ReadValue<Vector2>();
            aimVel += Vector2.ClampMagnitude(push, 1f) * 8.5f * dt;
            aimVel.y -= 0.35f * dt;
            aimVel *= Mathf.Exp(-3.4f * dt);
            aim += aimVel * dt;
            if (Cursor.lockState == CursorLockMode.Locked) aim += game.Input.LookMouse.ReadValue<Vector2>() * 0.0028f;
            aim.x = Mathf.Clamp(aim.x, -1f, 1f);
            aim.y = Mathf.Clamp(aim.y, -1f, 1f);
            wobble += dt * (6f + power * 5f);

            if (ride >= 1f) Meet(game);
        }

        void Tapped(string word, Color c, float gain)
        {
            tapWord = word;
            tapCol = c;
            tapFlash = 1f;
            power = Mathf.Clamp01(power + gain);
        }

        static readonly Color Dust = new Color(0.93f, 0.86f, 0.68f);

        // Where the point of the lance really is, jogging and all.
        Vector2 Point()
        {
            float jog = state == State.Charge ? 0.025f + 0.035f * power : 0f;
            return aim + new Vector2(Mathf.Sin(wobble * 0.9f), Mathf.Abs(Mathf.Sin(wobble)) - 0.5f) * jog;
        }

        void Meet(PatchworkGame game)
        {
            var r = Rivals[rival];
            float miss = Vector2.Distance(Point(), star);
            gotMine = miss < Bull ? (power > 0.62f ? 3 : 2) : miss < Good ? 2 : miss < Scrape ? 1 : 0;
            float roll = Random.value;
            gotTheirs = roll < r.Aim * 0.55f ? 2 : roll < r.Aim * 0.55f + 0.38f ? 1 : 0;
            if (gotMine == 3) gotTheirs = Mathf.Min(gotTheirs, 1);
            pass++;
            mine += gotMine;
            unhorsed = gotMine == 3;
            Vector3 at = Shield.position;
            Color c = r.Col;
            switch (gotMine)
            {
                case 3: Shout("UNHORSED!", "Dead centre at full gallop: 3 points", new Color(1f, 0.82f, 0.3f)); break;
                case 2: Shout(miss < Bull ? "BULLSEYE!" : "LANCE BROKEN!", miss < Bull ? "2 points (go faster to knock them off!)" : "2 points", new Color(1f, 0.82f, 0.3f)); break;
                case 1: Shout("A scrape!", "1 point", new Color(0.75f, 0.92f, 1f)); break;
                default: Shout("Missed!", "Nothing but air", new Color(1f, 0.75f, 0.7f)); break;
            }
            if (gotMine >= 2)
            {
                game.HitStop(0.12f);
                game.CameraRig.Kick(0.9f);
                LanceEnd.gameObject.SetActive(false);
                FxBurst.Spawn(FxBurst.Kind.Scraps, at, c);
                FxBurst.Spawn(FxBurst.Kind.Threads, at, new Color(1f, 0.93f, 0.75f));
                FxBurst.Spawn(FxBurst.Kind.Sparkle, at, new Color(1f, 0.85f, 0.4f));
                Sfx.Play(SfxId.Drum, 0.9f);
                Sfx.Play(SfxId.Clack, 0.8f);
                Haptics.Pulse(0.8f, 0.7f, 0.25f);
                cheer = Mathf.Max(cheer, unhorsed ? 3.5f : 2.2f);
                Sfx.Play(SfxId.Collect, 0.4f);
            }
            else if (gotMine == 1)
            {
                game.CameraRig.Kick(0.35f);
                FxBurst.Spawn(FxBurst.Kind.Scraps, at, c);
                Sfx.Play(SfxId.Clack, 0.7f);
                Haptics.Pulse(0.4f, 0.3f, 0.12f);
                cheer = Mathf.Max(cheer, 1f);
            }
            else Sfx.Play(SfxId.Whoosh, 0.6f);
            if (unhorsed)
            {
                Shield.gameObject.SetActive(false);
                Sfx.PlayPitched(SfxId.Boing, 0.6f, 0.9f);
                thrownFrom = Knights[rival].position;
            }
            // (Points for each hit until this rival's been beaten once.)
            if (gotMine > 0 && !GameState.IsHintSeen(Flag(rival))) ScoreKeeper.Bonus(gotMine * 50, at + Vector3.up);
            slow = 0.22f;
            Go(State.Hit);
        }

        void AfterHit(PatchworkGame game, float dt)
        {
            slow = Mathf.MoveTowards(slow, 1f, dt * (t < 0.7f ? 0.15f : 1.6f));
            // On down the lane, pulling up before the end.
            float left = 14.5f - myX;
            speed = Mathf.Min(speed, 0.4f + Mathf.Max(0f, left) * 1.4f);
            myX = Mathf.Min(14.5f, myX + speed * slow * dt);
            theirX = Mathf.Max(-14.5f, theirX - speed * slow * dt);
            couch = Mathf.MoveTowards(couch, 0f, dt * (t > 0.6f ? 1.5f : 0f));

            if (unhorsed)
            {
                // Off they go: up, over and sat down in the sand with a puff.
                float k = Mathf.Clamp01(t * Mathf.Lerp(0.55f, 0.9f, Mathf.Clamp01(t)));
                Vector3 land = new Vector3(thrownFrom.x + 3.4f, Centre.y + 0.05f, Centre.z + 2f);
                var kn = Knights[rival];
                kn.position = Vector3.Lerp(thrownFrom, land, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f;
                kn.rotation = Quaternion.Euler(k < 1f ? -k * 440f : -80f, 270f, 0f);
                if (k >= 1f && !landed) { landed = true; FxBurst.Spawn(FxBurst.Kind.Poof, land + Vector3.up * 0.4f, new Color(0.95f, 0.88f, 0.7f)); Sfx.Play(SfxId.Land, 0.8f); }
            }
            if (!revealed && t > 1.5f)
            {
                revealed = true;
                theirs += gotTheirs;
                string who = Rivals[rival].Name;
                subShout = gotTheirs == 2 ? who + " breaks a lance on you: 2" : gotTheirs == 1 ? who + " scrapes your shoulder: 1" : who + " misses you!";
                if (gotTheirs > 0)
                {
                    game.Player.Visuals.PunchScale(new Vector3(1.2f, 0.8f, 1.2f));
                    Sfx.Play(SfxId.Clack, 0.5f);
                    if (gotTheirs == 2) { TheirLanceEnd.gameObject.SetActive(false); FxBurst.Spawn(FxBurst.Kind.Scraps, game.Player.Motor.Center + Vector3.up, Rivals[rival].Col); game.CameraRig.Kick(0.4f); }
                }
            }
            if (t < 3.6f) return;
            bool over = pass >= 3 && mine != theirs || pass >= 6;
            game.Blackout(1f);
            if (!over) { NewPass(); Go(State.Ready); return; }
            Finish(game);
        }

        void Finish(PatchworkGame game)
        {
            won = mine > theirs;
            NewPass();
            Go(State.Final);
            shoutAge = 99f;
            if (!won) { Sfx.Voice(SfxId.VoiceAww, game.Player.Forms.Current, 0.5f); return; }
            Vector3 at = MySpot() + Vector3.up * 2.4f;
            Sfx.Play(SfxId.Complete, 0.7f);
            Sfx.Voice(SfxId.VoiceYay, game.Player.Forms.Current, 0.5f);
            cheer = 5f;
            Color[] confetti = { new Color(1f, 0.5f, 0.55f), new Color(1f, 0.85f, 0.35f), new Color(0.5f, 0.75f, 1f) };
            foreach (var c in confetti) FxBurst.Spawn(FxBurst.Kind.Scraps, at, c);
            bool first = !GameState.IsHintSeen(Flag(rival));
            ScoreKeeper.Bonus(first ? Rivals[rival].Points : 100, at);
            if (!first) return;
            GameState.SetHintSeen(Flag(rival));
            if (rival == Rivals.Length - 1)
            {
                Merits.Earn(Merits.Id.KnightOfTheLists);
                Prizes.GrantSticker(StickerId.Shield);
            }
        }

        void Shout(string words, string sub, Color c) { shout = words; subShout = sub; shoutCol = c; shoutAge = 0f; }

        // ---------------------------------------------------------------- Horses, lances, camera

        void Place(bool still)
        {
            Mine.transform.SetPositionAndRotation(MySpot(), Quaternion.Euler(0f, 90f, 0f));
            Theirs.transform.SetPositionAndRotation(TheirSpot(), Quaternion.Euler(0f, 270f, 0f));
            if (still) { Mine.Gallop(0f, 0f); Theirs.Gallop(0f, 0f); }
            Lances();
        }

        void Lances()
        {
            // Both are held on the side nearest the barrier: pointing at the sky until the charge.
            float k = Mathf.SmoothStep(0f, 1f, couch);
            Vector2 p = Point();
            Vector3 grip = Mine.Body.TransformPoint(new Vector3(-0.44f, 1.82f, 0.2f));
            Vector3 to = Shield.position + new Vector3(0f, p.y * 0.4f, -p.x * 0.35f) - grip;
            Vector3 up = Mine.transform.TransformDirection(new Vector3(-0.08f, 1f, 0.22f));
            Point(Lance, grip, Vector3.Slerp(up.normalized, to.normalized, k));
            grip = Theirs.Body.TransformPoint(new Vector3(-0.52f, 1.66f, 0.2f));
            to = Mine.Body.TransformPoint(new Vector3(-0.1f, 1.9f, 0f)) - grip;
            up = Theirs.transform.TransformDirection(new Vector3(-0.08f, 1f, 0.22f));
            Point(TheirLance, grip, Vector3.Slerp(up.normalized, to.normalized, k));
        }

        static void Point(Transform lance, Vector3 grip, Vector3 dir)
        {
            lance.SetPositionAndRotation(grip, Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up));
        }

        void Film(PatchworkGame game)
        {
            var cam = game.CameraRig;
            cam.Showcase = true;   // (Photo Mode lets go of it)
            Vector3 me = MySpot(), them = TheirSpot();
            float fast = state == State.Charge ? Mathf.Clamp01(speed / 13f) : 0f;
            cam.Rumble = state == State.Charge ? 0.03f + power * 0.05f + fast * 0.12f : 0f;
            Widen(game, fast);
            if (state == State.Brief)
            {
                // A look down the lane at who's waiting at the far end.
                cam.ShowcasePosition = them + new Vector3(-4.8f, 2.2f, 2.3f);
                cam.ShowcaseLookAt = them + new Vector3(0f, 1.7f, 0f);
            }
            else if (state == State.Hit && t < 1.6f)
            {
                // The big moment from the side, in slow motion.
                float x = Centre.x + (MyMeet + TheirMeet) * 0.5f + t * 0.5f;
                cam.ShowcasePosition = new Vector3(x + 0.6f, Centre.y + 2.1f, Centre.z - 6.1f + t * 0.3f);
                cam.ShowcaseLookAt = new Vector3(x, Centre.y + 1.9f, Centre.z);
            }
            else if (state == State.Final)
            {
                float a = 0.5f + t * 0.12f;
                cam.ShowcasePosition = me + new Vector3(Mathf.Cos(a) * 5f, 2.4f, -Mathf.Sin(a) * 4.4f);
                cam.ShowcaseLookAt = me + Vector3.up * 1.7f;
            }
            else
            {
                // Behind the shoulder, dropping in low and close as they pick up speed.
                close = Mathf.MoveTowards(close, fast, Time.deltaTime * 2.2f);
                cam.ShowcasePosition = me + Vector3.Lerp(new Vector3(-4.8f, 3.5f, -1.8f), new Vector3(-3.7f, 2.9f, -1.5f), close);
                cam.ShowcaseLookAt = me + new Vector3(8f, 1.5f, 1.4f);
            }
        }

        // The view opens out with speed: it's most of what makes it feel fast.
        float close, plainView, wide;

        void Widen(PatchworkGame game, float fast)
        {
            var c = game.CameraRig.GetComponentInChildren<Camera>();
            if (c == null) c = Camera.main;
            if (c == null) return;
            if (plainView <= 0f) plainView = c.fieldOfView;
            wide = Busy ? Mathf.MoveTowards(wide, fast, Time.deltaTime * (fast > wide ? 2.5f : 6f)) : 0f;
            c.fieldOfView = plainView + 20f * Mathf.SmoothStep(0f, 1f, wide);
        }

        void Cheering(float dt)
        {
            fanT += dt;
            cheer = Mathf.Max(0f, cheer - dt);
            for (int i = 0; i < Fans.Count && i < fanHomes.Count; i++)
            {
                float ph = i * 1.7f;
                float hop = cheer > 0f ? Mathf.Abs(Mathf.Sin(fanT * 9f + ph)) * 0.45f : Mathf.Abs(Mathf.Sin(fanT * 2f + ph)) * 0.04f;
                Fans[i].localPosition = fanHomes[i] + Vector3.up * hop;
                Fans[i].localRotation = Quaternion.Euler(0f, 180f, cheer > 0f ? Mathf.Sin(fanT * 12f + ph) * 12f : 0f);
            }
        }

        // ---------------------------------------------------------------- On screen

        public static void Draw(bool kb) { if (Busy && current != null) current.DrawBout(kb); }

        static readonly Color MineCol = new Color(0.98f, 0.6f, 0.3f);

        void DrawBout(bool kb)
        {
            float W = UIKit.Width, H = UIKit.Height;
            var r = Rivals[rival];
            var ink = UIKit.Ink;
            if (state == State.Charge && wide > 0.05f) DrawRush(W, H);
            if (state != State.Brief) DrawScores(W, r, ink);
            if (state == State.Charge) { DrawTarget(new Vector2(W * 0.5f + 470f, H * 0.56f), r); DrawBeat(new Vector2(W * 0.5f, H - 190f), kb, ink); }
            if (shoutAge < 2.8f && state != State.Final && state != State.Brief)
            {
                float a = Mathf.Clamp01((2.8f - shoutAge) / 0.4f), grow = UIKit.EaseOutBack(Mathf.Clamp01(shoutAge / 0.22f));
                if (state == State.Charge) a *= Mathf.Clamp01((1f - shoutAge) / 0.3f);
                if (state == State.Ready) a *= Mathf.Clamp01((Beat - shoutAge) / 0.15f);
                UIKit.Label(new Rect(0f, H * 0.2f, W, 110f), shout, UIKit.Style(Mathf.RoundToInt(84f * Mathf.Max(0.05f, grow)), true, TextAnchor.MiddleCenter, new Color(shoutCol.r, shoutCol.g, shoutCol.b, a)), true);
            }
            if (state == State.Hit && !string.IsNullOrEmpty(subShout) && t < 3.4f)
                UIKit.Label(new Rect(0f, H * 0.2f + 104f, W, 44f), subShout, UIKit.Style(30, true, TextAnchor.MiddleCenter, Color.white), true);
            if (state == State.Brief) DrawCard(W, H, kb, r, ink);
            if (state == State.Final) DrawResult(W, H, kb, r, ink);
        }

        // Threads of wind streaming past the edges of the screen.
        void DrawRush(float W, float H)
        {
            for (int i = 0; i < 18; i++)
            {
                float seed = Mathf.Repeat(i * 0.618f, 1f), run = Mathf.Repeat(t * (1.6f + seed) + seed * 7f, 1f);
                float side = i % 2 == 0 ? 1f : -1f, y = H * (0.08f + 0.84f * Mathf.Repeat(i * 0.377f, 1f));
                float len = (90f + 190f * run) * wide, x = W * 0.5f + side * Mathf.Lerp(W * 0.3f, W * 0.56f, run);
                UIKit.Fill(new Rect(side > 0f ? x : x - len, y, len, 3f + 2f * run), new Color(1f, 0.98f, 0.92f, 0.4f * wide * Mathf.Sin(run * Mathf.PI)), 2f);
            }
        }

        void DrawScores(float W, Rival r, Color ink)
        {
            var p = new Rect((W - 640f) * 0.5f, 22f, 640f, 96f);
            UIKit.Panel(p, new Color(0.99f, 0.95f, 0.87f, 0.95f), UIKit.Thread, 20f);
            UIKit.Fill(new Rect(p.x + 14f, p.y + 18f, 10f, 60f), MineCol, 5f);
            UIKit.Fill(new Rect(p.xMax - 24f, p.y + 18f, 10f, 60f), r.Col, 5f);
            UIKit.Label(new Rect(p.x + 40f, p.y + 16f, 170f, 64f), "Patch", UIKit.Style(28, true, TextAnchor.MiddleLeft, ink));
            UIKit.Label(new Rect(p.xMax - 240f, p.y + 16f, 200f, 64f), r.Name, UIKit.Style(26, true, TextAnchor.MiddleRight, ink));
            UIKit.Label(new Rect(p.x + 200f, p.y + 6f, 240f, 52f), mine + "  -  " + theirs, UIKit.Style(42, true, TextAnchor.MiddleCenter, ink));
            int now = Mathf.Max(1, state == State.Hit || state == State.Final ? pass : pass + 1);
            UIKit.Label(new Rect(p.x + 200f, p.y + 52f, 240f, 26f), now <= 3 ? "Pass " + now + " of 3" : "Tie-break!", UIKit.Style(18, true, TextAnchor.MiddleCenter, new Color(ink.r, ink.g, ink.b, 0.75f)));
        }

        // Their shield, close up: rings round the spot to hit, and the point of your lance.
        void DrawTarget(Vector2 c, Rival r)
        {
            const float size = 190f;   // pixels for 1.0
            float show = UIKit.EaseOutBack(Mathf.Clamp01(t / 0.35f));
            var box = new Rect(c.x - 215f * show, c.y - 225f * show, 430f * show, 450f * show);
            UIKit.Panel(box, new Color(r.Col.r * 0.55f + 0.1f, r.Col.g * 0.55f + 0.1f, r.Col.b * 0.55f + 0.1f, 0.88f), new Color(1f, 0.95f, 0.85f, 0.9f), 60f);
            if (t < 0.25f) return;
            Vector2 s = c + new Vector2(star.x, -star.y) * size;
            UIKit.Circle(s, Scrape * 2f * size, new Color(0.98f, 0.94f, 0.86f, 0.95f));
            UIKit.Circle(s, Good * 2f * size, new Color(r.Col.r, r.Col.g, r.Col.b, 1f));
            UIKit.Circle(s, Bull * 2f * size, new Color(1f, 0.82f, 0.28f, 1f));
            Vector2 q = Point();
            Vector2 l = c + new Vector2(q.x, -q.y) * size;
            float off = Vector2.Distance(q, star);
            Color glow = off < Bull ? new Color(1f, 1f, 1f, 1f) : off < Good ? new Color(1f, 0.95f, 0.7f, 1f) : new Color(1f, 0.75f, 0.7f, 1f);
            UIKit.CircleOutline(l, 62f, new Color(0.15f, 0.1f, 0.15f, 0.9f), 9f);
            UIKit.CircleOutline(l, 58f, glow, 5f);
            UIKit.Circle(l, 16f, new Color(0.15f, 0.1f, 0.15f, 0.9f));
            UIKit.Circle(l, 11f, glow);
            UIKit.Label(new Rect(c.x - 215f, c.y + 228f, 430f, 34f), "Keep your lance on the gold", UIKit.Style(22, true, TextAnchor.MiddleCenter, Color.white), true);
        }

        // The hoofbeat: a ring closes on the button; press as they meet. Speed underneath.
        void DrawBeat(Vector2 c, bool kb, Color ink)
        {
            float phase = Mathf.Repeat(beatClock / Beat, 1f);
            float ring = Mathf.Lerp(230f, 96f, phase);
            float hitGlow = Mathf.Clamp01(1f - phase * 5f);
            UIKit.Circle(c, 104f + hitGlow * 16f, new Color(0.99f, 0.95f, 0.87f, 0.95f));
            UIKit.CircleOutline(c, 100f, new Color(1f, 0.8f, 0.3f, 1f), 6f);
            UIKit.CircleOutline(c, ring, new Color(1f, 1f, 1f, 0.25f + phase * 0.7f), 7f);
            float w = UIKit.PromptWidth(PromptAction.Jump, 46f, kb);
            UIKit.Prompt(c.x - w * 0.5f, c.y - 23f, 46f, PromptAction.Jump, kb);
            if (tapFlash > 0f)
                UIKit.Label(new Rect(c.x - 200f, c.y - 158f - (1f - tapFlash) * 24f, 400f, 44f), tapWord, UIKit.Style(34, true, TextAnchor.MiddleCenter, new Color(tapCol.r, tapCol.g, tapCol.b, Mathf.Clamp01(tapFlash * 2f))), true);
            var bar = new Rect(c.x - 230f, c.y + 84f, 460f, 26f);
            UIKit.Fill(new Rect(bar.x - 5f, bar.y - 5f, bar.width + 10f, bar.height + 10f), new Color(ink.r, ink.g, ink.b, 0.75f), 18f);
            UIKit.Fill(new Rect(bar.x, bar.y, Mathf.Max(26f, bar.width * power), bar.height), power > 0.62f ? new Color(1f, 0.8f, 0.3f) : new Color(0.55f, 0.8f, 0.95f), 13f);
            UIKit.Fill(new Rect(bar.x + bar.width * 0.62f - 2f, bar.y - 5f, 4f, bar.height + 10f), Color.white);
            UIKit.Label(new Rect(bar.x, bar.yMax + 6f, bar.width, 28f), power > 0.62f ? "Full gallop!" : "Speed", UIKit.Style(20, true, TextAnchor.MiddleCenter, Color.white), true);
        }

        void DrawCard(float W, float H, bool kb, Rival r, Color ink)
        {
            float k = UIKit.EaseOutCubic(Mathf.Clamp01(t / 0.35f));
            var p = new Rect((W - 900f) * 0.5f, H - 350f * k, 900f, 316f);
            UIKit.Panel(p, new Color(0.99f, 0.95f, 0.87f, 0.97f), UIKit.Thread);
            UIKit.Fill(new Rect(p.x + 34f, p.y + 26f, 12f, 76f), r.Col, 6f);
            UIKit.Label(new Rect(p.x + 62f, p.y + 18f, 780f, 48f), "You ride against " + r.Name, UIKit.Style(36, true, TextAnchor.MiddleLeft, ink));
            UIKit.Label(new Rect(p.x + 62f, p.y + 64f, 800f, 40f), "\"" + r.Boast + "\"", UIKit.Style(22, false, TextAnchor.MiddleLeft, new Color(ink.r, ink.g, ink.b, 0.8f)));
            UIKit.RichText(new Rect(p.x + 44f, p.y + 122f, 812f, 40f), "Press {Jump} on every hoofbeat, from the first stamp, to go faster.", 25, true, ink, kb);
            UIKit.RichText(new Rect(p.x + 44f, p.y + 164f, 812f, 40f), (kb ? "Use the mouse or WASD" : "Use either stick") + " to keep your lance on the gold spot.", 25, true, ink, kb);
            UIKit.RichText(new Rect(p.x + 44f, p.y + 206f, 812f, 40f), "Three passes. Fast and dead centre knocks them off!", 25, true, ink, kb);
            Choices(p, kb, "Ride!", ink);
        }

        void DrawResult(float W, float H, bool kb, Rival r, Color ink)
        {
            float k = UIKit.EaseOutCubic(Mathf.Clamp01((t - 0.3f) / 0.35f));
            var p = new Rect((W - 900f) * 0.5f, H - 290f * k, 900f, 256f);
            UIKit.Panel(p, new Color(0.99f, 0.95f, 0.87f, 0.97f), won ? new Color(0.95f, 0.72f, 0.2f, 0.95f) : UIKit.Thread);
            bool champion = won && rival == Rivals.Length - 1;
            string head = champion ? "Champion of the Lists!" : won ? "You beat " + r.Name + "!" : mine == theirs ? "Honours even!" : r.Name + " wins this one";
            UIKit.Label(new Rect(p.x, p.y + 22f, p.width, 60f), head, UIKit.Style(46, true, TextAnchor.MiddleCenter, ink));
            UIKit.Label(new Rect(p.x + 30f, p.y + 88f, p.width - 60f, 40f), mine == theirs ? "Not a stitch between you. Go again?" : r.Name + ": \"" + (won ? r.Beaten : r.Won) + "\"", UIKit.Style(23, false, TextAnchor.MiddleCenter, new Color(ink.r, ink.g, ink.b, 0.8f)));
            Choices(p, kb, champion ? "Ride again" : won ? "Next: " + Rivals[rival + 1].Name : "Try again", ink);
        }

        void Choices(Rect p, bool kb, string go, Color ink)
        {
            float w = UIKit.PromptLabel(p.x + 44f, p.yMax - 64f, 44f, PromptAction.Jump, go, kb, ink);
            UIKit.PromptLabel(p.x + 44f + w + 60f, p.yMax - 64f, 44f, PromptAction.Cancel, "Leave", kb, ink);
        }
    }
}
