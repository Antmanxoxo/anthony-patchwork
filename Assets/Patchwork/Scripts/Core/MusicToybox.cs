using UnityEngine;

namespace Patchwork
{
    public enum MusicTrack { Skiff, Toybox, Pod, Museum }

    // Toybox Town's own soundtrack: "The Patchwork Crown", a grand overture and a medieval
    // dance with a storybook sparkle (see the notes on ComposeToybox). It's built in layers that match the town band:
    //   Bed     - always on (the drummer's the only one whose instrument still works)
    //   Lute    - on once the lute's string is found
    //   Trumpet - on once the trumpet's valves are oiled
    //   Pipe    - on once the piper is home
    public partial class MusicPlayer
    {
        enum ToyStem { Bed, Lute, Trumpet, Pipe }
        const int ToyStemCount = 4;
        // Dotted crotchets a minute (the piece is in 6/8): the beat the town's toys bob to.
        public const float ToyBpm = 76f;

        static AudioClip[] toyStems;
        AudioSource[] toySources;
        AudioLowPassFilter[] toyFilters;
        MusicTrack track = MusicTrack.Skiff;
        float toyMix;
        readonly float[] toyLayer = { 1f, 0f, 0f, 0f };
        readonly bool[] toyWant = { true, false, false, false };

        public static void SetTrack(MusicTrack t)
        {
            if (instance == null) return;
            instance.track = t;
            if (t == MusicTrack.Toybox) instance.StartToybox();
            if (t == MusicTrack.Pod) instance.StartPod();
            if (t == MusicTrack.Museum) instance.StartMuseum();
        }

        // Which band layers are playing in Toybox Town.
        public static void SetBand(bool lute, bool trumpet, bool pipe)
        {
            if (instance == null) return;
            instance.toyWant[(int)ToyStem.Lute] = lute;
            instance.toyWant[(int)ToyStem.Trumpet] = trumpet;
            instance.toyWant[(int)ToyStem.Pipe] = pipe;
        }

        // Jump the band layers straight to their state (no fade), e.g. when the level loads.
        public static void SnapBand()
        {
            if (instance == null) return;
            for (int i = 1; i < ToyStemCount; i++) instance.toyLayer[i] = instance.toyWant[i] ? 1f : 0f;
        }

        void StartToybox()
        {
            if (toySources != null) return;
            if (toyStems == null || toyStems[0] == null) toyStems = ComposeToybox();
            toySources = new AudioSource[ToyStemCount];
            toyFilters = new AudioLowPassFilter[ToyStemCount];
            for (int i = 0; i < ToyStemCount; i++)
            {
                var go = new GameObject("Music Toybox " + (ToyStem)i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.clip = toyStems[i];
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = SilentVolume;
                src.priority = 0;
                src.ignoreListenerPause = true;
                toyFilters[i] = go.AddComponent<AudioLowPassFilter>();
                toySources[i] = src;
            }
            StartTogether(toySources, 0);
        }

        // Fades between the Skiff music and the level track. Returns how loud the Skiff music should be.
        float UpdateLevelTrack(float udt)
        {
            float want = track == MusicTrack.Toybox ? 1f : 0f;
            toyMix = Mathf.MoveTowards(toyMix, want, udt / 1.5f);
            if (toySources != null)
            {
                for (int i = 0; i < ToyStemCount; i++)
                {
                    if (toySources[i] == null) continue;
                    toyLayer[i] = Mathf.MoveTowards(toyLayer[i], toyWant[i] ? 1f : 0f, udt / 2f);
                    float gain = Mathf.Sin(toyLayer[i] * Mathf.PI * 0.5f);
                    toySources[i].volume = Mathf.Max(SilentVolume, master * gain * Mathf.Sin(toyMix * Mathf.PI * 0.5f));
                    toyFilters[i].cutoffFrequency = cutoff;
                }
                // Back on the Skiff and fully faded: stop the town band.
                if (toyMix <= 0f && track != MusicTrack.Toybox)
                {
                    foreach (var s in toySources) if (s != null) Destroy(s.gameObject);
                    toySources = null;
                }
            }
            return Mathf.Cos(toyMix * Mathf.PI * 0.5f);
        }

        // ------------------------------------------------------------------ Composition
        //
        // "The Patchwork Crown": a grand overture, then a medieval dance with a storybook sparkle
        // on it. 6/8, 76 dotted crotchets a minute, mostly D Dorian, 64 bars:
        //   Overture (1-8)   the Crown theme: a boom of drums, a tolling bell, timpani, the
        //                    choir, shivering strings, and the theme on low horns, strings and
        //                    (for its answer) flutes; then it falls away to a twinkle
        //   A        (9-16)  the town: a lilting dance on fiddle and recorder over the
        //                    hurdy-gurdy's drone, the lute, a frame drum and tambourine
        //   A'      (17-24)  again, the hurdy-gurdy joining an octave down, lifting into...
        //   B       (25-32)  the soaring part: strings and flute up high, a choir, harp
        //                    rolling, the heralds' countermelody and timpani every bar
        //   C       (33-40)  a starlit interlude in D major: celesta, music box, a low flute
        //   March   (41-48)  the knights ride out: the Crown theme in the minor, cellos
        //                    driving underneath, snare and timpani, a fife over the top
        //   Dance   (49-56)  the inn: hurdy-gurdy, shawm and recorder, strummed lute,
        //                    sackbuts on the off-beat, tambourine on every quaver
        //   Coda    (57-64)  up a step into E for the town tune with the whole band, and a
        //                    great roll back up into the overture
        // Times are counted in quavers (six a bar). The bed (always playing) is the whole piece
        // on its own. Each band member found adds a layer:
        //   Lute    - the lute's picking and strumming, harp in the overture and the soaring
        //             part, and harp glissandos into each new part
        //   Trumpet - the heralds: the Crown theme on horns, calls at the big moments, sackbuts,
        //             the countermelody when it soars, chords in the coda
        //   Pipe    - recorder, flute, fife and shawm singing the tune, and trills into the
        //             soaring part and the coda
        // Inspired by the court-and-tavern music of old Bohemia, by the choirs and tolling bells
        // of dark fantasy epics, and by the starry, sweeping waltzes of storybook space
        // adventures.

        static readonly string[] ToyChords =
        {
            // Overture (bars 1-8)
            "Dm", "C", "Bb", "A", "Dm", "C", "Gm", "A",
            // A, A' (9-24)
            "Dm", "C", "Dm", "Am", "F", "C", "G", "A",
            "Dm", "C", "Dm", "Am", "Bb", "C", "A7", "Dm",
            // B, C (25-40)
            "Bb", "F", "C", "Dm", "Bb", "F", "Gm", "A",
            "D", "C", "G", "D", "Bm", "C", "Em", "A",
            // March, dance (41-56)
            "Dm", "Bb", "C", "Dm", "Gm", "Dm", "Bb", "A",
            "Dm", "C", "Dm", "C", "F", "C", "Dm C", "A",
            // Coda (57-64), in E
            "Em", "D", "Em", "Bm", "G", "D", "C", "D",
        };

        // One bar per entry, lengths in quavers (6 a bar).
        static readonly string[] ToyTune =
        {
            // Overture: the Crown theme
            "D4:2 F4:1 A4:3", "G4:2 E4:1 C5:3", "Bb4:2 A4:1 F4:3", "E4:3 C#4:2 E4:1",
            "A4:2 D5:1 F5:3", "E5:2 D5:1 C5:3", "D5:2 Bb4:1 G4:3", "A4:6",
            // A: the town dance
            "D5:2 E5:1 F5:2 A5:1", "G5:2 F5:1 E5:2 C5:1", "D5:2 E5:1 F5:2 G5:1", "A5:3 E5:2 r:1",
            "F5:2 G5:1 A5:2 C6:1", "C6:2 B5:1 G5:2 E5:1", "D5:2 G5:1 B5:2 A5:1", "A5:3 C#5:2 E5:1",
            // A'
            "D5:2 E5:1 F5:2 A5:1", "G5:2 F5:1 E5:1 D5:1 C5:1", "D5:2 E5:1 F5:1 G5:1 A5:1", "C6:2 B5:1 A5:2 G5:1",
            "D5:2 F5:1 Bb5:2 A5:1", "G5:2 E5:1 C6:2 B5:1", "A5:2 G5:1 E5:2 C#5:1", "D5:3 A5:1 Bb5:1 C6:1",
            // B: soaring
            "D6:3 F6:2 D6:1", "C6:4 A5:2", "G5:2 C6:1 E6:2 G6:1", "F6:3 D6:2 E6:1",
            "D6:3 Bb5:2 D6:1", "C6:2 A5:1 F5:2 A5:1", "Bb5:2 D6:1 G6:2 F6:1", "E6:3 C#6:2 A5:1",
            // C: starlit
            "F#5:3 A5:3", "G5:3 E5:3", "D5:2 G5:1 B5:3", "A5:6",
            "F#5:2 B5:1 D6:3", "C6:2 B5:1 G5:3", "B5:2 G5:1 E5:3", "E5:3 C#5:2 A4:1",
            // March: the Crown theme in the minor
            "D4:2 F4:1 A4:3", "Bb4:2 A4:1 F4:3", "G4:2 E4:1 C5:3", "D5:2 A4:1 F4:3",
            "G4:2 Bb4:1 D5:3", "F5:2 E5:1 D5:3", "D5:2 C5:1 Bb4:3", "A4:3 C#5:2 E5:1",
            // Dance
            "A5:1 G5:1 F5:1 D5:1 E5:1 F5:1", "E5:1 F5:1 G5:1 C5:1 E5:1 G5:1", "A5:1 B5:1 A5:1 F5:1 G5:1 E5:1", "G5:1 E5:1 C5:1 E5:1 G5:1 C6:1",
            "A5:1 C6:1 A5:1 F5:1 A5:1 C6:1", "C6:1 B5:1 C6:1 G5:1 E5:1 G5:1", "D6:1 C6:1 A5:1 C6:1 B5:1 G5:1", "A5:2 E5:1 C#5:2 E5:1",
            // Coda, up a step in E
            "E5:2 F#5:1 G5:2 B5:1", "A5:2 G5:1 F#5:2 D5:1", "E5:2 F#5:1 G5:2 A5:1", "B5:3 F#5:2 r:1",
            "G5:2 A5:1 B5:2 D6:1", "D6:2 C#6:1 A5:2 F#5:1", "E6:3 G6:2 E6:1", "F#6:3 A6:3",
        };

        // The heralds' countermelody under the soaring part (bars 25-32).
        static readonly string[] ToyHornsB =
        {
            "F4:3 Bb4:3", "A4:6", "G4:3 C5:3", "A4:3 D5:3", "F4:3 Bb4:3", "C5:6", "D5:3 Bb4:3", "C#5:3 E5:3",
        };

        // The first bar of each part after the overture.
        static readonly int[] ToyStarts = { 8, 16, 24, 32, 40, 48, 56 };

        // Which part a bar belongs to: 0 overture, 1 A, 2 A', 3 B (soaring), 4 C (starlit),
        // 5 march, 6 dance, 7 coda.
        static int ToySection(int bar)
        {
            int s = 0;
            for (int i = 0; i < ToyStarts.Length; i++) if (bar >= ToyStarts[i]) s = i + 1;
            return s;
        }

        static bool ToySectionStart(int bar) { return System.Array.IndexOf(ToyStarts, bar) >= 0; }

        // The scale each part is in (as pitch classes), for the shawm's harmony and the grace
        // notes: D Dorian, and E Dorian for the coda.
        static readonly int[] DDorian = { 2, 4, 5, 7, 9, 11, 0 };
        static readonly int[] EDorian = { 4, 6, 7, 9, 11, 1, 2 };

        // The note a third under this one, in the scale.
        static int ThirdBelow(int m, int[] scale)
        {
            int pc = m % 12;
            int i = System.Array.IndexOf(scale, pc);
            if (i < 0) return m - 3;
            int t = scale[(i + 5) % 7];
            return m - ((pc - t + 12) % 12);
        }

        // The next note up the scale.
        static int StepUp(int m, int[] scale)
        {
            for (int k = 1; k <= 3; k++)
                if (System.Array.IndexOf(scale, (m + k) % 12) >= 0) return m + k;
            return m + 2;
        }

        // Flutes and horns take a moment to "speak", so their notes are started this much early
        // and their loudest point lands on the beat with the plucked and struck instruments.
        // (Without it they sound as if they're trailing behind the rest of the band.)
        const float FluteLead = 0.04f, BrassLead = 0.025f;

        static AudioClip[] ComposeToybox()
        {
            float q = 60f / (ToyBpm * 3f);   // one quaver
            const int Bar = 6;
            int bars = ToyChords.Length;
            int n = Mathf.CeilToInt(q * Bar * bars * Rate);
            var data = new float[ToyStemCount][];
            for (int i = 0; i < ToyStemCount; i++) data[i] = new float[n];
            var bed = data[(int)ToyStem.Bed];
            var lute = data[(int)ToyStem.Lute];
            var brass = data[(int)ToyStem.Trumpet];
            var pipe = data[(int)ToyStem.Pipe];

            // ----- Drones: the hurdy-gurdy's two strings, held under the town's parts. They stop
            // for the A-major bar at the end of a part (its C# would rub on the D), which also
            // gives each part a breath before the next.
            // (first bar, bar after the last, low note, loudness, fade-in seconds)
            float[,] drones = { { 8, 15, 50, 0.044f, 0.6f }, { 16, 22, 50, 0.044f, 0.4f }, { 32, 39, 50, 0.028f, 1.2f }, { 48, 55, 50, 0.052f, 0.3f }, { 56, 62, 52, 0.05f, 0.3f } };
            for (int d = 0; d < drones.GetLength(0); d++)
            {
                float t0 = drones[d, 0] * Bar * q, dur = (drones[d, 1] - drones[d, 0]) * Bar * q + 0.3f;
                AddDrone(bed, t0, dur, Freq(drones[d, 2]), drones[d, 3], drones[d, 4]);
                AddDrone(bed, t0, dur, Freq(drones[d, 2] + 7), drones[d, 3] * 0.7f, drones[d, 4]);
            }

            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                bool grand = section == 0 || section == 5;
                bool quiet = section == 4;
                bool big = section == 3 || section == 7;
                bool dance = section == 6;
                bool start = ToySectionStart(b);
                bool end = ToySectionStart(b + 1) || b == bars - 1;
                float b0 = b * Bar;
                var names = ToyChords[b].Split(' ');
                string first = names[0], second = names.Length > 1 ? names[1] : names[0];
                string next = ToyChords[(b + 1) % bars].Split(' ')[0];

                // ----- Bed -----
                int r1 = Root(first, 38), r2 = Root(second, 38);
                int r2b = first != second ? r2 : r1 + 7;
                if (grand)
                {
                    // Bowed basses, a whole bar, doubled an octave down at the top of each phrase.
                    AddBass(bed, b0 * q, q * 5.8f, Freq(r1), 0.085f);
                    if (b % 4 == 0) AddBass(bed, b0 * q, q * 5.8f, Freq(r1 - 12), 0.05f);
                }
                else if (quiet) AddPizz(bed, b0 * q, Freq(r1), 0.09f, 1000 + b * 4);
                else if (dance)
                {
                    AddBass(bed, b0 * q, q * 2.6f, Freq(r1), 0.085f);
                    AddBass(bed, (b0 + 3f) * q, q * 2.6f, Freq(r2b), 0.072f);
                    AddPizz(bed, (b0 + 5f) * q, Freq(r2 + 7), 0.045f, 1002 + b * 4);
                }
                else
                {
                    AddBass(bed, b0 * q, q * 2.8f, Freq(r1), 0.085f);
                    AddBass(bed, (b0 + 3f) * q, q * 2.8f, Freq(r2b), 0.068f);
                }

                for (int half = 0; half < 2; half++)
                {
                    var ch = Ch(half == 0 ? first : second, 57);
                    float h0 = b0 + half * 3f;
                    // Held strings: a warm cushion (fullest in the grand and soaring parts).
                    float pv = grand ? 0.024f : big ? 0.022f : dance ? 0.01f : quiet ? 0.012f : 0.014f;
                    foreach (int c in ch) AddPad(bed, h0 * q, q * 3f, Freq(c - 12), pv);
                    if (big || grand) AddPad(bed, h0 * q, q * 3f, Freq(ch[0] - 24), 0.018f);
                    // The choir: full in the grand parts (with the low voices), an "ah" when it
                    // soars, a hush of it under the stars.
                    if (grand)
                    {
                        foreach (int c in ch) AddChoir(bed, h0 * q, q * 3f, Freq(c), section == 5 || b >= 4 ? 0.026f : 0.018f);
                        for (int i = 0; i < 2; i++) AddChoir(bed, h0 * q, q * 3f, Freq(ch[i] - 12), 0.02f);
                    }
                    else if (big) foreach (int c in ch) AddChoir(bed, h0 * q, q * 3f, Freq(c), 0.02f);
                    else if (quiet)
                    {
                        for (int i = 0; i < 2; i++) AddChoir(bed, h0 * q, q * 3f, Freq(ch[i]), 0.011f);
                        // Celesta rippling up the chord, like stars coming out.
                        for (int e = 0; e < 3; e++) AddCelesta(bed, (h0 + e) * q, q * 1.5f, Freq(ch[e % ch.Length] + 12), 0.016f);
                    }
                }

                // Strings shivering on the root under the overture's first phrase, and the
                // cellos driving the march along.
                if (section == 0 && b < 4)
                {
                    AddTremolo(bed, b0 * q, q * 6f, Freq(r1 + 12), 0.03f);
                    AddTremolo(bed, b0 * q, q * 6f, Freq(r1 + 19), 0.02f);
                }
                if (section == 5)
                    for (int e = 0; e < 6; e++)
                        AddFiddle(bed, (b0 + e) * q, q * 0.8f, Freq(e != 3 ? r1 + 12 : r1 + 19), e % 3 == 0 ? 0.05f : 0.03f);

                // ----- Drums -----
                if (section == 0)
                {
                    // The overture's great drums: timpani on the first and fourth beats, and at the
                    // top of each phrase a boom of the bass drum and a bell tolling.
                    AddTimpani(bed, b0 * q, Freq(r1), 0.13f);
                    AddTimpani(bed, (b0 + 3f) * q, Freq(r1 + 7 < 50 ? r1 + 7 : r1 - 5), 0.09f);
                    if (b % 4 == 0)
                    {
                        AddGranCassa(bed, b0 * q, b == 0 ? 0.14f : 0.11f, 3000 + b);
                        AddBell(bed, b0 * q, Freq(50), 0.05f);
                        AddBell(bed, b0 * q, Freq(62), 0.025f);
                    }
                    if (b % 4 == 3 && b != 7)
                        for (int s = 0; s < 5; s++) AddTimpani(bed, (b0 + 3.5f + s * 0.5f) * q, Freq(Root(next, 38)), 0.04f + s * 0.02f);
                }
                else if (section == 5)
                {
                    // The march: timpani, a snare on the off-beats, a boom and a bell every four bars.
                    AddTimpani(bed, b0 * q, Freq(r1), 0.1f);
                    AddTimpani(bed, (b0 + 3f) * q, Freq(r1), 0.07f);
                    AddSnare(bed, (b0 + 2f) * q, 0.03f, 1250 + b * 2 + 2);
                    AddSnare(bed, (b0 + 5f) * q, 0.03f, 1250 + b * 2 + 5);
                    AddSnare(bed, (b0 + 4.5f) * q, 0.015f, 1270 + b);
                    if (b % 4 == 0)
                    {
                        AddGranCassa(bed, b0 * q, 0.11f, 3000 + b);
                        AddBell(bed, b0 * q, Freq(50), 0.04f);
                    }
                }
                else if (section == 1 || section == 2 || section == 7)
                {
                    // A frame drum and a tambourine, like a band in the square.
                    AddBodhran(bed, b0 * q, 0.11f, 1100 + b);
                    AddBodhran(bed, (b0 + 3f) * q, 0.075f, 1150 + b);
                    AddBodhran(bed, (b0 + 5f) * q, 0.03f, 1180 + b);
                    foreach (int e in new[] { 1, 2, 4, 5 }) AddTambourine(bed, (b0 + e) * q, section == 1 ? 0.026f : 0.04f, 1200 + b * 6 + e);
                }
                else if (dance)
                {
                    AddBodhran(bed, b0 * q, 0.12f, 1100 + b);
                    AddBodhran(bed, (b0 + 2f) * q, 0.045f, 1130 + b);
                    AddBodhran(bed, (b0 + 3f) * q, 0.09f, 1150 + b);
                    AddBodhran(bed, (b0 + 5f) * q, 0.045f, 1180 + b);
                    for (int e = 0; e < 6; e++) AddTambourine(bed, (b0 + e) * q, e % 3 == 0 ? 0.03f : 0.06f, 1200 + b * 6 + e);
                }
                else if (big)
                {
                    AddBodhran(bed, b0 * q, 0.07f, 1100 + b);
                    AddBodhran(bed, (b0 + 3f) * q, 0.045f, 1150 + b);
                    AddTimpani(bed, b0 * q, Freq(r1), 0.09f);
                    AddSnare(bed, (b0 + 2f) * q, 0.012f, 1250 + b * 2 + 2);
                    AddSnare(bed, (b0 + 5f) * q, 0.012f, 1250 + b * 2 + 5);
                }
                if (start && !quiet && !grand) AddTimpani(bed, b0 * q, Freq(r1), 0.12f);
                if (end && section != 0 && section != 4)
                {
                    // A roll swelling into the next part: snare and timpani. (The last one, back
                    // up into the overture, is the longest and biggest.)
                    bool last = b == bars - 1;
                    for (int s = 0; s < (last ? 12 : 6); s++)
                        AddSnare(bed, (b0 + (last ? 0f : 3f) + s * 0.5f) * q, (0.008f + s * 0.004f) * (last ? 1.4f : 1f), 1400 + b * 16 + s);
                    for (int s = 0; s < (last ? 10 : 5); s++)
                        AddTimpani(bed, (b0 + (last ? 1f : 3.5f) + s * 0.5f) * q, Freq(Root(next, 38)), 0.02f + s * (last ? 0.009f : 0.012f));
                }
                // Glockenspiel twinkles high up, every other bar: the storybook sparkle.
                if (b % 2 == 1 && (section == 1 || section == 2 || section == 3 || section == 7))
                {
                    var g = Ch(second, 84);
                    for (int i = 0; i < 3; i++) AddGlock(bed, (b0 + 4f + i * 0.5f) * q, Freq(g[i % g.Length]), 0.011f);
                }
                if (b == 7)
                {
                    // The overture falls away to a twinkle: the curtain going up on the town.
                    var g = Ch("D", 74);
                    for (int i = 0; i < 6; i++) AddCelesta(bed, (b0 + 3f + i * 0.5f) * q, q * 1.2f, Freq(g[i % 3] + 12 * (i / 3)), 0.02f);
                }

                // ----- Lute -----
                var lc = Ch(first, 50);
                var lc2 = Ch(second, 50);
                if (grand)
                {
                    // Big rolled chords: harp in the overture, the lute's hard strokes in the march.
                    for (int e = 0; e < 6; e += 3)
                    {
                        if (e == 3 && section != 5) break;
                        var cc = e < 3 ? lc : lc2;
                        int[] roll = { cc[0] - 12, cc[0], cc[1], cc[2], cc[0] + 12, cc[1] + 12, cc[2] + 12 };
                        for (int k = 0; k < roll.Length; k++)
                        {
                            if (section == 0) AddPluck(lute, (b0 + e) * q + k * 0.03f, q * 5f, Freq(roll[k]), 0.07f, 2100 + b * 20 + k);
                            else AddLute(lute, (b0 + e) * q + k * 0.01f, q * 2.4f, Freq(roll[k]), 0.07f, 2100 + b * 20 + e * 8 + k);
                        }
                    }
                }
                else if (dance)
                {
                    // Strummed chords on the dance's lilt: 1 . 3 4 . 6
                    int[] at = { 0, 2, 3, 5 };
                    float[] loud = { 0.05f, 0.032f, 0.045f, 0.032f };
                    for (int k = 0; k < at.Length; k++)
                    {
                        int e = at[k];
                        var cc = e < 3 ? lc : lc2;
                        int[] strum = { cc[0], cc[1], cc[2], cc[0] + 12, cc[1] + 12 };
                        for (int j = 0; j < strum.Length; j++)
                            AddLute(lute, (b0 + e) * q + j * 0.012f, q * 1.6f, Freq(strum[j]), loud[k] * 1.2f, 2100 + b * 40 + e * 6 + j);
                    }
                }
                else if (section == 3)
                {
                    // Harp, rolling up and over the chord, two octaves.
                    for (int e = 0; e < 6; e++)
                    {
                        var cc = e < 3 ? lc : lc2;
                        AddPluck(lute, (b0 + e) * q, q * 2.5f, Freq(cc[e % 3] + 12 * (e / 3) + 12), 0.075f, 2100 + b * 8 + e);
                    }
                }
                else
                {
                    // The lute picking a lilting pattern: low root, fifth, octave, third, fifth, octave.
                    for (int e = 0; e < 6; e++)
                    {
                        var cc = e < 3 ? lc : lc2;
                        int[] pat = { cc[0], cc[2], cc[0] + 12, cc[1] + 12, cc[2], cc[0] + 12 };
                        float v = (e == 0 || e == 3 ? 0.1f : 0.07f) * (quiet ? 1.1f : 1f);
                        AddLute(lute, (b0 + e) * q, q * 2.2f, Freq(pat[e]), v, 2100 + b * 8 + e);
                    }
                }
                if (end || b == 3 || b == 7)
                {
                    var into = Ch(next, 62);
                    var run = new int[12];
                    for (int i = 0; i < run.Length; i++) run[i] = into[i % 3] + 12 * (i / 3) - 12;
                    AddGliss(lute, (b0 + 4f) * q, run, q * 1.8f, 0.045f, 2500 + b * 14);
                }

                // ----- Trumpet (the heralds) -----
                if (grand)
                {
                    // The horns carry the Crown theme (with the low brass an octave under), and
                    // the trumpets ring out the chord every other bar.
                    foreach (var nt in Line(ToyTune[b], b0))
                    {
                        AddBrass(brass, nt.Beat * q - BrassLead, nt.Len * q * 0.95f, Freq(nt.Midi), 0.05f);
                        AddBrass(brass, nt.Beat * q - BrassLead, nt.Len * q * 0.95f, Freq(nt.Midi - 12), 0.04f);
                    }
                    if (b % 2 == 0 || b == 7)
                        foreach (int c in Ch(first, 62)) AddBrass(brass, b0 * q - BrassLead, q * (b == 7 ? 5.5f : 1.4f), Freq(c), 0.03f);
                }
                else if (section == 1 || section == 2)
                {
                    // Sackbuts holding a soft open fifth.
                    int r = Root(first, 50);
                    AddBrass(brass, b0 * q - BrassLead, q * 5.6f, Freq(r), 0.018f);
                    AddBrass(brass, b0 * q - BrassLead, q * 5.6f, Freq(r + 7), 0.013f);
                }
                if (b == 8 || b == 16 || b == 48 || b == 52 || b == 56)
                {
                    // A herald's call: two quick notes and a long one, then up a fifth and an
                    // octave, in fourths and fifths like trumpets from a tower.
                    int r = Root(first, 62);
                    float[] at = { 0f, 0.5f, 1f, 3f, 4f };
                    float[] len = { 0.4f, 0.4f, 1.6f, 0.9f, 1.8f };
                    float[] dv = { 0.9f, 0.8f, 1f, 0.85f, 1f };
                    int[] up = { 0, 0, 0, 7, 12 };
                    for (int k = 0; k < at.Length; k++)
                    {
                        int top = r + up[k];
                        AddBrass(brass, (b0 + at[k]) * q - BrassLead, len[k] * q, Freq(top), 0.032f * dv[k]);
                        AddBrass(brass, (b0 + at[k]) * q - BrassLead, len[k] * q, Freq(top - (k == 3 ? 7 : 5)), 0.032f * dv[k] * 0.7f);
                    }
                }
                if (section == 3)
                {
                    foreach (var nt in Line(ToyHornsB[b - 24], b0)) AddBrass(brass, nt.Beat * q - BrassLead, nt.Len * q * 0.96f, Freq(nt.Midi), 0.05f);
                    if (b == 24) foreach (int c in Ch(first, 62)) AddBrass(brass, b0 * q - BrassLead, q * 1.2f, Freq(c), 0.032f);
                }
                else if (section == 7)
                {
                    // Chords for the coda, swelling over the last two bars.
                    float swell = 1f + Mathf.Max(0, b - 61) * 0.35f;
                    foreach (int c in Ch(first, 58)) AddBrass(brass, b0 * q - BrassLead, q * 5.6f, Freq(c), 0.03f * swell);
                }
                else if (quiet && b >= 38)
                {
                    // Horns creeping back in under the end of the starlit part.
                    AddBrass(brass, b0 * q - BrassLead, q * 5.7f, Freq(Root(first, 50)), 0.016f + (b - 38) * 0.008f);
                }
                else if (dance)
                {
                    // Sackbuts on the off-beat, oom-pa style.
                    for (int k = 0; k < 2; k++)
                        foreach (int c in k == 0 ? lc : lc2) AddBrass(brass, (b0 + 1.5f + k * 3f) * q - BrassLead, q * 0.7f, Freq(c + 12), 0.009f);
                }
            }

            // ----- The tune -----
            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                var scale = section == 7 ? EDorian : DDorian;
                foreach (var nt in Line(ToyTune[b], b * Bar))
                {
                    float t = nt.Beat * q;
                    float len = nt.Len * q;
                    float f = Freq(nt.Midi);
                    // In the bed: the Crown theme on strings in octaves, celesta and music box
                    // under the stars, strings, fiddle and glockenspiel when it soars, the
                    // hurdy-gurdy at the dance, and the fiddle (with a music box twinkling on it)
                    // in the town parts.
                    if (section == 0 || section == 5)
                    {
                        AddStrings(bed, t - 0.06f, len, f, 0.036f);
                        AddStrings(bed, t - 0.06f, len, f * 0.5f, 0.026f);
                    }
                    else if (section == 4)
                    {
                        AddCelesta(bed, t, len + 0.4f, f, 0.03f);
                        AddMusicBox(bed, t, len + 0.3f, f * 0.5f, 0.012f);
                    }
                    else if (section == 3 || section == 7)
                    {
                        if (nt.Len >= 2f)
                        {
                            AddStrings(bed, t - 0.06f, len, f, 0.034f);
                            AddStrings(bed, t - 0.06f, len, f * 0.5f, 0.022f);
                        }
                        AddFiddle(bed, t, len * 0.95f, f, 0.022f);
                        AddGlock(bed, t, f, 0.02f);
                    }
                    else if (section == 6)
                    {
                        AddHurdy(bed, t, len * 0.92f, f, 0.045f);
                        AddFiddle(bed, t, len * 0.9f, f * 0.5f, 0.02f);
                    }
                    else
                    {
                        AddFiddle(bed, t, len * 0.95f, f, section == 1 ? 0.04f : 0.034f);
                        if (section == 2) AddHurdy(bed, t, len * 0.92f, f * 0.5f, 0.03f);
                        AddMusicBox(bed, t, len + 0.3f, f, 0.012f);
                    }

                    // The pipe: flutes over the overture's answer, a fife over the march, a
                    // recorder in the town parts (with a grace note into the long notes), a flute
                    // when it soars or under the stars, and a shawm a third under the recorder at
                    // the dance.
                    if (section == 0) { if (b >= 4) AddFlute(pipe, t - FluteLead, len * 0.95f + 0.05f, f * 2f, 0.05f); }
                    else if (section == 5) AddWhistle(pipe, t - FluteLead, len * 0.9f + 0.03f, f * 2f, b < 44 ? 0.03f : 0.042f);
                    else if (section == 1 || section == 2 || section == 7)
                    {
                        AddRecorder(pipe, t - FluteLead, len * 0.95f + 0.04f, f, 0.06f);
                        if (nt.Len >= 2f) AddRecorder(pipe, t - FluteLead - 0.06f, 0.06f, Freq(StepUp(nt.Midi, scale)), 0.035f);
                    }
                    else if (section == 3) AddFlute(pipe, t - FluteLead, len * 0.95f + 0.05f, f, 0.065f);
                    else if (section == 4) AddFlute(pipe, t - FluteLead, len * 0.95f + 0.05f, f * 0.5f, 0.06f);
                    else
                    {
                        AddRecorder(pipe, t - FluteLead, len * 0.9f + 0.03f, f, 0.05f);
                        AddShawm(pipe, t - FluteLead, len * 0.9f, Freq(ThirdBelow(nt.Midi, scale)), 0.04f);
                    }
                }
            }
            // Trills fluttering into the soaring part and into the coda.
            int[] trillBar = { 23, 55 }, trillNote = { 86, 88 };
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 8; i++)
                    AddRecorder(pipe, (trillBar[k] * Bar + 4f + i * 0.25f) * q - FluteLead, q * 0.26f, Freq(trillNote[k] + (i % 2 == 0 ? 0 : 2)), 0.03f);

            return FinishStems(data, "pw_toybox_", new[] { "bed", "lute", "trumpet", "pipe" }, 7500f);
        }

        // A soft string pad for held chords: like AddStrings but with a simpler tone, so a whole
        // piece of it is quick to build.
        static void AddPad(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.3f) * Rate);
            float pa = 0f, pb = 0f;
            float da = 2f * Mathf.PI * f * 1.004f / Rate, db = 2f * Mathf.PI * f * 0.996f / Rate;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((dur + 0.3f - t) / 0.3f);
                pa += da;
                pb += db;
                float w = Mathf.Sin(pa) + Mathf.Sin(pb) + 0.35f * (Mathf.Sin(pa * 2f) + Mathf.Sin(pb * 2f)) + 0.12f * Mathf.Sin(pa * 3f);
                Add(data, s0 + i, w * 0.4f * env * vol);
            }
        }

        // Brass: a stack of harmonics that brighten as the note swells, with a little vibrato.
        static void AddBrass(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.08f) * Rate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float att = Mathf.Clamp01(t / 0.05f);
                float rel = Mathf.Clamp01((dur + 0.08f - t) / 0.08f);
                float vib = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * 5.5f * t) * Mathf.Clamp01((t - 0.2f) * 3f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                float bright = 0.4f + 0.6f * att;
                float w = 0f;
                float amp = 1f;
                for (int h = 1; h <= 8; h++)
                {
                    w += Mathf.Sin(phase * h) * amp / h;
                    amp *= bright;
                }
                Add(data, s0 + i, w * att * rel * vol);
            }
        }
    }
}
