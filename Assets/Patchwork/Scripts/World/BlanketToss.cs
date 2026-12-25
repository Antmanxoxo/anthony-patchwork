using UnityEngine;

namespace Patchwork
{
    // The blanket toss: six townsfolk holding a big patchwork blanket by its edges. Hop on and
    // it catches Patch, sags, and flings him back up. Press Jump just as it catches him and they
    // all heave together: higher every time, up to the bell hanging way over the middle. Miss the
    // beat and he only drops back a step; the blanket always throws him back towards the middle,
    // so there's nothing to fall off unless he steers away.
    // Works the same in every form. The sums are all in Touch / Sink / Result, so they can be
    // tried out away from the game.
    public class BlanketToss : PlayerVolume
    {
        public const float Top = 1f, Half = 2.4f;
        public const float SinkTime = 0.3f;                 // caught to flung
        // A press is bang on just after he touches the blanket (everybody presses as he lands),
        // and has to be this close to that to count as spot on, or as near enough.
        public const float Beat = 0.08f, Spot = 0.12f, Near = 0.24f;
        public static readonly float[] Heights = { 2.6f, 4.5f, 6.8f, 9.4f, 12.2f };
        const float Deepest = 0.42f;

        public MeshFilter Cloth;
        public Transform[] Folk = new Transform[0];
        public Transform[] Arms = new Transform[0];
        public Transform Bell;
        public float BellY = 13.6f;

        public int Level { get; private set; }
        int best;
        float sinkT = -1f, lastPress = 9f, prevPress = 9f, wave, waveVel, heave, ringing;
        bool pressedWhileDown, rung, rungThisFlight;
        float pressAt;
        PatchworkPlayer caught;
        Vector3[] homes, verts;
        Mesh mesh;
        Vector2 dent;               // where on the blanket he landed

        void Start()
        {
            homes = new Vector3[Folk.Length];
            for (int i = 0; i < Folk.Length; i++) if (Folk[i] != null) homes[i] = Folk[i].localPosition;
            if (Cloth != null) { mesh = Cloth.sharedMesh; verts = mesh.vertices; }
        }

        // ---------------------------------------------------------------- The sums

        // How hard to throw to reach this height, for this form's gravity.
        public static float Throw(int level, float gravityScale)
        {
            return Mathf.Sqrt(2f * PlayerMotor.BaseGravity * gravityScale * Heights[Mathf.Clamp(level, 0, Heights.Length - 1)]);
        }

        // How far off the beat a press was: `pressAt` in seconds since he was caught (minus for a
        // press just before).
        public static float Off(float pressAt) { return Mathf.Abs(pressAt - Beat); }

        // The next level: right on the beat goes up, nearly keeps him going, a miss drops back one.
        public static int Next(int level, float off)
        {
            if (off <= Spot) return Mathf.Min(level + 1, Heights.Length - 1);
            if (off <= Near) return level < 2 ? level + 1 : level;
            return Mathf.Max(0, level - 1);
        }

        // ---------------------------------------------------------------- Each frame

        protected override void OnPlayerStay(PatchworkPlayer player, float dt)
        {
            if (caught != null || player.Motor.ExternalControl || player.Motor.Velocity.y > 0.5f) return;
            Vector3 d = player.transform.position - transform.position;
            float edge = Half + 0.3f;
            if (Mathf.Abs(d.x) > edge || Mathf.Abs(d.z) > edge || player.transform.position.y > FloorY + Top + 0.08f) return;
            Catch(player);
        }

        float FloorY { get { return transform.position.y - Size.y * 0.5f; } }

        void Catch(PatchworkPlayer player)
        {
            caught = player;
            sinkT = 0f;
            Vector3 d = player.transform.position - transform.position;
            dent = new Vector2(Mathf.Clamp(d.x, -Half, Half), Mathf.Clamp(d.z, -Half, Half));
            // A press on the way down counts, if it was the only one (no just hammering the button).
            pressedWhileDown = lastPress < 0.3f && prevPress - lastPress > 0.3f;
            pressAt = -lastPress;
            player.Motor.ResetTransientState();
            player.Motor.ExternalControl = true;
            player.Visuals.PunchScale(new Vector3(1.35f, 0.62f, 1.35f));
            Sfx.PlayPitched(SfxId.Land, 0.4f, 0.75f);
            Sfx.PlayPitched(SfxId.Rustle, 0.35f, 0.8f);
            Haptics.Pulse(0.3f, 0.05f, 0.1f);
        }

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null) return;
            if ((game.Player.transform.position - transform.position).sqrMagnitude > 60f * 60f && caught == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            lastPress += dt;
            prevPress += dt;
            bool press = game.Mode == UIMode.Gameplay && game.Input.Jump.WasPressedThisFrame();
            if (press)
            {
                if (caught != null && !pressedWhileDown) { pressedWhileDown = true; pressAt = sinkT; }
                prevPress = lastPress;
                lastPress = 0f;
            }
            if (caught != null) Sink(game, dt);
            else CheckBell(game);
            Animate(dt);
        }

        void Sink(PatchworkGame game, float dt)
        {
            var motor = caught.Motor;
            Vector3 p = caught.transform.position;
            // Sent somewhere else while he was in it.
            if ((new Vector3(p.x, transform.position.y, p.z) - transform.position).sqrMagnitude > 30f) { caught = null; sinkT = -1f; motor.ExternalControl = false; return; }
            motor.ExternalControl = true;
            if (game.Mode != UIMode.Gameplay) return;
            sinkT += dt;
            float k = Mathf.Clamp01(sinkT / SinkTime);
            wave = Mathf.Sin(k * Mathf.PI) * Deepest;
            waveVel = 0f;
            float y = FloorY + Top - wave;
            motor.Controller.Move(new Vector3(0f, y - p.y, 0f));
            motor.Velocity = Vector3.zero;
            motor.SetAirborneFromExternal(true);
            if (k >= 1f) Fling(game);
        }

        void Fling(PatchworkGame game)
        {
            var p = caught;
            var motor = p.Motor;
            caught = null;
            sinkT = -1f;
            float off = pressedWhileDown ? Off(pressAt) : 9f;
            int was = Level;
            Level = Next(Level, off);
            float scale = motor.Params != null ? motor.Params.GravityScale : 1f;
            float up = Throw(Level, scale);
            float air = 2f * up / (PlayerMotor.BaseGravity * scale);
            Vector3 home = transform.position - p.transform.position;
            home.y = 0f;
            Vector3 carry = home * (0.9f / Mathf.Max(0.5f, air));
            motor.ExternalControl = false;
            motor.Velocity = carry;
            motor.Bounce(up);
            motor.AirCarry = carry;
            rungThisFlight = false;
            waveVel = 5f;
            heave = 1f;
            float k = Level / (float)(Heights.Length - 1);
            Vector3 at = p.transform.position + Vector3.up * 1.2f;
            p.Visuals.PunchScale(new Vector3(0.78f, 1.3f + k * 0.2f, 0.78f));
            Haptics.Pulse(0.25f + k * 0.35f, 0.2f, 0.12f);
            Sfx.PlayPitched(SfxId.Drum, 0.35f + k * 0.3f, 0.85f + k * 0.3f);
            if (off <= Near && Level > 0)
            {
                string[] calls = { "", "HUP!", "HIGHER!", "HEAVE!", "HEAVE HO!" };
                PatchStrike.Pop(at, off <= Spot ? calls[Level] : "Nearly!", off <= Spot ? new Color(1f, 0.8f, 0.3f) : new Color(0.75f, 0.92f, 1f));
                Sfx.PlayPitched(SfxId.Xylo, 0.45f, Mathf.Pow(2f, Level * 4 / 12f) * 0.8f);
                if (off <= Spot) FxBurst.Spawn(FxBurst.Kind.Sparkle, p.transform.position, new Color(1f, 0.85f, 0.4f));
                if (Level >= 3) { Sfx.Voice(SfxId.VoiceYay, p.Forms.Current, 0.4f); Sfx.Play(SfxId.Whoosh, 0.35f); game.CameraRig.Dip(0.1f); }
            }
            else if (Level < was) PatchStrike.Pop(at, "Whoops!", new Color(1f, 0.7f, 0.65f));
            // Points for getting higher than he has so far.
            if (Level > best) { best = Level; ScoreKeeper.Bonus(25 * Level, at); }
        }

        // Up at the top there's a bell.
        void CheckBell(PatchworkGame game)
        {
            if (rungThisFlight || Level < Heights.Length - 1 || Bell == null) return;
            Vector3 d = game.Player.Motor.Center - Bell.position;
            if (d.x * d.x + d.z * d.z > 4f || Mathf.Abs(d.y) > 1.6f) return;
            rungThisFlight = true;
            ringing = 1f;
            const string key = "L1_blanket_bell";
            bool first = !GameState.IsHintSeen(key);
            if (first) GameState.SetHintSeen(key);
            Sfx.Play(SfxId.BigBell, 0.6f);
            game.HitStop(0.05f);
            Haptics.Pulse(0.4f, 0.4f, 0.15f);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Bell.position, new Color(1f, 0.85f, 0.4f));
            PatchStrike.Pop(Bell.position + Vector3.down * 1.2f, "DING!", new Color(1f, 0.8f, 0.3f));
            ScoreKeeper.Bonus(first ? 300 : rung ? 5 : 40, Bell.position);
            if (first || !rung) ScoreBubbles.BurstAt(Bell.position + Vector3.down, first ? 14 : 5, 10);
            if (first) Sfx.Play(SfxId.PrizeFanfare, 0.45f);
            rung = true;
        }

        protected override void OnPlayerExit(PatchworkPlayer player)
        {
            // Off the edge and away: the next go starts from the bottom again.
            if (caught == null) Level = 0;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (caught != null) caught.Motor.ExternalControl = false;
            caught = null;
            sinkT = -1f;
        }

        // The blanket sags where he is and ripples after; the folk crouch as it sags and
        // straighten up as they heave.
        void Animate(float dt)
        {
            if (caught == null)
            {
                waveVel += (-wave * 210f - waveVel * 7f) * dt;
                wave += waveVel * dt;
            }
            heave = Mathf.MoveTowards(heave, 0f, dt * 2.2f);
            bool still = caught == null && Mathf.Abs(wave) < 0.002f && Mathf.Abs(waveVel) < 0.02f && heave <= 0f;
            if (Bell != null && ringing > 0f)
            {
                ringing = Mathf.Max(0f, ringing - dt * 0.4f);
                Bell.localRotation = Quaternion.Euler(Mathf.Sin(ringing * 45f) * 30f * ringing, 0f, 0f);
            }
            if (still && wave == 0f) return;
            if (still) wave = waveVel = 0f;
            if (mesh != null)
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    float x = verts[i].x, z = verts[i].z;
                    // Held at the edges, deepest where he is.
                    float hold = (1f - Mathf.Pow(Mathf.Abs(x) / Half, 3f)) * (1f - Mathf.Pow(Mathf.Abs(z) / Half, 3f));
                    float away = new Vector2(x - dent.x * 0.7f, z - dent.y * 0.7f).magnitude;
                    verts[i].y = -(Slack + wave * Mathf.Lerp(1.15f, 0.45f, Mathf.Clamp01(away / Half))) * hold;
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
            float down = caught != null ? wave / Deepest : 0f;
            for (int i = 0; i < Folk.Length; i++)
            {
                if (Folk[i] == null || homes == null) continue;
                float up = Mathf.Sin(heave * Mathf.PI) * (0.12f + Level * 0.05f);
                Folk[i].localPosition = homes[i] + Vector3.up * up;
                Folk[i].localScale = new Vector3(1f + down * 0.07f, 1f - down * 0.12f, 1f + down * 0.07f);
                if (i < Arms.Length && Arms[i] != null) Arms[i].localRotation = Quaternion.Euler(-70f + down * 25f - up * 260f, 0f, 0f);
            }
        }

        public const float Slack = 0.1f;   // how much it hangs in the middle with nobody on it
    }
}
