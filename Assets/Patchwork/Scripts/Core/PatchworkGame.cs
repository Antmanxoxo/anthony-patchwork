using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Patchwork
{
    public enum UIMode
    {
        Gameplay,
        FormWheel,
        Satchel,
        Paused,
        Complete,
        Loading,
        Dance,      // the D-pad easter egg: Patch dances, the camera turns it into a little cutscene
        Intro,      // studio logo and title screen (first time the Skiff loads)
        LevelSelect, // at the Skiff's helm, turning the globe
        Talk,        // chatting with an NPC
        Cutscene,    // a scripted moment (the wedding)
        Ask,         // a little Yes / No question (like "go back to the square?")
        Map,         // the pull-up map
        Sticker,     // aiming and placing stickers
        Photo,       // Photo Mode: time stopped, free camera
        PodEdit,     // the Pod's decorating menu
        Store        // the Store (from the pause menu): points buy looks, modelled on a little stage
    }

    // Main game object, one per scene. Builds the level, camera, light and player,
    // then runs everything from one Update: input, then menus, then player, then camera.
    // Only one menu can be open at once so the wheel/pause/satchel never clash.
    public class PatchworkGame : MonoBehaviour
    {
        public static PatchworkGame Instance { get; private set; }

        public PatchworkInput Input { get; private set; }
        public PatchworkPlayer Player { get; private set; }
        public PlayerCamera CameraRig { get; private set; }
        public LevelInfo Level { get; private set; }
        public Transform LevelRoot { get; private set; }
        public UIMode Mode { get; private set; }
        public PatchworkHUD Hud { get; private set; }
        public DanceParty Dance { get; private set; }

        public FormSelector Selector { get; private set; }
        public ScoreKeeper Score { get; private set; }
        public StickerSystem Stickers { get; private set; }
        public PhotoMode Photo { get; private set; }
        public StoreMenu Store { get; private set; }
        public PodEditor PodEdit { get; private set; }

        // ---- Hearts: three hits from the Fray's creatures and Patch unravels (back to the checkpoint).
        public const int MaxHearts = 3;
        public int Hearts { get; private set; } = MaxHearts;
        public float HurtTimer { get; private set; }      // can't be hurt again while this runs
        public float HeartsShake { get; private set; }    // the HUD hearts wobble when they change
        float unravelTimer = -1f;
        public bool Unravelling { get { return unravelTimer >= 0f; } }
        // The prize card that pops up when a prize bubble is opened.
        public PrizeDef PrizeShown { get; private set; }
        public float PrizeTimer { get; private set; }
        public bool NewBestScore { get; private set; }
        // Seconds since the level-complete card opened (the score counts up on it).
        public float CompleteTime { get { return completeTime; } }
        float completeTime;
        public SatchelMenu Satchel { get; private set; }
        public PauseMenu Pause { get; private set; }
        public TitleSequence Title { get; private set; }
        public LevelSelectMenu LevelSelect { get; private set; }
        // The helm you're standing at on the Skiff (null when you're not at it).
        public HelmStation Helm { get; private set; }
        // The NPC you're close enough to talk to (null if none).
        public TalkZone Talker { get; private set; }
        public DialogueBox Dialogue { get; private set; }
        public AskBox Asker { get; private set; }
        public MapScreen Map { get; private set; }
        // The ears: sit between the camera and Patch, so sounds get louder as Patch walks up to them.
        Transform listener;

        // Messages
        public string ToastText { get; private set; }
        public float ToastTimer { get; private set; }
        public HintZone ActiveHint { get; private set; }
        // How long a tutorial card stays up before sliding away.
        public const float HintDuration = 7f;
        public float HintAge { get; private set; }
        bool hintPlayerInside;
        public bool HintHeld { get { return hintPlayerInside; } }
        // After walking out of a hint zone, the card stays this long before sliding away.
        const float HintLinger = 1.5f;
        const float HintSlideOut = 0.45f;
        public float TitleTimer { get; private set; }
        public float Fade { get; private set; }
        public Color FadeColor { get; private set; }

        static readonly Color DefaultFadeColor = new Color(0.16f, 0.1f, 0.2f);
        static Color carriedFadeColor = new Color(0.16f, 0.1f, 0.2f);

        Checkpoint activeCheckpoint;
        Vector3 respawnPoint;
        float respawnYaw;
        bool modeChangedThisFrame;

        public Vector3 CameraForwardFlat
        {
            get { return Quaternion.Euler(0f, CameraRig != null ? CameraRig.Yaw : 0f, 0f) * Vector3.forward; }
        }

        // ------------------------------------------------------------------ Boot

        public static void ResetStatics()
        {
            Instance = null;
            carriedFadeColor = DefaultFadeColor;
        }

        public static void Boot(LevelId level)
        {
            PatchworkAssets.EnsureInit();
            MusicPlayer.EnsurePlaying();
            var go = new GameObject("Patchwork Game");
            var game = go.AddComponent<PatchworkGame>();
            game.Init(level);
        }

        LevelId currentLevel;

        void Init(LevelId levelId)
        {
            Instance = this;
            currentLevel = levelId;
            CollectibleTheme.Use(levelId);
            MusicPlayer.SetTrack(levelId == LevelId.Level1 ? MusicTrack.Toybox : levelId == LevelId.Level2 ? MusicTrack.Museum : MusicTrack.Pod);
            Time.timeScale = 1f;
            // VSync is on in Quality settings; this cap only matters if a graphics driver forces it off,
            // so the game never runs at hundreds of frames per second and heats up people's computers.
            Application.targetFrameRate = 120;
            GameSettings.ApplyVSync();
            GameSettings.ApplyGraphics();
            Input = new PatchworkInput();

            // Camera + audio
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            // (Not too close: a near plane of 0.1 m leaves so little depth precision far away
            // that floors, rugs and trims flicker against each other.)
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 600f;
            var ears = new GameObject("Listener");
            ears.AddComponent<AudioListener>();
            listener = ears.transform;
            var urpData = cam.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = true;
                urpData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            CameraRig = camGo.AddComponent<PlayerCamera>();
            Sfx.Init(camGo);
            Dance = new DanceParty(camGo);

            // Level
            var kit = new LevelKit(levelId.ToString());
            LevelRoot = kit.Root;
            // What the Fray looks like here.
            FrayTheme.Style = levelId == LevelId.Level1 ? FrayStyle.Toy : FrayStyle.Thread;
            DialogueBox.MaxLines = levelId == LevelId.Level2 ? 3 : 0;
            DialogueBox.MaxChars = levelId == LevelId.Level2 ? 170 : 0;
            switch (levelId)
            {
                case LevelId.Level1: Level = Level1Builder.Build(kit); break;
                case LevelId.Level2: Level = Level2Builder.Build(kit); break;
                default: Level = HubBuilder.Build(kit); break;
            }
            SetupEnvironment(cam);
            cam.farClipPlane = Level.FarClip;
            // Lighter meshes for small round things, no shadows from tiny ones, and distance
            // culling for small decorations (not in the Pod, where the stars outside need to show).
            // Brick, cobble, plaster, planks and shingles repeat at their real size on every block
            // (in the museum, and in Toybox Town, whose long walls (the ravine, the canal, the
            // barracks) had their bricks squashed into thin shimmering stripes).
            RenderOptimizer.WorldTiling = levelId == LevelId.Level2 || levelId == LevelId.Level1;
            // (Not in the museum: it's all indoors, and small things popping in and out at the
            // culling distance as the camera turned looked like flickering.)
            RenderOptimizer.Run(kit.Root, cam, Level.FarClip, !Level.IsHub && levelId != LevelId.Level2);
            if (!Level.IsHub)
            {
                Physics.SyncTransforms();
                LayoutSurvey.Run(Level.Id, kit.Root, Level.Area);
                // Merge the still decorations into a few big meshes (much faster to draw).
                StaticCombine.Run(kit.Root);
            }
            LevelLook.Apply(Level);

            // Player
            Player = PatchworkPlayer.Create(this, Level.Spawn, Level.SpawnYaw);
            respawnPoint = Level.Spawn;
            respawnYaw = Level.SpawnYaw;
            CameraRig.Target = Player.transform;
            CameraRig.SnapBehind(Level.SpawnYaw);
            CameraRig.Rumble = Level.CameraRumble;

            Selector = new FormSelector(this);
            Satchel = new SatchelMenu(this);
            Pause = new PauseMenu(this);

            Title = new TitleSequence(this);
            LevelSelect = new LevelSelectMenu(this);
            Dialogue = new DialogueBox(this);
            Asker = new AskBox(this);
            Map = new MapScreen(this);
            Score = new ScoreKeeper();
            Stickers = new StickerSystem(this);
            Stickers.LoadLevel(Level.Id);
            Photo = new PhotoMode(this);
            Store = new StoreMenu(this);
            PodEdit = new PodEditor(this);
            GameSettings.ApplyLook();

            Mode = UIMode.Gameplay;
            // Coming from the loading screen, it's still covering everything, so skip our own fade.
            Fade = LoadingScreen.Busy ? 0f : 1f;
            FadeColor = carriedFadeColor;
            carriedFadeColor = DefaultFadeColor;
            TitleTimer = LoadingScreen.Busy ? 5.2f : 4.5f;

            Hud = gameObject.AddComponent<PatchworkHUD>();
            // Start painting the level's map now, while the loading screen is still up.
            if (MapScreen.Available(Level)) Map.Prepare();
#if UNITY_EDITOR
            LevelAudit.Schedule(this);
#endif
            Hud.Game = this;

            // First time on the Skiff since the game started: studio logo, then the title screen.
            if (Level.IsHub && TitleSequence.ShouldPlay() && !LoadingScreen.Busy)
            {
                Mode = UIMode.Intro;
                Fade = 0f;
                TitleTimer = 0f;
                Title.Start();
            }
            ApplyAudioMode();
        }

        void SetupEnvironment(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Level.Sky;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Level.SunColor;
            sun.intensity = Level.SunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = Level.ShadowStrength;   // soft shadows: a bright room, not a spotlight
            sunGo.transform.rotation = Quaternion.Euler(Level.SunEuler);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Level.Sky, Color.white, 0.2f) * 0.85f;
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.7f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.4f, 0.42f);
            if (Level.AmbientSky.a > 0f) RenderSettings.ambientSkyColor = Level.AmbientSky;
            if (Level.AmbientSide.a > 0f) RenderSettings.ambientEquatorColor = Level.AmbientSide;
            if (Level.AmbientGround.a > 0f) RenderSettings.ambientGroundColor = Level.AmbientGround;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Level.FogColor.a > 0f ? Level.FogColor : Level.Sky;
            RenderSettings.fogStartDistance = Level.FogStart;
            RenderSettings.fogEndDistance = Level.FogEnd;
            // The scenes still point at Unity's default blue sky; it doesn't match the pastel rooms.
            RenderSettings.skybox = null;
            // The Pod's chosen light tints the room, so apply it now the room's light is set.
            if (Level.IsHub) PodDecor.CaptureRoomLight();
            DynamicGI.UpdateEnvironment();
            AddReflectionProbe();
        }

        // One snapshot of the room for shiny things (thimbles, needles, the bubble) to reflect,
        // so they show the room's colours instead of looking like grey plastic. Taken once at load.
        void AddReflectionProbe()
        {
            Bounds area = Level.Area;
            if (area.size.sqrMagnitude < 1f) area = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(60f, 30f, 60f));
            // The walls reach far below the floor; the probe only needs the playable height.
            float bottom = Mathf.Max(area.min.y, -10f);
            var box = new Bounds();
            box.SetMinMax(new Vector3(area.min.x, bottom, area.min.z), area.max);

            var go = new GameObject("Room Reflections");
            go.transform.position = new Vector3(box.center.x, Mathf.Min(6f, box.max.y - 1f), box.center.z);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.boxProjection = true;
            probe.size = box.size;
            probe.center = box.center - go.transform.position;
            probe.resolution = 128;
            probe.hdr = true;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = Level.Sky;
            probe.cullingMask = ~(1 << 2); // leave Patch out of his own reflections
            probe.shadowDistance = 0f;
            probe.importance = 1;
            probe.RenderProbe();
        }

        void OnApplicationQuit()
        {
            GameState.Save();
        }

        void OnDestroy()
        {
            if (Input != null) Input.Dispose();
            if (Map != null) Map.Release();
            Haptics.StopAll();
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ Frame

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            modeChangedThisFrame = false;
            Input.UpdateDeviceKind();
            Map.Tick();

            switch (Mode)
            {
                case UIMode.Gameplay:
                    if (JoustGame.OffersLeave) break;
                    if (PodLaunch.Busy || ScriptedHop.Busy || JoustGame.Busy) { if (Input.Pause.WasPressedThisFrame()) OpenPause(); break; }
                    if (Input.Pause.WasPressedThisFrame()) OpenPause();
                    else if (Input.FormWheel.WasPressedThisFrame()) OpenWheel();
                    else if (Input.Satchel.WasPressedThisFrame()) OpenSatchel();
                    else if (Input.Map.WasPressedThisFrame() && MapScreen.Available(Level)) OpenMap();
                    else if (Helm != null && Input.Ability.WasPressedThisFrame() && Player.Motor.Grounded) OpenLevelSelect();
                    else if (Talker != null && Talker.Npc != null && Input.Ability.WasPressedThisFrame() && Player.Motor.Grounded) StartTalk();
                    else if (Input.Sticker.WasPressedThisFrame()) OpenStickers();
                    else if (Input.QuickWater.WasPressedThisFrame()) QuickForm(FormType.Water);
                    else if (Input.QuickYarn.WasPressedThisFrame()) QuickForm(FormType.Yarn);
                    else if (Input.QuickWind.WasPressedThisFrame()) QuickForm(FormType.Wind);
                    else if (Input.FaceNext.WasPressedThisFrame())
                    {
                        CycleFace(true);
                        if (Dance.RegisterTap() && CanDance()) StartDance();
                    }
                    break;
                case UIMode.Sticker:
                    if (!Stickers.Update(udt)) CloseStickers();
                    break;
                case UIMode.Photo:
                    if (!Photo.Update(udt)) ClosePhotoMode();
                    break;
                case UIMode.Store:
                    // Closing it goes back to the controller it was opened from.
                    if (!Store.Update(udt))
                    {
                        SetMode(UIMode.LevelSelect, 1f);
                        LevelSelect.BackFromStore();
                    }
                    break;
                case UIMode.PodEdit:
                    if (!PodEdit.Update(udt)) ClosePodEditor();
                    break;
                case UIMode.Dance:
                    if (Input.Pause.WasPressedThisFrame() || Input.Cancel.WasPressedThisFrame()) EndDance();
                    else
                    {
                        // Keep tapping to keep dancing; each tap also swaps his face (quietly).
                        if (Input.FaceNext.WasPressedThisFrame()) { Dance.RegisterTap(); CycleFace(false); }
                        if (Dance.TimedOut) EndDance();
                    }
                    break;
                case UIMode.FormWheel:
                    Selector.Update(udt);
                    break;
                case UIMode.Satchel:
                    Satchel.Update(udt);
                    break;
                case UIMode.Paused:
                    Pause.Update(udt);
                    break;
                case UIMode.Complete:
                    completeTime += udt;
                    if (completeTime > 0.6f && Input.Confirm.WasPressedThisFrame()) LoadScene(HubBuilder.SceneName);
                    else if (completeTime > 0.6f && Input.Cancel.WasPressedThisFrame())
                    {
                        // Stay and keep exploring the mended town (head home from the Pod later).
                        SetMode(UIMode.Gameplay, 1f);
                        Sfx.Play(SfxId.MenuConfirm, 0.5f);
                        ShowToast(Level.Id == Level1Builder.SceneName ? "Enjoy the party! Walk back to your Pod whenever you're ready to go home." : "Take your time. Walk back to your Pod whenever you're ready to go home.");
                    }
                    break;
                case UIMode.Intro:
                    if (Title.Update(udt))
                    {
                        SetMode(UIMode.Gameplay, 1f);
                        TitleTimer = 4.5f;
                    }
                    break;
                case UIMode.LevelSelect:
                    LevelSelect.Update(udt);
                    break;
                case UIMode.Talk:
                    Dialogue.Update(udt);
                    break;
                case UIMode.Ask:
                    Asker.Update(udt);
                    break;
                case UIMode.Map:
                    Map.Update(udt);
                    break;
                case UIMode.Cutscene:
                    if (!cutsceneManual)
                    {
                        cutsceneAngle += udt * 9f;
                        PlaceCutsceneCamera();
                    }
                    break;
            }

            FilmLook(udt);

            if (Mode == UIMode.Gameplay || Mode == UIMode.FormWheel || Mode == UIMode.Dance || Mode == UIMode.Intro || Mode == UIMode.LevelSelect || Mode == UIMode.Talk || Mode == UIMode.Cutscene || Mode == UIMode.Ask || Mode == UIMode.Sticker)
            {
                PlayerInputFrame frame;
                if (Mode == UIMode.Gameplay && !modeChangedThisFrame && !PodLaunch.Busy && !ScriptedHop.Busy && !JoustGame.Busy && !Unravelling)
                {
                    frame = ReadFrame();
                }
                else
                {
                    // Menus open: no new actions, but keep "held" states so an active swing/glide isn't cut off.
                    frame = PlayerInputFrame.Empty;
                    frame.AbilityHeld = Input.Ability.IsPressed();
                    frame.JumpHeld = Input.Jump.IsPressed();
                }
                Player.Tick(frame, dt);

                // (FailY is for falling into the dark; a swimmer diving down a deep tank is fine.)
                if (Player.transform.position.y < Level.KillY || (Player.Motor.Center.y < Level.FailY && !Swinging() && !Player.Motor.WasSwimming && !Player.Motor.Swimming)) Respawn(true);
            }

            if (Dance.Update(udt) && Mode == UIMode.Dance) Haptics.Pulse(0.15f, 0.05f, 0.08f);
            Player.Visuals.DanceBeat = Dance.Beat;
            // The level's background sounds (breeze, water, birds) now come from spots in the
            // world (AmbientEmitters), so you only hear them when you're near.
            Sfx.TickLoops(udt);
            MusicPlayer.SetForm(Player.Forms.Current);
            Haptics.Tick(udt);
            if (ActiveHint != null)
            {
                HintAge += udt;
                // The card waits while you're standing in its zone, so slow readers can finish it.
                if (hintPlayerInside) HintAge = Mathf.Min(HintAge, HintDuration - HintSlideOut - 0.01f);
                if (HintAge >= HintDuration) ActiveHint = null;
            }
            if (ToastTimer > 0f) ToastTimer -= udt;
            UpdateHearts(dt, udt);
            Merits.Tick(this, udt);
            UpdateHitStop(udt);
            if (PrizeTimer > 0f) PrizeTimer -= udt;
            if (SecretTimer > 0f) SecretTimer -= udt;
            Score.Tick(dt);
            if (TitleTimer > 0f) TitleTimer -= udt;
            UpdateFade(udt);
            UpdateCursor();
        }

        void LateUpdate()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Vector2 stick = Vector2.zero, mouse = Vector2.zero;
            if (Mode == UIMode.Gameplay || Mode == UIMode.Sticker)
            {
                stick = Input.LookStick.ReadValue<Vector2>();
                if (Cursor.lockState == CursorLockMode.Locked) mouse = Input.LookMouse.ReadValue<Vector2>();
            }
            if (Mode != UIMode.Paused && Mode != UIMode.Satchel && Mode != UIMode.Store)
            {
                // Lower the camera focus for small forms so it fits through tunnels.
                float wantHeight = Player.Forms.Definition.HeadHeight * 0.75f + 0.2f;
                CameraRig.TargetHeight = Mathf.MoveTowards(CameraRig.TargetHeight, wantHeight, udt * 2.5f);
                CameraRig.TargetGrounded = Player.Motor.Grounded || Player.Motor.WasSwimming;
                // While swimming, keep the camera up above the water.
                // (Unless he's diving: then the camera goes down with him.)
                CameraRig.MinY = Player.Motor.WasSwimming && !Player.Motor.WasSubmerged ? Player.Motor.SwimSurface + 1.1f : float.NegativeInfinity;
                CameraRig.TargetVelocity = Player.Motor.Velocity;
                var yarn = Player.Forms.Ability as YarnAbility;
                CameraRig.Swinging = yarn != null && yarn.Attached;
                if (CameraRig.Swinging) CameraRig.SwingAnchor = yarn.AnchorPosition;
                var wind = Player.Forms.Ability as WindAbility;
                CameraRig.Gliding = wind != null && wind.Gliding;
                CameraRig.Tick(stick, mouse, udt);
            }
            if (listener != null && CameraRig != null && Player != null)
            {
                Transform cam = CameraRig.transform;
                listener.position = Vector3.Lerp(cam.position, Player.Motor.Center + Vector3.up * 0.3f, 0.7f);
                listener.rotation = cam.rotation;
            }
        }

        PlayerInputFrame ReadFrame()
        {
            var f = new PlayerInputFrame();
            f.Move = Vector2.ClampMagnitude(Input.Move.ReadValue<Vector2>(), 1f);
            f.MoveWorld = CameraRig.ToWorld(f.Move);
            f.JumpPressed = Input.Jump.WasPressedThisFrame();
            f.JumpHeld = Input.Jump.IsPressed();
            f.AbilityPressed = Input.Ability.WasPressedThisFrame();
            f.AbilityHeld = Input.Ability.IsPressed();
            f.GrabPressed = Input.Grab.WasPressedThisFrame();
            f.GrabHeld = Input.Grab.IsPressed();
            f.AttackPressed = Input.Attack.WasPressedThisFrame();
            f.AttackHeld = Input.Attack.IsPressed();
            f.RunHeld = Input.Run.IsPressed();
            return f;
        }

        void UpdateCursor()
        {
            bool lockIt = (Mode == UIMode.Gameplay || Mode == UIMode.Dance || Mode == UIMode.Sticker || Mode == UIMode.Photo) && Input.UsingKeyboard && Application.isFocused;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        // ------------------------------------------------------------------ Menus

        void SetMode(UIMode mode, float timeScale)
        {
            Mode = mode;
            Time.timeScale = timeScale;
            modeChangedThisFrame = true;
            ApplyAudioMode();
        }

        // Pause and Satchel sound "behind glass" (quieter, muffled music); the Form Wheel muffles
        // music and loops so time feels like it thickens. Rumble stops in all three.
        void ApplyAudioMode()
        {
            switch (Mode)
            {
                case UIMode.Paused:
                case UIMode.Satchel:
                case UIMode.Map:
                case UIMode.Store:
                    MusicPlayer.SetMuffle(900f, Level != null && Level.QuietMusic ? 0f : 0.5f);
                    Sfx.SetLoopCutoff(900f);
                    Haptics.SetSilenced(true);
                    break;
                case UIMode.Dance:
                    // The dance song takes over from the background music.
                    MusicPlayer.SetMuffle(22000f, 0f);
                    Sfx.SetLoopCutoff(22000f);
                    Haptics.SetSilenced(false);
                    break;
                case UIMode.FormWheel:
                    MusicPlayer.SetMuffle(1500f, Level != null && Level.QuietMusic ? 0f : 1f);
                    Sfx.SetLoopCutoff(1500f);
                    Haptics.SetSilenced(true);
                    break;
                case UIMode.Intro:
                    // The title sequence sets the music itself (quiet under the studio logo).
                    Sfx.SetLoopCutoff(22000f);
                    Haptics.SetSilenced(true);
                    break;
                case UIMode.Talk:
                    MusicPlayer.SetMuffle(22000f, Level != null && Level.QuietMusic ? 0f : 0.6f);
                    Sfx.SetLoopCutoff(22000f);
                    Haptics.SetSilenced(true);
                    break;
                case UIMode.LevelSelect:
                    MusicPlayer.SetMuffle(Level != null && Level.QuietMusic ? 22000f : 5000f, 0.85f);
                    Sfx.SetLoopCutoff(3000f);
                    Haptics.SetSilenced(true);
                    break;
                default:
                    // (The Pod is quiet until Patch picks up the controller.)
                    MusicPlayer.SetMuffle(22000f, Level != null && Level.QuietMusic ? 0f : 1f);
                    Sfx.SetLoopCutoff(22000f);
                    Haptics.SetSilenced(false);
                    break;
            }
        }

        void OpenWheel()
        {
            Selector.Open();
            SetMode(UIMode.FormWheel, 0.2f);
            Sfx.Play(SfxId.MenuOpen, 0.5f);
        }

        // Closes the form wheel; if confirmed, asks the form controller to transform.
        public void CloseWheel(bool confirm, FormType choice)
        {
            SetMode(UIMode.Gameplay, 1f);
            if (confirm)
            {
                if (choice == Player.Forms.Current && !Player.Forms.HasPending)
                    ShowToast("Already in " + FormLibrary.Get(choice).DisplayName + ".");
                else
                    Player.Forms.Request(choice);
            }
            else
            {
                Sfx.Play(SfxId.MenuCancel, 0.4f);
            }
        }

        void OpenMap()
        {
            Map.Open();
            SetMode(UIMode.Map, 0f);
            Sfx.Play(SfxId.PageTurn, 0.6f);
        }

        public void CloseMap()
        {
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.PageTurn, 0.4f);
        }

        void OpenSatchel()
        {
            Satchel.Open();
            SetMode(UIMode.Satchel, 0f);
            Sfx.Play(SfxId.MenuOpen, 0.5f);
        }

        public void CloseSatchel()
        {
            SetMode(UIMode.Gameplay, 1f);
            if (Hud != null) Hud.PokeBadge();
            Sfx.Play(SfxId.MenuCancel, 0.4f);
        }

        void OpenPause()
        {
            Pause.Open();
            SetMode(UIMode.Paused, 0f);
            Sfx.Play(SfxId.MenuOpen, 0.5f);
        }

        public void ClosePause()
        {
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.4f);
        }

        // ------------------------------------------------------------------ The Skiff's helm

        public void SetHelm(HelmStation station) { Helm = station; }

        public void ClearHelm(HelmStation station) { if (Helm == station) Helm = null; }

        public void SetTalker(TalkZone zone) { Talker = zone; }

        public void ClearTalker(TalkZone zone) { if (Talker == zone) Talker = null; }

        void StartTalk()
        {
            Player.Forms.CancelAll();
            Player.Motor.Velocity = Vector3.zero;
            Dialogue.Open(Talker.Npc);
            SetMode(UIMode.Talk, 1f);
            ToastTimer = 0f;
            if (ActiveHint != null) HintAge = HintDuration;
        }

        public void EndTalk()
        {
            var who = Dialogue.Close();
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.3f);
            if (who != null) who.OnTalkEnd();
        }

        // ------------------------------------------------------------------ Yes / No questions

        // Pops up a little question card. Patch stops where he is; Yes runs onYes.
        public void Ask(string title, string body, System.Action onYes)
        {
            if (Mode != UIMode.Gameplay) return;
            Player.Motor.Velocity = new Vector3(0f, Mathf.Min(0f, Player.Motor.Velocity.y), 0f);
            Asker.Open(title, body, onYes);
            SetMode(UIMode.Ask, 1f);
            ToastTimer = 0f;
            Sfx.Play(SfxId.MenuOpen, 0.45f);
        }

        public void CloseAsk(bool yes)
        {
            var action = Asker.Close();
            SetMode(UIMode.Gameplay, 1f);
            if (yes && action != null) action();
        }

        // ------------------------------------------------------------------ Cutscenes
        // A little scripted moment (like the Mayor's wedding): Patch stands still, the camera slowly
        // circles a spot with cinema bars, and whoever started it calls EndCutscene when it's done.

        public string CutsceneCaption { get; set; }
        public bool CutsceneSkippable { get; set; }
        public float CutsceneSkipFill { get; set; }   // 0..1 while the skip button is held
        public float CutsceneIris { get; set; }       // the round wipe between scenes: 0 open, 1 closed
        public float WipeIris { get; private set; }   // the same wipe, opening by itself (IrisIn)
        float filmFocus, filmFocusDist = 30f;

        // A scene in a story jumps somewhere new: the picture opens out from a closed circle.
        public void IrisIn()
        {
            WipeIris = 1f;
            Sfx.Play(SfxId.PageTurn, 0.2f);
        }

        // How cutscenes and conversations are filmed, whoever runs them: the hand-held float,
        // and the soft focus (the subject sharp, the background melting away behind it).
        void FilmLook(float udt)
        {
            WipeIris = Mathf.MoveTowards(WipeIris, 0f, udt / 0.55f);
            bool filming = Mode == UIMode.Cutscene || Mode == UIMode.Talk;
            if (CameraRig == null) return;
            CameraRig.HandHeld = Mathf.MoveTowards(CameraRig.HandHeld, filming ? 1f : 0f, udt * 1.5f);
            if (!filming && filmFocus <= 0f) return;
            float d = Vector3.Distance(CameraRig.ShowcasePosition, CameraRig.ShowcaseLookAt);
            filmFocusDist = filmFocus <= 0f ? d : Mathf.Lerp(filmFocusDist, d, 1f - Mathf.Exp(-3f * udt));
            filmFocus = Mathf.MoveTowards(filmFocus, filming ? CameraRig.ShowcaseBlend : 0f, udt * 1.2f);
            LevelLook.SetCutsceneFocus(filmFocusDist, filmFocus);
        }
        bool cutsceneManual;   // the camera is placed by whoever runs the cutscene
        Vector3 cutsceneCenter;
        float cutsceneRadius, cutsceneHeight, cutsceneAngle;

        public void StartCutscene(Vector3 center, float radius, float height, float startAngle)
        {
            Player.Forms.CancelAll();
            Player.Motor.Velocity = Vector3.zero;
            cutsceneCenter = center;
            cutsceneRadius = radius;
            cutsceneHeight = height;
            cutsceneAngle = startAngle;
            cutsceneManual = false;
            CameraRig.ShowcaseBlendSpeed = 0.7f;
            CameraRig.Showcase = true;
            PlaceCutsceneCamera();
            ToastTimer = 0f;
            if (ActiveHint != null) HintAge = HintDuration;
            SetMode(UIMode.Cutscene, 1f);
        }

        // A cutscene where the caller moves the camera itself (SetCutsceneCamera every frame).
        public void StartScriptedCutscene(Vector3 camPos, Vector3 lookAt, float blendSpeed)
        {
            Player.Forms.CancelAll();
            Player.Motor.Velocity = Vector3.zero;
            cutsceneManual = true;
            CameraRig.ShowcaseBlendSpeed = blendSpeed;
            CameraRig.Showcase = true;
            SetCutsceneCamera(camPos, lookAt);
            ToastTimer = 0f;
            if (ActiveHint != null) HintAge = HintDuration;
            SetMode(UIMode.Cutscene, 1f);
        }

        public void SetCutsceneCamera(Vector3 camPos, Vector3 lookAt)
        {
            CameraRig.ShowcasePosition = camPos;
            CameraRig.ShowcaseLookAt = lookAt;
        }

        public void EndCutscene()
        {
            cutsceneManual = false;
            CutsceneSkippable = false;
            CameraRig.ShowcaseBlendSpeed = 0.9f;
            CameraRig.Showcase = false;
            SetMode(UIMode.Gameplay, 1f);
        }

        void PlaceCutsceneCamera()
        {
            float a = cutsceneAngle * Mathf.Deg2Rad;
            CameraRig.ShowcasePosition = cutsceneCenter + new Vector3(Mathf.Sin(a) * cutsceneRadius, cutsceneHeight, Mathf.Cos(a) * cutsceneRadius);
            CameraRig.ShowcaseLookAt = cutsceneCenter + Vector3.up * 1.5f;
        }

        void OpenLevelSelect()
        {
            Player.Forms.CancelAll();
            Player.Motor.Velocity = Vector3.zero;
            if (Level.QuietMusic) MusicPlayer.CuePod();
            LevelSelect.Open();
            SetMode(UIMode.LevelSelect, 1f);
            ToastTimer = 0f;
            if (ActiveHint != null) HintAge = HintDuration;
            Sfx.Play(SfxId.MenuOpen, 0.5f);
        }

        public void CloseLevelSelect()
        {
            LevelSelect.Close();
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.4f);
        }

        // Chosen a level on the globe: off we go.
        public void SetSail(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return;
            LoadScene(scene);
        }

        // ------------------------------------------------------------------ Gameplay events

        public void ShowToast(string message)
        {
            ToastText = message;
            ToastTimer = 2.6f;
        }

        public void ShowHint(HintZone zone)
        {
            if (ActiveHint == zone && HintAge < HintDuration)
            {
                // Walked back in before it slid away: keep it up.
                hintPlayerInside = true;
                HintAge = Mathf.Min(HintAge, HintDuration - HintSlideOut - 0.01f);
                return;
            }
            // Level cards only show the first time; the hub's practice cards always show.
            if (!Level.IsHub)
            {
                string id = Level.Id + "_" + zone.Title;
                if (GameState.IsHintSeen(id)) return;
                GameState.SetHintSeen(id);
            }
            ActiveHint = zone;
            HintAge = 0f;
            hintPlayerInside = true;
            switch (zone.Theme)
            {
                case HintTheme.Water: Sfx.Play(SfxId.HintWater, 0.55f); break;
                case HintTheme.Yarn: Sfx.Play(SfxId.HintYarn, 0.6f); break;
                case HintTheme.Wind: Sfx.Play(SfxId.HintWind, 0.55f); break;
                default: Sfx.Play(SfxId.HintNeutral, 0.45f); break;
            }
        }

        // Leaving the zone makes the card slide away early.
        public void ClearHint(HintZone zone)
        {
            if (ActiveHint != zone) return;
            hintPlayerInside = false;
            HintAge = Mathf.Max(HintAge, HintDuration - HintSlideOut - HintLinger);
        }

        // Thread spools picked up this visit.
        public int ThreadsCollected { get; private set; }

        public void CollectThread()
        {
            ThreadsCollected++;
            if (Score != null && Player != null) Score.AddChained(25, Player.Motor.Center + Vector3.up * 0.5f);
            if (Hud != null) Hud.PokeThreads();
        }

        public void SetCheckpoint(Checkpoint cp)
        {
            if (activeCheckpoint == cp) return;
            if (activeCheckpoint != null) activeCheckpoint.SetActiveVisual(false);
            bool first = activeCheckpoint == null && Vector3.Distance(cp.SpawnPoint, Level.Spawn) < 1f;
            activeCheckpoint = cp;
            cp.SetActiveVisual(true);
            respawnPoint = cp.SpawnPoint;
            respawnYaw = cp.SpawnYaw;
            if (!first)
            {
                Sfx.Play(SfxId.Checkpoint, 0.6f);
                ShowToast(Heal(MaxHearts) ? "Checkpoint stitched! Hearts patched up." : "Checkpoint stitched!");
            }
        }

        bool Swinging()
        {
            var yarn = Player.Forms.Ability as YarnAbility;
            return yarn != null && yarn.Attached;
        }

        // The screen goes black (and fades back by itself over half a second or so).
        public void Blackout(float amount)
        {
            FadeColor = Color.black;
            Fade = Mathf.Max(Fade, amount);
        }

        // Moves Patch somewhere else in the level (homeward hoops) with a quick fade, and makes
        // that spot the new respawn point.
        public void WarpPlayer(Vector3 feet, float yaw)
        {
            FadeColor = new Color(0.97f, 0.93f, 1f);
            Fade = Mathf.Max(Fade, 0.85f);
            respawnPoint = feet;
            respawnYaw = yaw;
            Player.Respawn(feet, yaw);
            CameraRig.SnapBehind(yaw);
            FxBurst.Spawn(FxBurst.Kind.Sparkle, feet + Vector3.up, new Color(0.85f, 0.7f, 1f));
        }

        // A creature of the Fray caught Patch: lose a heart, get knocked back, flash for a moment.
        // A tiny freeze-frame on a big hit, so stomps land with a thump.
        float hitStop;
        public void HitStop(float seconds)
        {
            if (Mode != UIMode.Gameplay) return;
            hitStop = Mathf.Max(hitStop, seconds);
            Time.timeScale = 0.05f;
        }

        void UpdateHitStop(float udt)
        {
            if (hitStop <= 0f) return;
            hitStop -= udt;
            if (hitStop <= 0f && Mode == UIMode.Gameplay) Time.timeScale = 1f;
        }

        public void Hurt(Vector3 from)
        {
            if (Level == null || Level.IsHub || HurtTimer > 0f || Unravelling || Mode != UIMode.Gameplay || PodLaunch.Busy || JoustGame.Busy) return;
            if (GameState.DevMode) { SnarlKnot.Bump(Player, from); return; }   // (dev mode: bumped, never hurt)
            Hearts = Mathf.Max(0, Hearts - 1);
            HurtTimer = 1.6f;
            HeartsShake = 1f;
            CameraRig.Kick(0.35f);
            SnarlKnot.Bump(Player, from);
            Sfx.Voice(SfxId.VoiceAww, Player.Forms.Current, 0.5f);
            Haptics.Pulse(0.6f, 0.45f, 0.2f);
            if (Hearts <= 0) StartUnravel();
            else if (Hearts == 1) ShowToast("One heart left! Look for felt hearts to patch up.");
        }

        public bool Heal(int amount)
        {
            if (Hearts >= MaxHearts) return false;
            Hearts = Mathf.Min(MaxHearts, Hearts + amount);
            HeartsShake = 1f;
            return true;
        }

        void StartUnravel()
        {
            unravelTimer = 0f;
            Player.Hand.Release();
            Player.Forms.CancelAll();
            Player.Motor.ExternalControl = true;
            Player.Motor.Velocity = Vector3.zero;
            FxBurst.Spawn(FxBurst.Kind.Threads, Player.Motor.Center, FormLibrary.Get(Player.Forms.Current).PrimaryColor);
            FxBurst.Spawn(FxBurst.Kind.Scraps, Player.Motor.Center, FormLibrary.Get(Player.Forms.Current).PrimaryColor);
            Sfx.Play(SfxId.Unravel, 0.8f);
            Player.Visuals.SetHidden(true);
            ShowToast("Unravelled! Back to the last checkpoint...");
        }

        void UpdateHearts(float dt, float udt)
        {
            HeartsShake = Mathf.MoveTowards(HeartsShake, 0f, udt * 2f);
            if (Unravelling)
            {
                unravelTimer += udt;
                if (unravelTimer > 0.7f)
                {
                    FadeColor = DefaultFadeColor;
                    Fade = Mathf.Max(Fade, Mathf.Clamp01((unravelTimer - 0.7f) / 0.4f));
                }
                if (unravelTimer > 1.3f)
                {
                    unravelTimer = -1f;
                    Player.Motor.ExternalControl = false;
                    Player.Visuals.SetHidden(false);
                    Hearts = MaxHearts;
                    HeartsShake = 1f;
                    HurtTimer = 1.2f;
                    Fade = 1f;
                    Respawn(false);
                }
                return;
            }
            if (HurtTimer > 0f)
            {
                HurtTimer -= dt;
                // Flicker while hurt.
                Player.Visuals.SetHidden(HurtTimer > 0f && Mathf.Repeat(HurtTimer * 12f, 1f) < 0.35f);
            }
        }

        public void Respawn(bool fell)
        {
            if (fell && Level != null && !Level.IsHub && !Unravelling)
            {
                // A fall costs a heart; out of hearts, Patch unravels (and comes back with all three).
                Hearts = Mathf.Max(0, Hearts - 1);
                HeartsShake = 1f;
                if (Hearts <= 0)
                {
                    Hearts = MaxHearts;
                    ShowToast("Unravelled! Back to the last checkpoint.");
                    fell = false;
                    FadeColor = DefaultFadeColor;
                    Fade = 1f;
                    Sfx.Play(SfxId.Unravel, 0.6f);
                }
            }
            if (fell)
            {
                // Quick dip to dark so the jump back to the checkpoint isn't a jarring cut.
                FadeColor = DefaultFadeColor;
                Fade = Mathf.Max(Fade, 0.65f);
            }
            Player.Respawn(respawnPoint, respawnYaw);
            CameraRig.SnapBehind(respawnYaw);
            Sfx.Play(SfxId.Respawn, 0.5f);
            if (fell) Sfx.Voice(SfxId.VoiceAww, Player.Forms.Current, 0.45f);
            FxBurst.Spawn(FxBurst.Kind.Scraps, respawnPoint + Vector3.up, FormLibrary.Get(Player.Forms.Current).PrimaryColor);
            if (fell) ShowToast("Oops! Back to the last checkpoint.");
        }

        // D-pad down: happy, sad, angry, happy...
        void CycleFace(bool withSound)
        {
            var next = (PatchModel.Face)(((int)PatchModel.CurrentFace + 1) % 3);
            SetPatchFace(next, withSound);
        }

        // D-pad left / up / right: straight to Water / Yarn / Wind, no wheel needed.
        void QuickForm(FormType form)
        {
            if (!Player.Forms.IsAvailable(form))
            {
                Sfx.Play(SfxId.TransformFail, 0.5f);
                ShowToast(FormLibrary.Get(form).DisplayName + " isn't sewn yet.");
                return;
            }
            if (form == Player.Forms.Current && !Player.Forms.HasPending)
            {
                Player.Visuals.PunchScale(new Vector3(1.06f, 0.95f, 1.06f));
                return;
            }
            Player.Forms.Request(form);
            if (Hud != null) Hud.PokeBadge();
        }

        // ------------------------------------------------------------------ Stickers and prizes

        void OpenStickers()
        {
            Player.Hand.Release();
            Stickers.Open();
            SetMode(UIMode.Sticker, 1f);
            Sfx.Play(SfxId.PageTurn, 0.5f);
            if (ActiveHint != null) HintAge = HintDuration;
        }

        // The Pod's decorating menu (from the pattern book).
        public void OpenPodEditor()
        {
            if (Mode != UIMode.Gameplay) return;
            Player.Hand.Release();
            Player.Motor.Velocity = Vector3.zero;
            PodEdit.Open();
            SetMode(UIMode.PodEdit, 1f);
            Sfx.Play(SfxId.MenuOpen, 0.5f);
        }

        void ClosePodEditor()
        {
            PodEdit.Close();
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.4f);
        }

        // From the controller in the Pod: the Store, with time stopped.
        public void OpenStore()
        {
            Store.Open();
            SetMode(UIMode.Store, 0f);
        }

        // From the pause menu: freeze time and let the camera roam.
        public void OpenPhotoMode()
        {
            Photo.Open();
            SetMode(UIMode.Photo, 0f);
            Sfx.Play(SfxId.MenuConfirm, 0.5f);
        }

        void ClosePhotoMode()
        {
            Photo.Close();
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.4f);
        }

        void CloseStickers()
        {
            Stickers.Close();
            SetMode(UIMode.Gameplay, 1f);
            Sfx.Play(SfxId.MenuCancel, 0.35f);
        }

        public void ShowPrize(PrizeDef prize)
        {
            PrizeShown = prize;
            PrizeTimer = 3.6f;
            SecretTimer = 0f;
        }

        // The "Secret marble!" card.
        public float SecretTimer { get; private set; }
        public void ShowSecret()
        {
            SecretTimer = 3.6f;
            PrizeTimer = 0f;
        }

        // Swap Patch's face (every form has happy / sad / angry). A little pop and sound so it's obvious.
        public void SetFace(PatchModel.Face face) { SetPatchFace(face, true); }

        void SetPatchFace(PatchModel.Face face, bool withSound)
        {
            Player.Visuals.SetFace(face);
            Player.Visuals.PunchScale(new Vector3(1.08f, 0.94f, 1.08f));
            if (withSound) Sfx.Play(SfxId.HintYarn, 0.3f);
        }

        // ------------------------------------------------------------------ Dance easter egg

        bool CanDance()
        {
            var yarn = Player.Forms.Ability as YarnAbility;
            return Mode == UIMode.Gameplay && Player.Motor.Grounded && !Player.Forms.HasPending
                   && (yarn == null || !yarn.Attached);
        }

        void StartDance()
        {
            Player.Forms.CancelAll();
            Player.Motor.Velocity = Vector3.zero;
            SetMode(UIMode.Dance, 1f);
            Dance.Start(Player.Forms.Current);
            Player.Visuals.SetDancing(true);
            CameraRig.Cutscene = true;
            ToastTimer = 0f;
            Merits.Earn(Merits.Id.DanceFloor);
            if (ActiveHint != null) HintAge = HintDuration;
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Player.Motor.Center + Vector3.up * 0.5f, new Color(1f, 0.85f, 0.4f));
        }

        void EndDance()
        {
            Dance.Stop();
            Player.Visuals.SetDancing(false);
            CameraRig.Cutscene = false;
            SetMode(UIMode.Gameplay, 1f);
        }

        public void CompleteLevel()
        {
            if (Mode != UIMode.Gameplay && Mode != UIMode.FormWheel) return;
            GameState.SetLevelComplete(Level.Id);
            if (Level.Id == Level1Builder.SceneName) Merits.Earn(Merits.Id.WeddingBells);
            // A sticker to remember it by.
            if (Level.Id == Level1Builder.SceneName) Prizes.GrantSticker(StickerId.Cake);
            if (Level.Id == Level2Builder.SceneName) Prizes.GrantSticker(StickerId.Whale);
            // Best thread count unlocks hats.
            bool topHat = GameState.IsHatUnlocked(2), daisy = GameState.IsHatUnlocked(3);
            bool newBest = GameState.RecordThreads(Level.Id, ThreadsCollected, Level.ThreadTotal);
            if (!daisy && GameState.IsHatUnlocked(3)) ShowToast("Every thread! New hat: Daisy Clip (see the Satchel).");
            else if (!topHat && GameState.IsHatUnlocked(2)) ShowToast("Half the threads! New hat: Felt Top Hat (see the Satchel).");
            else if (newBest && Level.ThreadTotal > 0) ShowToast("New best: " + ThreadsCollected + " threads!");
            NewBestScore = GameState.RecordScore(Level.Id, Score.Total, Level.ScorePossible);
            SetMode(UIMode.Complete, 1f);
            completeTime = 0f;
            Player.Forms.CancelAll();
            Sfx.Play(SfxId.Complete, 0.8f);
            FxBurst.Spawn(FxBurst.Kind.Scraps, Player.Motor.Center + Vector3.up, new Color(1f, 0.8f, 0.25f));
            FxBurst.Spawn(FxBurst.Kind.Sparkle, Player.Motor.Center + Vector3.up, Color.white);
        }

        // Every scene change goes through the loading screen (quilt patches, the level card, the
        // yarn-ball loading bar).
        public void LoadScene(string sceneName)
        {
            if (Mode == UIMode.Loading || LoadingScreen.Busy) return;
            GameState.Save();
            SetMode(UIMode.Loading, 1f);
            Player.Forms.CancelAll();
            Sfx.StopLoops();
            Haptics.StopAll();
            LoadingScreen.Begin(sceneName);
        }

        public void QuitGame()
        {
            GameState.Save();
            Haptics.StopAll();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void UpdateFade(float udt)
        {
            Fade = Mathf.MoveTowards(Fade, 0f, udt * 2f);
        }
    }
}
