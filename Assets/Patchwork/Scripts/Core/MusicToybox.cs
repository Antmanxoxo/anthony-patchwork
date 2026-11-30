using UnityEngine;

namespace Patchwork
{
    public enum MusicTrack { Skiff, Toybox, Pod, Museum }

    // Toybox Town's own soundtrack: "Market Day in the Barony", a cosy village folk dance (see
    // the notes on ComposeToybox). It's built in layers that match the town band:
    //   Bed     - always on (the drummer's the only one whose instrument still works)
    //   Lute    - on once the lute's string is found
    //   Trumpet - on once the trumpet's valves are oiled
    //   Pipe    - on once the piper is home
    public partial class MusicPlayer
    {
        enum ToyStem { Bed, Lute, Trumpet, Pipe }
        const int ToyStemCount = 4;
        // Beats a minute (dotted crotchets: the music is a jig in 6/8): the beat the town's toys bob to.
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
        // "Market Day in the Barony": a cosy village folk dance, the sort the town band would
        // play in Wedding Square on a market morning. A jig in 6/8 (two lilting beats a bar, 76 a
        // minute), in G major, 42 bars, in a small warm room of a reverb rather than a cathedral:
        //   Tuning up (1-2)   the hurdy-gurdy's drone and the bodhran, then a pick-up into...
        //   A        (3-10)   the dance tune on the fiddle, the bass and the squeezebox going
        //                     oom-pa, oom-pa underneath
        //   A again  (11-18)  the whole band in: tambourine, the recorder doubling the tune
        //   B        (19-26)  up the hill and round the square, in E minor turning home to G
        //   C        (27-34)  quieter, evening by the canal: the hurdy-gurdy sings the tune and
        //                     the recorder answers it, the bass and drum stepping softly
        //   A last time (35-42) everyone, with the tin whistle on top and a last chord
        // The bed (always playing) is the whole piece on its own. Each band member found adds
        // a layer:
        //   Lute    - the lute, picking out the chords
        //   Trumpet - the herald's trumpet: held harmony notes and fanfares into each part
        //   Pipe    - the recorder (and the tin whistle at the end)

        static readonly string[] ToyChords =
        {
            // Tuning up
            "G", "G",
            // A
            "G", "C", "G", "D", "G", "C", "D", "G",
            // A again
            "G", "C", "G", "D", "G", "C", "D", "G",
            // B
            "Em", "C", "G", "D", "Em", "C", "D", "G",
            // C
            "Em", "Am", "D", "G", "C", "Am", "B7", "Em",
            // A last time
            "G", "C", "G", "D", "G", "C", "D", "G",
        };

        // One bar per entry, lengths in quavers (6 a bar).
        static readonly string[] ToyTune =
        {
            // Tuning up, and the pick-up
            "r:6", "r:5 D5:1",
            // A
            "G5:2 A5:1 B5:2 G5:1", "C6:2 B5:1 A5:2 G5:1", "B5:2 D6:1 B5:1 A5:1 G5:1", "A5:2 F#5:1 D5:3",
            "G5:2 A5:1 B5:2 C6:1", "E6:2 D6:1 C6:2 E6:1", "D6:1 C6:1 B5:1 A5:2 F#5:1", "G5:3 G5:2 D5:1",
            // A again, ending up on the top D
            "G5:2 A5:1 B5:2 G5:1", "C6:2 B5:1 A5:2 G5:1", "B5:2 D6:1 B5:1 A5:1 G5:1", "A5:2 F#5:1 D5:3",
            "G5:2 A5:1 B5:2 C6:1", "E6:2 D6:1 C6:2 E6:1", "D6:2 B5:1 A5:2 F#5:1", "G5:3 r:2 D6:1",
            // B
            "E6:2 B5:1 E6:2 F#6:1", "G6:2 E6:1 C6:2 E6:1", "D6:2 B5:1 G5:2 B5:1", "A5:2 B5:1 C6:1 B5:1 A5:1",
            "B5:2 E6:1 E6:2 F#6:1", "G6:2 F#6:1 E6:2 C6:1", "D6:1 C6:1 B5:1 A5:2 F#5:1", "G5:3 r:2 D5:1",
            // C
            "E5:2 G5:1 B5:3", "A5:2 C6:1 E6:3", "D6:2 C6:1 B5:1 A5:1 F#5:1", "G5:3 B5:3",
            "C6:2 B5:1 A5:2 G5:1", "A5:2 B5:1 C6:2 E6:1", "D#6:2 C6:1 B5:2 A5:1", "E5:3 r:2 D5:1",
            // A last time
            "G5:2 A5:1 B5:2 G5:1", "C6:2 B5:1 A5:2 G5:1", "B5:2 D6:1 B5:1 A5:1 G5:1", "A5:2 F#5:1 D5:3",
            "G5:2 A5:1 B5:2 C6:1", "E6:2 D6:1 C6:2 E6:1", "D6:1 C6:1 B5:1 A5:2 F#5:1", "G5:3 r:3",
        };

        // The first bar of each part after the tuning up.
        static readonly int[] ToyStarts = { 2, 10, 18, 26, 34 };

        // Which part a bar belongs to: 0 tuning up, 1 A, 2 A again, 3 B, 4 C (quiet), 5 A last time.
        static int ToySection(int bar)
        {
            int s = 0;
            for (int i = 0; i < ToyStarts.Length; i++) if (bar >= ToyStarts[i]) s = i + 1;
            return s;
        }

        // Flutes and horns take a moment to "speak", so their notes are started this much early
        // and their loudest point lands on the beat with the plucked and struck instruments.
        // (Without it they sound as if they're trailing behind the rest of the band.)
        const float FluteLead = 0.04f, BrassLead = 0.025f;

        static AudioClip[] ComposeToybox()
        {
            float q = 60f / ToyBpm / 3f;   // one quaver
            const int Bar = 6;
            int bars = ToyChords.Length;
            int n = Mathf.CeilToInt(q * Bar * bars * Rate);
            var data = new float[ToyStemCount][];
            for (int i = 0; i < ToyStemCount; i++) data[i] = new float[n];
            var bed = data[(int)ToyStem.Bed];
            var lutes = data[(int)ToyStem.Lute];
            var brass = data[(int)ToyStem.Trumpet];
            var pipe = data[(int)ToyStem.Pipe];

            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                float b0 = b * Bar;
                string name = ToyChords[b], next = ToyChords[(b + 1) % bars];
                var c = Ch(name, 55);       // the chord, from G3 up
                int r = Root(name, 43);     // its root, from G2 up
                int five = r + 7 <= 55 ? r + 7 : r - 5;
                bool full = section == 2 || section == 3 || section == 5;
                bool quiet = section == 4;
                bool last = System.Array.IndexOf(ToyStarts, b + 1) >= 0 || b == bars - 1;

                // ----- Bed: the drone, the drum, the bass, the squeezebox (and the fiddle, below) -----
                // The hurdy-gurdy's drone: G and D under the tune (E and B in the quiet part).
                int dr = quiet ? 40 : 43;
                AddDrone(bed, b0 * q, Bar * q + 0.05f, Freq(dr), quiet ? 0.035f : 0.03f, 0.4f);
                AddDrone(bed, b0 * q, Bar * q + 0.05f, Freq(dr + 7), 0.02f, 0.4f);
                // The bodhran: a jig's lilt, strong on one, softer on four, with little taps between.
                AddBodhran(bed, b0 * q, quiet ? 0.06f : 0.11f, 5000 + b * 6);
                AddBodhran(bed, (b0 + 3) * q, quiet ? 0.04f : 0.07f, 5003 + b * 6);
                if (section >= 1 && !quiet)
                {
                    AddBodhran(bed, (b0 + 2) * q, 0.035f, 5002 + b * 6);
                    AddBodhran(bed, (b0 + 5) * q, 0.035f, 5005 + b * 6);
                }
                if (full)
                {
                    AddTambourine(bed, (b0 + 3) * q, 0.05f, 5100 + b);
                    if (section == 5) AddTambourine(bed, (b0 + 5) * q, 0.03f, 5200 + b);
                }
                if (section >= 1)
                {
                    // Plucked bass on one and four, the accordion's chord on three and six
                    // (oom-pa, oom-pa); in the quiet part the accordion just holds the chord.
                    AddPizz(bed, b0 * q, Freq(r), quiet ? 0.05f : 0.075f, 5300 + b * 2);
                    AddPizz(bed, (b0 + 3) * q, Freq(five), quiet ? 0.04f : 0.055f, 5301 + b * 2);
                    if (!quiet)
                    {
                        for (int e = 2; e < 6; e += 3)
                            foreach (int m in c) AddAccordion(bed, (b0 + e) * q, q * 0.8f, Freq(m), full ? 0.022f : 0.017f);
                    }
                    else foreach (int m in c) AddAccordion(bed, b0 * q, Bar * q * 0.95f, Freq(m), 0.012f);
                }
                if (last && b != bars - 1)
                    for (int s = 0; s < 3; s++) AddBodhran(bed, (b0 + 3 + s) * q, 0.05f + s * 0.02f, 5400 + b * 3 + s);   // a little run into the next part

                // ----- Lute layer: picking out the chord, with a strum on the downbeat -----
                var lc = Ch(name, 50);
                if (section == 0)
                {
                    int[] pick = { lc[0], lc[1], lc[2], lc[0] + 12, lc[2], lc[1] };
                    for (int k = 0; k < pick.Length; k++) AddLute(lutes, (b0 + k) * q, q * 2.2f, Freq(pick[k]), 0.045f, 6000 + b * 6 + k);
                }
                else if (quiet)
                {
                    int[] pick = { lc[0] - 12, lc[0], lc[1], lc[2], lc[0] + 12, lc[2] };
                    for (int k = 0; k < pick.Length; k++) AddLute(lutes, (b0 + k) * q, q * 3f, Freq(pick[k]), 0.04f, 6000 + b * 6 + k);
                }
                else
                {
                    int[] strum = { lc[0], lc[1], lc[2], lc[0] + 12 };
                    for (int k = 0; k < strum.Length; k++) AddLute(lutes, b0 * q + k * 0.012f, q * 2.5f, Freq(strum[k]), 0.04f, 6100 + b * 8 + k);
                    int[] pick = { lc[2], lc[0] + 12, lc[1] + 12, lc[2], lc[1] };
                    for (int k = 0; k < pick.Length; k++) AddLute(lutes, (b0 + 1 + k) * q, q * 1.6f, Freq(pick[k]), 0.035f, 6200 + b * 8 + k);
                }

                // ----- Trumpet layer: the herald's trumpet, holding the band together -----
                var th = Ch(name, 62);
                if (section == 3 || section == 5)
                {
                    AddBrass(brass, b0 * q - BrassLead, q * 2.6f, Freq(th[1]), 0.022f);
                    AddBrass(brass, (b0 + 3) * q - BrassLead, q * 2.6f, Freq(th[0]), 0.018f);
                }
                if (section == 2 && b % 2 == 1) AddBrass(brass, (b0 + 3) * q - BrassLead, q * 2.8f, Freq(th[1]), 0.018f);
                if (b == 9 || b == 17 || b == 33)
                {
                    // A fanfare into the next part.
                    int t0 = Root(next, 62);
                    float[] at = { 3f, 4f, 4.5f, 5f };
                    int[] up = { 0, 0, 0, 7 };
                    for (int k = 0; k < at.Length; k++) AddBrass(brass, (b0 + at[k]) * q - BrassLead, q * (k < 3 ? 0.45f : 1.2f), Freq(t0 + up[k]), 0.024f);
                }
                if (b == bars - 1) foreach (int m in th) AddBrass(brass, b0 * q - BrassLead, q * 2.5f, Freq(m), 0.025f);
            }

            // ----- The tune -----
            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                foreach (var nt in Line(ToyTune[b], b * Bar))
                {
                    float t = nt.Beat * q;
                    float len = nt.Len * q;
                    float f = Freq(nt.Midi);
                    if (section == 4)
                    {
                        // The quiet part: the hurdy-gurdy sings it, and the recorder answers an octave up.
                        AddHurdy(bed, t, len * 0.95f, f * 0.5f, 0.07f);
                        AddRecorder(pipe, t, len * 0.95f, f, 0.05f);
                    }
                    else
                    {
                        // The fiddle has the tune, every time round.
                        AddFiddle(bed, t, len * 0.9f, f, section <= 1 ? 0.065f : 0.07f);
                        // The recorder doubles it an octave up once the band's in, and the tin
                        // whistle joins at the end; first time round it just touches the long notes.
                        if (section == 2 || section == 3 || section == 5) AddRecorder(pipe, t, len * 0.9f, f * 2f, 0.03f);
                        if (section == 5) AddWhistle(pipe, t, len * 0.85f, f * 2f, 0.018f);
                        if (section == 1 && nt.Len >= 2f) AddRecorder(pipe, t, len * 0.9f, f, 0.025f);
                    }
                }
            }

            // A warm little room rather than a cathedral: the band in the square.
            for (int i = 0; i < ToyStemCount; i++) Reverb(data[i], 0.6f, 0.45f, 0.18f);
            return FinishStems(data, "pw_toybox_", new[] { "bed", "lute", "trumpet", "pipe" }, 9000f);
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
