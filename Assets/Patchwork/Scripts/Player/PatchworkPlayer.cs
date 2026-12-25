using UnityEngine;

namespace Patchwork
{
    // The player root ("Patch"). Holds the motor, form controller and visuals, and runs them
    // in a fixed order each frame so abilities, volumes and movement never fight each other.
    public class PatchworkPlayer : MonoBehaviour
    {
        public PlayerMotor Motor { get; private set; }
        public FormController Forms { get; private set; }
        public FormVisuals Visuals { get; private set; }
        public PatchworkGame Game { get; private set; }
        public GrabHand Hand { get; private set; }
        public PatchStrike Strike { get; private set; }
        StitchTrail trail;

        public static PatchworkPlayer Create(PatchworkGame game, Vector3 feet, float yaw)
        {
            var go = new GameObject("Patch (Player)");
            go.layer = 2; // Ignore Raycast: camera and anchor checks skip the player.
            go.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));

            var cc = go.AddComponent<CharacterController>();
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.06f;
            cc.minMoveDistance = 0f;
            cc.height = 1.4f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.7f, 0f);

            var player = go.AddComponent<PatchworkPlayer>();
            player.Game = game;
            player.Motor = go.AddComponent<PlayerMotor>();
            player.Visuals = new FormVisuals(go.transform);
            player.Forms = new FormController(player);
            player.Forms.Initialise(GameState.CurrentForm);
            player.Hand = go.AddComponent<GrabHand>();
            player.Hand.Init(player);
            player.Strike = new PatchStrike(player);
            BlobShadow.Create(player);
            player.trail = StitchTrail.Create(player);
            return player;
        }

        // Sliding down a hillside too steep to climb: grass and dust kicked up under him, and a
        // soft rustle now and then, so it's clear he's slipping, not falling.
        float slideTimer, slideSound;
        void SlideDust(float dt)
        {
            if (!Motor.Sliding) { slideSound = 0f; return; }
            slideTimer -= dt;
            slideSound -= dt;
            if (slideTimer > 0f) return;
            slideTimer = 0.09f;
            Vector3 v = Motor.Velocity;
            FxBurst.Spawn(FxBurst.Kind.Puff, transform.position + Vector3.up * 0.1f, new Color(0.7f, 0.78f, 0.55f), -v.normalized * 0.5f + Vector3.up * 0.3f);
            if (slideSound <= 0f)
            {
                slideSound = 0.45f;
                Sfx.PlayPitched(SfxId.Rustle, 0.18f, 0.9f + Random.value * 0.2f);
            }
        }

        // Little puffs kicked up behind him while he runs, in his form's own colour.
        float dustTimer;
        float runTipTimer;
        void RunDust(float dt)
        {
            // The first time he's been walking a while, say how to run.
            if (!Motor.Running && Motor.Grounded && Game != null && Game.Mode == UIMode.Gameplay && !GameState.IsHintSeen("pw_run_tip"))
            {
                Vector3 hv = Motor.Velocity;
                hv.y = 0f;
                runTipTimer = hv.sqrMagnitude > 16f ? runTipTimer + dt : 0f;
                if (runTipTimer > 4f)
                {
                    GameState.SetHintSeen("pw_run_tip");
                    Game.ShowToast(Game.Input.UsingKeyboard ? "Hold Left Ctrl to run! Keep holding to break into a sprint." : "Hold L2 to run! Keep holding to break into a sprint.");
                }
            }
            if (!Motor.Running || !Motor.Grounded) return;
            Vector3 v = Motor.Velocity;
            v.y = 0f;
            if (v.sqrMagnitude < 25f) return;
            dustTimer -= dt;
            if (dustTimer > 0f) return;
            dustTimer = 0.2f;
            var col = Forms.Current == FormType.Water ? new Color(0.75f, 0.9f, 1f) : Forms.Current == FormType.Wind ? Color.white : new Color(0.92f, 0.86f, 0.8f);
            FxBurst.Spawn(Forms.Current == FormType.Water ? FxBurst.Kind.Drips : FxBurst.Kind.Puff, transform.position + Vector3.up * 0.15f - v.normalized * 0.4f, col, -v.normalized);
        }

        // The moment he breaks into a full sprint: a little burst and a sound of his own.
        void SprintKick()
        {
            Vector3 back = -transform.forward;
            Vector3 at = transform.position + Vector3.up * 0.3f + back * 0.4f;
            var def = FormLibrary.Get(Forms.Current);
            switch (Forms.Current)
            {
                case FormType.Water:
                    Sfx.PlayPitched(SfxId.Splash, 0.3f, 1.3f);
                    FxBurst.Spawn(FxBurst.Kind.Drips, at, new Color(0.75f, 0.9f, 1f), back);
                    break;
                case FormType.Wind:
                    Sfx.PlayPitched(SfxId.Gust, 0.3f, 1.25f);
                    FxBurst.Spawn(FxBurst.Kind.Puff, at, Color.white, back);
                    break;
                default:
                    Sfx.PlayPitched(SfxId.Thread, 0.3f, 1.2f);
                    FxBurst.Spawn(FxBurst.Kind.Puff, at, Color.Lerp(def.PrimaryColor, Color.white, 0.5f), back);
                    break;
            }
            Visuals.PunchScale(new Vector3(0.92f, 1.08f, 1.1f));
        }

        // Turned on his heel at a run: a scuff, a spray of whatever he's made of, and he squashes
        // into it. (He turns exactly as quickly as before; it just feels like he's got weight.)
        void Skid()
        {
            Vector3 v = Motor.Velocity;
            v.y = 0f;
            Vector3 ahead = v.sqrMagnitude > 0.01f ? v.normalized : -transform.forward;
            bool water = Forms.Current == FormType.Water;
            FxBurst.Spawn(water ? FxBurst.Kind.Splash : FxBurst.Kind.Puff, transform.position + Vector3.up * 0.12f + ahead * 0.3f,
                water ? new Color(0.75f, 0.9f, 1f) : new Color(0.93f, 0.88f, 0.8f), ahead + Vector3.up * 0.4f);
            Sfx.PlayPitched(water ? SfxId.StepSquelch : SfxId.Rustle, 0.3f, 1.15f + Random.value * 0.15f);
            Visuals.PunchScale(new Vector3(1.14f, 0.86f, 1.14f));
            Haptics.Pulse(0.12f, 0.1f, 0.05f);
        }

        // Coming down. A hop is a pat; a drop off a tower is a thump that squashes him flat,
        // dips the camera, throws up dust and makes everything (and everybody) nearby jump.
        void TouchDown()
        {
            float k = Mathf.InverseLerp(6f, 24f, Motor.LandImpact);
            float wide = Mathf.Lerp(1.14f, 1.48f, k);
            Visuals.PunchScale(new Vector3(wide, Mathf.Lerp(0.86f, 0.52f, k), wide));
            Sfx.PlayPitched(SfxId.Land, Mathf.Lerp(0.28f, 0.62f, k), Mathf.Lerp(1.1f, 0.8f, k) + Random.value * 0.06f);
            Haptics.Pulse(Mathf.Lerp(0.16f, 0.6f, k), k > 0.6f ? 0.25f : 0f, Mathf.Lerp(0.06f, 0.14f, k));
            if (k < 0.5f) return;
            if (Game != null && Game.CameraRig != null) Game.CameraRig.Dip(Mathf.Lerp(0.08f, 0.3f, (k - 0.5f) * 2f));
            Sfx.PlayPitched(SfxId.PlatformThunk, Mathf.Lerp(0.15f, 0.4f, k), 0.9f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = Quaternion.Euler(0f, 45f + i * 90f, 0f) * transform.forward;
                FxBurst.Spawn(FxBurst.Kind.Puff, transform.position + d * 0.4f + Vector3.up * 0.1f, new Color(0.95f, 0.9f, 0.82f), d);
            }
            Knocks.Thump(transform.position, k);
        }

        // Jumping off something that's moving (the ox-cart, the train) keeps its speed, so he
        // comes down where he'd expect to instead of it driving out from under him.
        Vector3 rideSpeed;

        public void Tick(PlayerInputFrame input, float dt)
        {
            RideCarrier(dt);
            Forms.Tick(dt);
            // At a door, a horse or anything else with a prompt, the Ability button means that:
            // Yarn doesn't also grumble about anchors, and Wind doesn't gust away from it.
            var forAbility = input;
            if (Warp.Active != null || YarnHorse.Ridden != null || UseSpot.Active != null && Motor.Grounded) forAbility.AbilityPressed = false;
            Forms.Ability.PreMove(forAbility, dt);
            PlayerVolume.UpdateAll(this, dt);
            Hand.Tick(input, dt);
            Strike.Tick(input, dt);
            // Running: hold Run with the stick well over. (In the air it keeps the run it had.)
            bool wantRun = input.RunHeld && input.Move.sqrMagnitude > 0.3f;
            Motor.Running = Motor.Grounded || Motor.Swimming ? wantRun : Motor.Running && wantRun;
            RunDust(dt);
            SlideDust(dt);
            Motor.Step(input.MoveWorld, input.JumpPressed, input.JumpHeld, dt);
            Forms.Ability.PostMove(dt);
            if (Motor.JustSprinted) SprintKick();
            if (Motor.JustTurned) Skid();
            if (Game != null && Game.CameraRig != null) Game.CameraRig.Sprint = Motor.Sprint;

            if (Motor.JustJumped)
            {
                if (rideSpeed.sqrMagnitude > 0.25f) Motor.AirCarry = Vector3.ClampMagnitude(rideSpeed, 6f);
                Visuals.PunchScale(new Vector3(0.8f, 1.25f, 0.8f));
                Sfx.PlayPitched(SfxId.Jump, 0.35f, 0.95f + Random.value * 0.12f);
                // A little "hup" on about every other jump, so it never gets tiring.
                if (Random.value < 0.45f) Sfx.Voice(SfxId.VoiceHup, Forms.Current, 0.28f);
                Haptics.Pulse(0f, 0.1f, 0.05f);
            }
            if (Motor.JustLanded) TouchDown();

            Footsteps(dt);
            trail.Tick(dt);
            Visuals.Tick(Motor, dt);
        }

        // Standing on something that moves (the toy train, a see-saw): move along with it.
        void RideCarrier(float dt)
        {
            rideSpeed = Vector3.zero;
            if (!Motor.Grounded || Motor.ExternalControl || Motor.GroundCollider == null) return;
            var c = Motor.GroundCollider.GetComponentInParent<Carrier>();
            if (c == null || !c.HasDelta) return;
            Vector3 p = transform.position;
            Vector3 moved = c.CarryPoint(p) - p;
            if (moved.sqrMagnitude > 0f) Motor.Controller.Move(moved);
            if (dt > 0.001f) rideSpeed = new Vector3(moved.x, 0f, moved.z) / dt;
            if (Mathf.Abs(c.DeltaYaw) > 0.0001f) transform.rotation = Quaternion.Euler(0f, c.DeltaYaw, 0f) * transform.rotation;
        }

        // ----- Footsteps -----
        float stepDistance;
        Collider lastGround;
        SfxId lastGroundStep = SfxId.StepFelt;

        void Footsteps(float dt)
        {
            var form = Forms.Current;
            if (form == FormType.Wind || !Motor.Grounded || Motor.ExternalControl) { stepDistance = 0.3f; return; }
            Vector3 v = Motor.Velocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            if (speed < 0.8f) { stepDistance = 0.3f; return; }
            float stride = form == FormType.Water ? 0.6f : Mathf.Lerp(0.7f, 1.05f, Mathf.Clamp01(speed / 7f));
            stepDistance += speed * dt;
            if (stepDistance < stride) return;
            stepDistance -= stride;
            float vol = Mathf.Lerp(0.12f, 0.22f, Mathf.Clamp01(speed / 7f));
            if (form == FormType.Water) { Sfx.Step(SfxId.StepSquelch, vol * 1.2f); return; }
            Sfx.Step(SurfaceStep(Motor.GroundCollider), vol);
        }

        // Works out the footstep sound from the material of whatever Patch is standing on.
        SfxId SurfaceStep(Collider ground)
        {
            if (ground == null) return SfxId.StepFelt;
            if (ground == lastGround) return lastGroundStep;
            lastGround = ground;
            var r = ground.GetComponent<Renderer>();
            string name = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
            if (name.Contains("wicker")) lastGroundStep = SfxId.StepWicker;
            else if (name.Contains("cardboard")) lastGroundStep = SfxId.StepCardboard;
            else if (name.Contains("wood") || name.Contains("planks") || name.Contains("cobble") || name.Contains("brick") || name.Contains("shingle")) lastGroundStep = SfxId.StepWood;
            else if (name.Contains("grass")) lastGroundStep = SfxId.StepGrass;
            else lastGroundStep = SfxId.StepFelt;
            return lastGroundStep;
        }

        // Safe respawn: cancels abilities, restores collision, puts the player on the checkpoint.
        public void Respawn(Vector3 feet, float yaw)
        {
            Hand.Release();
            Strike.Cancel();
            Forms.CancelAll();
            Motor.Teleport(feet, yaw);
            Forms.Ability.ForceCancel();
            Visuals.PunchScale(new Vector3(0.5f, 1.4f, 0.5f));
        }
    }
}
