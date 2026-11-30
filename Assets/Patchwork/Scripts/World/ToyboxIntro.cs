using UnityEngine;

namespace Patchwork
{
    // The first time you visit Toybox Town: the opening chapter of the storybook, told by the
    // Storyteller (see Narrator).
    //   1. A chapter card over the toybox seen from outside, in the nursery.
    //   2. In over the Toybox Gate to the heralds' trumpets, up the High Street through the Common
    //      Quarter as the wedding bells ring, past the keep on its hill, then across the canal and
    //      down over the Old Town into Wedding Square (each quarter's name comes up as you cross).
    //   3. The band practising on the bandstand (with all their music).
    //   4. A crack opens in the toybox lid and the Fray creeps out and swoops onto the bandstand.
    //      The music stops.
    //   5. The camera follows each thing the band has lost to where it ends up, with the
    //      place's name, so you know the three places to go: the lute string to Spindle Hill,
    //      the Dye Works (for the trumpet's cure), and Wisp the piper to the weathervane.
    //   6. The Fray ties itself round the clock tower and grey threads spread over town.
    //   6b. (The clock's bell gives one smothered toll as the knot ties.)
    //   7. From the empty wedding arch, slowly in on the Mayor and his bride, with no band.
    //   8. Patch, who has just landed. Over to you!
    // Hold Confirm or Pause to skip it. It only plays once (saved), and never once you've found
    // any of the band's things.
    public class ToyboxIntro : MonoBehaviour
    {
        public const string SeenKey = "L1_intro_seen";
        public const string ReplayPref = "Patchwork_ReplayToyboxIntro";   // editor only: play it again once
        public Level1Director Director;
        public Transform Crack, Blob, Streak, Master;

        bool active, finished;
        float t = -1f, wait;
        Vector3 knotScale, crackScale;
        Vector3 wispFrom, wispTo, streakFrom, streakTo, blobHover;
        bool snapped, wispGone, knotTied;
        float skipHold;

        static readonly Vector3 CrackPos = new Vector3(0f, 40.8f, Level1Builder.BoxHalf - 0.15f);

        void Start()
        {
            blobHover = new Vector3(0f, 7.9f, 7f);
            bool replay = false;
#if UNITY_EDITOR
            // Patchwork > Replay Toybox Town Opening.
            replay = UnityEditor.EditorPrefs.GetBool(ReplayPref, false);
            if (replay) UnityEditor.EditorPrefs.SetBool(ReplayPref, false);
#endif
            if (Director == null || !replay && (GameState.IsHintSeen(SeenKey) || GameState.IsLevelComplete(Level1Builder.SceneName) || Level1Director.BandCount() > 0))
            {
                finished = true;
                // The crack the Fray came in by stays until the town is mended.
                if (Crack != null) Crack.gameObject.SetActive(!GameState.IsLevelComplete(Level1Builder.SceneName));
                return;
            }
            active = true;
            // The town as it was before the Fray came: band whole and playing, no grey anywhere.
            if (Director.Lute != null) Director.Lute.SetInstrumentFixed(true);
            if (Director.Trumpet != null) Director.Trumpet.SetInstrumentFixed(true);
            if (Director.Piper != null) Director.Piper.gameObject.SetActive(true);
            if (Director.StrandedPiper != null) Director.StrandedPiper.gameObject.SetActive(false);
            foreach (var n in new[] { Director.Lute, Director.Trumpet, Director.Piper, Director.Drummer }) if (n != null) n.Playing = true;
            foreach (var kv in Director.Regions) kv.Value.HideFray();
            if (Director.SquareRegion != null) Director.SquareRegion.HideFray();
            if (Director.TowerKnot != null)
            {
                knotScale = Director.TowerKnot.localScale;
                Director.TowerKnot.gameObject.SetActive(false);
            }
            if (Crack != null) crackScale = Crack.localScale;
            MusicPlayer.SetBand(true, true, true);
            MusicPlayer.SnapBand();
        }

        void Update()
        {
            if (finished)
            {
                // The last wipe opens back up onto Patch, ready to play.
                if (iris > 0f)
                {
                    iris = Mathf.MoveTowards(iris, 0f, Time.unscaledDeltaTime / 0.55f);
                    var g = PatchworkGame.Instance;
                    if (g != null) g.CutsceneIris = iris;
                }
                return;
            }
            if (!active) return;
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null) return;
            if (t < 0f)
            {
                // Take over the camera straight away, behind the loading screen, so the first
                // thing you see is the chapter card (not Patch, then a jump cut).
                if (game.Mode != UIMode.Gameplay) return;
                t = 0f;
                // Patch has already hopped out of the Pod by the time the story gets to him.
                var arrival = FindAnyObjectByType<PodLaunch>();
                if (arrival != null) arrival.SkipToLanded(game);
                game.StartScriptedCutscene(new Vector3(0f, 150f, -200f), new Vector3(0f, 26f, 0f), 0.9f);
                game.CutsceneSkippable = true;
                game.CameraRig.SnapShowcase();
                // The whole town is on show from far off: draw every little thing at any
                // distance while the story plays, so nothing pops in as the camera flies about.
                RenderOptimizer.SetFarView(true);
                // The story opens like a book: out of the dark through a round, stitched wipe.
                iris = 1f;
                game.CutsceneIris = 1f;
            }
            if (game.Mode != UIMode.Cutscene) return;
            float udt = Time.unscaledDeltaTime;

            // Hold on the opening shot until the loading screen has gone and the picture has
            // settled for a moment, then start the story.
            if (LoadingScreen.Busy || game.Fade > 0.02f) { wait = 0f; return; }
            if (wait < 0.6f)
            {
                wait += udt;
                iris = Mathf.MoveTowards(iris, 0f, udt / 1.1f);
                game.CutsceneIris = iris;
                Narrator.Card("Chapter One", "The Wedding That Nearly Wasn't");
                return;
            }

            // The Storyteller reads each caption out, so each shot runs at the pace of his
            // reading: a shot whose line is longer than the shot plays a little slower, all the
            // way through, so the camera never stops dead waiting for him.
            float step = Time.deltaTime * StoryPace();
            float beat = NextBeat(t);
            if (irisClosing)
            {
                // Mid-wipe: the story waits while the circle closes, then jumps to the next shot
                // behind it (so a change of place is never a hard jump cut).
                step = 0f;
                iris = Mathf.MoveTowards(iris, 1f, udt / 0.32f);
                if (iris >= 1f)
                {
                    irisClosing = false;
                    t = beat;
                    snapCam = true;
                }
            }
            else if (IsWipe(beat) && t + step >= beat - 0.02f)
            {
                // He's finished the line and the story is moving somewhere new: close the circle.
                step = Mathf.Max(0f, beat - 0.02f - t);
                irisClosing = true;
                Sfx.Play(SfxId.PageTurn, 0.22f);
            }
            else iris = Mathf.MoveTowards(iris, 0f, udt / 0.5f);
            game.CutsceneIris = iris;
            holding = step <= 0f && !irisClosing;
            prevT = t;
            t += step;
            // Hold Confirm (or Pause) to skip, so a stray jump press can't skip it by accident.
            bool held = t > 0.6f && (game.Input.Confirm.IsPressed() || game.Input.Pause.IsPressed());
            skipHold = held ? skipHold + Time.unscaledDeltaTime : Mathf.Max(0f, skipHold - Time.unscaledDeltaTime * 2f);
            game.CutsceneSkipFill = skipHold / 0.9f;
            if (skipHold >= 0.9f)
            {
                Finish(game);
                return;
            }

            var band = Bandstand();
            Vector3 hill = Level1Builder.OnHill(new Vector3(-67f, 6f, 31f));
            Vector3 dye = Level1Builder.DyeWorksPoint;
            Vector3 outside = new Vector3(40f, 150f, -230f), overWall = new Vector3(14f, 18f, -30f);
            if (t < TTown)
            {
                // The toybox from outside, in the nursery, under its mobile.
                Narrator.Card("Chapter One", "The Wedding That Nearly Wasn't");
                Caption(game, "Once upon a bedtime, at the foot of a perfectly ordinary bed, there sat a most extraordinary toybox.");
                float k = Ease(t / TTown);
                Shot(outside + new Vector3(Mathf.Sin(k * 1.2f) * 30f, -k * 14f, k * 18f), new Vector3(0f, 26f, 0f));
            }
            else if (t < TBand)
            {
                // Down past the mountains and in over the Toybox Gate as the heralds sound their
                // trumpets, up the High Street over the blue slate of the Common Quarter while the
                // bells of St. Stitch's ring out for the wedding, with the keep standing over it all
                // on its hill, then west across the canal and down over the red roofs of the Old
                // Town into Wedding Square. Each quarter's name comes up as the camera crosses it.
                Narrator.Card(null, null);
                Caption(game, "Inside it lay Toybox Town, seat of the Barony of the Toybox, which was having the finest morning of its life. The Mayor was getting married.");
                float k = Ease((t - TTown) / (TBand - TTown));
                Vector3 from = outside + new Vector3(Mathf.Sin(1.2f) * 30f, -14f, 18f);
                Vector3[] route =
                {
                    from,
                    Level1Builder.MainGate + new Vector3(4f, 30f, -26f),   // over the Toybox Gate
                    new Vector3(82f, 26f, -28f),                           // up the High Street
                    new Vector3(58f, 26f, 16f),                            // over the Dye Works and Mill Square
                    new Vector3(36f, 21f, 0f),                             // across the canal
                    new Vector3(16f, 15f, -16f),                           // down into Wedding Square
                };
                Vector3 path = Route(route, k);
                Vector3 look;
                if (k < 0.3f) look = Vector3.Lerp(new Vector3(66f, 6f, -40f), new Vector3(78f, 8f, 10f), Ease(k / 0.3f));
                else if (k < 0.62f) look = Vector3.Lerp(new Vector3(78f, 8f, 10f), new Vector3(-8f, 22f, 100f), Ease((k - 0.3f) / 0.32f));
                else look = Vector3.Lerp(new Vector3(-8f, 22f, 100f), band + Vector3.up * 3f, Ease((k - 0.62f) / 0.38f));
                Shot(path, look);
                Narrator.Place(k > 0.22f && k < 0.58f ? "The Common Quarter" : k > 0.68f ? "The Old Town" : null);
                // The heralds on the gate, then the wedding bells.
                if (Crossed(TTown + (TBand - TTown) * 0.12f)) Sfx.Play(SfxId.PrizeFanfare, 0.45f);
                for (int b = 0; b < 4; b++)
                    if (Crossed(TTown + (TBand - TTown) * (0.4f + b * 0.06f))) Sfx.PlayPitched(SfxId.BigBell, 0.32f - b * 0.03f, new[] { 1f, 0.89f, 0.79f, 0.67f }[b]);
            }
            else if (t < TCrack)
            {
                Caption(game, "In Wedding Square, the town band had been practising for weeks. They had very nearly learned the tune.");
                Narrator.Place("Wedding Square");
                float k = Ease((t - TBand) / (TCrack - TBand));
                Shot(Vector3.Lerp(new Vector3(7f, 3.5f, -3f), new Vector3(-7f, 3.8f, -2f), k), band + new Vector3(0f, 2.2f, 0f));
            }
            else if (t < TSnap)
            {
                Narrator.Place(null);
                // The crack opens, and something looks in. The camera goes right up to the lid
                // for it: the Unravelled King lowering himself through the crack, head first, upside
                // down, all his eyes on the town. Then the Fray comes pouring out past him.
                float cReal = t - TCrack;
                float c = cReal * CrackAnim / (TSnap - TCrack);
                Caption(game, cReal < 5.4f ? "But then, as things so often do at the worst possible moment, something came unstitched."
                                       : "Something on the other side of the cloth had been listening. It did not care for the tune.");
                if (Crack != null)
                {
                    if (!Crack.gameObject.activeSelf) { Crack.gameObject.SetActive(true); Sfx.Play(SfxId.Unravel, 0.7f); }
                    Crack.localScale = crackScale * UIKit.EaseOutBack(Mathf.Clamp01(c / 0.7f));
                }
                Vector3 masterHead = CrackPos + new Vector3(3f, -17f, -1.2f);
                if (Master != null)
                {
                    float lowered = Mathf.Clamp01((c - 0.6f) / 1.8f), raised = Mathf.Clamp01((c - 5.2f) / 1.4f);
                    bool show = lowered > 0f && raised < 1f;
                    if (Master.gameObject.activeSelf != show) Master.gameObject.SetActive(show);
                    if (c > 0.6f && c < 0.7f) Sfx.Play(SfxId.GateRumble, 0.5f);
                    Master.localScale = new Vector3(3.5f, 3.5f * Mathf.Max(0.01f, Mathf.SmoothStep(0f, 1f, lowered) * (1f - Mathf.SmoothStep(0f, 1f, raised))), 3.5f);
                }
                Vector3 above = band + new Vector3(0f, 7f, 0f);
                blobHover = above;
                Vector3 bp = CrackPos + Vector3.back * 2f;
                if (c > 4f)
                {
                    if (Blob != null && !Blob.gameObject.activeSelf)
                    {
                        Blob.gameObject.SetActive(true);
                        FxBurst.Spawn(FxBurst.Kind.Threads, CrackPos, SnarlKnot.FrayDark);
                    }
                    float k = Ease((c - 4f) / (CrackAnim - 4f));
                    // A swooping curve down from the lid to over the bandstand.
                    Vector3 mid = new Vector3(14f, 30f, 45f);
                    bp = Vector3.Lerp(Vector3.Lerp(CrackPos + Vector3.back * 2f, mid, k), Vector3.Lerp(mid, above, k), k);
                    if (Blob != null) Blob.position = bp;
                }
                if (c < 4.6f)
                {
                    // Close on the lid: a slow push in on him.
                    float k = Ease(c / 4.6f);
                    Vector3 from = CrackPos + new Vector3(-8f, -14f, -34f), to = CrackPos + new Vector3(-4f, -16f, -22f);
                    Shot(Vector3.Lerp(from, to, k), Vector3.Lerp(CrackPos + Vector3.down * 4f, masterHead, Mathf.SmoothStep(0f, 1f, (c - 0.6f) / 2f)));
                }
                else
                {
                    // Down at the bandstand, looking up as the Fray comes swooping in.
                    float k = Ease((c - 4.6f) / (CrackAnim - 4.6f));
                    Shot(Vector3.Lerp(new Vector3(-3f, 5f, -5f), new Vector3(0f, 6f, -9f), k), Vector3.Lerp(bp + Vector3.up * 2f, bp, k));
                }
            }
            else if (t < THill)
            {
                // The Fray over the bandstand: the music stops.
                Hover();
                if (!snapped && t > TSnap + 0.5f) Snap(game);
                Caption(game, "So it sent the Fray: the grey things that eat colour. They have never cared for music either.");
                if (Master != null && Master.gameObject.activeSelf) Master.gameObject.SetActive(false);
                Shot(Vector3.Lerp(new Vector3(0f, 5.5f, -5.5f), new Vector3(1.5f, 6.5f, -7.5f), Ease((t - TSnap) / (THill - TSnap))), band + Vector3.up * 3.6f);
            }
            else if (t < TDye)
            {
                // Follow the lute string all the way to Spindle Hill.
                Hover();
                Caption(game, "It flung the lute's only string clean across town to the top of Spindle Hill...");
                float k = Mathf.Clamp01((t - THill) / 3f);
                Vector3 p = Vector3.Lerp(streakFrom, streakTo, Ease(k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 16f;
                if (Streak != null && Streak.gameObject.activeSelf)
                {
                    if (k > 0f) Streak.rotation = Quaternion.LookRotation((p - Streak.position).normalized + Vector3.forward * 0.001f);
                    Streak.position = p;
                    if (k >= 1f)
                    {
                        Streak.gameObject.SetActive(false);
                        FxBurst.Spawn(FxBurst.Kind.Sparkle, streakTo, new Color(1f, 0.85f, 0.5f));
                    }
                }
                if (k >= 0.85f) Narrator.Place("Spindle Hill");
                // The camera chases it, then settles looking up at where it came down.
                Vector3 chase = p + new Vector3(9f, 4f, -11f);
                Vector3 settle = hill + new Vector3(15f, 5f, -16f);
                Shot(Vector3.Lerp(chase, settle, Ease((k - 0.6f) / 0.4f)), Vector3.Lerp(p, hill, Ease((k - 0.6f) / 0.4f)));
            }
            else if (t < TVane)
            {
                // The Dye Works, where the cure for the trumpet is.
                Hover();
                Narrator.Place("The Dye Works");
                Caption(game, "...gummed up the trumpet so thoroughly that only valve dew from the Dye Works will ever cure it...");
                float k = Ease((t - TDye) / (TVane - TDye));
                Shot(dye + Vector3.Lerp(new Vector3(-20f, 13f, -22f), new Vector3(-12f, 9f, -19f), k), dye + new Vector3(0f, 5f, 0f));
            }
            else if (t < TKnot)
            {
                // Wisp is blown away south to the weathervane; the camera goes with him.
                Hover();
                Caption(game, "...and blew poor Wisp the piper up onto the weathervane, where he is being very brave about it.");
                float k = Mathf.Clamp01((t - TVane - 0.3f) / 3f);
                Vector3 look = wispTo;
                if (Director.Piper != null && Director.Piper.gameObject.activeSelf && !wispGone)
                {
                    Vector3 p = Vector3.Lerp(wispFrom, wispTo, Ease(k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 10f;
                    Director.Piper.transform.position = p;
                    Director.Piper.transform.rotation = Quaternion.Euler(t * 400f, t * 220f, 0f);
                    look = p;
                    if (k >= 1f)
                    {
                        wispGone = true;
                        Director.Piper.gameObject.SetActive(false);
                        if (Director.StrandedPiper != null) Director.StrandedPiper.gameObject.SetActive(true);
                        FxBurst.Spawn(FxBurst.Kind.Puff, wispTo, Color.white);
                    }
                }
                if (k >= 0.85f) Narrator.Place("The Weathervane");
                else Narrator.Place(null);
                Vector3 chase = look + new Vector3(-8f, 3f, 12f);
                Vector3 settle = wispTo + new Vector3(-7f, 2.5f, 9f);
                Shot(Vector3.Lerp(chase, settle, Ease((k - 0.6f) / 0.4f)), look);
            }
            else if (t < TCouple)
            {
                Narrator.Place(null);
                if (t < TKnot + 4.9f) Caption(game, "Then it tied itself in a smug little knot around the clock tower...");
                else Caption(game, "...and the colour drained out of everything it touched.");
                Vector3 knotPos = Director.TowerKnot != null ? Director.TowerKnot.position : new Vector3(0f, 19f, 22.1f);
                float k = Ease(Mathf.Clamp01((t - TKnot) / 2f));
                if (Blob != null && Blob.gameObject.activeSelf)
                {
                    Blob.position = Vector3.Lerp(blobHover, knotPos, k);
                    if (t > TKnot + 2f)
                    {
                        float sc = 1f - Mathf.Clamp01((t - TKnot - 2f) / 0.6f);
                        Blob.localScale = Vector3.one * Mathf.Max(0.01f, sc);
                        if (sc <= 0f) Blob.gameObject.SetActive(false);
                    }
                }
                if (!knotTied && t > TKnot + 2f)
                {
                    knotTied = true;
                    if (Director.TowerKnot != null) { Director.TowerKnot.gameObject.SetActive(true); Director.TowerKnot.localScale = Vector3.zero; }
                    FxBurst.Spawn(FxBurst.Kind.Threads, knotPos, SnarlKnot.FrayDark);
                    Sfx.Play(SfxId.Unravel, 0.8f);
                    // The clock's own bell, smothered: one low, dull toll.
                    Sfx.PlayPitched(SfxId.BigBell, 0.55f, 0.5f);
                    foreach (var kv in Director.Regions) kv.Value.GrowFray();
                    if (Director.SquareRegion != null) Director.SquareRegion.GrowFray();
                }
                if (knotTied && Director.TowerKnot != null)
                    Director.TowerKnot.localScale = knotScale * UIKit.EaseOutBack(Mathf.Clamp01((t - TKnot - 2f) / 0.8f));
                // Pulling back and up, so you see the grey spreading out over the town.
                float pull = Ease((t - TKnot) / (TCouple - TKnot));
                Shot(Vector3.Lerp(new Vector3(7f, 7f, -2f), new Vector3(10f, 24f, -30f), pull), Vector3.Lerp(blobHover, knotPos, Mathf.Clamp01(k * 1.3f)));
            }
            else if (t < TPatch)
            {
                Caption(game, "No band, no music. No music, no wedding. And the Baron away at court, of all times. It was all a dreadful pickle.");
                // From the empty wedding arch and the grey square, slowly in on the couple.
                Vector3 couple = (Director.MayorSpot + Director.BrideSpot) * 0.5f;
                float k = Ease((t - TCouple) / (TPatch - TCouple));
                Shot(Vector3.Lerp(couple + new Vector3(1.5f, 4.6f, -11f), couple + new Vector3(0f, 2.1f, -4.8f), k), couple + Vector3.Lerp(new Vector3(0f, 2.4f, 0f), new Vector3(0f, 1.4f, 0f), k));
            }
            else if (t < TEnd)
            {
                // Patch, who has only just landed.
                Narrator.Place("Landing Meadow");
                Caption(game, "Fortunately, somebody small and woolly had just dropped in. Go and talk to the toys, Patch. They'll know what the band needs.");
                Vector3 patch = game.Player.transform.position;
                Vector3 fwd = game.Player.transform.forward;
                float k = Ease((t - TPatch) / (TEnd - TPatch));
                Shot(patch + Quaternion.AngleAxis(Mathf.Lerp(150f, 180f, k), Vector3.up) * fwd * -Mathf.Lerp(9f, 6f, k) + Vector3.up * Mathf.Lerp(5f, 2.6f, k), patch + Vector3.up * 1.1f);
            }
            else Finish(game);
            if (finished) return;
            Act(game);
            Frame(game, udt);
        }

        // When each part of the story starts, in seconds.
        // (Each part lasts long enough for its line to be written out and then read: about a
        // second for every 34 letters, plus nearly three to read it.)
        const float TTown = 6.5f, TBand = 12.5f, TCrack = 18f, TSnap = 29f, THill = 34.5f, TDye = 39.5f, TVane = 45.5f, TKnot = 51.5f, TCouple = 61f, TPatch = 66.2f, TEnd = 73.2f;
        // The crack scene was made to last seven seconds; it's played out over the longer time.
        const float CrackAnim = 7f;

        // The Fray hanging over the bandstand, twitching.
        void Hover()
        {
            // (On the clock, not the story, so it keeps twitching while he finishes a line.)
            float tt = Time.time;
            if (Blob != null) Blob.position = blobHover + new Vector3(Mathf.Sin(tt * 5f) * 0.4f, Mathf.Sin(tt * 3.3f) * 0.3f, 0f);
        }

        Vector3 Bandstand()
        {
            return Director.Drummer != null ? Director.Drummer.transform.position + new Vector3(0f, 0f, -2.8f) : new Vector3(0f, 0.9f, 7f);
        }

        // The moment the music stops.
        void Snap(PatchworkGame game)
        {
            snapped = true;
            MusicPlayer.SetBand(false, false, false);
            MusicPlayer.SnapBand();
            Sfx.Play(SfxId.Unravel, 1f);
            Sfx.Play(SfxId.TransformFail, 0.7f);
            Sfx.PlayPitched(SfxId.Drum, 0.6f, 0.6f);   // the last beat, cut off
            if (Blob != null) FxBurst.Spawn(FxBurst.Kind.Threads, Blob.position, SnarlKnot.FrayDark);
            if (Director.Lute != null)
            {
                Director.Lute.SetInstrumentFixed(false);
                Director.Lute.Playing = false;
                streakFrom = Director.Lute.transform.position + Vector3.up * 1.2f;
                streakTo = Level1Builder.OnHill(new Vector3(-67f, 6f, 31f));
                if (Streak != null) { Streak.position = streakFrom; Streak.gameObject.SetActive(true); }
            }
            if (Director.Trumpet != null)
            {
                Director.Trumpet.SetInstrumentFixed(false);
                Director.Trumpet.Playing = false;
                FxBurst.Spawn(FxBurst.Kind.Puff, Director.Trumpet.transform.position + Vector3.up * 1.2f, new Color(0.6f, 0.58f, 0.62f));
            }
            if (Director.Piper != null)
            {
                Director.Piper.Playing = false;
                wispFrom = Director.Piper.transform.position;
                wispTo = Director.StrandedPiper != null ? Director.StrandedPiper.transform.position : new Vector3(1.4f, 16f, -71.2f);
            }
        }

        void Finish(PatchworkGame game)
        {
            NarratorVoice.Stop();   // (skipped part-way through a line)
            finished = true;
            active = false;
            if (Master != null) Master.gameObject.SetActive(false);
            if (Blob != null) Blob.gameObject.SetActive(false);
            if (Streak != null) Streak.gameObject.SetActive(false);
            if (Crack != null) { Crack.gameObject.SetActive(true); Crack.localScale = crackScale; }
            if (Director.TowerKnot != null) { Director.TowerKnot.gameObject.SetActive(true); Director.TowerKnot.localScale = knotScale; }
            foreach (var kv in Director.Regions) kv.Value.ShowFrayNow();
            if (Director.SquareRegion != null) Director.SquareRegion.ShowFrayNow();
            if (Director.Piper != null)
            {
                Director.Piper.transform.position = Director.Drummer != null ? Director.Drummer.transform.position + new Vector3(0f, 0f, -2.4f) : new Vector3(0f, 0.9f, 7.4f);
                Director.Piper.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (Director.StrandedPiper != null) Director.StrandedPiper.gameObject.SetActive(true);
            // Back to how the town really is now (broken instruments, the band's music gone).
            Director.ApplySavedState();
            GameState.SetHintSeen(SeenKey);
            game.CutsceneCaption = null;
            RenderOptimizer.SetFarView(false);
            LevelLook.SetMiniature(true);
            ToyNpc.Focus = null;
            // Wipe out of the story and back into the game (skipped or not).
            iris = 1f;
            game.CutsceneIris = 1f;
            Narrator.Card(null, null);
            Narrator.Place(null);
            game.CutsceneSkipFill = 0f;
            game.EndCutscene();
            Narrator.Say("Three things lost, in three corners of town. I do hope you brought sensible shoes.");
        }

        // Did the story just pass this moment (this frame)?
        bool Crossed(float at) { return prevT < at && t >= at; }

        // A smooth path through the points (Catmull-Rom), k from 0 to 1 along it.
        static Vector3 Route(Vector3[] p, float k)
        {
            int n = p.Length - 1;
            float f = Mathf.Clamp01(k) * n;
            int i = Mathf.Min(n - 1, Mathf.FloorToInt(f));
            float u = f - i;
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(n, i + 2)];
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
        }

        // When the caption changes next (after t).
        static readonly float[] Beats = { TTown, TBand, TCrack, TCrack + 5.4f, TSnap, THill, TDye, TVane, TKnot, TKnot + 4.9f, TCouple, TPatch, TEnd };
        static float NextBeat(float at)
        {
            foreach (float b in Beats) if (b > at) return b;
            return float.MaxValue;
        }

        int paceShot = -1;
        bool paceSet;
        float pace = 1f;

        float StoryPace()
        {
            int shot = 0;
            foreach (float b in Beats) if (t >= b) shot++;
            if (shot != paceShot) { paceShot = shot; paceSet = false; pace = 1f; }
            float left = NextBeat(t) - t;
            if (!paceSet && NarratorVoice.Speaking)
            {
                // (Worked out once, as soon as he starts the shot's line.)
                pace = Mathf.Clamp(left / (NarratorVoice.Remaining + 0.6f), 0.4f, 1f);
                paceSet = true;
            }
            // Never cut away while he's mid-sentence.
            if (NarratorVoice.Speaking && left < 0.1f) return 0f;
            return pace;
        }

        // ------------------------------------------------------------------ Direction
        // Each shot says where it wants the camera (Shot); Frame then films it the way a
        // storybook cutscene would: a slow, floaty hand-held drift that never quite stops (even
        // while he finishes a line), a gentle push in while it waits, a smooth glide when a shot
        // moves on within the same place, a round stitched wipe between places, and the soft
        // focus coming in on the close-ups. Act makes the toys react to what's happening.

        Vector3 shotPos, shotLook, camPos, camLook, glideFromPos, glideFromLook, lastShotPos;
        bool haveCam, snapCam, irisClosing, holding;
        float glide = 1f, glideTime = 1.2f, iris, push, holdTime, prevT, noteTimer;
        int lastShot = -1;

        // (Leaving the level mid-wipe mustn't leave the screen dark.)
        void OnDestroy()
        {
            var g = PatchworkGame.Instance;
            if (iris > 0f && g != null) g.CutsceneIris = 0f;
        }

        void Shot(Vector3 pos, Vector3 look)
        {
            shotPos = pos;
            shotLook = look;
        }

        // The places the story moves to somewhere new (rather than gliding on): a wipe.
        static bool IsWipe(float b)
        {
            return b == TBand || b == TCrack || b == TDye || b == TVane || b == TKnot || b == TCouple || b == TPatch || b == TEnd;
        }

        // The story has just reached this moment (this frame).
        bool Cue(float when)
        {
            return prevT < when && t >= when;
        }

        void Frame(PatchworkGame game, float udt)
        {
            int shot = 0;
            foreach (float b in Beats) if (t >= b) shot++;
            bool newShot = shot != lastShot;
            lastShot = shot;
            if (!haveCam || snapCam)
            {
                // Behind the wipe: straight there.
                camPos = shotPos;
                camLook = shotLook;
                glide = 1f;
                push = 0f;
                holdTime = 0f;
                haveCam = true;
                snapCam = false;
            }
            else
            {
                // A new shot in the same place, or the shot itself jumping somewhere (the Fray
                // swooping down from the lid): glide over rather than cut.
                if (newShot || (shotPos - lastShotPos).sqrMagnitude > 36f)
                {
                    glideFromPos = camPos;
                    glideFromLook = camLook;
                    glide = 0f;
                    holdTime = 0f;
                    // (Further to go, a little longer to get there, so it never whips.)
                    glideTime = Mathf.Clamp(0.8f + Vector3.Distance(camPos, shotPos) / 45f, 0.8f, 1.9f);
                }
                glide = Mathf.MoveTowards(glide, 1f, udt / glideTime);
                float g = Ease(glide);
                camPos = glide < 1f ? Vector3.Lerp(glideFromPos, shotPos, g) : shotPos;
                camLook = glide < 1f ? Vector3.Lerp(glideFromLook, shotLook, g) : shotLook;
            }
            lastShotPos = shotPos;

            float dist = Mathf.Max(0.5f, Vector3.Distance(camPos, camLook));
            // Waiting for him to finish a line: creep in a little, so the picture stays alive.
            // (The hand-held float and the soft focus are added by the game, for every cutscene.)
            holdTime = holding ? holdTime + udt : 0f;
            float wantPush = Mathf.Min(holdTime, 5f) * 0.014f * dist;
            push = Mathf.Lerp(push, wantPush, 1f - Mathf.Exp(-2.5f * udt));
            Vector3 fwd = (camLook - camPos) / dist;
            game.SetCutsceneCamera(camPos + fwd * push, camLook);
        }

        // The toys are part of the story too: they play, jump, look round at whatever's
        // happening and show how they feel, like a puppet show behind the Storyteller.
        void Act(PatchworkGame game)
        {
            var d = Director;
            if (t >= TBand && t < TCrack + 2f)
            {
                // Practising: little notes popping up off the band in time.
                noteTimer -= Time.deltaTime;
                if (noteTimer <= 0f)
                {
                    noteTimer = Random.Range(0.45f, 0.85f);
                    var players = new[] { d.Lute, d.Trumpet, d.Piper, d.Drummer };
                    var who = players[Random.Range(0, players.Length)];
                    if (who != null && who.gameObject.activeInHierarchy && who.Playing) Emote.Show(who.HeadPosition + Vector3.up * 0.4f, Emote.Kind.Note);
                }
            }
            // "...very nearly learned the tune": one honk from the trumpet, and the drummer
            // jumps at it.
            if (Cue(TBand + (TCrack - TBand) * 0.72f))
            {
                Sfx.PlayPitched(SfxId.Squeak, 0.32f, 0.62f);
                if (d.Trumpet != null) Emote.Show(d.Trumpet.HeadPosition + Vector3.up * 0.4f, Emote.Kind.Surprise);
                if (d.Drummer != null) d.Drummer.Hop(4f);
            }
            // Everyone in town turns to look at whatever the Fray is up to.
            if (t >= TCrack + 5.4f && t < TCouple)
            {
                Vector3? focus = null;
                if (Streak != null && Streak.gameObject.activeSelf) focus = Streak.position;
                else if (t >= TVane && t < TKnot && d.Piper != null && d.Piper.gameObject.activeSelf) focus = d.Piper.transform.position;
                else if (Blob != null && Blob.gameObject.activeSelf) focus = Blob.position;
                else if (t >= TKnot && d.TowerKnot != null) focus = d.TowerKnot.position;
                if (focus.HasValue) ToyNpc.Focus = focus;
            }
            // The music stops: they all jump out of their skins.
            if (Cue(TSnap + 0.55f))
            {
                if (game.CameraRig != null) game.CameraRig.Kick(0.35f);
                foreach (var n in new[] { d.Lute, d.Trumpet, d.Piper, d.Drummer, d.Mayor, d.Bride })
                    if (n != null && n.gameObject.activeInHierarchy) n.Startle();
            }
            // The happy couple, and their wedding with no band.
            if (Cue(TCouple + 0.05f)) ToyNpc.Focus = null;
            if (Cue(TCouple + 0.5f))
            {
                if (d.Mayor != null) Emote.Show(d.Mayor.HeadPosition + Vector3.up * 0.4f, Emote.Kind.Heart);
                if (d.Bride != null) d.Bride.Hop(3f);
            }
            if (Cue(TCouple + 0.9f) && d.Bride != null) Emote.Show(d.Bride.HeadPosition + Vector3.up * 0.4f, Emote.Kind.Heart);
            if (Cue(TCouple + (TPatch - TCouple) * 0.6f))
            {
                // "...a dreadful pickle": a sorry little sigh from the Mayor.
                if (d.Mayor != null) d.Mayor.Hop(2.2f);
                Sfx.PlayPitched(SfxId.Babble4, 0.22f, 0.55f);
            }
            // And Patch, who gives the camera a wave.
            if (Cue(TPatch + 0.7f) && game.Player != null)
            {
                game.Player.Visuals.Wave();
                game.Player.Visuals.PunchScale(new Vector3(0.9f, 1.12f, 0.9f));
                Sfx.Voice(SfxId.VoiceYay, game.Player.Forms.Current, 0.24f);
            }
        }

        static void Caption(PatchworkGame game, string text)
        {
            if (game.CutsceneCaption != text) game.CutsceneCaption = text;
        }

        static float Ease(float k)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
        }
    }
}
