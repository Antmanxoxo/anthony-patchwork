# Dev Notes

Stuff I need to remember about how Patchwork is put together.

## Setup
- Unity 6 (6000.6.7f1), URP, C#. Input System only (old input manager is off).
- Company name is "Little Colossus", app id `com.LittleColossus.Patchwork`. Don't change these once
  people have the game: saves and settings live under the company + product name
  (registry `HKCU\Software\Little Colossus\Patchwork` on Windows), so a rename resets them.
- There are no hand-built scenes or prefabs. `Hub.unity` and `Level1.unity` only have a Global Volume
  and a `LevelBootstrap`. When you press Play, `PatchworkGame.Boot()` builds the level, lights,
  camera, player and HUD in code.
- Almost all the art, textures, icons, sounds and music are made in code (`PatchworkAssets`,
  `PatchworkTextures`, `UIArt`, `Sfx`, `MusicPlayer`). The one imported asset is Patch himself
  (Yarn form): `Resources/Characters/Patch.fbx` with baked `Patch_Albedo.png` / `Patch_Normal.png`.
- Patch's source files are in `Art/` next to the project (not inside Assets):
  `Patch_Yarn.blend` is the rigged, animated version I export from, `Patch_Yarn_Parts.blend` has
  every piece separate for design changes. Re-export = bake textures, then FBX into `Resources/Characters`.
- `PatchModelImport` (Editor) sets the import options for that folder: generic rig, no materials,
  looping clips, normal map type.
- UI is OnGUI, drawn at 1080p and scaled (`UIKit`). Might move to UI Toolkit later.
- `PatchworkEditorSetup` makes Play always start in the Hub and saves `Resources/PW_Lit.mat`
  so the URP Lit shader makes it into builds.

## Where things are (`Assets/Patchwork/Scripts`)
- **Core** - `PatchworkGame` (main loop, menus, checkpoints, loading), `GameState` (save data),
  `PatchworkAssets` / `PatchworkTextures` (materials + textures), `Sfx`, `MusicPlayer`
- **Input** - `PatchworkInput` (all controls)
- **Player** - `PatchworkPlayer`, `PlayerMotor` (one movement script for every form), `PlayerCamera`
- **Forms** - `FormDefinition` (numbers per form), `FormController` (switching),
  `WaterAbility` / `YarnAbility` / `WindAbility`, `FormVisuals` (bodies + change animations), `FxBurst`,
  `PatchModel` (loads the Blender model, picks his animation from movement, swaps his three faces)
- **World** - `LevelKit` (building blocks), `HubBuilder`, `Level1Builder`, and the interactive bits
  (`PlayerVolume` and friends, `YarnAnchor`, `WaterGrate`, `BouncePad`, `ThreadSpool`)
- **UI** - `UIKit`, `UIArt`, `PatchworkHUD`, `FormSelector` (wheel), `SatchelMenu`, `PauseMenu`

## Rules I'm sticking to
- One motor for all forms. Forms only change numbers in `FormDefinition` plus their own ability.
- Order every frame: form controller -> ability PreMove -> volumes -> motor -> ability PostMove -> visuals.
- Switching forms waits if you're swinging, refuses if the new body won't fit, and keeps your feet in place.
- Hats are separate from forms and never reset when you change.
- If `Patch.fbx` is missing, Yarn falls back to the old block-built toy, so the game never breaks.
- Patch's animations: Idle, Walk, Run, Jump, Fall, Land, Swing, Wave (if you stand still a while),
  Celebrate (level complete). Played with the Playables API, no Animator Controller asset needed.
- Only one menu open at a time.
- Dance easter egg (`DanceParty`, `UIMode.Dance`): 6 face taps within 2.2 s while standing starts it,
  it stops 1.6 s after the last tap (or on Pause/Back). Songs are made in `MusicPlayer.DanceSong`,
  dances are in `FormVisuals.ApplyDance`, the camera orbit is `PlayerCamera.Cutscene`.
- Settings are in `GameSettings` (PlayerPrefs). Progress is in `GameState` (save.json).
- `CameraZone` boxes (made with `kit.AddCameraZone`) add camera distance/tilt for a section.
- Music is four stems (base + Water/Yarn/Wind tune) started together with `PlayScheduled`;
  `MusicPlayer.SetForm` crossfades the tune layer.
- Play mode doesn't reload scripts, so any new static value that should start fresh needs a line
  in `StaticReset`.
- Rumble goes through `Haptics` only (never call the gamepad directly), so pausing and quitting
  always stop it.
- Saved settings: `pw_music_volume`, `pw_sfx_volume`, `pw_rumble` (0-10), `pw_look` (0 plain,
  1 Storybook, 2 Stitched).
- The look is `Shaders/PatchworkLook.shader`, run by a Full Screen Pass renderer feature called
  "PatchworkLook" that the editor setup adds to every URP renderer (material
  `Resources/PW_Look.mat`). It reads the global `_PatchworkLook`, set by
  `GameSettings.ApplyLook()`. If the shader ever fails to compile, the setup switches the pass
  off and logs a warning, so the game still runs in the plain look.
- Photo Mode is `UIMode.Photo` (`PhotoMode.cs`): time scale 0, the camera driven through the
  showcase shot. The UI is hidden for a couple of frames around the capture so it isn't in the
  picture.
- Colour rule: saturated pink (`Palette.AnchorPink`) is only for yarn anchors, bright blue only for
  water things, white only for Wind/updrafts. Decoration uses the softer `Rose` / `Sky`.
- Fonts: `UIKit.Style` uses `Resources/Fonts/Fredoka-Medium`, `Fredoka-SemiBold` (bold) and
  `Sniglet-ExtraBold` (bold, 30px and up). Missing files fall back to Unity's default font.
- Progress is saved in `save.json` (with a `save.json.bak` backup) in Unity's persistent data folder;
  settings stay in PlayerPrefs. Patchwork > Reset Save Data clears progress but keeps settings.
- Level 1's tutorial cards show once (stored in the save). Hub cards always show.
- Hint text can use `{Jump}`, `{Ability}`, `{Wheel}`, `{Satchel}` and `{Pause}`; `UIKit.RichText`
  swaps them for the button icon.
- Hats: 0-1 free, 2 = half of Level 1's threads in one run, 3 = all threads, 4 = Golden Crown from the
  Button Box (`HatPedestal`). Best thread counts are saved as "Level1=23/40".
- Footstep sound comes from the ground's material name (wicker / wood, planks, cobble, brick,
  shingle / grass, otherwise felt).
- Ambience loops (`LoopId.Meadow`, `LoopId.Room`) are requested every frame by `PatchworkGame`.
- Start-up: `TitleSequence` plays the studio logo + title the first time the hub loads after
  starting the game. The logo is `Resources/Branding/StudioLogo.png` if it exists, otherwise a
  drawn placeholder badge.
- All scene changes go through `PatchworkGame.LoadScene` -> `LoadingScreen` (async load, min 3.2 s,
  1.2 s for a restart). Level names, blurbs, colours and globe pins live in `LevelCatalog`.
- The hub is the Pod (`HubBuilder`): an egg-shaped shell of curved cardboard panels (28 columns,
  rings from `ProfileY` / `ProfileR`), a window at +z with invisible panes, and the Button Box
  room through a doorway at the back. `LevelInfo.QuietMusic` keeps the music silent while you
  walk about; it comes in when the level select opens.
- The hub's level select: `HelmStation` (the controller on the desk; stand there, press Ability)
  -> `LevelSelectMenu`, which turns the `LevelGlobe` floating outside the window and uses the
  camera's Showcase mode (`PlayerCamera.Showcase`). The camera spot is `LevelGlobe.ViewOffset`.
- Pod wallpaper: `PodTheme` (saved as `pw_pod_theme`), flipped by the pattern book, a `UseSpot`
  (stand in it, press Ability; the HUD floats its label). Wall panels register with
  `PodTheme.Register`. Printed felt patterns (zigzag, polka dots, gingham, stars, stripes):
  `PatchworkAssets.Print`.
- Arriving in the Pod: `PodLaunch` holds Patch inside the launch tube (motor `ExternalControl`)
  until the fade and any title are done, then flies him along an arc; `PodLaunch.Busy` blocks
  input. The Pod song is `MusicPod.cs` (`MusicTrack.Pod`, cued from the top by
  `MusicPlayer.CuePod()` when the level select opens). `LevelInfo.CameraRumble` wobbles the camera.
- Toybox Town clutter: `Level1Katamari.cs` scatters `Clumpable` things by raycasting for clear
  ground at y 0; ones 1.1 m and up get a box collider. `TapeBall` picks up anything up to
  1.15x its radius (volume adds as half the item's size cubed) and becomes a star at 1.8 m.
  `Grabbable.Rolls` gives it a smooth push (no hop); `NoGrab` keeps it out of Grab.
- Hearts: `PatchworkGame.Hearts` / `MaxHearts` (3), `Hurt(from)` (knockback + 1.6 s of
  flicker via `FormVisuals.SetHidden`), `Heal(n)`, and the unravel-and-respawn when they run out.
  No damage in the hub, or outside gameplay. Creatures share `Monsters` (`Touch`, `Popped` for
  combos and heart drops, `Gust` for Wind) and tag themselves with `FrayCreature`. Toybox Town's
  creatures and hearts are placed in `Level1Monsters.cs` with `FindSpot` (clear ground near a
  point) and `PatrolEnd`.
- The HUD slides its panels in and out (`PatchworkHUD.UpdateVisibility` / `Shifted`).
- The Big Top (`Level1BigTop.cs`) is a room at (250, 0, -350) reached by a `Warp` at the town
  tent (placed with `FindSpot`). Its parts live in `BigTop.cs`: `Grumblewool` (boss state machine,
  `Active` drives the HUD boss bar, resets when Patch unravels), `Shockwave`, `WhackASnarl` (a
  `TimedChallenge`), `Crowd` (`Crowd.Cheer()`), `ScriptedHop` (the cannon's flight; blocks input
  like `PodLaunch`) and `TouchZone`. Beating the boss saves `L1_bigtop_boss`.
- Merit Patches: `Merits.cs`. Earned ones are saved as hint ids `merit_<Id>`; running counts in
  PlayerPrefs (`pw_mc_*`). `Merits.Earn(id)` from events, `Merits.Tick` polls the rest.
- Juice: `PatchworkGame.HitStop(seconds)` and `PlayerCamera.Kick(amount)`.
- Toybox Town's size is `Level1Builder.BoxHalf` (115). Everything along the walls is placed
  relative to it. The start is `SpawnPoint` in Landing Meadow; `SquareSpot` is the old start
  (the square's checkpoint and the ink hole's target). New areas are in `Level1Expansion.cs`.
- Arriving by Pod: `LandedPod.Build` (the exterior model) and `PodLaunch` with `Door` and
  `Gentle` set (the door swings open, then Patch hops out).
- The Pod's decorating menu: `PodEditor` (`UIMode.PodEdit`) over `PodDecor` (floor, rug, light,
  items on/off; PlayerPrefs `pw_pod_*`) and `PodTheme` (walls). Things that can be switched are
  built inside `HubBuilder.Collect(kit, key, build)`, which groups whatever the build made.
  The editor camera is a `PlayerCamera` showcase shot set in `PodEditor.Open` and must stay
  inside the shell (`ProfileY`/`ProfileR`: about 8.8 m radius at 6.5 m up).
- Hats: `FormVisuals.accessoryRoot`. For Patch's Blender model it's set in `PlaceHatOnHead`
  (subscribed to `PatchModel.PoseApplied`, which runs at the end of its LateUpdate) from
  `PatchModel.HatPose`: the head bone's rotation relative to its rest pose (captured at load)
  and a fit scale from the head size. Don't move it in Update for that model, or it lags a frame.
- Button prompts: use `UIKit.PromptWidth` to lay out text next to `UIKit.Prompt`; keyboard key
  caps are wider than pad glyphs.
- Outskirts: `Level1Outskirts.cs`, built by `Outskirts(kit)` after `ApplySavedState` (before
  ground cover, so `ClearGrass` works). Placement goes through `Spot` (FindSpot plus our own
  `taken` circles). Toy animals are `ToyCritter` (wander near `Home`, flee within `Shy`, skip
  updating beyond 90 m). Trails only lay stones on open ground at y 0.
- Spooky music: `MusicSpooky.cs`. `MusicPlayer.SetSpookyArea(levelId, bounds)` composes it and
  sets the area; it plays (and ducks everything else) while the player is inside.
  `MusicPlayer.SpookyMix` drives `SpookyLook` (a priority-11 global Volume: darker, bluer).
- The wood secret: `WoodSecret` + three `SpiritLantern` volumes; opens the hollow oak and
  reveals `L1_marble_wood` and the `deco_owl` prize (Pod decoration 5, built in
  `HubBuilder.Decorations`). `PeekingEyes`, `FireflySwarm` (also butterflies, `Pulse = false`)
  and `Smoker` are small helpers in `WoodSecret.cs`.
- The landed Pod (`LandedPod.Build`) builds its crater too; the rim is tilted solid slabs
  (`Slope`) so it's walkable. The `PodHome` UseSpot at the hatch asks to go home.
- Level Complete: Cancel returns to Gameplay ("Stay and explore").
- The wood: `Level1Forest.cs` (`ForestExpansion`, `BuildMoonGlade`, `WishingWillow`,
  `RavineCrossings`); the deep corner is still `WhisperingWood` in `Level1Outskirts.cs`.
  `ForestArea` sets the spooky music/look. Trails are reserved first as `lanes`
  (`TrailLines()` + `ForestPaths`) so nothing is planted on them; `Spot` checks `NearLane`.
- Moon secret: `MoonMagic.cs` (`MoonGlade`, `MoonNeedle`, `Floater`). The needle is saved as
  collected id `L1_moon_needle`; the glade reveals `L1_marble_moon` and `prize_wizardhat`
  (hat 8, "Starry Wizard Hat").
- Riding: `YarnHorse` (built by `YarnHorse.Build`). Mounting sets `FormVisuals.RideHeight`
  and `PatchModel.Riding` (idle pose), and the horse adds `PlayerMotor.SpeedBoost` each
  LateUpdate while grounded. It knocks you off when swimming, warping or under external control.
- `LayoutSurvey.Run` (editor only) writes Logs/patchwork_layout_<level>.txt: a 4 m grid of
  how much is drawn per cell, and of solid heights.
- Performance: `StaticCombine.Run(root)` runs after `RenderOptimizer` in levels (not the hub).
  It treats as "live" every transform a MonoBehaviour is on or references (fields, lists,
  dictionaries, delegate closures, static fields in the Patchwork namespace) plus their
  children, and merges everything else that's opaque, single-material and under 2500 verts.
  If a new script changes a plain decoration it doesn't hold a reference to, give it one (or put
  any MonoBehaviour on that object) so it stays separate.
- Graphics setting: `GameSettings.ApplyGraphics` (copies the URP asset at runtime in builds only).
- Build output: build number in Resources/PatchworkBuild.txt, zip and "Patchwork Log.txt"
  (`BuildLog`); DirectX 11 first and fog kept are set by `PatchworkBuildChecks`.
- Builds: keep URP's "strip unused post-processing variants" OFF (Project Settings > Graphics >
  URP). `PatchworkBuildChecks` (IPreprocessBuildWithReport) enforces it. The built game's log is
  %USERPROFILE%/AppData/LocalLow/Little Colossus/Patchwork/Player.log.
- Pod sounds: `PodWhimsy` (on the PodSounds group) plays a random soft one-shot every 6-12 s in
  Gameplay / PodEdit (`SfxId.Beeper`, `AlienCoo`, `Twinkle`, `Warble`, plus pitched chimes).
  `Sfx.SoftRocket` makes `PodPop` (launch tube) and `PodRocket` (level select launch).
  Outside props from the storybook sky are in `HubBuilder.StorybookSky`.
- `RenderOptimizer.Run` (called in `PatchworkGame` after the level is built): swaps built-in
  sphere/capsule meshes under 2.6 m / 3.2 m for lighter generated ones, turns off shadows for
  things under 0.5 m, and moves plain collider-less decorations to layer 8 (small, culled at
  80 m) or 9 (medium, 180 m) via `Camera.layerCullDistances`. It logs what it did. Objects made
  after the level is built (effects, dropped hearts) aren't touched.
- Per-level sun and title camera: `LevelInfo.SunEuler` / `SunIntensity` and `TitleCenter` /
  `TitleRadius` / `TitleHeight` / `TitleLookOffset`.
- Yarn birds (`YarnBird`, `kit.YarnBird`) play their chirps from their own 3D AudioSource.
- `PaintLake` scrolls a marbled texture (`PatchworkTextures.PaintMarble`).
- NPCs: `NpcYarny` (looks, lines, 3D voice blips) + `TalkZone` (stand in it, press Ability) ->
  `DialogueBox` (UIMode.Talk). Whether you've met him is saved as the hint id "Yarny_met".
- Positional loops: `AmbientEmitter.Create(parent, pos, Sfx.Ambient(...), volume, near, far)`.
  `kit.Fountain` and `kit.Updraft` add their own.
  The AudioListener is on its own object between the camera and Patch.
- Don't let two boxes overlap with faces at the same height (they flicker). Use `kit.Prism` for
  odd shapes, or make one piece a hair shorter.
- `BlobShadow` puts the shadow disc under Patch; its material copies the see-through + glow setup
  so the build already keeps that shader version.

## Numbers the level depends on
- Every floor's top is at y = 0. Dropping 3m below that (`LevelInfo.FailY`) counts as a fall,
  except while swinging on yarn. Don't build anything you're meant to stand on below y = -2.
- Normal jump goes about 5m. Wind with glide + gust goes about 13.4m (the gust only gives a small
  fixed lift, so it can't re-launch the glide).
- Toybox Town: the square is an octagon (radius 21) round (0,0,0), spawn at (0,0,-14). Clock tower
  at z 27 (barracks behind it), Spindle Hill west over the ravine (x -51..-37, bed at -5), the Dye
  Works east over the canal (x 32..40, bed at -2), rooftops south. Toybox walls at +-90.
  `LevelInfo.FailY` is -9 there so you can climb out of the ravine and canal.
- `Level1Director` runs the wedding story: band pieces are `L1_band_lute/trumpet/piper` in the
  collected list (`BandPiece`), each mends its `FrayRegion` and adds a music stem
  (`MusicPlayer.SetBand`). Talking to the Mayor with all three starts the wedding cutscene
  (`PatchworkGame.StartCutscene`). Bonus Heartstring ids are `L1_hs_*`.
- Toys are `ToyNpc.Create(kit, feet, yaw, kind, name, colours, instrument)`; their lines are a
  `Func<string[]>` so they change with progress. Their `TalkZone` is parented to them.
- The look: `LevelLook.Apply` makes a global post-processing Volume from LevelInfo's
  Saturation / Contrast / Warmth / Glow / Vignette. Fog and draw distance are LevelInfo's
  FogColor / FogStart / FogEnd / FarClip.
- Textures: `PatchworkTextures.Build(size, height, shade, range, relief, cavityColour, edge,
  macro, macroCells, tipColour)`. Cavity colour tints the low points, edge brightens ridges.
- The Fray's look per world: set `FrayTheme.Style` (PatchworkGame.Init does it per level);
  knots, tears, tendrils and Snarlings ask FrayTheme how to build themselves.
- The map: fill `LevelInfo.MapPins` (and MapTitle / MapNote / MapArea / MapCameraHeight).
  `MapScreen` paints the level once from above (camera below any clouds) and stylises it.
- Music: tunes are written as text in `MusicKit` ("C5:0.5 F5:1 r:1"), chords by name ("Gm7").
  Hub shanty: `MusicPlayer.Compose`. Toybox: `MusicToybox.ComposeToybox` (`ToyBpm` 84).
- Toybox Town's dressing is in `Level1Details.cs` (same `Level1Builder` partial class). The
  first-visit cutscene is `ToyboxIntro` (saved as hint id "L1_intro_seen"); it uses
  `PatchworkGame.StartScriptedCutscene` + `SetCutsceneCamera` to move the camera itself.
- Lots of small shapes go through `MeshBatch` (one mesh per material). `YarnGrass.Scatter` /
  `Patches` grow ground cover only where a downward ray hits a grass/knit collider at ground
  height, so build them last. `YarnGrass.ClearZones` keeps spots bare.
- `PatchworkGame.Ask(title, body, onYes)` shows a Yes/No card (`AskBox`, `UIMode.Ask`). Home
  hoops use it.
- Moving decorations: `PathMover` (loops of points), `Rocker` (rock on one axis), `Butterfly`.
- Deep water: `WaterBody` volume (SurfaceY). Water Form gets `Motor.Swimming` + `SpeedBoost`
  each frame (lift to the surface, jump allowed); other forms splash and respawn.
  Toybox Town's canal surface is y -0.6 (bed -5), the stream -5.35 (bed -8).
- `PatchworkAssets.CraftWater(alpha, tiling)` is the crafted water material (scroll it with
  PaintLake). Its shader variant is kept for builds by `Resources/PW_Keep_SeeThroughBumpy.mat`.
- `kit.AddDrumPad` is a bounce pad dressed as a toy drum. `XyloKey` plays a note when stepped on.
- Other toys: `DominoRun` (pivots tip in turn, `Finished` callback), `BubbleBlower` +
  `BubbleBounce` (pool of bubble volumes), `WindChime`, `SqueakToy`, `BellRinger`.
- Decorations don't collide. `Level1Builder.Solid` / `TownKit.Solid` add an invisible box;
  `Bumper.Add` gives a moving prop a collider and pushes Patch away from it.
- Save version is 2 (`GameState.Version`). Older saves drop the Level 1 completion and its
  Heartstrings when they load.
- `PatchworkAssets.Plain` uses the gentle `PatchworkTextures.Paint` brushstroke texture.
- Grab: `GrabHand` on the player (`Player.Hand`), `Grabbable` on physics toys (builders:
  `Grabbable.Crate / ToyBlock / BeachBall`). `Motor.FacingOverride` and `Motor.AirCarry` are
  per-frame / per-launch helpers. Standing on anything with a `Carrier` moves Patch with it.
- Contraptions (`Contraptions.cs`): `Lever` (Grab to pull, `Pulled`), `PressurePad`
  (`Changed`, MinMass; crates ~40, Patch counts 10), `Gate`, `Seesaw` (Drop, launches to
  Target), `Jiggle`.
- Score: `PatchworkGame.Score` (`ScoreKeeper`). `ScoreBubbles.Place` adds to
  `LevelInfo.ScorePossible`; medals are 50% / 100% / 160% of it. `ScoreBubbles.BurstAt` for
  rewards, `ScoreKeeper.Bonus` for points.
- Prizes: `Prizes.All` (stickers, hats 5-7, decorations 0-3). `PrizeBubble.Place(kit, pos, id,
  hidden)`, `Reveal()` to show a hidden one. Hub decorations are in `HubBuilder.Decorations`.
- Stickers: `StickerSystem` (UIMode.Sticker), art in `StickerArt`, saved per level in the save
  file. `StickerSwitch` is a spot that wants a sticker (`Done`).
- Toybox Town's playground layer is `Level1Fun.cs` (score trails, prizes, boards, workshop).
- Secrets: `Level1Secrets.cs` places them; the pieces are in `Secrets.cs` (`SecretMarble`,
  `Warp`, `DigSpot`, `Peekaboo`, `TimedChallenge` / `BubbleRush` / `StitchPath`, `GoalNet`,
  `Hatch`, `Duckling`, `MusicBox`). Marble ids are `Level1Builder.MarbleIds`, listed in
  `LevelInfo.SecretIds`. The hidden rooms are built out in the nursery (around x 250,
  z -200 and -262) where the box walls hide them.
- `ScoreBubbles.Settle(kit)` runs after the level is built and moves bubbles, prize bubbles
  and marbles out of anything they overlap. Place things after it and they won't be checked.
- `LevelAudit` (editor only) runs 1.5 s after a level loads in Play mode and writes
  `Logs/PatchworkAudit_<level>.txt`: walk-through props, flickering faces, collectibles stuck in
  solids, broken materials and counts. It also lists props sunk into each other (a prop = a
  group with no mesh of its own, under 12 m across; read from mesh bounds so it still works
  after `StaticCombine`) and, in the Pod, anything sticking out past `HubBuilder.RadiusAt(y)`.
- Pod: `HubBuilder.TidyRoom` runs after `CosyDetails` and pushes `Item_*` groups inside the wall,
  out of the doorway / window desk / landing spot / centre, and apart from each other.
  `PodIdleCam` (on the level root) waits 40 s with no input, shows `PodExterior` (inactive
  otherwise) and orbits the camera with `PlayerCamera.Showcase`. Bulb light: range 10.5,
  shadows on Balanced and Best.
- `Declutter.Run(root)` runs in Level1Builder just before `ScoreBubbles.Settle`. It only looks at
  direct children of the level root, only touches "pure" decorations (no scripts but Spinner /
  Rocker / Blinker), removes the smaller of two trees closer than 0.55 x their crown radii, and
  pushes small props (< 4 m) out of trunks, solid 4-9 m things and each other (max 2 m). Tree
  names and filler names are listed at the top of the file. Add new tree types there.
- Yarn grass: `YarnGrass.Scatter` takes a colour palette (index = mesh kind; colours +
  3 + flower colours must stay <= 16), grows nearly everywhere, scales density by
  `GameSettings.Graphics`, builds 16 m chunks and puts them on `RenderOptimizer.GrassLayer` (10),
  culled at 70 m x CullScale.
- Map: see "The map" below. MapPlaces.cs decides which places get a marker.
- Thin ground decals (biome tints) have no collider: keep them off the ravine and the canal.
- `StitchTrail` (on the player, ticked from `PatchworkPlayer.Tick`): a pool of 72 flat cubes.
  It won't sew onto anything with a `Carrier`, a rigidbody, or a collider named "Tape".
- `PropWobble.Attach(root, names...)` runs after `Declutter` in Level1Builder and springs
  the named top-level groups (their origin must be at their base). Add a name to the list to
  make a new kind of prop react. Wobbling props are not merged by `StaticCombine`, so don't add
  kinds that exist in the hundreds (ferns).
- `WobbleStone` needs a `Carrier` on the same object and its `Top` collider set. `TapeBridge`
  runs along -x from `Anchor`; the hedge on the ravine's east edge runs z 16.5..60, so new
  crossings go north of that or need a gap cut.
- The nursery mobile is on layer 1 so its small parts are never distance-culled; its lowest
  toy must stay above `MapCameraHeight` (70) or it shows up in the map picture.
- Art direction (Toybox Town): bright pastel diorama. Box walls = sky-blue felt with paper
  hills and clouds (`Toybox` in Level1Builder); keep big backdrops light. Texture relief is set
  in `PatchworkTextures.EnsureBuilt` (base shade, shade range, normal strength): keep base
  >= 0.58 so dips never go near black. Grass: `MeshBatch.Strand` (blunt), Felt material, first
  3 palette colours are the greens, the rest are blossom drifts.
- Map picture: `MapScreen.Stylize` blurs, snaps every pixel to `Land` colours or 12 pastel
  hues (`MapColour`), then outlines where kinds meet. If the ground colour changes a lot,
  check it still falls in the "meadow" range (hue 62-170, value > 0.6).
- `LevelInfo.Miniature` (0..1) adds Gaussian depth of field (start 42 m, end 150 m) in
  `LevelLook`. Only Level 1 sets it (0.7), and I like it: keep it.
- All IMGUI text goes through `UIKit.Sharp` (via `UIKit.Label`), which takes the UI scale off
  and draws the font at the real pixel size so letters stay crisp. Don't call `GUI.Label`
  directly (the one exception is the loading-screen title inside a `GUI.BeginGroup`).
- If the whole game looks soft in the editor, check the Game view's Scale slider is at 1x.
- In IMGUI code never use `GUIUtility.RotateAroundPivot` (it turns about a screen pixel and
  breaks under the UI scale); use `MapScreen.Turn` / `UIKit.IconTransformed` style matrices.
- Toybox music ("Market Day in the Barony"): `MusicToybox.ComposeToybox`, 42 bars of 6/8 at
  `ToyBpm` 76 (dotted crotchets a minute; `q` is one quaver, 6 to a bar). Sections come from
  `ToySection(bar)` and `ToyStarts` (0 tuning up, 1 A, 2 A again, 3 B, 4 C quiet, 5 A last time).
  Chords and tune are the string tables above it, one bar per entry, lengths in quavers. Keep tune
  notes on quavers 1 and 4 inside the bar's chord. Every stem goes through `Reverb` (MusicKit,
  small-room settings 0.6 / 0.45 / 0.18) before `FinishStems`. The bed is fiddle, hurdy-gurdy
  drone, bodhran, tambourine, plucked bass and accordion; the layers are lute, the herald's
  trumpet and recorder plus tin whistle. A numpy mirror (outside the project) renders previews.
- `Emote.Show(pos, kind)` pops a felt emote anywhere. `Puffballs.Ensure(kit).Add(...)` adds a
  puffball; `ChimneySmoke.Add` is called by `TownKit` for every chimney.
- `MusicPlayer.Hush()` fades the music out and keeps it silent until the next loading screen
  has finished; the music is also always silent while `LoadingScreen.Busy`.
- `LevelInfo.SunColor`, `AmbientSky/Side/Ground` (alpha 0 = work it out from the sky) and
  `ShadowStrength` set a level's lighting mood. The Pod's extras (space glow, motes, mouse)
  are in `PodDreams`.
- Water form: `FormVisuals.BuildWater` / `AnimateWater` (pivots `wHipL/R`, `wArmL/R`, `wBody`,
  `wHead`, `wFish` under `bubble`, the whole-doll wobble pivot at the feet). Keep the top of
  its head under about 0.8 m: the collider is 0.8 m so it fits through grates.
- Wind form: `BuildWind` / `AnimateWind`. `windRing[0..5]` (tip to top, heights from `RingY`),
  `windArm`, `windHead`, all under `cloud` (the float pivot). `windStream` is 0 still .. 1 gliding.
- Hats: made for a head 0.6 m across with the hat's origin at the top of the head. Water and
  Wind place it with `PlaceHatOnFormHead` using `WaterHeadRadius` / `WindHeadRadius`; if a head
  changes size, change those constants. Things that stand up on a head go under
  `waterTopper` / `windTopper` so `SetHat` can hide them.
- Sounds from things out in the level that the player didn't cause go through
  `Sfx.PlayNear(id, pos, volume, range)` so they fade with distance (plain `Sfx.Play` is
  heard at full volume anywhere).
- Builds: Patchwork > Build for Windows. Every shader keyword combo the game turns on at runtime
  needs a `PW_Keep_*` material in Resources (the editor setup recreates them). The app icon is
  `Assets/Patchwork/Icons/PatchworkIcon.png`, applied on editor load.
- Town pieces are in `TownKit` (houses, lamps, clotheslines, lantern gates, bridges, stairs...).
  `MakeHouse` returns where its chimney top is, for a chimney-smoke updraft.
- Fountain rule: height = shelf top + 2, shelf edge 1.2-2.2 m from the jet. Updraft height = rise.
- `kit.Anchor(pos, range, style, hangLength)`: the thread is only drawn when hangLength > 0, so
  give it something to hang from.
- Fray knots (`SnarlKnot`) and `Snarling`s pop when Patch lands on them moving down, crashes in
  faster than 9 m/s, gusts into them, or swings into them. Otherwise they push him away.
- Yarn gaps are 15m, Wind glide gap is 7m, gust gap is 11m. The rim swing goes from the thimble
  (top 6m) to the rim (top 6m).
- Water is 0.8m tall (0.32 radius), tunnels are 1m tall. Other forms are 1.4m tall (0.45 radius).
- If I change movement numbers I need to re-check the gaps in `Level1Builder`.
- Falling is 1.5x gravity for Yarn and Water (`FallGravityMultiplier`), but not after a launch
  (swing release, gust, bounce pad), so those distances stayed the same.

## The Storyteller and the Toybox Town opening
- `UI/Narrator.cs`: `Narrator.Say(line)` for a timed remark in play, `Narrator.Card(kicker, title)`
  and `Narrator.Place(name)` for the chapter card and place tags (pass null to hide), and
  `Narrator.Draw` which the HUD calls. Cutscene captions (`game.CutsceneCaption`) are drawn by
  the Storyteller too. `NarrationZone` is a volume that says its line once (hint-seen key).
- Remarks round town are in `Level1Crafts.StorytellerRemarks` (keys `L1_say_<place>`).
- `World/ToyboxIntro.cs` is one timeline; the `T...` constants at the top are when each shot
  starts. It takes the camera as soon as the level is in Gameplay mode (behind the loading
  screen) and holds the first shot until the fade has gone. It calls
  `PodLaunch.SkipToLanded` so Patch is already outside the Pod, and
  `RenderOptimizer.SetFarView(true)` and `LevelLook.SetMiniature(false)` (both undone in
  `Finish`) so small things aren't distance-culled and the wide shots stay sharp.
- The Storyteller is text plus a murmur sound. If a voice is ever added it has to be my own
  recording or one I have the rights to, never an imitation of a real narrator.
- Play starts without reloading scripts, so anything kept in a `static` that Unity made
  (meshes, materials, textures) must be checked with `== null` before reuse, not just "did I
  make it once". `RenderOptimizer.Prepare` does this now (it's what made the Pod vanish).

## Toybox Town's quests and wedding presents
- `World/Level1Quests.cs` places everything; `World/QuestBits.cs` has the moving parts
  (`PirateQuest`, `ScaredPiper`, `DyeTap` / `DyeWorksQuest`, `WeddingPresent`).
- A `BandPiece` can be `SetLocked(true)` until its story is done (`HideWhenLocked`,
  `LockedToast`). The pirate, the piper and the dye works each unlock theirs.
- Quest progress that isn't a pickup is saved with `GameState.SetHintSeen(key)`:
  `L1_pirate_met`, `L1_pirate_treasure`, `L1_pirate_paid`, `L1_dye_rose` / `_butter` / `_sky`.
- Presents are `Level1Director.GiftIds` (saved as collected). What each adds is built hidden in
  `Level1Builder.WeddingExtras` and kept in `director.GiftScenes`; `director.Explored()`
  (0..1 of all secrets) sets how many of `ExtraGuests` come. To add a present: add an id, a
  name and a hint in the director, a `Present(...)` in `WeddingPresents`, and its scene.
- `DigSpot` can dig up anything now: pass a null marble and set `OnDug`.
- `ToyNpc.Kind.Pirate` is a new toy body.

## Music layers must stay in step
- Never set a music layer's volume to 0: use `MusicPlayer.SilentVolume`. Unity stops really
  playing silent sounds and they come back slightly late.
- Start layers with `StartTogether(sources, sample)`; `KeepInStep` checks them once a second.
- `MusicPlayer.PodBands(float[])` gives the Pod song's loudness from low to high notes and
  `PodBeat` its beat count; `SoundRing` (in PodDreams.cs) draws the ring from them.

## The planet, the pictures and the Merit Quilt
- `World/GlobeDetail.cs`: the planet's map is `GlobeDetail.Paint(lon, lat)` (used by
  `PatchworkTextures.BuildGlobe`), wrapped on `GlobeDetail.Sphere()`, a sphere laid out by
  longitude and latitude the same way `LevelGlobe.Direction` places pins. `Height(dir)` says
  what's land; `Dress` stands trees, cottages and mountains on it and adds the clouds.
- `World/PodPictures.cs`: the four wall pictures, built flat inside their frames. Add a scene
  by adding a case to `Build`.
- `HubBuilder.MeritWall` draws every Merit's square; unearned ones are dashed rings.
- Hub furniture collisions: `TidyRoom` gives wide items a box per part (`BumpBox`).
- `ToyNpc.Focus`: set a point and every toy not playing turns to watch it; clear it after.
- The editor is set to recompile after you stop playing (`PatchworkStoryMenu` sets
  `ScriptCompilationDuringPlay`): recompiling mid-play leaves the code-built level broken.

## The Fray (FrayKin.cs)
- `FrayBodies` builds every creature's look (`Walker`, `Hopper`, `Flit`, `Gawp`), knot eyes and
  the Unravelled King. The behaviour scripts (Snarling.cs, Monsters.cs) only move the parts they're
  handed back (legs, eyes, mouth, wings). Shared pieces: `EyeStalk`, `Leg`, `Fuzz`.
- `GreyStain` (one per level, added in `Level1Builder.Creatures`) leaves grey blots under
  everything in `FrayCreature.All`, and calls `LevelLook.SetDrain(amount, flash)` from how
  near the nearest creature or knot is. `Monsters.Popped` calls `GreyStain.Restore`.
- `KingWatch` shows the Unravelled King on top of whatever is highest at one of its `Spots`
  (x, z), 42 to 100 m from Patch; he folds away if Patch comes within 26 m. Hint-seen keys
  `L1_unpicker_seen` / `L1_unpicker_named` are the Storyteller's two remarks.
- The creature designs are original. The museum pieces were inspiration for the feel only:
  don't copy a particular sculpture.

## Invisible boxes and collecting
- `TownKit.Solid` boxes belong to whatever prop is around them. `Declutter` moves them with
  the prop, disables them with a removed tree, and switches off any prop-sized one (up to 6 m)
  with nothing visible where it is. A box that's meant to be invisible and alone must be
  bigger than 6 m or not be named "Solid".
- Score bubbles: wrap a line or ring in `ScoreBubbles.BeginSet(kit)` / `EndSet()` to make it
  a set (4+ bubbles pays a "perfect" bonus). `Level1Fun.Trail` and `Ring` already do.
- `ScoreKeeper.Sparks`, `Shout(words, colour)`, `ChainLeft`; the HUD draws them.
- `PatchworkHUD.ShowGet(title, line, colour, icon)` shows the big "got it" card (icon 0 a
  button, 1 a heart). `PrizeLeap` makes a picked-up thing leap over Patch's head.

## Level 2 (The Oceanic Museum)
- Files: `Level2Builder.cs` (plan, moods, Forecourt, Atrium), `Level2History.cs`,
  `Level2Aquarium.cs` (Kelp Galleries, Great Deep, tunnel, Bell), `Level2Ruins.cs` (Ruins,
  lift, Orrery Bridge, Observatory), `Level2Kit.cs` (all the building blocks),
  `MuseumLife.cs` (the moving things and the director), `MusicMuseum.cs`.
- The scene is `Scenes/Level2.unity` (same as Level 1's, with Level = 2). `LevelId.Level2`.
- Room sizes are the constants at the top of `Level2Builder` (AtriumHalf, HistX0, KelpZ0...).
- `Level2Mood` zones set the light, fog, backdrop colour and how "underwater" the music is
  for each hall. The first box that contains Patch wins. No sun shadows in this level
  (`ShadowStrength = 0`): it's lit by point lights and glowing materials.
- Tanks: `Tank(...)` makes the glass, frame, glowing back wall, surface and light shafts and
  returns a `TankSpace`; put things in it with `Kelp`, `Reef`, `TankSwim`, `TankShoal`,
  `Bubbles`. In tank space x runs along the glass, y up from the tank floor, z back.
  Swimmers are stitched by `StitchSwimmer` (Fish, Tall, Shark, Ray, Turtle, Whale, Angler).
- `Plaque(kit, foot, yaw, title, lines...)` is a readable plaque (an `ExhibitPlaque`, which
  is an `Npc` whose prompt says "Read"). Keep what's on them true.
- `Pool(...)` = water surface + `WaterBody`. `RoundPlatform(...)` = a round solid platform;
  add `Glider` + `Carrier` to make it move. `Stump(...)` = a broken column to stand on.
- The lift is the Observatory Express (`Level2Lift.cs` builds it, `CardboardLift.cs` runs
  it): a cardboard tower in the Ruins' south-west corner (x 44..52.4, z 6..14) with two
  identical cars, one at y 0 (doors east) and one at DeckY (doors west, onto the bridge).
  Riding is a scripted cutscene: doors shut, the camera sits in the car's corner, the lift
  music plays (`MusicPlayer.LiftMusic()`, `LiftDing()` in `MusicLift.cs`; `LiftHush` drops
  the other music), and halfway through Patch is teleported to the other car. The two
  cars must stay exactly alike or the swap shows. `LiftDoor` = a sliding door leaf,
  `LiftDial` = a floor dial's needle (reads `CardboardLift.Dial`). The bottom doors stay
  shut until 3 Heartstrings; `Level2Director` hides the "out of order" sign then.
- `Level2Director` sets the music's layers and runs the telescope ending.
- Music layers: `MusicPlayer.SetMuseumLayers(strings, winds, grand)` and
  `SetMuseumDepth(0..1)`.
- `Level2Details.cs` is the second pass (decor only, plus the atrium's `StarCeiling`);
  `Level2Arms.cs` is the Hall of Arms (ArmsX0.. constants). `Armour(kit, foot, yaw,
  Warrior.X)` makes one suit; its helmet has a `WatchPlayer`.
- Little effects in `MuseumLife.cs`: `StarTwinkle`, `ConstellationShow`, `ShootingStar`,
  `DriftMotes`, `StarMobile`, `SeaBob`, `WatchPlayer`. Helpers: `Twinkling`, `Motes`,
  `Shooting`, `Painting`, `Palm`, `Crate`, `Vine`, `Boat`.
- The museum's piano and violins are `AddPiano` / `AddViolins` in `MusicMuseum.cs`.
- `Level2Life.cs` is the third pass: people, animals and the big set pieces (Carousel,
  chandelier, Keepers, frieze, café, door signs). Components for it are in `MuseumLife.cs`:
  `Leaper` (seals and jumping fish), `CarouselBob`, `WingFlap`, `SleepyNpc` (an Npc whose
  prompt says "Nudge"). Walking figures use `PathMover`; they can't be talked to.
- `Level2Grandeur.cs` is the fourth pass (sky lanterns over the sea, the atrium's river of
  stars, kelp moonbeams, the whale calf, fireflies, the Hall of Arms' pennants).
  `SkyLantern` lives there too.
- Checkpoints (all levels) are sewing stations: `LevelKit.AddCheckpoint` builds a tomato
  pincushion with pins, a cotton reel and a needle beside the spawn spot, parented under the
  Checkpoint so it stays live. `Checkpoint` animates it: asleep (needle lying across the reel,
  grey thread) or stitched (needle up and swaying, gold thread, reel winding, lamp on, a
  bounce and sparkles). The map's checkpoint icon is a reel with a needle.
- `Level2Flourish.cs`: paper boats on the sea, the museum map board and leaflet rack by the
  front doors, dinosaur footprints in Deep Time, fishing floats in the Kelp Galleries.
- The lift's two cars aren't stacked: the bottom one is in the Ruins tower (`LiftLower`),
  the top one is at the far end of the Star Corridor (`LiftUpper` = (52, DeckY, -38)).
  Both are built by `CarShell` + `CarInside` and must stay identical. The Ruins' old upper
  doorway onto the bridge is walled up.
- `Level2Corridor.cs`: the Star Corridor (x 32..55, z -42..4, floor DeckY, 6.5 high),
  five rooms: Hall of Clocks, Night Sky Gallery, Planet Walk, Moon Steps, Comet Gallery.
  It comes out through a new arch in the Orrery Bridge's south wall (x 34..38) onto the
  bridge's east landing. Its own mood zone and map area.
- See-through draw order is fixed, not left to distance sorting (that swaps big
  overlapping see-through things as you move: flicker). `Renderer.sortingOrder` (URP
  ignores `rendererPriority` for see-through things): pool haze -15, glass -20 (domes:
  inside shell -21, outside -20; `ZFightFix.OrderSeeThrough` sets all "PW_glass"
  materials), everything else 0, pool surfaces 5, light beams 20.
- A light that casts shadows never moves (`CausticLight` only sways the shadowless ones).
- Tanks are full to the roof: looking up through the glass you see the dark ceiling, its
  beams and lamps.
- Light beams are `LightBeam`s (CinematicShot.cs): a soft-edged additive quad that turns
  round its own axis to face the camera (`LightBeam.Make(parent, top, bottom, width,
  colour, strength)`); placed in `Level2Light.Beams`. Never use flat `Shaft` sheets for
  light again.
- Tanks: the water stops below the top of the glass (`waterline`), with a dark band of
  "air" walls, lamps and the roof above, so the top reads as a closed tank. The Great Deep
  has the same.
- Camera near clip is 0.25 m (it was 0.1, which made distant flat things flicker).
- `Plinth()` caps stand 3 cm proud; `ZFightFix` also handles blocks turned to any angle.
- The lion spouts pour from open mouths in an arc of round stream segments; the springs
  rise from a stone fish's mouth (`SpringMouth`).
- No see-through "light shaft" sheets any more (they read as flat grey panels and flickered
  as they sorted against each other): light through windows is real spot lights only.
  `Shaft()` is still used for the waterfall ribbon, soft aurora blobs and clouds.
- `Tank()` puts a dark stone lid over every tank, so you can't see over the top.
- `ZFightFix.Run(root)` (end of the Level 2 build) nudges apart blocks/discs whose faces sit
  in the same place. Fountains: the stone basin's water sits above its band, and the
  column/jet/bubbles have fixed `rendererPriority` so the see-through parts don't swap.
- `CausticLight` now keeps one pattern and turns/sways it smoothly (swapping patterns made
  lit things flicker). Shadowed spots use a large shadow bias.
- `Level2Light.cs`: `Lighting` (spot lights: caustic cookies via `CausticLight`, a few with
  soft shadows: the Great Window, the Observatory moon, the kelp pool) and `Cinematics`
  (one `CinematicShot` per hall). Spot lights fall off with distance squared, so a spot
  20-40 m from what it lights needs an intensity of roughly 30-110.
- `CinematicShot` (CinematicShot.cs): a PlayerVolume that plays a camera move once (save key
  `L2_cine_<name>`), waits for gameplay / no loading / no lift ride, hold Confirm to skip.
  `Tick(k)` and `Done` hooks; a zero-size one is started by `Trigger()` (the "lift wakes"
  shot, run by `Level2Director.WakeTheLift`, which drops the sign and opens the doors via
  `CardboardLift.ShowOff`).
- Diving: `WaterBody.Divable` (all Level 2 pools; Level 1's water is unchanged). Water Form
  holds Ability to dive, floats up when let go, Jump kicks up. `PlayerMotor.Submerged` /
  `WasSubmerged`; while submerged the camera may go under the surface, and `Level2Mood`
  turns the fog and ambient blue-green and calls `LevelLook.SetUnderwater`.
- Editor menu: Patchwork > Replay Level 2 Moments (keep what you found) forgets the
  cutscenes, cards, Storyteller lines and map for Level 2; Patchwork > Reset Level 2
  (first visit) also puts back everything found there. Both use `GameState.ForgetLevel`
  with the prefixes `L2_`, `Level2_` and `map_cp_Level2_`, so new Level 2 save keys
  should start with one of those.
- `Level2Undersea.cs`: the kelp pool floor (Sea Gate, anemones, boat, giant clam with
  marble `L2_marble_clam`), the Drowned Colonnade along the Ruins' east wall (x 93.5..100,
  z 72..100, roofed at y -1.5) with a `TreasureChest` that opens for a swimmer and shows
  marble `L2_marble_treasure`, and the Ruins' pool floor (sun mosaic, sphinx, coins).
- `RenderOptimizer.WorldTiling` (on for Level 2 only, set in PatchworkGame before Run): cubes
  wearing Brick/Cobble/Plaster/Planks/Shingle/Damask get their own mesh with world-space UVs
  (tops map x,z; sides map along-wall and y), one texture repeat per 3 m (brick, cobble),
  4 m (plaster), 1.6 m (planks), 2-2.4 m (others). Done before StaticCombine, so it merges.
- Facade detail lives in `Level2Flourish.FacadeDetail` (outer face z -110, towers x 51..61).
- Star Corridor walls are non-overlapping segments (each corner owned by one wall); the
  dado and gilt are added per wall face by the `W` helper, never per room.
- ScoreBubbles.Settle treats any renderer under 9 m as a prop by its bounding box, so one
  MeshBatch spread across a passage blocks the whole passage: split batches per wall.
- Walk-through props from the audit are fixed with `TownKit.Solid` boxes beside the decor.
- `Painting()` now adds its own picture light, liner and title plate (all paintings get them).
- `Level2Flourish.HistoryOutside` dresses the Hall of Deep Time's outer south face (z -106).
- `Level2Engravings.cs`: `Letters(mb, text, centre, facing, px, depth)` draws text in a 5x7
  dot font (capitals only; add glyphs to `Font`). Also the tower tablets/roundels, garlands,
  door fanlight, atrium compass rose and skirting boards. Called from Flourish.
- WorldTiling divides by the material's baked `_BaseMap` scale (LevelKit.Block bakes a repeat
  count into a material copy), so the world repeat is the only one.
- Sandstone (and the Hall of Arms' stone) use `PatchworkAssets.AgedBrick` (PatchworkTextures
  .AgedBrick, 512px, 8 courses x 3 blocks, one repeat per 3.6 m under WorldTiling).
- Checkpoint = embroidery hoop (LevelKit.AddCheckpoint builds it; Checkpoint.Setup takes the
  hoop, needle, ring stitches and heart stitches). Used by every level.
- Level 2 is built with distance culling off (URP has no spherical layer culling, so culled
  decorations popped as the camera turned).
- ZFightFix: up to 4 passes, includes transparent cubes, one move per block per axis per pass.
- RopeLine adds a solid box along the whole line.
- Behind the Glass (Level2Keepers.cs), x -88..-34, z 78..178. Keepers' Room z 78..94 (ceiling 8),
  Tank Hall z 95..178 (roof 24, catwalks at y 8). Tanks (x0,x1,z0,z1,bed): Coral -86,-63,98,126,-9;
  Lantern -57,-36,98,126,-24; Frozen -86,-63,134,175,-12; Mangrove -57,-36,134,175,-7; water top -0.6.
  Undercroft in the spine x -63..-57, floor -8. Pipes are WaterBody volumes through the rock.
- Hooks for the narration and enemy parts: empty objects under "KeepersWing_Markers"
  (Narration_*, EnemyPatrol_*, EnemyLair_*, EnemyArena_*, Secret_*, Dive_*, Pipe_*).
- Level2Mood.Zone has UnderFog / UnderFogEnd for each tank's own underwater look.
- FailY no longer respawns a swimmer; Level 2 KillY is -45.
- Level2KeepersLife.cs (called from KeepersWing): room/hall dressing, June and Pippa, tank
  creatures, sounds, and the atrium's Gosse bust (AtriumFounder). New behaviours there:
  DripLoop, GardenEel (shrinks when Patch is within Shy metres), GaugeWaver.
- Level2Touches.cs: CorridorTouches (called at the end of StarCorridor).
- Museum music: MusicPlayer.MuseumSong (PlayerPrefs "pw_l2_song": 0 The Lantern Tide in
  MusicMuseumTide.cs, 1 The Star Carousel = ComposeCarousel in MusicMuseum.cs). Editor menu
  Patchwork > Level 2 Music. Both use the same four stems (Bed, Strings, Winds, Grand).
- Room details (Level2Rooms.cs, plus Level2RoomsFront / Middle / Keepers.cs): Rooms(kit) runs
  last in Build, after Life. It gathers the bounds of every renderer except walls, floors,
  ceilings and water (anything over 7 m in two directions), then places each detail with
  RmFloor / RmFlat / RmWall / RmAir / RmTry. Each one searches outwards for the nearest clear
  spot: it raycasts for level floor, uses Physics.CheckBox against colliders, and checks the
  gathered bounds. RmExhibit is a stand plus plaque; RmCase is a glass case; RmBits batches
  parts by material in a group's own frame.
- Room detail log lines: "[Level2] Room details: N placed, M left out" and "[Level2] No room
  for <thing> near <spot>" for anything skipped.
- New behaviours: Puffer, ColourShift, PopOut, KeplerOrbit, RmSway (Level2Rooms.cs) and RmTick
  (Level2RoomsMiddle.cs).
- New markers: Secret_CuckooClock, Secret_KeepersSlate, Secret_DropCamera, Story_NightKeepersBed,
  Story_UndercroftLeak and Story_PippasSnowman.
- Museum music now has three pieces: MusicPlayer.MuseumSong (PlayerPrefs "pw_l2_song") is
  0 The Skyward Waltz (ComposeSkyward, MusicMuseumSkyward.cs, 3/4 at 156 BPM, 96 bars, the
  default), 1 The Star Carousel (ComposeCarousel) and 2 The Lantern Tide (ComposeTide).
  SkyBass sets the bass note for each bar separately from SkyChords, so the A tune's bass
  can walk down by half-steps under a chord that stays the same.
- The Skyward Waltz has its own instruments (SkyPluck, SkyPianoNote, SkyBowed, SkyAccordion,
  SkyFlute, SkyBrass, SkyBell, SkyTimp, SkyPadNote, SkyCymbal), a sparse 60-tap room echo
  (SkyRoom), and folds the echo tail back onto the loop's start. The full song is in Bed
  (everything but strings) plus Strings (every bowed part). Winds and Grand only add extras.
- PlayerCamera.AddBlocker(transform, center, radii) lists egg shapes the camera stays outside
  of (checked analytically each frame, on top of the SphereCast). LandedPod registers its egg.
  SnapBehind raises the pitch in 4-degree steps from 18 up to 56 until the view of Patch is clear.
- The landed Pod's details live in LandedPodDetails.cs (LandedPod is now partial). Build calls
  Details(kit, g, feet, yaw) just before making the Pod solid.
  - OnShell(deg, y, lift) gives a frame on the egg's surface, its +z pointing out.
  - The yard group sits at the Pod's feet, turned with the yaw but not the tilt. Its solid
    things are the pots, letterbox, signpost, washing pole, bucket, windsock and supplies.
- Level2Builder.Letters is now internal so other classes can write lettering. New behaviours
  for the Pod: PodTwinkle (fairy lights) and PodWindsock.

- **The story lives in `Level2Quest.cs`** (builder part `Quest(kit)`, run after `Rooms`; the
  `Level2Quest` component; `HallOfArmsFight`). Every save key starts `L2_q_` (met, lens0-2,
  arms, clot0-3, crab1, crab2, crab, fitted, defended). The telescope's Look spot asks
  `Level2Quest.Instance.TelescopeReady()` first.
- **The museum's Fray are in `MuseumFray.cs`**, all built on `MuseumFoe` (health, flinch,
  knock-back, `Blocks()` for shields and brass, `Contact()` for stomps and stings):
  `HollowGuard`, `InkJelly`, `GreyClot`, `Chessling`, `HelmetCrab`, plus `ToyArrow` and
  `LensPickup`.
- **`HallOfArmsFight` holds references to the eight display armours** (`ArmourKnight` etc.).
  That reference is what stops StaticCombine merging them, so they can be hidden while their
  Hollow copy is walking. Don't rename those groups without changing the `Find`.
- **Guards never use physics.** They stay inside `HallOfArmsFight.Fence` (between the plinth
  rows, round the horseman). If furniture moves in the hall, move the fence.
- **Strikes are `PatchStrike` (Forms).** Attack = Circle / left click / R. A creature takes
  hits through `FrayCreature.TakeHit`; set `Struck` for anything with more than one hit point,
  otherwise it just calls `Pop`. `Radius` makes big things reachable; `Quiet` stops GreyStain
  blotting under it. Left click is no longer Ability (that's E / Square only).
- **Strike poses** are laid over the normal animation: `FormVisuals.ApplyStrike` for Water,
  Wind and the block Yarn rig, `PatchModel.StrikePose` for the Blender model.

- **Quest extras** (all in `Level2Quest.cs` / `MuseumFray.cs`): night-book pages
  (`L2_q_page0-5`, `L2_q_pages_told`), `Clock()`, the lens lamps (`LampGlows`), `GreyAnchor`
  (three per clot; `GreyClot.AnchorsLeft` blocks hits), `HelmetCrab.Guarded`, `KingVisit`.
  Anchors aren't saved: an unbroken clot gets all three back when the level reloads.

- **Seams** are `FraySeam` (MuseumFray.cs), made at runtime in `Level2Quest.Start` from
  `SeamSpots` (keys `L2_q_seam0-4`). `Birth` says what climbs out; `Every` and `Most` set how
  fast and how many. A shut seam is just `FraySeam.Stitches`. The Great Seam in the finale
  is the same class, bigger, hatching moths. `Flavour(name, over, during, after)` gives a
  bystander one line during the trouble and one after.

- **Secrets**: `Level2Quest.Secret(key)` marks one (`L2_q_s_<key>`), `Tell(key)` /
  `Tell(key, who)` is true the first time somebody mentions it. The three found objects are
  `Keepsake`s spawned at the `Secret_CoralCave`, `Secret_Biscuits` and `Secret_IceCave`
  markers; if a marker is renamed the keepsake silently doesn't appear.

- **The level's look follows the quest** through `Level2Quest.RefreshWorld()`: it sets
  `GreyStain.Baseline` (how grey the air is with no Fray near), the clock hands, lens lamps,
  lens rack and lost property shelf. Call it after anything that changes progress.
  `FrayCreep` and `NightLamp` are in `MuseumDressing.cs`. Lamp keys are `L2_q_lamp0-7`.
  `PatchStrike.Landed` reports how many things one strike hit.

- **Museum floors** all come from `Floor()` in `Level2Kit.cs`. The floor's NAME picks the
  kind: starts with Ruin/Temple = stone flags; contains Deck or starts with
  Bridge/Corridor/Undercroft = straight decking; anything else = parquet. Boards are flat
  quads drawn by `MeshBatch.Board` (one mesh per stain per floor) over a dark slab; the
  palette passed in only tints the wood (`FloorWood`, `FlagStone`).

- **Anything that uses RmFloor / RmAir / RmTry must be built between `Rooms(kit)` and
  `RmDone()`** in `Level2Builder.Build`. Outside that window the room record is null and
  the whole level fails to build.

- **MuseumFoe extras**: health pips appear automatically for `MaxHealth > 1`; override
  `BlockHint` to give a one-time tip when a hit is blocked; `HintOnce(key, text)` for any
  other one-time tip (keys `L2_q_hint_...`).

- **The audit** is `MuseumAudit.cs` (`Audit(kit)`, `ExhibitAudit`, `ExhibitCase`, `Mimic`).
  The list in `Audit` and the `switch` in `ExhibitCase.BuildModel` are in the same order:
  add to both. Keys `L2_q_fake<i>` (unmasked) and `L2_q_tested<i>` (a real one hit by
  mistake). Real cards must be true; a fake needs a `Truth` line for when it's caught.
- **The Easter eggs** are `MuseumEggs.cs`. The Long Gallery loops Patch between z -29 and -23
  of the Night Sky Gallery in steps of 6 (the spacing of the paintings and globes there), and
  overrides the fog and ambient light in LateUpdate. If that gallery's furniture is moved,
  the loop will show. `PlayerCamera.Shift` and `PatchworkGame.Blackout` were added for it.
- **Exhibit cases and dust sheets carry a FrayCreature** (marked Quiet) only so strikes and
  gusts can reach them. They aren't enemies.

- **Quest dialogue is in `Level2QuestTalk.cs`** (the same class, split in two). To give
  somebody a new line, add a source to their `Says(...)` entry in `WireTalk`: sources are
  tried in order and each new thing is said once. `Mood(over, during, after)` makes a simple
  before/after source.

- **Floor boards and flicker**: `ZFightFix` only knows plain cubes and cylinders, so the
  board meshes look after themselves: `FloorTaken` stops a later floor laying boards where
  an earlier one already has. Anything flat laid on a museum floor should start at least
  1 cm above the floor's top (the boards are 1 mm above it).

- **Hands-on exhibits** are `MuseumHandsOn.cs`: `HandsOn(kit)` places them (with
  `RmFloor`, so it runs before `RmDone`), `HandsOnExhibit` builds and animates each by its
  `Kind`, `MuseumPassport` keeps the stamps (`L2_q_stamp0-4`).

- **Patchwork touches** (`Level2Patchwork.cs`) run after everything else is placed and
  before `RmDone`. Mended patches only go on blocks named `Wall` or `Lintel` that are direct
  children of the level root; bunting spans are listed in `Bunting` and drop out on their
  own if blocked. The log line `[Level2] Patchwork touches:` says how many of each fitted.

- **`MusicPlayer.Silence`** fades the music out completely (LiftHush only ducks it).
  **`LevelLook.SetGloom(0..1)`** drains colour, darkens and closes the vignette on top of
  whatever else the look is doing; whoever sets it must set it back to 0.

- **Doorways and spacing** (`Level2Tidy.cs`): `FindDoorways` runs at the start of `Rooms`
  and claims a keep-clear box at every gap between two `Wall` blocks on one line. `RmFits`
  adds `Spacing` (0.45 m) round every check. `TidyUp` runs last (before `RmDone`) and logs
  `[Level2] Tidy: ...` lines for anything left in a doorway. Hand-placed things in a doorway
  that have a collider or a script are only logged, never removed.

- **Photo tour**: `Level2PhotoTour.cs`. The menu sets the PlayerPrefs key `pw_l2_tour`;
  the builder adds the tour component when it's set, and the tour clears it when done.
  Shots are in `TourShots()`. Pictures go to `<project>/Screenshots/Level2Tour`.
- **Never auto-remove pieces of a level.** Levels are built from many loose overlapping
  blocks; an overlap check can't tell a column from a crate. `TidyUp` only reports. For
  overlaps and flicker read `Logs/PatchworkAudit_Level2.txt` (written by `LevelAudit` a
  moment after the level loads in Play mode).

- Checkpoint easels stand 1.8 to the left of the checkpoint spot (turned with its yaw), so pick the spot so the easel lands off carpets and out of doorways.
- After a big change, run the Level 2 Photo Tour and read Logs/PatchworkAudit_Level2.txt; overlaps of moving things (fish, kelp, foes) are fine, overlaps of fixed displays are not.

- Props built from Deco pieces have no colliders. Anything standing where the player walks (easels, coat stands, poles) needs its own solid box, or the player walks straight through it.

- When trim follows a wall that can run along x or along z, scale its thickness (the axis out from the wall), never a fixed axis: on a wall along z, `size.z` is the wall's length.

- Level 2's opening story is MuseumIntro (seen key "L2_intro_seen"); it marks "L2_cine_arrive" seen too. CinematicShot now drops a pending shot whose key was marked seen by something else.
- Narrator.Owl is true in Level 2: the owl voice and seal. Other levels keep the Storyteller's murmur.
- Level2Quest.ObjectiveTarget() feeds the on-screen pointer; Objective() and the pointer both use NextLens() so they always agree.
- ToyNpc.HasNews (gold "!") and ToyNpc.Bark (walk-by speech bubble) are set for Level 2 in Level2QuestGuide.cs.
- Level 2 now has 19 secrets ("moon" added). The lost property shelf lays them out in three rows.

- Cutscene captions need time: a line takes length / 34 seconds to write out, then needs about 2.8 seconds to read. MuseumIntro sizes every shot from its line; do the same for any new cutscene.
- Level 2 HUD: DrawNightGlassCard. Full details only when paused. Heartstrings show once Level2Quest.LiftKnown ("L2_q_liftknown").

- Run is PatchworkInput.Run (L2, L3, Left Ctrl); PlayerMotor.Running multiplies MoveSpeed by FormDefinition.RunMultiplier.
- PatchStrike: Combo/ComboAge and Words (static) are drawn by PatchworkHUD.DrawCombat. Spin() is the charged attack.
- ExhibitPlaque.Read is a multicast action (use +=): StarDials and Level2Quest.WirePlaques both listen.
- Level 2 ending order: lenses, Stella fits them, Great Seam (Defended), Stella's rhyme (RiddleGiven), star dials (DialsSet), then the telescope.
- Anything outside the Observatory's glass must skip the north side (about 52 to 128 degrees): the Orrery Bridge is there.

- Wardrobe.cs has the catalogue (names, prices, tints, fabric settings). FormVisuals.ApplyLook() puts it on; call it after changing GameState.ColourScheme/Fabric/Outfit. Outfits hang under the hat root (head 0.6 across, top at 0, neck about -0.62).
- ScoreKeeper banks every point it adds with GameState.EarnPoints. GameState.Buy(item, price) spends them.

- GameState.DevMode unlocks everything (hats, Owns, OwnsSticker, HasDecoration, Purse), stops Hurt, and opens the museum lift. Check it before adding new locks.
- Story stickers: Prizes.GrantSticker(StickerId) for a big moment. Add the id to StickerId, a PrizeDef with kind Sticker, a name in StickerArt.Name and a shape in StickerArt.Shape.

- Wardrobe looks: `Wardrobe.DyedAlbedo` re-dyes the Yarn texture (gold hue 0.045-0.17 to the scheme's colour, teal 0.4-0.6 to `SecondTints`) and bakes in the fabric weave, worked at up to 1024 px, latest one cached. Water and Wind get `Wardrobe.WeaveTexture` (tiled 3x) on top of the tint; glitter is woven in as white-gold specks (`Wardrobe.Speck`), not a glow.
- Outfits live under two roots on `root`: `OutfitNeck` (neck radius = 1) and `OutfitBody` (body radius = 1), placed each frame by `FormVisuals.PlaceOutfit` from the fit for the form (`FitFor`: measured for Yarn, fixed sizes for Water and Wind).

- Wardrobe photo tour: `Forms/WardrobeTour.cs`, started by `Screenshots/take_wardrobe.txt` (editor only, deleted when done) once the game is in Gameplay mode. Forms are switched for looks only (`Visuals.SetForm`), and the camera frames Patch from his renderer bounds.

- Outfit fit: `FormVisuals.MeasureFit` bakes the form's meshes into root space, slices them (48 slices, 90th-percentile half-width and depth, arms ignored across), takes the narrowest slice between 45% and 88% of his height as the neck and the widest slice under it as the body. The anchors are kept in the head and body bones' spaces; `neckRoot`/`torsoRoot` get the measured half-sizes as their scale. The measurements are logged as `[Wardrobe] <form> fit:`.

- Fit measuring uses `RestMatrix` (each transform's local TRS up to `root`, with the body root's own scale left out) so a body that is mid-change still measures at full size. The neck is the narrowest slice under the widest slice of the top half. `HeadMask` rasterises the UVs of the Yarn triangles above the neck, and `Wardrobe.SetHeadMask` stops the teal dye there.

- Pod photo tour: `World/PodPhotoTour.cs`, started by `Screenshots/take_pod_tour.txt` (editor only, deleted when done) once the Pod is in Gameplay mode. It writes `Screenshots/PodTour/clipping_report.txt`: renderer boxes past the egg wall (the same `ProfileY`/`ProfileR` as HubBuilder), boxes under the floor, and `Physics.ComputePenetration` between solid colliders, plus every top-level group's centre and size.

- Pod construction: `HubBuilder.Taper` turns a cube into a trapezoid (by local y for wall panels, by local z for ring pieces). Wall panels are tapered to the chord at the bottom and top of their tier (outer face). `FitToRing(t, r, depth)` cuts a per-column ring piece (desk, trim, piping, shelves, outer ledge) to a wedge. `WallInward(deg, y)` gives the wall's inward normal for things hung flat on it. The Button Box is 1.7 half-wide inside, with a `DoorFrame` (posts and lintel, z -8.35 to -9.65) covering the join with the pod wall.

- Pod curtains: `World/PodCurtains.cs`. Thirteen pleats a side, each in two pieces (desk to y 4, y 4 to under the window piping), with a shut and an open pose; they open once `UIMode.LevelSelect` is first seen in the scene. A new scene means shut again.
- Merit board spans `MeritFrom`..`MeritTo` (104.8° to 136.8°); ribs in tiers 1 and 2 inside that span are skipped. Things hung on the wall use `WallInward` to lie flat.
- Pod decorations 6 to 11 (`deco_ship`, `deco_jelly`, `deco_ammonite`, `deco_telescope`, `deco_starchart`, `deco_whale`) are placed in Level 2 by `Level2Builder.PodTreasures` (World/Level2PodTreasures.cs), just before `TidyUp`; `PlaceTreasure` raises a bubble until `Physics.CheckSphere` (radius 1.2) is clear.
- TidyRoom's bump boxes skip any item with a `BouncePad` in it.

- Trophy Room (`HubBuilder.ButtonBox`, plus `World/TrophyRoom.cs` for `ParticipationTrophy` and `DelayedToast`): passage x ±1.7 from z -9.1 to -10.6, room x ±3.4 from z -10.6 to -16.6, 4.4 high. It uses `Level2Builder.Letters` for its lettering. `PodIdleCam` hides renderers there (|x| < 4.2, z > -17.6). The Golden Crown (hat 4) is unlocked on Pod load once every golden button is found.
- Curtains hang `PodCurtains.Off(y)` in from the glass (0.72 to 0.95, in front of the 0.6-deep struts); `HubBuilder.ClearForCurtains` slides desk items in front of that line.

- Outfits (FormVisuals): the cape, sash and ring are made by `Sheet(name, nu, nv, f)`, a double-sided grid mesh from a function of (u, v). Its helpers are `CapeMesh(hem)`, `SashMesh` / `SashCentre(t)` and `RingMesh(half)`, and each piece is placed with `ClothPart`. `PlaceOutfit` rotates outfits by the body bone's rotation times `OutfitFit.Turn`, which is the inverse of that bone's rest rotation and is worked out once.
- Trophy Room finishing (`HubBuilder.TrophyRoomDetails`):
  - Panelling, the dado rail at y 1 and the skirting sit flat on the inner wall faces (x ±3.4, z -10.6 and z -16.6).
  - Bunting hangs at z -12.2 and z -14.4.
  - The sconces are at z -10.95, in front of the shelf's end at z -11.2.
  - The guest book is at (2.65, -11.35), turned 110° so it faces the way in.
- Level 2 pointer: once the lenses are all found, if the lift is short of Heartstrings, the pointer goes to the nearest uncollected ground-floor Heartstring (`NearestHeartstring`; the Orrery's, at y 16, is skipped).
- After Stella's riddle, the pointer goes to the nearest unread clue plaque (`StarDials.Instance.NearestClue`), using the lift door on the other floor if needed (`LiftDoor` below, `LiftTopDoor` (48, 14, -38) above).
- Clues read are saved as `L2_q_clue0-2`.

- Sprint: `PlayerMotor.Sprinting` / `Sprint` (eased 0..1) / `JustSprinted`.
  - It starts after Run has been held for 0.45 s on the ground at over 90% of walking speed.
  - `SprintBoost` (1.2) applies on the ground only.
  - `HoldForDisplay()` is for the Store's models.
- Sprint looks (visual only):
  - Yarn: `PatchModel.SprintPose` in LateUpdate.
  - Water: the belly slide in `AnimateWater` (`waterSlide`, which rotates `bubble`).
  - Wind: in `AnimateWind` (`ws`).
  - Trails are `Forms/SprintTrail.cs` (LineRenderers), ticked from `FormVisuals.TickSprintTrails`.
  - The burst when a sprint starts is `PatchworkPlayer.SprintKick`.
- Quests: `IQuestGuide.BuildLog(List<QuestEntry>)` (Level1Guide; Level2Quest in `Level2QuestLog.cs`).
  - Each `QuestEntry` has an Id, a Kind (Main/Side/Collection), Title, Giver, Summary, Steps and Done.
  - It can also have `Target` (a `Func<Vector3?>`) for tracking. The story's own entry has Id "main".
- `QuestGuide.Target()` is what the HUD pointer uses:
  - the tracked quest (PlayerPrefs `pw_track_<level>`) if it has a target and isn't done;
  - otherwise `ObjectiveTarget`;
  - nothing if `GameSettings.QuestMarker` is off.
- The other quest options:
  - `GameSettings.QuestObjective` hides the "Next:" lines on the HUD cards.
  - `QuestPopups` gates `QuestGuide.NextToast`.
- The quest menu is `UI/QuestMenu.cs`, opened from PauseMenu (`Item.Quests`). It draws over the pause menu.
- Store: `UIMode.Store`, `PatchworkGame.OpenStore()`. Closing it goes back to `UIMode.Paused`.
- `UI/StoreMenu.cs` is the screen. `UI/StoreStage.cs` is the theatre:
  - It's built at y -600 on layer 29, with its own cameras rendering to RenderTextures.
  - Every other camera has layer 29 removed from its culling mask.
- The stage has three display models plus one thumbnail model, each a `FormVisuals` on a dummy `PlayerMotor` (with its CharacterController disabled).
- Looks are previewed by setting `GameState` colour/fabric/outfit for a moment, calling `ApplyLook`, and setting them straight back (`StoreStage.Dress`).
- `Wardrobe.DyedAlbedo` now keeps the last 4 dyed textures (it used to keep 1). `FormVisuals.headMaskCache` is static, so every Patch shares it.
- Level 1 photo tour: `World/Level1PhotoTour.cs` hooks itself on scene load. It's triggered by Screenshots/take_tour1.txt and saves to Screenshots/Level1Tour. `ZFightFix.Run` now runs at the end of `Level1Builder.Build`.

- Yarn's outfit fit (`MeasureFit`, Yarn case) uses fractions of his measured height `h` (the soles of his feet to the tip of his antenna), taken from Patch.fbx:
  - body centre at 0.335h; `BodySize` (0.125h, 0.14h, 0.12h);
  - neck/shoulder ring at 0.45h; `NeckSize` (0.14h, 0.09h, 0.135h).

  Only the x/z centre line is measured, from the slice at 0.47 to 0.53h.
- Store: `StoreStage.FitTo(w, h)` remakes the RenderTexture to the box's shape (drawn with StretchToFill). The camera is at (0, 1.5, 5.8) looking at (0, 0.9, 0), with an FOV of 34.
- `RenderOptimizer.WorldTiling` is now on for Level 1 as well as Level 2.
- `Level1Builder.Gem(kit, foot, radius, tall, tip, mat, turn)` makes a flat-shaded six-sided crystal (a flat top when tip is 0). It's used for the Drain Grotto crystals; the pillars' own blocks stay as invisible colliders.

- The controller menu is in `LevelSelectMenu`: the `choosing` stage, with `UpdateChoice` and `DrawChoice`.
  - Choice 0 runs `Globe.Focus` and goes to the globe card. Choice 1 calls `game.OpenStore()`.
  - Cancel on the globe returns to the choice. Closing the Store sets `UIMode.LevelSelect` and calls `LevelSelect.BackFromStore()`.
  - `Item.Store` has been removed from the pause menu's list.
- The controller model is `HubBuilder.Controller`. It's built from primitives on the `pad` group via a local `part(...)` helper, with the top of the slab at y 0.14 and the far edge at +z.
- `RenderOptimizer.Prepare` builds the sphere and capsule sets for the current `GameSettings.Graphics` (4 sizes: < 0.45, < 1.3, < 2.6 and bigger). They're rebuilt when the setting changes, and apply from the next level load.
- `GameSettings.ApplyGraphics` sets `QualitySettings.anisotropicFiltering`.

- Store visuals (`StoreMenu`): `DrawShopBack`, `DrawAwning`, `Diamond` (a rotated square drawn with GUI.matrix), `DrawProscenium` (drawn over the stage view), and the pegboard and shelves in `DrawGrid`.
- Store music: `MusicPlayer.StoreMusic()` (Core/MusicStore.cs, 118 bpm, 16 bars) is generated during the Pod build. `StoreMusicPlayer.Play()`/`Stop()` handle the fading and set `MusicPlayer.LiftHush` to duck the level music.

- Area sounds: `AmbientZones` (World/AmbientZones.cs) holds 2D looping beds, each with a `Weigh(Vector3)` function (`Box`, `Round` helpers, feathered edges). Weights over 1 in total are scaled down, and the `Otherwise` bed gets what's left. Levels move at 0.45 a second. A null clip means a quiet area. It follows `Sfx.Volume`, `Sfx.LoopCutoff`, and fades out while loading.
- Level 1's areas are set up in `Level1Builder.AreaSounds`. The Woods emitters in Level1Forest/Level1Outskirts were removed in favour of the Woods bed.
- New `Sfx.AmbientClip`s: Fields, Town, Lapping, Stream, Farm, Drips. They use the helpers `Mix` (writes with a wrapped index so loops are seamless), `Breeze`, `Bird` and `Ting`.
- `TangleHopper.LandSound`: within 10 m when chasing or 6 m when idle, within 4 m in height, and only if a ray from the hopper to Patch hits nothing else first (it ignores the hopper's and the player's own colliders).
- `PatchModel.KeepArmsClear` runs after every pose except strikes, tether, grip, dancing and riding. It re-aims each arm so the shoulder-to-hand direction is at least 0.4 (about 24 degrees) along the outward axis. The outward axis is `arm.R - arm.L`, flattened against the body's up. Don't use `transform.right`: the import mirrors the model, so `arm.R` sits on Patch's left.
- `PatchModel.RightArmSide()` returns +1 or -1 for which side `arm.R` is on. `SprintPose` uses it for its yaw. The strike poses still use fixed signs.
- `FormVisuals.outfitShown` is set in `ApplyLook`, and `PlaceOutfit` uses it instead of `GameState.Outfit`.
- `StoreMenu.FitLabel` draws one line of bold text, shrinking it to fit. Card picture size is `min(width - 24, height - 80)`.
- The Chimney Lane end house is now at x 25.5 with width 10.5 (it was at 28 with width 12, and went past `CanalWest`).

- The villain is the Unravelled King. In code: `FrayBodies.UnravelledKing`, `KingWatch` (Level 1), `KingVisit` and `Level2Quest.KingKnocked` (Level 2), and the objects `TheUnravelledKing*`. The save keys `L1_unpicker_seen`/`L1_unpicker_named` were deliberately left as they were.
- Narrator voice lines: the script is kept outside the project (a Sheet with columns ID, Level, When it plays, Line, How to say it). IDs are `L1_###`/`L2_###`, in order of source file and line. Every line uses the same narrator voice.

- Narrator voice: `NarratorVoice` (UI/NarratorVoice.cs).
  - `Resources/Voice/NarratorLines.txt` maps `ID|text`. Matching is on trimmed text with collapsed whitespace and straight quotes.
  - Clips live in `Resources/Voice/Level1|Level2/<ID>.mp3`.
  - `Narrator.Draw` calls `NarratorVoice.Speak` when a new line appears, and skips `Murmur()` if it's voiced. `Narrator.Say` keeps the line up for the clip's length + 1.2 s.
  - The music ducks via `NarratorVoice.MusicDuck` (`voiceDuck` in MusicPlayer). The volume is `pw_voice_volume`, set by the new `PauseMenu.Item.Voice`.
  - The source ignores listener pause.
- `ToyboxIntro` holds `t` just before the next caption beat (the `Beats` list) while the voice is still speaking, and `Finish` stops the voice.
- To add more lines: put the clips in `Resources/Voice/LevelN`, named by their ID from the script. Any line whose text matches gets the voice; lines with no clip keep the murmur.
- Recording notes: one take per line, with delivery cues like [dryly] written in the script. The digits in the "with N of its five" lines were written as words for the recording.

- `SnarlKnot.HitHard` (used by every Fray creature): only a stomp from above, a dash, or an attached rope counts. The old `flat > 9` speed rule is gone (the run is 6.5 × 1.5 = 9.75, which beat it).
- Fray "dread" on the music is now a cutoff of 22000·0.4^dread and a volume of 1 − 0.1·dread (it was 0.09^dread and 0.22).
- `Narrator`: a voiced line is drawn whole (no typewriter).
- `ToyboxIntro.StoryPace()`: as soon as a shot's voice starts, its pace is set to (time left in the shot) / (voice left + 0.6), clamped to 0.4..1, and `dt` is scaled by it. It holds at 0.1 s before a beat if he's still speaking.

- Area-sound beds: avoid short pitched knocks or rising blips in any bed (they read as hopping creatures). The town bed has no clip-clop, and the canal's slaps are low-passed noise bursts.

- `MuseumIntro.StoryPace()` works the same way as Level 1's, with the shots taken from `starts[]` and `total`. `Finish` stops the voice.
- Level 2 voice so far: L2_003 to L2_011, L2_019 and L2_108 to L2_121.

- **ToyboxIntro filming (Shot / Frame / Act).**
  - Each shot calls `Shot(pos, look)`; `Frame` films it.
  - `Frame` glides 1.2 s on a new shot or a jump over 6 m. It snaps behind a wipe, adds a Perlin "hand-held" drift (scaled to the camera's distance, on unscaled time), and adds a push-in while `StoryPace` is holding for the voice.
  - `Frame` also drives `LevelLook.SetCutsceneFocus` (soft background when the look point is under 22 m away). `ClearCutsceneFocus` puts the normal miniature focus back.
  - Wipes: `IsWipe(beat)` lists the beats that change place. When the story reaches one, `irisClosing` freezes `t`, closes `game.CutsceneIris` in 0.32 s, jumps `t` to the beat with `snapCam`, then opens it in 0.5 s.
  - `PatchworkHUD.DrawIris` draws the wipe: a big `CircleOutline` ring with gold stitch dots.
  - `Finish` sets the iris to closed, and the finished branch of `Update` opens it over gameplay. `OnDestroy` clears it.
  - `Act` holds the toys' reactions, using `Cue(time)` (crossed this frame). It uses `ToyNpc.Hop`, `ToyNpc.Startle` and `ToyNpc.Focus`, which are set to whatever the Fray is doing and cleared in `Finish`, plus `FormVisuals.Wave` / `PatchModel.Wave`.

- **Cutscene filming for everything.**
  - `PatchworkGame.FilmLook` runs every frame. In Cutscene or Talk mode it raises `PlayerCamera.HandHeld`, which adds a Perlin position float scaled to the shot's distance plus a tiny pitch/yaw/roll, inside the showcase blend.
  - `FilmLook` also blends `LevelLook.SetCutsceneFocus(dist, k)`: k = 0 is the everyday miniature (42/150), and k = 1 starts the blur at 1.7 × the shot distance + 3.
  - `game.IrisIn()` pops `WipeIris` closed so it opens by itself. The HUD draws the larger of `CutsceneIris` and `WipeIris`. MuseumIntro uses it in place of `Blackout`.
  - ToyboxIntro no longer adds its own float or focus. Its glide time is 0.8 + distance/45 seconds, capped at 1.9.
  - Narrator `linePop` scales the strip in from its bottom edge on each new line.

- **Spindle Hill (Level1SpindleHill.cs).**
  - `HillHeight(x, z)` is the one shape everything uses. It's an ellipse round `HillCentre` (-73, 0, 33), radii 20 × 22. The profile is a monotone cubic through `ProfileS`/`ProfileH`: flat at `HillTop` 16 out to s = 0.33, steep from 0.40 to 0.60, gentle foot to 1.0. `Wobble(a)` shapes the outline and `HeightAt` varies the shoulders.
  - The mesh comes in two pieces: `HillTop` (a flat disc, flat UVs) and `HillSides` (UVs round and down the hill, with a skirt below the ground). `HillSides` has `NoClimb`.
  - `OnHill(old)` moves a position from the old box summit (-67, 4, 32) onto the new one. Anything that was up there uses it: SpinningWheel, BandPieceAt (lute), the home hoop, the Fray bits, the pirate and flag, the dig spot, the yarn bird, the butterfly, the beach ball, the hopper, and ToyboxIntro's hill shots.
  - `HillClimb` builds the route with `Step(angle, top, width, kind)`. Each step sits where the hill is `top - 0.7` high at that angle, facing out, with a box collider whose top is at `top`. The gaps were checked: the widest is 3 m with a rise of 0.6 (the swing).
  - `HillWood` places trees, undergrowth, leaf litter and tufts, kept clear of the route by `HillClear`. Hill pines are named "SpookyPine" so Declutter treats them as trees.
  - GroundCover's old y = 4 summit grass is now at `HillTop` over the new summit.
- **NoClimb (PlayerMotor).** After `Move`, if the most upward-facing thing touched has normal.y < 0.62 and a `NoClimb` component, the motor isn't grounded. Patch can't jump, slides down (fall speed capped at 14) and `Sliding` is true. `PatchworkPlayer.SlideDust` makes the puffs and the rustle.
- **Level2Details.LeftBehind:** the visitors' things on five benches, placed with `on(bench, yaw, local)` (seat top 0.55).

- **Town wall (Level1TownWall.cs).**
  - The wall lines are `WallWest` -36.55 (the ravine's top), `WallEast` 31.55 (the canal's edge), `WallNorth` 58.5 (behind the barracks) and `WallSouth` -72 (behind Chimney Lane).
  - `WallRun(a, b)` builds an axis-aligned length: a 3.6 m block, a plinth, a trim, batched battlements and one flat collider over them.
  - `WallTower` builds a cylinder with a capsule collider, crenellations, arrow slits, a `TowerCone` roof and a pennant. Towers on the west and east lines are moved just inside the ravine or canal edge.
  - `Gatehouse` builds two towers, a lintel 4.6 m up, the portcullis teeth, shields and banners.
  - The gaps follow the old hedge and railing gaps: west z -22.5 to 18.5, the canal bridges, the canal steps (z 12.5 to 18), and the north-east corner for the xylophone bridge.
  - The barracks' own north wall block was removed (the town wall replaces it). The ravine hedges are gone, and the canal railings now only run outside the wall.
- **Medieval street style (TownKit).** `MakeHouse` has a jettied beam band at every floor line and no gutters. `StreetLamp` builds a wooden lantern post, with its light at the lantern. Level 1's `Walls`/`Roofs` palettes are medieval.

- **Village re-themes.**
  - `Carousel` uses `TowerCone` for its canopy, plus pennant flaps, a top flag and caparisons and lances on the horses.
  - `BubbleWand` builds the cauldron: the ring for `BubbleBlower` is 3.1 m up, and the sponge is now a plank "Lookout" on a pole with the same Heartstring id `L1_hs_bubbles`.
  - `SkyHoop.Create` beads use iron `Plain` (gold when passed) plus two ribbons. The challenge title is "Tilting Rings".
  - `Heraldic` colours (Level1TownWall) are used for street bunting. `TownWell` replaces `PostBox`. `PostBox`, `PennyFarthing` and `StringLights` are no longer called.

- **Bigger box, rivers, approach (Level1Rivers, Level1Approach).** `BoxHalf` is 150.
  - The flat town boxes (`TownGround`, `EastGround`) and the canal blocks now only run between `CanalSouthEnd` (-73) and `CanalNorthEnd` (111), the two water gates.
  - North and south of those, `RiverGround` builds `SouthMeadow` and `NorthMeadow` as height-field meshes (`HeightField`, 1.5 m cells, a dry grass part and a wet sand part, both with MeshColliders). `MeadowHeight` carves the River Weft's channel along `RiverSouth` and `RiverNorth` (Chaikin-smoothed control points), and `RiverHalfWidth(t)` widens it from 4 m to 5.6 m.
  - `RibbonWater` lays the water along any path: a world-mapped `CraftWater` ribbon with `PaintLake` drift, a darker layer under it, foam scallops on both shores, and a chain of `WaterBody` boxes (about 3 m long each, slightly overlapping; the water only acts below `SurfaceY`, so the bank inside a box doesn't matter).
  - The ravine floor is a height-field too (`RavineFloorHeight`). The brook follows `StreamX(z)`, which is pinned to -44 at the stepping stones (z -30). `RavineDressing` rocks and the doves present use `StreamX`.
  - `RiverEdgeDistance(p)` is used for the river's ambient sound and to keep props out of the water.
  - `RoadIn` runs from `SpawnPoint` (108, -134; facing `SpawnFacing`, -38°) to `MainGate`. `Ribbon` lays it as a raised strip with a collider, so grass doesn't grow through. The road is skipped over the `StoneBridge`, which goes where the road is closest to the river.
  - `Hamlet` places cottages (snapped to quarter-turns, as `MakeHouse` bodies are axis-aligned) and stalls along the last third of the road, checked with `Physics.CheckBox` and `Taken`. `Fields` lays hedged plots with crop batches, skipping any plot near the river or road or with something solid in it. `NewLand` fills the outer band with trees, orchard rows and flowers.
  - Grass scatter density is 1.4 (from 1.7) over the bigger box.
- **The outer wall (Level1TownWall).** `OuterWall` is a polyline from the old south-east corner tower to the ravine by the keep.
  - `OuterTownWall` cuts gaps for the gates, the Farm Gate and the two canal crossings (`OuterWater`), and builds `OuterRun` stretches (6.4 m high and 1.6 m thick, at any angle, with buttresses and a merlon collider). It puts a tower at each corner that isn't near a gap.
  - `GrandGate(centre, yaw, span, scale)` builds a rotated gatehouse; `Postern` and `WaterGate` build the small openings.
  - `InTown(p)` and `OuterWallDistance(p)` are the helpers for "is this inside the town?".
  - The old east wall along the canal is gone. The west wall continues north to z 104 with posterns at `TapeZ` and `StonesZ`. `WallHeight` is 5 (from 3.6), and `WallTower` adds `TowerExtra` (2 m) to every tower.
- **The Common Quarter and the keep (Level1City).** `City` runs right after `TownWall`.
  - `CityLots` holds the generated houses as (x, z, front width, depth, wall height, facing, wall colour, roof colour); the plan was made to keep clear of the Dye Works, the Workshop and the Tea House.
  - Streets are `Ribbon`s (`HighStreet` path, `CrossStreets`, `CastleWay` north of the green, `FarmLane`); `CitySquares` are paved discs with `ClearGrass`.
  - Landmarks: `Guardhouse`, `MarketCross`, `ChapelOfStStitch` (`Chapel` rect) and `Keep` (`Bailey` rect, `KeepAt`). The keep's turrets reach about 41 m.
  - Every house, street, square and landmark adds a footprint to `cityFootprints`. `CityClearance` runs just before `Declutter`: any top-level child that isn't the city's and is plain (`Plain`: nothing but Spinner/Rocker/Blinker/FlagWave/OwnedMesh behaviours) and sits in a footprint, or on the outer wall's line, is deactivated, along with any `Solid` box inside it. Anything that isn't plain is logged as a warning instead, to move by hand.
  - Moved for the quarter: `TrainCentre` (125, -73) for the train, station, its bubbles and prize; `ToyCorner` (+40 x) for the north-east alphabet stack, drums, marbles and jack; `FootballShift` (+40 x). New `ClearArea` targets for Pinwheel Hill and Paper Boat Pond, new puffball centres, `KiteHill` at (60, 126), and new trails out of the East Gate, the Farm Gate and the button-stones postern.

- **City life (Level1CityLife).** `CityLife` runs at the end of `City`, so its things count as the city's and `CityClearance` leaves them alone. It adds the quarter's NPCs (built with `Toy`), `QuayCrane` (its treadwheel uses a `Spinner` and its bale a `Rocker`, with two `Solid` boxes), `Barge`, bollards, cargo, square clutter and High Street banners. `ApproachLife` runs from `Approach` after `Hamlet`. It adds Old Tiller's jetty near the river point closest to a spot beside the bridge, a shrine, a hay cart (each checked with `Physics.CheckSphere`) and three ducks on a `PathMover` loop down the middle of `RiverSouth`.
- **Countryside landmarks (Level1Countryside).** `Countryside` runs in `Approach` before `Fields` and `NewLand`, so their solid checks keep clear of it.
  - `Lists` at (-2, -139): solid tilt barrier blocks, three climbable `StandTier` blocks, `Pavilion` (a capsule collider on the group), a `Spinner` quintain, `ScoreBubbles` down the lane and two `Toy` NPCs. It calls `Take`.
  - `Windmill` at (88, -141), with the sails on a `Spinner` hub, and the whole group turned 210 degrees.
  - `WeftMill` finds the `RiverSouth` point nearest (50, -131), puts a `MakeHouse` on that bank and a `Spinner` wheel at the water's edge.
  - The three field plots that overlapped them were removed.
  - `Watchtower` at (-134, 42): a capsule collider kept just under the `TowerTop` floor block (top at 9), 26 `TowerStep` blocks spiralling 540 degrees round it, and 50-point bubbles at the top.
  - `Ford` puts solid `FordStone` blocks (tops at 0.12) across the `RiverNorth` point nearest (44, 141).
  - `Smithy` sits in the bailey's north-east corner, with a point light for the forge. It adds its root children to `cityThings` so `CityClearance` doesn't clear it.
- **Gate tracks (Level1Approach).** `GateTracks` lays dirt `Ribbon`s out of the East and North Gates into `tracks`, with signposts at their ends. `Fields` and `NewLand` skip anything `OnTrack`.

- **Costumes (ToyNpc.Dress).** `ToyNpc.Costume` has Burgher, Lady, Maiden, Commoner, Knight, Herald, Minstrel and Monk. `Build` marks each kind's own hat parts with `Hat()`; `Dress(c, tint)` hides them (`dropHat`) and adds the costume using per-kind head and chest metrics. Bunnies get body pieces only, and JackInBox and Pirate are skipped. In Level 1 the `Toy` helper dresses everyone through `CostumeFor` (by name first, then by kind) and `CostumeTint`. The stranded Wisp is dressed directly.
- **Goblin Fray (FrayKin).** `FrayBodies.Goblin` is true when `FrayTheme.Style` is Toy (Level 1). `Walker`, `Hopper`, `Flit`, `Gawp` and `UnravelledKing` add their goblin gear at the end (`Ears`, `Pennant`, `EnsureGoblin` materials). Other levels are unchanged.
- **Mountain backdrop (Level1Backdrop).** `MountainBackdrop` replaces the old cut-paper hills in `Toybox`. `FlatRange` builds one range per wall as a `FlatMesh`: a face, a darker outline under the cut edge, a cardboard top edge and snow caps, at insets 0.4, 1.8 and 3 m from the wall. Ridges come from `Peaks` (seeded, per wall), and the north far range dips round x 0 for the lid crack. Only the front hills are solid (a MeshCollider plus `NoClimb`). Gaps are left for the river exits, the ravine and the crayons; the crayons now lean on the foothills. Clouds moved in front of the far range. NewLand trees and orchard rows keep 6 m from the walls.
- **Opening (ToyboxIntro).** The second shot follows a quadratic curve from outside the box, past `MainGate`, to above the old town's south end.
- **Depth (Level1Depth).** `Depth` runs after `CityClearance` (so the clearance can't take any of it away) and before `Declutter`. `ClearForDepth` clears small, plain props out of a rect first (used for the maze and the camp). New marbles are `MarbleIds[16..26]`.
  - `KeepScaffold`: 9 flights of 2 m, rotated `ScaffoldRamp` blocks in two 1.4 m lanes against the keep's south face (`KeepAt.z - 6`), between the corner turrets. Even flights go west to east on the inner lane, odd ones come back on the outer lane, with `ScaffoldLanding`s at the ends. The top extension runs along the outer lane only, because the inner lane has the last flight under it.
  - `SmugglersCellar`: a `Room` at `CellarRoom` (310, 0, -200). It's reached by a `WaterOnly` warp at the canal's west wall (z `CellarZ` 72), and you leave by a press-to-enter door back to the quay at z 74.5.
  - `HobsBurrow`: a press-to-enter round door on the ravine's west wall at z `BurrowZ` 40 leads to a `Room` at `BurrowRoom` (310, 0, -262). The toadstool steps are invisible blocks under scaled caps.
  - `BrambleMaze`: a 6 x 9 grid of 2.6 m cells at x -35.4, z 31, carved by a seeded backtracker (seed 1278) with two extra openings. The heart is the cell furthest from the gate (found by BFS). Hedge runs are merged. The east-west hedges are a hair thinner and lower and stop just short of the north-south ones, so their faces never sit together.
  - `SquiresTrial`: a `BubbleRush` of 19 bubbles and 5 hay bales at `ListsAt` (30 s).
  - `MillGallery`: 8 steps at r 5.4 from 140° down to -42°, and a gallery at r 3.8 from 282° to 498°. That leaves out the 150°-270° arc in front of the sails (the mill faces 210°).
  - `WoodcuttersCamp`: placed with `ClearArea` near (-118, 30), with a `DigSpot`.
  - `RiverTrail`: 24 bubbles every 4.5 m along `RiverSouth`, starting 24 m in.
  - `LookoutOak`: placed with `ClearArea` near (130, -133). The trunk has a capsule collider, with 10 steps at r 2.4 from 90° round to 0°, each 0.8 m higher. The deck sits east of the trunk at 8 m, so only the three lowest steps are under it.
  - `WishingWell`: finds Gate Hamlet's well where `Hamlet` puts it, if it was built. A `WaterOnly` warp sits on its rim and leads to a `Room` at `WellRoom` (310, 0, -320). You leave through a press-to-enter bucket that takes you back beside the well.
  - `LilyPadRun`: 10 pads every 2 m along `RiverNorth`, going upstream (toward the town) from 2.4 m short of the ford, weaving 1.8 m either side. Each is an invisible block from the riverbed to just above the surface. The island is 3.2 m beyond the last pad, about (34.5, 122).
  - `HarvestRush`: only built if `Fields` built its first plot (a `FieldSoil` at (125, -95)). It's a `BubbleRush` of 20 bubbles in 4 furrows, with the stopwatch outside the gap in the west hedge.
  - `TownCrier`: placed with `FindSpot` near (66, -55).
  - `ListsAt` and `WindmillAt` are now constants in Level1Countryside. `CostumeFor` dresses Old Hob as a monk and Crier Hollerby as a herald.
- **Collectibles per world (CollectibleTheme.cs).** `PatchworkGame.Init` calls `CollectibleTheme.Use(levelId)` before the level is built. `CollectibleTheme.Current` decides:
  - how score pickups look (`ScoreBubbles.Make`: bubbles, coins or pearls; coins turn instead of wobbling) and sound (`PointSound`);
  - how `SecretMarble.Place` looks (marble, jewel or bottle);
  - how `LevelKit.Thread` looks (spool, bobbin or shell);
  - the `MakeHeartstring` flourish;
  - the secret's names, its summary and its toast, and its flat icon (`DrawSecretIcon`).
  Golden buttons aren't themed. Secret ids stay `L1_marble_*` / `L2_marble_*` so saves keep working.

- **Town cohesion (Level1Cohesion.cs).**
  - **Quarter colours.** `QuarterAt(x, z)` works out which part of town a point is in: Old Town (inside the outer wall, west of the canal, south of `WallNorth`), Common (east of the canal), Castle (north of `WallNorth`) or Country (outside the walls; `InsideTownWalls` tests the `OuterWall` polygon closed along the old west wall). Every Level 1 `MakeHouse` call takes its colours from `WallAt` / `RoofAt` (country houses get the old `Walls` / `Roofs` mix). `TownKit.ShutterTint` and `TownKit.DoorTint` are optional hooks that `Build` sets to `ShutterAt` / `DoorAt` and clears at the end (`TownKit.ResetStatics` clears them too). Bunting uses `OldTownBunting` in the Old Town and `CommonBunting` on the High Street.
  - **Lanes.** `Cohesion` runs after `Depth` and before `Declutter`. Each lane is a `Ribbon` at y 0.03, under a group called `OldTownLanes`. That puts it under the old streets (0.05) and the square (0.06), so it can start beneath them out of sight. Where lanes meet, they butt edge to edge. `ClearLane` hides small plain things standing on the ground well inside a lane, then `DropAttached` puts back anything touching a small piece that stays, so a lamp is never left without its foot. Tower Walk and Maze Lane only clear from the square's edge.
  - **Terraces.** `Terrace` lines houses up along a front with 0.2 m gaps. Neighbouring houses always differ in height, so no two roofs share a plane. `InfillHouse` builds a house only if `PlotClear` passes.
  - **`PlotClear`** checks the footprint plus 0.35 m, up past the roof. It looks at each renderer's bounds and at `Physics.OverlapBox` colliders.
    - Ignored: ground pieces, flat decals, big triggers (camera zones, remarks), and anything built after `firstNew` (the terrace's own houses).
    - Big meshes without colliders (batches) only count if one of their vertices is in the plot.
    - Plain things 4.5 m or smaller are cleared, but a single piece only if it's wholly inside the plot. The same goes for invisible bump boxes and lamp poles.
    - Anything else rejects the plot, and the log names it.
  - **Planned houses.** 5 in all, 3 + 2 on the north side of Chimney Lane (front z -37.4). The log reports how many were built. The green inside the west wall is the Bramble Maze's (x -35.4 to -19.8, z 31 to 54.4, from `Depth`), so Maze Lane only leads to its gate.
  - **Lamps and fingerposts** are placed with `SpotFree` (a physics box check). Bunting is only hung where both houses it ties to were built.
  - **Trees moved.** `StreetDressing`'s outer corner trees moved to (-32.4, 22.4), (26.4, 25.2) and (25.6, -28.4), out of the lanes and plots.
  - **Map pins.** "Old Town" and "Common Quarter" are `Area` pins; "Old Quay" is a place pin.

- **Country ways (Level1Countryways.cs).**
  - **Footpaths** (`Footpaths`) are appended to `TrailLines()`. That registers them as lanes at the start of `Outskirts` (so `Spot`, `ClearArea`, the forest and the corners keep off them), and `Trails` lays them in stepping stones (mossy where `InForest`; only on open ground at y 0).
  - **Lanes.** `CountryLanes` (the East Lane's two halves) are registered the same way through `CountryLaneLines()`. `GateTracks` adds them to `tracks`, so they're built in the same earth ribbons. Their ends run onto the East Gate track; the overlap is the same material with the same world-space UVs, so it doesn't show. Only the two gate tracks get end signposts, now in `WayFields` / `WayTown`.
  - **Keeping things off the ways.** `NewLand`'s `clear` and `Fields`' blocked test now also check `NearLane`.
  - **Countryways** (called after `Cohesion`) puts down 8 fingerposts (`Fingerpost`, placed with `SpotFree`) and the map's area pins. Way colours: `WayTown`, `WayWoods`, `WayHill`, `WayFields`, `WayRiver`, `WayPod`.
  - **Routes** keep clear of these:
    - Spindle Hill (ellipse 20 x 22 round (-73, 33)) and the rocking horse (-62, 74).
    - The Lists (x -32 to 32, z -147 to -126 with the stand) and the Weft Mill.
    - The windmill: the path passes south of it, between it and the box wall.
    - The sheep pen (93.5, 106) and the Sky Hoops tower (103, -20): the East Lane passes east of the tower.

- **Level 1 side quests (Level1SideQuests.cs, part of `Level1Guide`).**
  - **Errands.** `Errands()` lists each side quest: id, title, giver (matched to `ToyNpc.Name`), summary, `Done`, a `Steps` builder and a `Target`. The 11 jewel errands are made by `JewelErrand(id, MarbleIds index, ...)` and marked `Rumour`.
  - **Heard and met.** These are hint keys `L1_g_heard_<id>` and `L1_g_met_<id>`.
    - Talking to the giver sets both; the giver's `HasNews` "!" stays up until then.
    - Talking to Crier Hollerby sets `heard_` for every rumour.
    - An entry shows in the quest menu once heard, or once done.
  - **Marker targets.** `Level1Builder.QuestSpots` holds the way in for prizes in rooms or behind doors (cellar grate, burrow door, hamlet well, Big Top tent). It's filled while building and cleared at the start of `Build`. Otherwise the marker points at the jewel (found by `SecretMarble.Id`, inactive ones included), the knots, Bun or the barracks.
  - **Heartstrings page.** `HeartstringNames` gives the six Heartstrings' names and where-to-look hints for the Collections page.
  - **Good turns.**
    - **Thanks.** Each `Errand` has `Thanks` lines, a `Next` quest id and `InRoom`. Once its prize is done, the giver's `Lines` are wrapped to say the thanks (until `L1_g_thanked_<id>`), and `HasNews` comes back on. Their `TalkEnded` then calls `GoodTurnDone`: it marks the quest thanked, gives a `ScoreKeeper.Bonus(300)`, pins the pennant, marks `Next` heard (with a "New quest" toast), and at 15 earns `Merits.Id.FriendOfTheTown`.
    - **Quest menu.** A side quest counts as done in the menu only once thanked; its last step is "Go back and tell ...". After the prize, the marker points at the giver (or at `QuestSpots` for givers in rooms).
    - **The board.** `Level1Favours.RollOfGoodTurns` (called from `Countryways`) builds the board with `FindSpot` near (12, -13) in Wedding Square. Its pennants live in `FavourPennants` (by id, in `FavourIds` order) and its crown in `FavourCrown`; all start hidden, and `ShowGoodTurns` sets them from the save.
    - **The Mayor.** His `Lines` get an extra line once all 15 are done.
- **Toybox Town opening (ToyboxIntro.cs).**
  - **The route.** The town swoop follows a Catmull-Rom `Route` through the Toybox Gate, the High Street, the Dye Works, the canal and the square. The look target moves from the High Street to the keep and then the bandstand.
  - **Sounds.** `Crossed(time)` fires one-off sounds: a `PrizeFanfare` at 12% of the swoop and four `BigBell`s from 40%. The knot gets a low bell, and the snap a cut-off drum.
  - **Place cards.** `Narrator.Place` names "The Common Quarter", "The Old Town" and "Wedding Square" during the swoop and the band shot (these are cards only, not voiced).
- **Medieval display names.** Only display strings changed (map pins, hints, dialogue, merit text). Object names (`Bandstand`, `DominoStart`, the `bigtop` quest id and so on) are unchanged.

- **The Barony (Level1Barony.cs, BaronyLife.cs).**
  - **When it runs.** `Barony(kit)` runs after `Declutter` (so nothing gets nudged), and calls `Physics.SyncTransforms` first. Everything is placed with `ClearArea` (which keeps off the ways and anything solid), except the field dressing, which goes inside the fields. `Fields` records each built field and its crop in `BuiltFields` / `BuiltFieldKinds`.
  - **Moving folk.** `PegFolk` builds a collider-free peg-doll villager with an arm pivot, and `Tool` puts a hoe, scythe, rake or broom in its hand. `Wander` adds a `PathMover` that loops there and back along the points; `Working` adds a `Rocker` to the arm.
  - **The ox-cart** follows `RoadIn` (indices 2 to n-5) up one side, 1.1 m off the centre, and back down the other. Its wheels are `Spinner`s, and an `AmbientCalls` gives the creak.
  - **New talkers:**
    - Tollkeeper Tuppence, at 45% along the road, 6.5 m off.
    - Smith Ironsides, in the hamlet at 70%, 10 m off, with a `SmithHammer` and a forge `Light`.
    - Goodwife Honeycomb, Charcoal Cobb and Mother Sudsworth.
  - **BaronyLife components:**
    - `SmithHammer` has a slow lift and a fast strike. It plays `Clack` plus `Chime` and sparks, only within 32 m and only during gameplay.
    - `TownBells` is on the level root. Every 150 s it strikes the next hour (starting at 9) with low `BigBell`s, and every 90 to 160 s it plays a four-note chime.
    - `AmbientCalls` plays an occasional pitched sound with distance falloff: hens and bees by the farm, pigs, the ox and the cart.
  - **Fief stones** are hints (title and lore). The map's area names are now Furrowfield, Westwood, Weftmere and The Baron's Demesne.

- **Troubles (BaronyDoings.cs, Level1Troubles.cs).**
  - **How the world hears Patch.** `FormChore` is a base class that hears every strike and gust. `PatchStrike.Land` calls `FormChore.Struck(form, move, centre, aim)` and `WindAbility`'s gust calls `FormChore.Gusted(centre, dir)`, whether or not a Fray creature was hit. `Reaches` and `GustReaches` say whether a hit or gust gets to a spot. Water's squirt (move 1) is a 7 m line; other hits reach 3 to 3.8 m round Patch. Height counts for half. Any new world toy that reacts to forms can subclass `FormChore`.
  - **The director.** `Doing` is one trouble with a Begin / Tick / PutRight cycle. `BaronyDoings`, on the level root, runs one at a time:
    - The first comes after 110 s of play, then every 150 to 220 s.
    - It's always somewhere more than 22 m from Patch, never the same one twice running, and kinds he hasn't done come up first.
    - A doing lapses after its timeout only if Patch is more than 45 m away. At 2.5× the timeout it lapses anyway.
    - It doesn't start while a Thread Race is running.
  - **What it saves.** `L1_doings_<n>` is the running count and `L1_doing_kind_<id>` marks each kind done. Every kind done earns `Merits.Id.GoodNeighbour`. `BaronyDoings.Log` adds the quest-menu entry, and its Target follows the live trouble (the nearest loose hen or sheet). `StartNow(id)` starts one on demand for testing.
  - **Where each trouble comes from.** `Barony` records the sites as it builds: `HayAt` (the first wheat field's haystack), `PenAt` / `PenHens`, `StyAt` / `StyMud` / `StyPigs`, `WashAt` / `WashLine`, `ForgeAt` / `ForgeCoals` / `ForgeLight` / `ForgeHammer`, `SmithyChimney`, `CharcoalAt` and `OxCart`. `Countryside` records `WindmillSails`. `Troubles` builds whichever of them exist.
  - **The washing's perches** are found by raycasting round the line for flat tops 1 to 4.5 m up.
  - **The ox-cart** gets a `Bumper` and a `Carrier`, so it can be ridden.
  - **Thermals** are `WindUpdraft` volumes (16 m over the smithy chimney, 14 m over the mound) with 25-point bubbles at the top.

- **Level photos (Core/LevelPhotos.cs, editor only).**
  - `LevelAudit` calls `LevelPhotos.Take` 1.5 s into Play mode. It writes `Logs/patchwork_photo_<level>_<name>.jpg`.
  - The top-down shots use a perspective camera 1500 m up with a narrow lens, with the near clip set to see only below 60 m (no nursery ceiling). A true orthographic camera broke the outline effect and came out blue.
  - Level 1 also gets angled views, listed in `Take`.
- **The way in (Approach / Expansion).**
  - `SpawnPoint` is (118, -135) and `PodLanding` is (118, -140).
  - `RoadIn` runs west along the south bank to (77.5, -140), straight north over the river at x 76 (the bridge's 23 m span is kept straight), then up to the gate.
  - `WindmillAt` is (58, -106). The Lookout Oak is looked for near (136, -128).
  - `NearLane` now also keeps things 3.8 m plus their radius off `RoadIn`, so anything placed with `ClearArea` or `NewLand` avoids the road.
  - `RoadAt(path, frac)` gives the point a fraction of the way along a path by distance (not by point index).
- **Gate Hamlet.**
  - Cottages and stalls go from 50 to 80% of the road. They never come within 28 m of `MainGate` or 14 m of the outer wall.
  - `MarketGreen` is at 64% of the road, 12 m to whichever side has room. Its well is `HamletWell`, which `WishingWell` now uses.
- **Gates (Level1Gates.cs, GateWorks.cs).**
  - `GateLock.Open` is the hint key `L1_gate_open`.
  - `GateWorks` animates door leaves (local Y, ±92° inwards), a grille or portcullis (rising `GrilleRise`) and a drawbridge (local X from `BridgeUpAngle` to 0), and turns off its `Blockers` once open. A gate that isn't `Lockable` starts open.
  - `GateDoors(kit, parent, centre, face, way, height, doorZ, lockable, portcullis, grilleZ, name)`: `face`'s z points out of town.
  - The calls are in `Gatehouse`, `GrandGate`, `Postern` and `WaterGate` (`WaterGrille`), plus `PosternDoors` for the old wall's gaps and `WestGate` for the ravine stretch: walls from z 18.5 to 5.9 and -2.9 to -22.5, a 5.4 m drawbridge at z 1.5.
- **The Barred Gate (`BarredGate`, `GateQuest`).**
  - The NPCs are Gatewarden Bolt and Watchman Rivet outside `MainGate`, and Dame Bobbin on the green.
  - The three `RibbonPickup`s each have a `RibbonKnock` (a `FormChore`). Their keys are `L1_gate_ribbon_<i>`, `L1_gate_talked`, `L1_gate_dame` and `L1_gate_favour`.
  - The quest unlocks itself if the save already has band pieces, gifts or the level complete, or if the player is ever `InTown` while it's locked.
  - `Level1Guide.Objective`, `ObjectiveTarget` and `BuildLog` defer to it while locked.
- **Fields.** The plots are bigger. Each one is tried at full size, then inset 2 m at a time (up to 6 times) until `FieldBlocked` is false. `InField` keeps `NewLand`'s trees and flowers out.
- **Far corners (Level1FarCorners.cs, FarCornerToys.cs).** `CornerCountry` runs after `BarredGate`:
  - `OldAbbey` is near (-112, 114).
  - `ThimbleStones` is near (-86, 137). `ThimbleRing` has a 24 s window, and its key is `L1_thimbles_done`.
  - `FleeceFold` is near (-128, 76) and uses `ToyCritter.Sheep`.
  - `MayFair` is near (128, 66), with `FrayPotShy` and `HighStriker` (move 2 rings it).
  - The two new Storyteller remarks (abbey, mayfair) aren't voiced yet.

- The Wishing Well's bucket exit faces the nearest point of the King's Road (Level1Depth, WishingWell).

- Gate Square is at (65, -47.5) r 7; the High Street goes (58,-69) (61,-58) (64.5,-47.5) (72.5,-43.5) (77,-36). The guardhouse is placed from OuterWall[3]->[4], 6.4 m along, set in by half the wall plus 3.3 m, and turned to face into town.
- The West Gate uses GateDoors (lockable, no portcullis). The clothesline's town post is at RavineEast + 2.4, outside the doors' swing; the ravine checkpoint is at (-32.4, 0, 1.5).
- Level1Room: RoomBegin(kit) grids the bounds of every renderer standing more than 0.45 m tall. RoomFor(near, r, out at, gap, step, rings) finds a site and takes it; PartFor (Level1FarCorners) finds room for a part of a site, looking only at what's visible. Mark/RoomAdd record new things. Declutter.Run runs a second time after CornerCountry.
- The Undercroft room is at (370, 0, -262). AbbeyHatch listens to BellRinger.Rung (new event) and saves "L1_abbey_crypt"; CryptCandles saves "L1_crypt_lit".

- Fleece Fold tries near, (-132,48), (-56,134), (-134,134), (-96,70) in turn, r 8, ten rings.
- To build: Patchwork > Build for Windows. It builds to Builds/Windows and zips it next to that folder (PatchworkBuildChecks).

- Hats: 0-8 (FormVisuals.HatNames). The God Mode Halo is gone; GameState.HatIndex reads an old saved 9 as 0.
- Dev mode (pause menu) only exists in the editor and development builds (GameState.DevAllowed); in a release build GameState.DevMode is always false.
- Shader keepers (Editor/PatchworkShaderKeep.cs): Resources/ShaderKeep holds a material per URP Lit keyword set the game uses. Made from every PatchworkAssets maker (as is, with _ENVIRONMENTREFLECTIONS_OFF, and with that plus _SPECULARHIGHLIGHTS_OFF), plus whatever Lit materials are alive when Play mode stops. The file name records the keywords; every build re-applies them if URP dropped any. Patchwork > Build Checks > Keep Shader Versions runs it by hand.
- Graphics levels in builds: Fast renders at 0.8 with FSR, Balanced and Best at full size (GameSettings.ApplyGraphics; the editor never changes the pipeline).

- Saves: the editor uses save.json and a build uses game_save.json, both in persistentDataPath (shared, same company and product name). PlayerPrefs are already separate between the editor and a build. A build starting with no save clears the map fog (MapScreen.ForgetAll).

- Dialogue limits (DialogueBox.MaxLines / MaxChars) are set per level in PatchworkGame: Level 2 is 3 lines and 170 characters, other levels have no limit. Over-long lines are cut at the last full sentence that fits. An Npc with KeepWhole set is never cut (the star-dial answer plaques).
- Level 2 plaques keep all their cards in ExhibitPlaque.Full but show only the first (Text). StarDials puts the full text back on the three answer plaques.
- Bloom (LevelLook): threshold 1.3 and clamp 5. The clamp is what stops sun sparkle on shiny materials from flickering into big halos at high resolutions. Level 1: Glow 0.38, SunIntensity 1.2.
- ScoreBubbles.Settle never nudges anything upward through a collider (it line-casts first), so collectibles in small rooms stay under the ceiling. Check "Bubbles settled" in the audit for big upward moves.
- Hob's Burrow is 6.5 m tall with a camera zone (-1.5 distance, +3 pitch). The jewel sits at (5.9, 3.95, 6.1) from the room's origin.

- Level1Edges.cs: GateArchTrim (curved arch over a gateway, looks only, no collider), GroundPatch (coloured ground with a wavy stitched edge, cut out of a 1 m grid; avoidRiver, avoidTown and ravineSide keep it off the water, out of town and straight along the ravine) and SandyShore (sand strip laid on the meadow mesh). Patch heights: wood 0.014 / 0.0175 / 0.0205 / 0.0235, the rest 0.02, under the roads (0.025 and up).
- HeightField's "wet" cells must stay hidden under the water. RavineFloor is 0.75 m cells with wet below -6.6 (reaches 2.5 m from the middle; the water is 2.75 m). The meadows are wet below -1.05 and SandyShore covers the rest.
- Backdrop gaps: FoothillsBehind and FrontHillsBehind fill every gap in the front ranges, 0.6 to 0.8 m from the wall.
- Declutter: Crowded (0.74) is how close two trees can stand, as a share of their canopies' reach. Lumps are things nothing can grow inside.
- ScoreBubbles.Settle only drops a bubble that is inside something solid. One that is only inside a prop's outline (a pipe, a hoop) stays where it was put.
- The Workshop catapult is all placed from pivotPos, except the shelf's bubbles (the Trail call at the top of Fun).
- KelpClear (Level2Kit.cs) lists the spots kelp keeps away from.
- FloorSlide (Level2Kit.cs) is how far a floorboard's texture is shifted. Keep texture offsets small (tens, not thousands) or they lose detail on the graphics card.
- YarnGrass.ClearRects keeps grass off things with corners. Add to it with ClearGrassUnder(centre, width, depth, yaw). ClearGrass is still the round one.
- PondWater(centre, width, depth) makes a pond's surface. Put any shore under it at least 1.5 cm lower.
- HeightField's `under`: only squares wholly below that height get the wet material.
- Backdrop: the ranges behind the gaps overlap the front ones by 20 m, and the front foothills stop 8 m short of the front hills at each gap, so no slit shows from the side. The ranges behind have their own random numbers (backRng).
- RoomBegin ignores anything within 5 m of the box's edge (the painted hills and their props).
- A place adds its map pin once, inside its own builder, after it knows it has room.
- ShopSign (TownKit.cs): pictures are built from flat pieces with `piece(shape, along, up, wide, tall, material)`.
- HelterSkelter: the slide you see is HelterRibbon and HelterLip; what you stand on is the hidden HelterSlide boxes under it.

- `CraftTree.cs` grows the trees (space colonization) once, 6 leafy + 6 blossom shapes, and shares them;
  `Grow` = a whole tree, `Coat` = leaves over hand-built crowns, `Clump` = one small ball of leaves,
  `Ivy` = climbing stems, `Litter` = leaves on the ground. Leaves share the crown's rounded normals so
  the ink outline doesn't scribble over them; keep that if the leaf shape ever changes.
- `TownKit.GableRoof` lays real tiles (`RoofTiles`) when the roof material is a Shingle. The collider is
  still the plain wedge underneath.
- `Koi.cs` puts fish in water: `InPond`, `InCanal`, `InRiver`. They use the museum's `FishSwim`.
- Contact shadows (SSAO) are in `Settings/PC_Renderer.asset`: intensity 0.5, radius 0.4 (were 0.4, 0.3).

- `Level1Ground.cs` colours all the ground outside the walls. Each area has a depth function (how far
  inside it a spot is) and a list of colours by depth. To change an area's reach or colour, change those.
- `JoustGame.cs` is the joust (rules, camera, screen); `Level1Joust.cs` builds its horses, lances and
  crowd. Difficulty is the `Rivals` table: Reach and Pace are how far and fast the target moves, Aim is
  how well they hit. While `JoustGame.Busy` the player's own controls are off.

- Riding: `YarnHorse.BackHeight` is the top of the blanket, `PatchModel.SeatHeight` how far his feet hang
  below it, and `PatchModel.SitPose` the pose. `YarnHorse.Carry` keeps him moving with the horse.

- `Level1Toys.cs` (`Toys`, after `CornerCountry`) places the rope rides, blanket toss and ninepins. `RopeWay`
  only strings a rope where `ClearRun` finds nothing in the way; the log says how many it managed (5).
- `RopeRide.Move`, `BlanketToss.Next` and `SkittleAlley.Step` hold the sums. Blanket timing is `Beat`, `Spot`
  and `Near`; heights are in `Heights`. Ninepins doesn't use Unity physics.
- `Knocks.cs` passes strikes, gusts and heavy landings to toys, bushes and `ToyNpc.All`.
- `Level1Tidy.cs` (`FinalTidy`) runs after the second `Declutter.Run`. It only moves or hides things: small
  things on roads, flowers inside houses, trees reaching into roofs, towers or the box walls.
- `LandedPod.Build` takes the material of the ground it landed in, for the crater's bank and clods.
- The helter-skelter only just fits on Whirligig Hill. Look for "No room for the helter-skelter" in the log
  after changing anything near there.
- Museum speech stops at 3 lines of 170 characters, so put what the player needs first.

## The map (MapScreen.cs)
- Painted once from an overhead camera. Outdoor levels get the felt look (`Stylize`);
  levels with `MapCameraHeight` under 20 (indoors) get `Lamplit`, which levels out the dark
  picture and keeps the real colours.
- **Which places show:** MapPlaces.cs. Major is always drawn, Minor fades in from about 1.8x zoom,
  and anything not listed is never drawn (it still names checkpoints and "You are in"). Keep
  Major to about ten a level. Icons: Sight, Nature, Fun, Shop, Treasure.
- Names: `LayOut` finds each one a spot clear of every marker and other name, big places first. One
  with no room is left out (it still shows when pointed at).
- The gold pin is `QuestGuide.Target`, so it follows the tracked quest, and it goes when the quest
  marker is switched off in the quest menu. The "Next" card goes with the quest objective setting.
- The picture is 1536 px, worked out in a Task off the main thread. `Stylize` and `Lamplit` must not
  touch Unity objects (textures, materials), only the pixel arrays.
- Exploring: a 96x96 grid over the map, uncovered within ~16 m of Patch (checked every
  0.3 s in `Tick`), saved in PlayerPrefs as `pw_map_<level id>` and wiped by
  `GameState.DeleteSave`. Names and markers only show once explored.
- Checkpoints you've stood at are remembered as hint ids `map_cp_<level>_<x>_<z>`; you can
  fast-travel to them (and to the Pod) from the map.
- Controls: stick / WASD / mouse moves the cursor, L1 / R1 (Z / X, mouse wheel) zooms,
  Triangle / F finds Patch, Confirm (or a click) travels.

## Habits
- Test every change with Play and check the Console.
- Keep it to C# 9 and older Unity APIs so it compiles everywhere.
- Never regenerate .meta files - both scenes point at the `LevelBootstrap.cs.meta` GUID.
- Commit each milestone, only push to `main` once it plays.
- Keep `PROJECT_STATUS.md` and `DEVELOPMENT_LOG.md` up to date.
