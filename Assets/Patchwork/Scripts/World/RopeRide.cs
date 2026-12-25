using UnityEngine;

namespace Patchwork
{
    // A yarn rope strung from somewhere high down to somewhere low, with a wooden bobbin on it
    // to hang from. Press Ability at the top (or jump and catch it) and away you go, in any form:
    //   - it picks up speed down the slope; push forward to go faster, pull back to brake;
    //   - lean left and right to swing out for the coins hung either side;
    //   - Jump lets go early and flings you on ahead with the speed you've got.
    // At the bottom he hops off by himself, rings the bell on the post, and the bobbin winds back
    // up on its own, so there's always one waiting. Ride() and Move() hold all the sums, so they
    // can be tried out away from the game.
    public class RopeRide : PlayerVolume
    {
        public static RopeRide Riding { get; private set; }
        public static void ResetStatics() { Riding = null; }

        public Vector3 From, To;       // where the rope's tied at the top and the bottom
        public float Sag = 1f;         // how far it dips in the middle
        public Transform Handle;       // the bobbin
        public Transform Wheel;        // the reel in the middle of it, which spins
        public Transform Bell;
        public UseSpot Spot;
        public string DoneKey;         // saved, for the first ride's bonus

        public const float Hang = 2.05f;   // from the rope down to his feet
        const float Slowest = 4.5f, Fastest = 14f, MaxLean = 48f;

        public float U { get; private set; }        // how far along, 0 at the top to 1
        public float Speed { get; private set; }
        public float Lean { get; private set; }     // degrees, to the right
        float leanVel, length, cooldown, wind, ringing, clack;
        bool windingBack;
        PatchworkPlayer rider;

        void Start()
        {
            length = Vector3.Distance(From, To);
            if (Spot != null) Spot.Used = p => Catch(p);
            Place();
        }

        // The rope itself: a straight line with a dip in it.
        public Vector3 At(float u)
        {
            return Vector3.Lerp(From, To, u) + Vector3.down * (4f * Sag * u * (1f - u));
        }

        Vector3 Along(float u)
        {
            return (At(Mathf.Min(1f, u + 0.01f)) - At(Mathf.Max(0f, u - 0.01f))).normalized;
        }

        // Where his feet hang, leaning and all.
        public Vector3 Feet(float u)
        {
            Vector3 d = Along(u);
            Vector3 right = Vector3.Cross(Vector3.up, d).normalized;
            float a = Lean * Mathf.Deg2Rad;
            return At(u) + right * Mathf.Sin(a) * Hang + Vector3.down * Mathf.Cos(a) * Hang;
        }

        // One step down the rope. `push` is the stick: x to his right, y ahead.
        public void Move(Vector2 push, float dt)
        {
            Vector3 d = Along(U);
            // Gravity down the slope, a little friction, and a lot of willingness to help.
            float pull = -d.y * 12f + push.y * 5f - Speed * 0.2f;
            Speed = Mathf.Clamp(Speed + pull * dt, Mathf.Min(Speed + 9f * dt, Slowest), Fastest);
            U = Mathf.Min(1f, U + Speed * dt / Mathf.Max(1f, length));
            // Swinging: a pendulum that the stick pushes.
            leanVel += (push.x * 420f - Lean * 9f - leanVel * 2.6f) * dt;
            Lean = Mathf.Clamp(Lean + leanVel * dt, -MaxLean, MaxLean);
            if (Mathf.Abs(Lean) >= MaxLean) leanVel = 0f;
        }

        public void Ride(float speed)
        {
            if (length <= 0f) length = Vector3.Distance(From, To);
            U = 0f;
            Speed = Mathf.Max(3f, speed);
            Lean = 0f;
            leanVel = 0f;
        }

        // Jumping up and catching the bobbin works as well as pressing the button.
        protected override void OnPlayerStay(PatchworkPlayer player, float dt)
        {
            if (!player.Motor.Grounded && player.Motor.Velocity.y < 4f) Catch(player);
        }

        void Catch(PatchworkPlayer player)
        {
            var motor = player.Motor;
            if (rider != null || Riding != null || cooldown > 0f || windingBack || motor.ExternalControl) return;
            if (TimedChallenge.Running != null || JoustGame.Busy || player.Game == null || player.Game.Mode != UIMode.Gameplay) return;
            if (YarnHorse.Ridden != null) YarnHorse.Ridden.Dismount(false);
            player.Hand.Release();
            player.Strike.Cancel();
            rider = player;
            Riding = this;
            Vector3 d = Along(0f);
            Ride(Vector3.Dot(motor.Velocity, d));
            motor.ResetTransientState();
            motor.ExternalControl = true;
            if (Spot != null) Spot.gameObject.SetActive(false);
            Sfx.Play(SfxId.TetherAttach, 0.6f);
            Sfx.Voice(SfxId.VoiceYay, player.Forms.Current, 0.45f);
            Haptics.Pulse(0.1f, 0.35f, 0.08f);
            player.Visuals.PunchScale(new Vector3(0.82f, 1.25f, 0.82f));
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            cooldown -= dt;
            if (rider != null) Glide(dt);
            else if (windingBack)
            {
                wind += dt;
                if (wind > 0.8f)
                {
                    U = Mathf.MoveTowards(U, 0f, dt * 0.42f);
                    Lean = Mathf.MoveTowards(Lean, 0f, dt * 60f);
                    if (Wheel != null) Wheel.Rotate(Vector3.right, -900f * dt, Space.Self);
                    if (U <= 0f)
                    {
                        windingBack = false;
                        if (Spot != null) Spot.gameObject.SetActive(true);
                    }
                    Place();
                }
            }
            if (Bell != null && ringing > 0f)
            {
                ringing = Mathf.Max(0f, ringing - dt * 0.6f);
                Bell.localRotation = Quaternion.Euler(Mathf.Sin(ringing * 40f) * 32f * ringing, 0f, 0f);
            }
        }

        void Glide(float dt)
        {
            var game = rider.Game;
            var motor = rider.Motor;
            var yarn = rider.Forms.Ability as YarnAbility;
            // Swung off on an anchor, warped, unravelled or sent back to a checkpoint: that's that.
            if (yarn != null && yarn.Attached) { LetGo(false); return; }
            if (game == null || game.Mode == UIMode.Loading || !motor.gameObject.activeInHierarchy || (rider.transform.position - Feet(U)).sqrMagnitude > 25f)
            {
                motor.ExternalControl = false;
                LetGo(false);
                return;
            }
            motor.ExternalControl = true;
            if (game.Mode != UIMode.Gameplay) return;
            if (motor.IsDashing || game.Input.Jump.WasPressedThisFrame()) { Fling(); return; }

            Vector3 d = Along(U);
            Vector3 flat = new Vector3(d.x, 0f, d.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            Vector3 stick = game.CameraRig.ToWorld(Vector2.ClampMagnitude(game.Input.Move.ReadValue<Vector2>(), 1f));
            Move(new Vector2(Vector3.Dot(stick, right), Vector3.Dot(stick, flat)), dt);
            Place();

            Vector3 want = Feet(U);
            Vector3 step = want - rider.transform.position;
            motor.Controller.Move(step);
            motor.Velocity = Along(U) * Speed;
            motor.SetAirborneFromExternal(false);
            rider.transform.rotation = Quaternion.RotateTowards(rider.transform.rotation, Quaternion.LookRotation(flat), 540f * dt);
            rider.Visuals.SetTether(true, At(U));
            game.CameraRig.RopeRiding = true;
            // Something's in the way (nothing should be): drop off, don't drag.
            if (U > 0.05f && (rider.transform.position - want).sqrMagnitude > 1.4f) { LetGo(false); return; }

            // The reel rattles faster and higher the quicker he goes.
            float k = Speed / Fastest;
            Sfx.RequestLoop(LoopId.Glide);
            Haptics.Hold(0.02f + k * 0.05f, k * 0.05f);
            if (Wheel != null) Wheel.Rotate(Vector3.right, Speed * 200f * dt, Space.Self);
            clack -= Speed * dt;
            if (clack <= 0f)
            {
                clack = 1.6f;
                Sfx.PlayPitched(SfxId.Clack, 0.07f + k * 0.07f, 0.9f + k * 0.9f);
            }
            if (U >= 1f) Arrive();
        }

        // Jump, half way down: off he goes with a bit extra.
        void Fling()
        {
            var motor = rider.Motor;
            Vector3 v = Along(U) * Speed;
            Vector3 side = Vector3.Cross(Vector3.up, Along(U)).normalized * leanVel * 0.03f;
            motor.Velocity = new Vector3(v.x, 0f, v.z) + side;
            motor.AirCarry = Vector3.ClampMagnitude(new Vector3(v.x, 0f, v.z) * 0.55f, 7f);
            motor.Bounce(8f);
            rider.Visuals.PunchScale(new Vector3(0.8f, 1.3f, 0.8f));
            Sfx.Play(SfxId.TetherRelease, 0.55f);
            Sfx.Voice(SfxId.VoiceHup, rider.Forms.Current, 0.4f);
            LetGo(true);
        }

        // The bottom: a hop off, a ring of the bell, and points.
        void Arrive()
        {
            var motor = rider.Motor;
            Vector3 v = Along(U) * Mathf.Min(Speed, 7f);
            motor.Velocity = new Vector3(v.x, 0f, v.z);
            motor.AirCarry = new Vector3(v.x, 0f, v.z) * 0.5f;
            motor.Bounce(5f);
            ringing = 1f;
            Vector3 at = Bell != null ? Bell.position : To;
            Sfx.PlayPitched(SfxId.Chime, 0.6f, 1.2f);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, at, new Color(1f, 0.85f, 0.4f));
            bool first = !string.IsNullOrEmpty(DoneKey) && !GameState.IsHintSeen(DoneKey);
            if (first) GameState.SetHintSeen(DoneKey);
            ScoreKeeper.Bonus(first ? 150 : 20, at);
            if (first) ScoreBubbles.BurstAt(at, 8, 10);
            LetGo(true);
        }

        void LetGo(bool launched)
        {
            var p = rider;
            rider = null;
            if (Riding == this) Riding = null;
            cooldown = 0.8f;
            wind = 0f;
            windingBack = true;
            if (p == null) return;
            if (launched || !(p.Forms.Ability is YarnAbility && ((YarnAbility)p.Forms.Ability).Attached))
            {
                p.Motor.ExternalControl = false;
                p.Visuals.SetTether(false, Vector3.zero);
            }
            if (p.Game != null && p.Game.CameraRig != null) p.Game.CameraRig.RopeRiding = false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (rider != null) LetGo(false);
        }

        void Place()
        {
            if (Handle == null) return;
            Vector3 d = Along(U);
            Handle.SetPositionAndRotation(At(U), Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(0f, 0f, Lean));
        }
    }
}
