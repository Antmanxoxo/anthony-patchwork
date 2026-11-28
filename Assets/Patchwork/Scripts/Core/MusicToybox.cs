using UnityEngine;

namespace Patchwork
{
    public enum MusicTrack { Skiff, Toybox, Pod, Museum }

    // Toybox Town's own soundtrack: "The Patchwork Crown", a holy hymn for a cathedral-sized
    // toybox, grand but with a smile (see the notes on ComposeToybox). It's built in layers that match the town band:
    //   Bed     - always on (the drummer's the only one whose instrument still works)
    //   Lute    - on once the lute's string is found
    //   Trumpet - on once the trumpet's valves are oiled
    //   Pipe    - on once the piper is home
    public partial class MusicPlayer
    {
        enum ToyStem { Bed, Lute, Trumpet, Pipe }
        const int ToyStemCount = 4;
        // Crotchets a minute: the beat the town's toys bob to.
        public const float ToyBpm = 84f;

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
        // "The Patchwork Crown": a holy hymn for a cathedral-sized toybox, grand but with a
        // smile. 4/4, 84 crotchets a minute, D minor turning to D major, 36 bars, all of it
        // ringing in a cathedral reverb:
        //   Introit (1-4)   one great chord (organ, drums and low voices together), then bells
        //                   tolling over the organ's pedal while the low voices chant
        //   Hymn    (5-12)  the hymn tune, sung: sopranos and tenors in octaves over the organ
        //                   and a held choir, strings pulsing, a harp rolling chords and a
        //                   celesta twinkling at the end of each bar
        //   Hymn    (13-20) its answer, with the whole cathedral: full organ, the choir in all
        //                   its parts, driving strings, horns, trumpets, bells and drums
        //   Procession (21-28) the toys parade in, in D major: toy piano and glockenspiel on
        //                   the tune, plucked strings going oom-pah, flute and piccolo
        //                   skipping along, a toy-soldier snare and horns on the off-beat
        //   Gloria  (29-36) the hymn's answer once more in the major, everything at once, and
        //                   a last great chord and bells that fall back to the introit
        // The bed (always playing) is the whole piece on its own. Each band member found adds
        // a layer:
        //   Lute    - the harp: rolled chords, running arpeggios, glissandos into each part
        //   Trumpet - horns, trombones and trumpets
        //   Pipe    - the woodwinds: flutes doubling the hymn, and flute and piccolo in the
        //             procession

        static readonly string[] ToyChords =
        {
            // Introit (bars 1-4)
            "Dm", "Dm", "C", "Dm",
            // The Hymn (5-20)
            "Dm", "Bb", "C", "A", "Dm", "Gm", "Eb", "A",
            "Dm", "Bb", "F", "C", "Bb", "Gm", "A", "Dm",
            // The Procession (21-28), in D major
            "D", "G", "D", "A", "D", "G", "Em", "A",
            // Gloria (29-36), in D major
            "D", "G", "D", "A", "G", "Em", "A", "D",
        };

        // One bar per entry, lengths in crotchets (4 a bar).
        static readonly string[] ToyTune =
        {
            // Introit: the low voices' chant
            "D4:2 E4:1 F4:1", "E4:2 D4:2", "C4:1 D4:1 E4:2", "D4:4",
            // The Hymn
            "D5:3 E5:1", "F5:2 D5:2", "E5:3 G5:1", "A5:4",
            "A5:3 G5:1", "Bb5:2 G5:2", "G5:2 Eb5:2", "C#5:2 E5:1 D5:1",
            "D5:3 E5:1", "F5:2 Bb5:2", "A5:2 C6:2", "C6:3 Bb5:1",
            "D6:4", "D6:2 Bb5:1 G5:1", "A5:2 C#6:2", "D6:4",
            // The Procession: the hymn's opening turned into a march
            "D5:1 F#5:0.5 A5:0.5 D6:1 A5:1", "B5:1 G5:0.5 B5:0.5 D6:2", "A5:1 F#5:0.5 A5:0.5 D6:1 A5:1", "C#6:1 E6:1 A5:2",
            "D6:1 C#6:0.5 B5:0.5 A5:1 F#5:1", "G5:1 B5:1 D6:2", "E5:1 G5:1 B5:1 E6:1", "C#6:2 E6:1 A5:1",
            // Gloria: the hymn's answer, in the major
            "D5:3 E5:1", "G5:2 B5:2", "A5:2 D6:2", "C#6:3 B5:1",
            "D6:4", "E6:2 B5:1 G5:1", "A5:2 C#6:2", "D6:4",
        };

        // The first bar of each part after the introit.
        static readonly int[] ToyStarts = { 4, 12, 20, 28 };

        // Which part a bar belongs to: 0 introit, 1 hymn (quiet), 2 hymn (full), 3 procession, 4 gloria.
        static int ToySection(int bar)
        {
            int s = 0;
            for (int i = 0; i < ToyStarts.Length; i++) if (bar >= ToyStarts[i]) s = i + 1;
            return s;
        }

        static bool ToySectionStart(int bar) { return System.Array.IndexOf(ToyStarts, bar) >= 0; }

        // Flutes and horns take a moment to "speak", so their notes are started this much early
        // and their loudest point lands on the beat with the plucked and struck instruments.
        // (Without it they sound as if they're trailing behind the rest of the band.)
        const float FluteLead = 0.04f, BrassLead = 0.025f;

        static AudioClip[] ComposeToybox()
        {
            float q = 60f / ToyBpm;   // one crotchet
            const int Bar = 4;
            int bars = ToyChords.Length;
            int n = Mathf.CeilToInt(q * Bar * bars * Rate);
            var data = new float[ToyStemCount][];
            for (int i = 0; i < ToyStemCount; i++) data[i] = new float[n];
            var bed = data[(int)ToyStem.Bed];
            var harp = data[(int)ToyStem.Lute];
            var brass = data[(int)ToyStem.Trumpet];
            var pipe = data[(int)ToyStem.Pipe];

            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                float b0 = b * Bar;
                string name = ToyChords[b], next = ToyChords[(b + 1) % bars];
                var c = Ch(name, 57);     // the chord, from A3 up
                var lo = Ch(name, 45);    // and an octave lower
                int r = Root(name, 38);   // its root, from D2 up
                bool end = ToySectionStart(b + 1) || b == bars - 1;
                bool loud = section >= 2;

                // ----- Bed: organ, choir, strings, drums and bells -----
                // The organ: pedal (16' and 8') under the chord; just the open fifth in the introit.
                AddOrgan(bed, b0 * q, q * 4f, Freq(r - 12), loud ? 0.05f : 0.04f);
                AddOrgan(bed, b0 * q, q * 4f, Freq(r), 0.045f);
                int[] manual = section == 0 ? new[] { r + 12, r + 19 } : c;
                foreach (int m in manual) AddOrgan(bed, b0 * q, q * 4f, Freq(m), loud ? 0.04f : 0.03f);
                if (loud) foreach (int m in c) AddOrgan(bed, b0 * q, q * 4f, Freq(m + 12), 0.022f);

                // The choir holding the chord: low voices dark ("oh"), the upper ones bright ("ah").
                if (section > 0)
                {
                    foreach (int m in lo) AddChorus(bed, b0 * q, q * 4f, Freq(m), loud ? 0.04f : 0.03f, section < 2);
                    if (loud) foreach (int m in c) AddChorus(bed, b0 * q, q * 4f, Freq(m), 0.04f, false);
                }

                // Strings: a held cushion, and a driving ostinato once it's going.
                foreach (int m in c) AddViolins(bed, b0 * q, q * 3.9f, Freq(m - 12), section < 2 ? 0.014f : 0.02f, 3);
                AddBass(bed, b0 * q, q * 3.9f, Freq(r), 0.085f);
                if (section == 1 || section == 2 || section == 4)
                {
                    for (int e = 0; e < (loud ? 8 : 4); e++)
                    {
                        float at = b0 + e * (loud ? 0.5f : 1f);
                        AddMarcato(bed, at * q, q * (loud ? 0.42f : 0.8f), Freq(e % 4 != 2 ? r + 12 : r + 19), (e % 4 == 0 ? 0.08f : 0.055f) * (loud ? 1f : 0.8f));
                    }
                }
                if (section == 3)
                {
                    // The procession: plucked strings going oom-pah, the bass on one and three
                    // and the chord on two and four.
                    for (int e = 0; e < 4; e++)
                    {
                        if (e % 2 == 0) AddPizz(bed, (b0 + e) * q, Freq(e == 0 ? r + 12 : r + 19), 0.07f, 1500 + b * 4 + e);
                        else for (int k = 0; k < c.Length; k++) AddPizz(bed, (b0 + e) * q, Freq(c[k]), 0.022f, 1600 + b * 8 + e * 3 + k);
                    }
                }
                if (section == 1 || section == 3 || (section == 4 && b % 2 == 1))
                {
                    // A celesta twinkling down the chord at the end of the bar.
                    for (int i = 0; i < 4; i++)
                        AddCelesta(bed, (b0 + 2.5f + i * 0.25f) * q, q * 0.6f, Freq(c[(2 - i + 3) % 3] + 24 + (i == 0 ? 12 : 0)), 0.012f);
                }

                // ----- Drums and bells -----
                if (b == 0)
                {
                    // The first chord: the whole organ, the drums and the low voices, all at once.
                    foreach (int m in c) AddOrgan(bed, 0f, q * 4f, Freq(m + 12), 0.045f);
                    foreach (int m in lo) AddChorus(bed, 0f, q * 3f, Freq(m), 0.07f, true);
                    AddGranCassa(bed, 0f, 0.14f, 2999);
                    AddTimpani(bed, 0f, Freq(r), 0.13f);
                }
                if (section == 0)
                {
                    AddBell(bed, b0 * q, Freq(50), 0.07f);
                    if (b % 2 == 0) AddBell(bed, (b0 + 2f) * q, Freq(57), 0.04f);
                }
                else
                {
                    AddTimpani(bed, b0 * q, Freq(r), loud ? 0.11f : 0.08f);
                    if (loud) AddTimpani(bed, (b0 + 2f) * q, Freq(r + 7 < 50 ? r + 7 : r - 5), 0.07f);
                    if (loud && (b - ToyStarts[section - 1]) % 4 == 0)
                    {
                        AddGranCassa(bed, b0 * q, 0.12f, 3000 + b);
                        AddBell(bed, b0 * q, Freq(50), 0.055f);
                        AddBell(bed, b0 * q, Freq(62), 0.03f);
                    }
                    if (section == 3)
                    {
                        // A toy-soldier march on the snare.
                        AddSnare(bed, (b0 + 1f) * q, 0.022f, 1250 + b * 4 + 1);
                        AddSnare(bed, (b0 + 3f) * q, 0.022f, 1250 + b * 4 + 3);
                        AddSnare(bed, (b0 + 3.5f) * q, 0.012f, 1300 + b * 4 + 14);
                        AddSnare(bed, (b0 + 3.75f) * q, 0.012f, 1300 + b * 4 + 15);
                    }
                }
                if (end)
                {
                    if (b != bars - 1)
                    {
                        // A roll swelling into the next part.
                        for (int s = 0; s < 10; s++) AddSnare(bed, (b0 + 2f + s * 0.2f) * q, 0.008f + s * 0.004f, 1400 + b * 16 + s);
                        for (int s = 0; s < 6; s++) AddTimpani(bed, (b0 + 2.5f + s * 0.25f) * q, Freq(Root(next, 38)), 0.03f + s * 0.016f);
                    }
                    else
                    {
                        // The last great chord, and the bells, falling back to the introit.
                        AddGranCassa(bed, b0 * q, 0.14f, 3300);
                        AddBell(bed, b0 * q, Freq(50), 0.07f);
                        AddBell(bed, b0 * q, Freq(62), 0.04f);
                        AddBell(bed, (b0 + 1f) * q, Freq(57), 0.03f);
                    }
                }

                // ----- Lute layer: the harp -----
                var hc = Ch(name, 50);
                if (section <= 1)
                {
                    // Slow rolled chords, low and shadowy.
                    int[] roll = { hc[0] - 12, hc[0], hc[1], hc[2], hc[0] + 12 };
                    for (int k = 0; k < roll.Length; k++)
                        AddPluck(harp, (b0 + (section == 1 ? 0f : 2f)) * q + k * 0.06f, q * 4f, Freq(roll[k]), 0.06f, 2100 + b * 20 + k);
                    if (section == 1)
                        for (int k = 1; k < roll.Length; k++)
                            AddPluck(harp, (b0 + 2f) * q + (k - 1) * 0.06f, q * 2f, Freq(roll[k] + 12), 0.04f, 2200 + b * 20 + k - 1);
                }
                else
                {
                    // Running quavers up through the chord and back, two octaves.
                    int[] arp = { hc[0], hc[1], hc[2], hc[0] + 12, hc[1] + 12, hc[2] + 12, hc[0] + 24, hc[2] + 12 };
                    for (int e = 0; e < 8; e++)
                        AddPluck(harp, (b0 + e * 0.5f) * q, q * 1.4f, Freq(arp[e] + 12), 0.06f, 2100 + b * 8 + e);
                }
                if (end)
                {
                    var into = Ch(next, 62);
                    var run = new int[12];
                    for (int i = 0; i < run.Length; i++) run[i] = into[i % 3] + 12 * (i / 3) - 12;
                    AddGliss(harp, (b0 + 3f) * q, run, q * 0.95f, 0.05f, 2500 + b * 14);
                }

                // ----- Trumpet layer: horns, trombones and trumpets -----
                if (section == 1)
                {
                    int hr = Root(name, 45);
                    AddBrass(brass, b0 * q - BrassLead, q * 3.9f, Freq(hr), 0.025f);
                    AddBrass(brass, b0 * q - BrassLead, q * 3.9f, Freq(hr + 7), 0.018f);
                }
                else if (section == 2 || section == 4)
                {
                    // Horns on the hymn an octave down, and trumpets ringing the chord out each bar.
                    foreach (var nt in Line(ToyTune[b], b0)) AddBrass(brass, nt.Beat * q - BrassLead, nt.Len * q * 0.95f, Freq(nt.Midi - 12), 0.045f);
                    foreach (int m in Ch(name, 62))
                    {
                        AddBrass(brass, b0 * q - BrassLead, q * 1.5f, Freq(m), 0.028f);
                        AddBrass(brass, (b0 + 2f) * q - BrassLead, q * 0.45f, Freq(m), 0.02f);
                    }
                }
                else if (section == 3)
                {
                    // Horns going oom-pah on two and four, and a trumpet joining the tune (an
                    // octave down) every other bar.
                    for (int e = 1; e < 4; e += 2)
                        foreach (int m in c) AddBrass(brass, (b0 + e) * q - BrassLead, q * 0.4f, Freq(m), 0.016f);
                    if (b % 2 == 1)
                        foreach (var nt in Line(ToyTune[b], b0)) AddBrass(brass, nt.Beat * q - BrassLead, nt.Len * q * 0.8f, Freq(nt.Midi - 12), 0.03f);
                }
                if (b == 11 || b == 27)
                {
                    // A fanfare tumbling into the next part.
                    int t0 = Root(next, 62);
                    float[] at = { 2f, 2.33f, 2.67f, 3f, 3.33f };
                    int[] up = { 0, 0, 0, next.Contains("m") ? 3 : 4, 7 };
                    for (int k = 0; k < at.Length; k++) AddBrass(brass, (b0 + at[k]) * q - BrassLead, q * 0.3f, Freq(t0 + up[k] + 12), 0.03f);
                }

                // ----- Pipe layer: a piccolo trill at the end of every other bar of the procession -----
                if (section == 3 && b % 2 == 1)
                {
                    int top = c[2] + 24;
                    for (int i = 0; i < 8; i++) AddFlute(pipe, (b0 + 3f + i * 0.125f) * q - FluteLead, q * 0.14f, Freq(top + (i % 2 == 0 ? 0 : 2)), 0.02f);
                }
            }

            // ----- The tune -----
            for (int b = 0; b < bars; b++)
            {
                int section = ToySection(b);
                bool loud = section >= 2;
                foreach (var nt in Line(ToyTune[b], b * Bar))
                {
                    float t = nt.Beat * q;
                    float len = nt.Len * q;
                    float f = Freq(nt.Midi);
                    if (section == 0)
                    {
                        // The low voices chanting the introit, in octaves.
                        AddChorus(bed, t, len, f, 0.09f, true);
                        AddChorus(bed, t, len, f * 0.5f, 0.08f, true);
                    }
                    else if (section == 3)
                    {
                        // The procession: toy piano and glockenspiel, with the fiddles playing short.
                        AddToyPiano(bed, t, f, 0.06f);
                        AddGlock(bed, t, f * 2f, 0.018f);
                        AddViolins(bed, t, len * 0.6f, f, 0.025f);
                    }
                    else
                    {
                        // The hymn: sopranos and tenors in octaves, the violins with them.
                        AddChorus(bed, t, len, f, loud ? 0.1f : 0.085f, false);
                        AddChorus(bed, t, len, f * 0.5f, 0.07f, section == 1);
                        if (loud) AddGlock(bed, t, f, 0.014f);
                        AddViolins(bed, t, len * 0.97f, f, loud ? 0.03f : 0.022f);
                        if (loud) AddViolins(bed, t, len * 0.97f, f * 2f, 0.016f);
                    }
                    // The woodwinds double the hymn (an octave up once it's full), and flute and
                    // piccolo skip along with the procession.
                    if (section == 1 || section == 2 || section == 4)
                        AddFlute(pipe, t - FluteLead, len * 0.97f + 0.05f, f * (section >= 2 ? 2f : 1f), 0.03f);
                    else if (section == 3)
                    {
                        AddFlute(pipe, t - FluteLead, len * 0.7f + 0.04f, f, 0.04f);
                        AddFlute(pipe, t - FluteLead, len * 0.7f + 0.04f, f * 2f, 0.022f);
                    }
                }
            }

            // The cathedral: every layer rings in the same great hall.
            for (int i = 0; i < ToyStemCount; i++) Reverb(data[i], 1.3f, 0.35f, 0.4f);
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
