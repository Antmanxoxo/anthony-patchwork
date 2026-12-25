using UnityEngine;

namespace Patchwork
{
    // Ninepins: a wooden lane, a big ball of yarn and nine toy soldiers standing in a diamond.
    // Hit the ball any way you like and it rolls off the way you were facing: a strike (the third
    // in a row sends it hardest), Water's long squirt, Wind's gust, or just running into it.
    // Two balls a rack, three racks a game:
    //   1. they stand still   2. the whole lot shuffles from side to side
    //   3. the front and back halves shuffle past each other
    // The low boards bounce the ball back, so a bank shot's as good as a straight one. The ball
    // always comes back by itself, and the soldiers always get up again, so it can't get stuck.
    // The ball and the pins have their own simple sums (Step) instead of the physics engine, so
    // the game's the same every time and can be tried out away from Unity.
    public class SkittleAlley : FormChore
    {
        public const float Length = 13.4f, HalfWidth = 1.75f, BallR = 0.5f, PinR = 0.2f, Foul = 2.2f;
        const int Pins9 = 9, King = 4;

        public Transform Lane;             // its origin is the ball's spot, +z towards the pins
        public Transform Ball;             // the ball's middle
        public Transform Roller;           // the part of it that turns
        public Collider BallSolid;
        public Transform[] Pins = new Transform[0];
        public Transform[] Pennants = new Transform[0];   // one for each rack, run up as they're cleared
        public float PennantLow = 0.7f, PennantHigh = 2.5f;

        public enum State { Ready, Rolling, Settling, Returning, Resetting }
        public State Now { get; private set; }
        public int Rack { get; private set; }
        public int Throw { get; private set; }
        public int Down { get; private set; }          // knocked over this rack
        public int Total { get; private set; }         // this game

        // (x across the lane, y along it.)
        public Vector2 BallAt, BallVel;
        readonly Vector2[] at = new Vector2[Pins9], vel = new Vector2[Pins9], tipDir = new Vector2[Pins9];
        readonly float[] tip = new float[Pins9];
        readonly bool[] down = new bool[Pins9], counted = new bool[Pins9];
        readonly int[] flagged = new int[3];
        float t, shuffle, rollSound;
        bool byHand;
        Vector2 flyFrom;

        // The diamond: 1, 2, 3, 2, 1, with the captain in the middle.
        public static Vector2 HomeOf(int i)
        {
            float[] x = { 0f, -0.58f, 0.58f, -1.16f, 0f, 1.16f, -0.58f, 0.58f, 0f };
            int[] row = { 0, 1, 1, 2, 2, 2, 3, 3, 4 };
            return new Vector2(x[i], 9f + row[i] * 0.84f);
        }

        void Start() { NewGame(); Show(0f); }

        // The first couple of games each visit pay in full; after that it's a few points, so it's
        // for fun and not the quickest way to fill a purse.
        int games;
        int Worth(int points) { return games < 2 ? points : Mathf.Max(1, points / 5); }

        public void NewGame()
        {
            Rack = 0;
            Total = 0;
            for (int i = 0; i < 3; i++) flagged[i] = 0;
            StandUp();
            BallHome();
            Now = State.Ready;
        }

        void StandUp()
        {
            Throw = 0;
            Down = 0;
            byHand = false;
            for (int i = 0; i < Pins9; i++)
            {
                down[i] = counted[i] = false;
                tip[i] = 0f;
                vel[i] = Vector2.zero;
                at[i] = HomeOf(i);
            }
        }

        void BallHome() { BallAt = Vector2.zero; BallVel = Vector2.zero; }

        // ---------------------------------------------------------------- Hitting it

        Vector2 ToLane(Vector3 world)
        {
            Vector3 p = Lane.InverseTransformPoint(world);
            return new Vector2(p.x, p.z);
        }
        Vector2 DirToLane(Vector3 dir)
        {
            Vector3 d = Lane.InverseTransformDirection(dir);
            return new Vector2(d.x, d.z);
        }

        protected override void OnStruck(FormType form, int move, Vector3 from, Vector3 aim)
        {
            if (Lane == null || (Lane.position - from).sqrMagnitude > 900f) return;
            if (CanHit && Reaches(form, move, from, aim, Ball.position, BallR) && Knocks.Ahead(form, move, from, aim, Ball.position))
            {
                Hit(ToLane(from), DirToLane(aim), move == 2 ? 15f : move == 1 ? 12f : 10.5f);
                Thwack(move == 2 ? 0.7f : 0.5f);
            }
            // Knocking them over by hand is fun, but it doesn't count.
            for (int i = 0; i < Pins9; i++)
                if (!down[i] && Reaches(form, move, from, aim, Lane.TransformPoint(new Vector3(at[i].x, 0.5f, at[i].y)), 0f)) ByHand(i, ToLane(from));
        }

        protected override void OnGust(Vector3 from, Vector3 dir)
        {
            if (Lane == null || !CanHit || !GustReaches(from, dir, Ball.position, 0.3f)) return;
            Hit(ToLane(from), DirToLane(dir), 13.5f);
            Thwack(0.5f);
        }

        public bool CanHit { get { return Now == State.Ready || Now == State.Rolling && BallAt.y < Foul + 1f; } }

        // Sends the ball off: half the way he's facing, half away from where he's standing.
        public void Hit(Vector2 from, Vector2 aim, float speed)
        {
            Vector2 away = BallAt - from;
            away = away.sqrMagnitude > 0.01f ? away.normalized : aim;
            Vector2 dir = away + aim.normalized * 1.2f;
            if (dir.sqrMagnitude < 0.01f) dir = aim;
            BallVel = dir.normalized * speed;
        }

        void Thwack(float volume)
        {
            Sfx.PlayPitched(SfxId.Drum, volume, 1.2f);
            FxBurst.Spawn(FxBurst.Kind.Threads, Ball.position, new Color(0.95f, 0.55f, 0.6f));
            var game = PatchworkGame.Instance;
            if (game != null) game.HitStop(0.03f);
        }

        void ByHand(int i, Vector2 from)
        {
            byHand = true;
            Vector2 away = at[i] - from;
            Topple(i, (away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up) * 3f, false);
        }

        // ---------------------------------------------------------------- The sums

        void Topple(int i, Vector2 push, bool counts)
        {
            if (down[i]) return;
            down[i] = true;
            counted[i] = counts;
            vel[i] = push;
            tipDir[i] = push.sqrMagnitude > 0.01f ? push.normalized : Vector2.up;
            tip[i] = 0.02f;
            if (counts) Down++;
            Toppled(i);
        }

        // One step of the ball and the pins. Nothing in here needs the rest of the game.
        public void Step(float dt)
        {
            shuffle += dt;
            // Standing soldiers shuffle about (from the second rack on).
            for (int i = 0; i < Pins9; i++)
            {
                if (down[i] || Now == State.Resetting) continue;
                float side = Rack == 0 ? 0f : Rack == 1 ? Mathf.Sin(shuffle * 1.5f) * 0.36f
                    : Mathf.Sin(shuffle * 1.9f) * 0.36f * (HomeOf(i).y < 10.5f ? 1f : -1f);
                at[i] = HomeOf(i) + Vector2.right * side;
            }
            // The ball: rolls, slows a little, and comes back off the side boards.
            BallAt += BallVel * dt;
            float edge = HalfWidth - BallR;
            if (Mathf.Abs(BallAt.x) > edge) { BallAt.x = Mathf.Sign(BallAt.x) * edge; if (BallVel.x * BallAt.x > 0f) { BallVel.x *= -0.65f; Bumped(); } }
            if (BallAt.y < -0.9f) { BallAt.y = -0.9f; BallVel.y = Mathf.Abs(BallVel.y) * 0.4f; }
            if (BallAt.y > Length - BallR) { BallAt.y = Length - BallR; BallVel *= 0.15f; BallVel.y = -Mathf.Abs(BallVel.y); }
            BallVel = Slower(BallVel, dt * 1.1f);

            // Ball into soldiers.
            for (int i = 0; i < Pins9; i++)
            {
                Vector2 d = at[i] - BallAt;
                float gap = BallR + PinR;
                if (d.sqrMagnitude > gap * gap || tip[i] > 0.7f) continue;
                Vector2 n = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.up;
                float into = Vector2.Dot(BallVel, n);
                if (into < 0.6f) continue;
                // Glancing blows send it off sideways, and turn the ball a little the other way.
                Topple(i, n * into * 0.6f + BallVel * 0.12f, true);
                BallVel -= n * into * 0.13f;
            }
            // Falling soldiers: they slide, and take their neighbours with them.
            for (int i = 0; i < Pins9; i++)
            {
                if (!down[i]) continue;
                tip[i] = Mathf.Min(1f, tip[i] + dt * (2.2f + tip[i] * 5f));
                at[i] += vel[i] * dt;
                vel[i] = Slower(vel[i], dt * 7f);
                at[i].x = Mathf.Clamp(at[i].x, -HalfWidth + 0.2f, HalfWidth - 0.2f);
                at[i].y = Mathf.Min(at[i].y, Length - 0.2f);
                float reach = 0.85f * Mathf.Sin(tip[i] * Mathf.PI * 0.5f);
                Vector2 head = at[i] + tipDir[i] * reach;
                if (tip[i] >= 1f && vel[i].sqrMagnitude < 0.5f) continue;
                for (int j = 0; j < Pins9; j++)
                {
                    if (down[j] || !Touches(at[i], head, at[j], PinR * 1.5f)) continue;
                    Vector2 n = (at[j] - at[i]).normalized;
                    Topple(j, (n + tipDir[i] * 0.4f) * Mathf.Max(1.3f, vel[i].magnitude * 0.55f), counted[i]);
                }
            }

            t += dt;
            switch (Now)
            {
                case State.Ready:
                    if (BallAt.y > Foul) { Now = State.Rolling; t = 0f; }
                    // Set them up again after some mischief.
                    else if (byHand && t > 2.5f) { Now = State.Resetting; t = 0f; StandUp(); }
                    // A ball nudged about in front of the line rolls back to its spot.
                    else if (BallVel.sqrMagnitude < 0.05f && BallAt.sqrMagnitude > 0.02f && t > 1.5f) BallVel = -BallAt * 1.2f;
                    if (Now == State.Ready && BallVel.sqrMagnitude > 0.4f && !byHand) t = 0f;
                    break;
                case State.Rolling:
                    if (BallVel.magnitude < 0.5f && t > 0.4f || t > 6f) { Now = State.Settling; t = 0f; BallVel = Vector2.zero; }
                    break;
                case State.Settling:
                    if (t > 0.9f) Count();
                    break;
                case State.Returning:
                    if (t > ReturnTime) { BallHome(); Now = State.Ready; t = 0f; }
                    break;
                case State.Resetting:
                    if (t > 0.7f) { Now = State.Ready; t = 0f; }
                    break;
            }
        }

        const float ReturnTime = 1.1f;

        static Vector2 Slower(Vector2 v, float by)
        {
            float m = v.magnitude;
            return m <= by ? Vector2.zero : v * ((m - by) / m);
        }

        static bool Touches(Vector2 a, Vector2 b, Vector2 p, float r)
        {
            Vector2 ab = b - a;
            float k = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * k - p).sqrMagnitude < r * r;
        }

        // The ball's done rolling: how many went over?
        void Count()
        {
            Throw++;
            flyFrom = BallAt;
            bool all = Down >= Pins9;
            bool rackOver = all || Throw >= 2;
            Said(all, rackOver);
            if (rackOver)
            {
                Total += Down;
                if (Rack == 0) flagged[1] = flagged[2] = 0;   // (a new game: last time's pennants come down)
                flagged[Rack] = all ? Throw == 1 ? 2 : 1 : 0;
                Rack++;
                if (Rack >= 3) { GameOver(); Rack = 0; Total = 0; }
                StandUp();
            }
            Now = State.Returning;
            t = 0f;
        }

        // ---------------------------------------------------------------- Showing it

        bool Playing { get { return PatchworkGame.Instance != null && PatchworkGame.Instance.Player != null; } }

        void Bumped() { if (Playing) Sfx.PlayNear(SfxId.Clack, Ball.position, 0.3f, 30f); }

        void Toppled(int i)
        {
            if (!Playing) return;
            Vector3 p = Lane.TransformPoint(new Vector3(at[i].x, 0.7f, at[i].y));
            Sfx.PlayPitched(i == King ? SfxId.Xylo : SfxId.Clack, 0.5f, i == King ? 1.5f : 0.85f + Down * 0.07f);
            if (counted[i]) ScoreKeeper.Bonus(Worth(i == King ? 30 : 10), p + Vector3.up * 0.6f);
            if (i == King) FxBurst.Spawn(FxBurst.Kind.Sparkle, p, new Color(1f, 0.85f, 0.4f));
        }

        void Said(bool all, bool rackOver)
        {
            if (!Playing) return;
            Vector3 over = Lane.TransformPoint(new Vector3(0f, 2.4f, 10.5f));
            if (all)
            {
                PatchStrike.Pop(over, Throw == 1 ? "ALL NINE!" : "CLEARED!", new Color(1f, 0.8f, 0.3f));
                ScoreKeeper.Bonus(Worth(Throw == 1 ? 120 : 50), over);
                if (games < 2) ScoreBubbles.BurstAt(over, Throw == 1 ? 8 : 4, 10);
                Sfx.Play(SfxId.PrizeFanfare, Throw == 1 ? 0.5f : 0.3f);
                FxBurst.Spawn(FxBurst.Kind.Scraps, over, new Color(1f, 0.8f, 0.35f));
                if (PatchworkGame.Instance.CameraRig != null) PatchworkGame.Instance.CameraRig.Kick(0.3f);
            }
            else PatchStrike.Pop(over, Down == 0 ? "Missed!" : rackOver ? Down + " down" : (Pins9 - Down) + " to go", Color.white);
        }

        void GameOver()
        {
            if (!Playing) return;
            // A good game (24 of the 27) is worth something the first time.
            const string key = "L1_ninepins";
            Vector3 over = Lane.TransformPoint(new Vector3(0f, 2.6f, 2f));
            var game = PatchworkGame.Instance;
            if (Total >= 24)
            {
                bool first = !GameState.IsHintSeen(key);
                if (first) GameState.SetHintSeen(key);
                ScoreKeeper.Bonus(first ? 400 : Worth(100), over);
                if (first || games < 2) ScoreBubbles.BurstAt(over, first ? 16 : 6, 10);
                Sfx.Play(SfxId.Complete, 0.55f);
                Sfx.Voice(SfxId.VoiceYay, game.Player.Forms.Current, 0.5f);
                game.ShowToast("Ninepins: " + Total + " out of 27. Champion bowling!");
            }
            else game.ShowToast("Ninepins: " + Total + " out of 27. Another go?");
            games++;
        }

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null || Lane == null) return;
            var player = game.Player;
            Vector3 p = player.transform.position;
            if ((p - Lane.position).sqrMagnitude > 45f * 45f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0f) return;
            // Running into the ball rolls it along; running into the soldiers bowls them over.
            Vector2 me = ToLane(p);
            float up = Lane.InverseTransformPoint(p).y;
            Vector2 going = DirToLane(player.Motor.Velocity);
            float body = player.Motor.Controller.radius;
            if (up < 0.9f && CanHit)
            {
                Vector2 d = BallAt - me;
                float gap = BallR + body + 0.1f;
                if (d.sqrMagnitude < gap * gap)
                {
                    Vector2 n = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up;
                    float push = Vector2.Dot(going, n) * 1.25f;
                    if (push > 1f && Vector2.Dot(BallVel, n) < push)
                    {
                        if (BallVel.magnitude < 1f) Sfx.PlayPitched(SfxId.Boing, 0.2f, 0.9f);
                        BallVel = n * push;
                    }
                }
            }
            if (up < 1f && going.sqrMagnitude > 4f)
                for (int i = 0; i < Pins9; i++)
                    if (!down[i] && (at[i] - me).magnitude < PinR + body + 0.05f) ByHand(i, me);
            Step(dt);
            Show(dt);
            if (Now == State.Rolling && BallVel.magnitude > 2f)
            {
                rollSound -= BallVel.magnitude * dt;
                if (rollSound <= 0f) { rollSound = 1.1f; Sfx.PlayNear(SfxId.StepWood, Ball.position, 0.3f, 30f); }
            }
        }

        // Puts the models where the sums say.
        public void Show(float dt)
        {
            if (Lane == null || Ball == null) return;
            Vector3 b = new Vector3(BallAt.x, BallR, BallAt.y);
            if (Now == State.Returning)
            {
                // Tossed back over to its spot.
                float k = Mathf.Clamp01(t / ReturnTime);
                b = Vector3.Lerp(new Vector3(flyFrom.x, BallR, flyFrom.y), new Vector3(0f, BallR, 0f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.6f;
            }
            Ball.localPosition = b;
            if (BallSolid != null) BallSolid.enabled = Now != State.Returning;
            if (Roller != null)
            {
                Vector3 axis = new Vector3(BallVel.y, 0f, -BallVel.x);
                float turn = Now == State.Returning ? 500f * dt : BallVel.magnitude / BallR * Mathf.Rad2Deg * dt;
                if (Now == State.Returning) axis = Vector3.left;
                if (axis.sqrMagnitude > 0.0001f) Roller.localRotation = Quaternion.AngleAxis(turn, axis.normalized) * Roller.localRotation;
            }
            for (int i = 0; i < Pins9 && i < Pins.Length; i++)
            {
                if (Pins[i] == null) continue;
                float e = Mathf.Sin(tip[i] * Mathf.PI * 0.5f) * 86f;
                Vector3 axis = new Vector3(tipDir[i].y, 0f, -tipDir[i].x);
                float bob = 0f;
                if (!down[i])
                {
                    // Marching on the spot when they shuffle; a hop back on to their feet when they're set up.
                    if (Rack > 0) bob = Mathf.Abs(Mathf.Sin(shuffle * 7f + i)) * 0.07f;
                    if (Now == State.Returning || Now == State.Resetting) { float k = Mathf.Clamp01(t / 0.7f - i * 0.04f); bob += Mathf.Sin(k * Mathf.PI) * 0.7f; }
                }
                Pins[i].localPosition = new Vector3(at[i].x, bob + (down[i] ? 0.15f * tip[i] + Mathf.Sin(tip[i] * Mathf.PI) * 0.12f : 0f), at[i].y);
                Pins[i].localRotation = down[i] && axis.sqrMagnitude > 0.01f ? Quaternion.AngleAxis(e, axis) : Quaternion.identity;
            }
            for (int i = 0; i < Pennants.Length && i < 3; i++)
            {
                if (Pennants[i] == null) continue;
                float want = flagged[i] == 2 ? PennantHigh : flagged[i] == 1 ? Mathf.Lerp(PennantLow, PennantHigh, 0.55f) : PennantLow;
                Vector3 p = Pennants[i].localPosition;
                p.y = Mathf.MoveTowards(p.y, want, dt * 2.2f);
                Pennants[i].localPosition = p;
            }
        }
    }
}
