using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Patchwork
{
    // Tools for writing the soundtrack: tunes written as text ("C5:0.5 F5:0.5 A5:1 r:1 ..."),
    // chord names ("Gm7", "D7", "Bbm"), and the instruments the songs are played on. Every sound
    // is synthesised when the song is first needed, so there are no audio files.
    public partial class MusicPlayer
    {
        protected struct Note
        {
            public float Beat;   // when it starts, in beats from the start of the song
            public int Midi;
            public float Len;    // in beats
        }

        // MIDI note number to frequency (A4 = 69 = 440 Hz).
        static float Freq(float midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
        }

        // Parses a tune: space-separated "Name:beats" tokens, "r" for a rest, "|" ignored.
        // Names are like C5, F#4, Bb5 (C4 is middle C).
        protected static List<Note> Line(string text, float startBeat)
        {
            var list = new List<Note>();
            float b = startBeat;
            foreach (var raw in text.Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (raw == "|") continue;
                int colon = raw.IndexOf(':');
                string name = colon >= 0 ? raw.Substring(0, colon) : raw;
                float len = colon >= 0 ? float.Parse(raw.Substring(colon + 1), CultureInfo.InvariantCulture) : 1f;
                if (name != "r") list.Add(new Note { Beat = b, Midi = NoteNum(name), Len = len });
                b += len;
            }
            return list;
        }

        protected static int NoteNum(string s)
        {
            int pc;
            switch (s[0])
            {
                case 'C': pc = 0; break;
                case 'D': pc = 2; break;
                case 'E': pc = 4; break;
                case 'F': pc = 5; break;
                case 'G': pc = 7; break;
                case 'A': pc = 9; break;
                default: pc = 11; break;
            }
            int i = 1;
            while (i < s.Length && (s[i] == '#' || s[i] == 'b'))
            {
                pc += s[i] == '#' ? 1 : -1;
                i++;
            }
            int octave = int.Parse(s.Substring(i), CultureInfo.InvariantCulture);
            return 12 * (octave + 1) + pc;
        }

        // Chord tones (low to high) for a chord name, voiced with the root at or above "low".
        protected static int[] Ch(string name, int low)
        {
            int pc = NoteNum(RootName(name) + "4") - 60;
            string q = name.Substring(RootName(name).Length);
            int[] iv;
            switch (q)
            {
                case "m": iv = new[] { 0, 3, 7 }; break;
                case "7": iv = new[] { 0, 4, 7, 10 }; break;
                case "m7": iv = new[] { 0, 3, 7, 10 }; break;
                case "maj7": iv = new[] { 0, 4, 7, 11 }; break;
                case "dim": iv = new[] { 0, 3, 6 }; break;
                case "sus4": iv = new[] { 0, 5, 7 }; break;
                default: iv = new[] { 0, 4, 7 }; break;
            }
            int root = pc;
            while (root < low) root += 12;
            var notes = new int[iv.Length];
            for (int i = 0; i < iv.Length; i++) notes[i] = root + iv[i];
            return notes;
        }

        // The chord's root note at or above "low".
        protected static int Root(string name, int low)
        {
            int r = NoteNum(RootName(name) + "4") - 60;
            while (r < low) r += 12;
            return r;
        }

        static string RootName(string name)
        {
            int i = 1;
            while (i < name.Length && (name[i] == '#' || name[i] == 'b')) i++;
            return name.Substring(0, i);
        }

        // Swing: notes on the "and" of a beat land a little late, for a bouncy, skipping feel.
        protected static float Swing(float beat, float amount)
        {
            float frac = beat - Mathf.Floor(beat);
            return Mathf.Abs(frac - 0.5f) < 0.01f ? beat + amount : beat;
        }

        // ------------------------------------------------------------------ Instruments

        // Accordion / concertina: two slightly detuned reeds, bright odd partials, bellows wobble.
        protected static void AddAccordion(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.06f) * Rate);
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((dur + 0.06f - t) / 0.06f) * (0.85f + 0.15f * Mathf.Exp(-t * 4f));
                p1 += 2f * Mathf.PI * f / Rate;
                p2 += 2f * Mathf.PI * f * 1.004f / Rate;
                float w = 0f;
                for (int h = 1; h <= 5; h++)
                {
                    float amp = (h % 2 == 1 ? 1f : 0.45f) / h;
                    w += (Mathf.Sin(p1 * h) + Mathf.Sin(p2 * h)) * amp;
                }
                w *= 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                Add(data, s0 + i, w * 0.5f * env * vol);
            }
        }

        // Fiddle: a bowed string (sawtooth-ish), slow-starting vibrato and a little bow hiss.
        protected static void AddFiddle(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.05f) * Rate);
            float phase = 0f;
            uint noise = 777u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.008f * Mathf.Sin(2f * Mathf.PI * 5.8f * t) * Mathf.Clamp01((t - 0.12f) * 4f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                float w = 0f;
                for (int h = 1; h <= 6; h++) w += Mathf.Sin(phase * h) / h;
                noise = noise * 1664525u + 1013904223u;
                w += ((noise >> 9) / 4194304f - 1f) * 0.06f;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((dur + 0.05f - t) / 0.05f) * (0.8f + 0.2f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / Mathf.Max(0.05f, dur))));
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Marimba: a warm wooden bar - fundamental plus a quick fourth partial.
        protected static void AddMarimba(float[] data, float start, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(0.9f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 4.5f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 3.95f * t) * Mathf.Exp(-t * 18f);
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Tin whistle: a bright breathy flute.
        protected static void AddWhistle(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(dur * Rate);
            float phase = 0f;
            uint noise = 4242u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.005f * Mathf.Sin(2f * Mathf.PI * 6f * t) * Mathf.Clamp01((t - 0.15f) * 4f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                noise = noise * 1664525u + 1013904223u;
                float breath = ((noise >> 9) / 4194304f - 1f) * 0.07f;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((dur - t) / 0.06f);
                float w = Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f) + 0.08f * Mathf.Sin(phase * 3f) + breath;
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Bodhran (frame drum): a low thump with a skin slap.
        protected static void AddBodhran(float[] data, float start, float vol, int seed)
        {
            AddKick(data, start, vol);
            AddBrush(data, start, 0.07f, vol * 0.35f, seed);
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(0.3f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                Add(data, s0 + i, Mathf.Sin(2f * Mathf.PI * 145f * t) * Mathf.Exp(-t * 18f) * vol * 0.4f);
            }
        }

        // Celesta: a soft glassy bell, rounder than a music box.
        protected static void AddCelesta(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.4f) * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 3f) * Mathf.Clamp01((dur + 0.4f - t) / 0.2f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 5f)
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * f * 4.1f * t) * Mathf.Exp(-t * 12f);
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Glockenspiel: a bright metal bar with a ringing, slightly sour overtone.
        protected static void AddGlock(float[] data, float start, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(1.4f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.001f) * Mathf.Exp(-t * 2.6f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 6f);
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Toy piano: a struck metal rod - plinky, with clangy inharmonic partials.
        protected static void AddToyPiano(float[] data, float start, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(0.8f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.001f) * Mathf.Exp(-t * 5f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * f * 2.92f * t) * Mathf.Exp(-t * 9f)
                        + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 20f);
                Add(data, s0 + i, w * env * vol);
            }
        }

        // A soft, rounded square-wave lead - a little chiptune voice, kept gentle for background play.
        protected static void AddChip(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.04f) * Rate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.01f * Mathf.Sin(2f * Mathf.PI * 6f * t) * Mathf.Clamp01((t - 0.18f) * 3f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                // Band-limited square from odd harmonics.
                float w = Mathf.Sin(phase) + Mathf.Sin(phase * 3f) / 3f + Mathf.Sin(phase * 5f) / 5f + Mathf.Sin(phase * 7f) / 7f;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Clamp01((dur + 0.04f - t) / 0.04f) * (0.75f + 0.25f * Mathf.Exp(-t * 6f));
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Pizzicato double bass: a short, round plucked note with a low thump.
        protected static void AddPizz(float[] data, float start, float f, float vol, int seed)
        {
            AddPluck(data, start, 0.45f, f, vol * 0.7f, seed);
            AddBass(data, start, 0.4f, f, vol);
        }

        // Brushed snare: a hiss with a little drum tone under it.
        protected static void AddSnare(float[] data, float start, float vol, int seed)
        {
            AddBrush(data, start, 0.16f, vol, seed);
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(0.12f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                Add(data, s0 + i, Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 30f) * vol * 0.5f);
            }
        }

        // Strings: a soft, slow-swelling ensemble (three detuned voices).
        protected static void AddStrings(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.3f) * Rate);
            float pa = 0f, pb = 0f, pc = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((dur + 0.3f - t) / 0.3f);
                pa += 2f * Mathf.PI * f / Rate;
                pb += 2f * Mathf.PI * f * 1.005f / Rate;
                pc += 2f * Mathf.PI * f * 0.995f / Rate;
                float w = 0f;
                for (int h = 1; h <= 4; h++) w += (Mathf.Sin(pa * h) + Mathf.Sin(pb * h) + Mathf.Sin(pc * h)) / (h * h * 0.8f + 0.2f);
                Add(data, s0 + i, w * 0.33f * env * vol);
            }
        }

        // Timpani: a deep tuned drum.
        protected static void AddTimpani(float[] data, float start, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(1.2f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 3.2f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * Mathf.Exp(-t * 6f);
                Add(data, s0 + i, w * env * vol);
            }
        }

        // A harp glissando: a quick run up through the given notes.
        protected static void AddGliss(float[] data, float start, int[] notes, float span, float vol, int seed)
        {
            for (int i = 0; i < notes.Length; i++)
                AddPluck(data, start + span * i / notes.Length, 1.2f, Freq(notes[i]), vol * (0.6f + 0.4f * i / notes.Length), seed + i);
        }

        // ------------------------------------------------------------------ Medieval instruments

        // Hurdy-gurdy melody string: bowed by a turning wheel, nasal and a little buzzy, with the
        // wheel's uneven wobble in it.
        protected static void AddHurdy(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.06f) * Rate);
            var nasal = new float[10];
            for (int h = 1; h <= 9; h++) nasal[h] = (1f + 1.1f * Mathf.Exp(-(h - 4.5f) * (h - 4.5f) / 3f)) / h;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * f * (1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 6.2f * t) * Mathf.Clamp01((t - 0.1f) * 5f)) / Rate;
                float w = 0f;
                for (int h = 1; h <= 9; h++) w += Mathf.Sin(phase * h) * nasal[h];
                w *= 1f + 0.05f * Mathf.Sin(2f * Mathf.PI * 7.3f * t) + 0.03f * Mathf.Sin(2f * Mathf.PI * 11.1f * t);
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((dur + 0.06f - t) / 0.06f);
                Add(data, s0 + i, w * 0.45f * env * vol);
            }
        }

        // The hurdy-gurdy's drone strings: a dark, steady bowed tone, held for a whole section.
        protected static void AddDrone(float[] data, float start, float dur, float f, float vol, float attack)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(dur * Rate);
            var amp = new float[7];
            for (int h = 1; h <= 6; h++) amp[h] = 1f / Mathf.Pow(h, 1.4f);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * f * (1f + 0.002f * Mathf.Sin(2f * Mathf.PI * 0.7f * t)) / Rate;
                float w = 0f;
                for (int h = 1; h <= 6; h++) w += Mathf.Sin(phase * h) * amp[h];
                w *= 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 5.1f * t) + 0.04f * Mathf.Sin(2f * Mathf.PI * 0.9f * t);
                float env = Mathf.Clamp01(t / attack) * Mathf.Clamp01((dur - t) / 0.4f);
                Add(data, s0 + i, w * 0.5f * env * vol);
            }
        }

        // Recorder: a pure, breathy wooden pipe with a little "chiff" as each note speaks.
        protected static void AddRecorder(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(dur * Rate);
            float phase = 0f;
            uint noise = 9091u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5.5f * t) * Mathf.Clamp01((t - 0.25f) * 3f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                noise = noise * 1664525u + 1013904223u;
                float n = (noise >> 9) / 4194304f - 1f;
                float chiff = Mathf.Sin(phase * 3f) * n * Mathf.Exp(-t * 60f) * 0.5f;
                float env = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((dur - t) / 0.06f);
                float w = Mathf.Sin(phase) + 0.12f * Mathf.Sin(phase * 2f) + 0.05f * Mathf.Sin(phase * 3f) + n * 0.03f + chiff;
                Add(data, s0 + i, w * env * vol);
            }
        }

        // Shawm: the medieval double reed, reedy and nasal (kept soft, as a harmony voice).
        protected static void AddShawm(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.04f) * Rate);
            var form = new float[11];
            for (int h = 1; h <= 10; h++)
            {
                float fh = f * h, a = (fh - 1300f) / 500f, b = (fh - 2600f) / 600f;
                form[h] = (0.25f + Mathf.Exp(-a * a) + 0.5f * Mathf.Exp(-b * b)) / Mathf.Sqrt(h);
            }
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.005f * Mathf.Sin(2f * Mathf.PI * 5.2f * t) * Mathf.Clamp01((t - 0.15f) * 3f);
                phase += 2f * Mathf.PI * f * vib / Rate;
                float w = 0f;
                for (int h = 1; h <= 10; h++) w += Mathf.Sin(phase * h) * form[h];
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((dur + 0.04f - t) / 0.04f) * (0.85f + 0.15f * Mathf.Exp(-t * 5f));
                Add(data, s0 + i, w * 0.35f * env * vol);
            }
        }

        // Lute: paired strings (courses) plucked together, the second a hair sharp and a moment late.
        protected static void AddLute(float[] data, float start, float dur, float f, float vol, int seed)
        {
            AddPluck(data, start, dur, f, vol, seed);
            AddPluck(data, start + 0.004f, dur, f * 1.0025f, vol * 0.55f, seed + 7919);
        }

        // Tambourine: a slap of skin and a shimmer of little cymbals.
        protected static void AddTambourine(float[] data, float start, float vol, int seed)
        {
            var rng = new System.Random(seed);
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(0.16f * Rate);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.3f * (x - lp);
                float jingle = Mathf.Sin(2f * Mathf.PI * 5300f * t) + 0.8f * Mathf.Sin(2f * Mathf.PI * 7150f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 8900f * t);
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 26f);
                Add(data, s0 + i, ((x - lp) * 0.8f + jingle * 0.25f * (0.6f + 0.4f * x)) * env * vol);
            }
        }

        // A soft choir singing "ah": two voices a little apart, shaped like a sung vowel.
        protected static void AddChoir(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.4f) * Rate);
            int harmonics = Mathf.Clamp(Mathf.FloorToInt(4000f / f), 1, 10);
            var vowel = new float[harmonics + 1];
            for (int h = 1; h <= harmonics; h++)
            {
                float fh = f * h, a = (fh - 700f) / 220f, b = (fh - 1150f) / 260f, c = (fh - 2700f) / 400f;
                vowel[h] = (0.08f + Mathf.Exp(-a * a) + 0.7f * Mathf.Exp(-b * b) + 0.25f * Mathf.Exp(-c * c)) / h;
            }
            float p0 = 0f, p1 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                p0 += 2f * Mathf.PI * f * 0.997f * (1f + 0.005f * Mathf.Sin(2f * Mathf.PI * 4.6f * t)) / Rate;
                p1 += 2f * Mathf.PI * f * 1.003f * (1f + 0.005f * Mathf.Sin(2f * Mathf.PI * 5.1f * t + 1f)) / Rate;
                float w = 0f;
                for (int h = 1; h <= harmonics; h++) w += (Mathf.Sin(p0 * h) + Mathf.Sin(p1 * h)) * vowel[h];
                float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((dur + 0.4f - t) / 0.4f);
                Add(data, s0 + i, w * 0.6f * env * vol);
            }
        }

        // A church bell: a hum below the note and a cluster of out-of-tune partials that ring on.
        protected static void AddBell(float[] data, float start, float f, float vol)
        {
            float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.52f, 3.01f };
            float[] amp = { 0.55f, 1f, 0.5f, 0.35f, 0.45f, 0.22f, 0.15f };
            float[] decay = { 0.6f, 0.9f, 1.4f, 1.8f, 1.6f, 2.6f, 3.4f };
            var rng = new System.Random(77 + (int)f);
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(4f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float w = 0f;
                for (int k = 0; k < ratio.Length; k++) w += Mathf.Sin(2f * Mathf.PI * f * ratio[k] * t) * amp[k] * Mathf.Exp(-t * decay[k]);
                w += (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 90f) * 0.4f;
                Add(data, s0 + i, w * Mathf.Clamp01(t / 0.002f) * vol);
            }
        }

        // The big orchestral bass drum: a deep boom that rolls on.
        protected static void AddGranCassa(float[] data, float start, float vol, int seed)
        {
            var rng = new System.Random(seed);
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt(1.6f * Rate);
            float phase = 0f, rumble = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * (42f + 30f * Mathf.Exp(-t * 18f)) / Rate;
                rumble = 0.98f * rumble + 0.02f * (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 2.2f);
                Add(data, s0 + i, (Mathf.Sin(phase) + rumble * 6f) * env * vol);
            }
        }

        // Strings shivering on a held note (fast bowing): tension under a big moment.
        protected static void AddTremolo(float[] data, float start, float dur, float f, float vol)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.2f) * Rate);
            float pa = 0f, pb = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((dur + 0.2f - t) / 0.2f) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 7.5f * t)));
                pa += 2f * Mathf.PI * f / Rate;
                pb += 2f * Mathf.PI * f * 1.006f / Rate;
                float w = 0f;
                for (int h = 1; h <= 6; h++) w += (Mathf.Sin(pa * h) + Mathf.Sin(pb * h)) / h;
                Add(data, s0 + i, w * 0.4f * env * vol);
            }
        }

        // ------------------------------------------------------------------ Wavetables
        //
        // Tones whose harmonics don't change through the note (organ pipes, a choir's vowel,
        // bowed strings) are cheaper to build from one cycle worked out in advance and read
        // back at the note's pitch than by adding up their harmonics sample by sample.
        const int TableSize = 2048;

        // One cycle of a tone made of these harmonics (amps[0] is the fundamental).
        protected static float[] Wavetable(float[] amps)
        {
            var t = new float[TableSize + 1];
            for (int k = 0; k <= TableSize; k++)
            {
                float x = 2f * Mathf.PI * k / TableSize;
                float v = 0f;
                for (int h = 0; h < amps.Length; h++) if (amps[h] != 0f) v += amps[h] * Mathf.Sin(x * (h + 1));
                t[k] = v;
            }
            return t;
        }

        // Reads a wavetable at a phase given in cycles (0..1).
        protected static float Lookup(float[] tab, float cycles)
        {
            float p = cycles * TableSize;
            int i = (int)p;
            if (i >= TableSize) i = TableSize - 1;
            float fr = p - i;
            return tab[i] * (1f - fr) + tab[i + 1] * fr;
        }

        static float[] organTable, marcatoTable;

        // A church organ: a principal with its octave, twelfth, fifteenth and mixture stops, a
        // second rank tuned a hair sharp so it shimmers, and a little chiff as the pipes speak.
        protected static void AddOrgan(float[] data, float start, float dur, float f, float vol)
        {
            if (organTable == null) organTable = Wavetable(new[] { 1f, 0.6f, 0.32f, 0.28f, 0f, 0.12f, 0f, 0.08f });
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.25f) * Rate);
            float pa = 0f, pb = 0f, step = f / Rate;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                pa += step; if (pa >= 1f) pa -= 1f;
                pb += step * 1.003f; if (pb >= 1f) pb -= 1f;
                float v = Lookup(organTable, pa) + 0.35f * Lookup(organTable, pb);
                if (t < 0.15f) v += Mathf.Sin(2f * Mathf.PI * pa * 5f) * Mathf.Exp(-t * 40f) * 0.25f;
                float env = Mathf.Clamp01(t / 0.07f) * Mathf.Clamp01((dur + 0.25f - t) / 0.25f);
                Add(data, s0 + i, v * 0.32f * env * vol);
            }
        }

        // Strings digging in: a short, biting bowed note (two desks a hair apart), for ostinatos.
        protected static void AddMarcato(float[] data, float start, float dur, float f, float vol)
        {
            if (marcatoTable == null)
            {
                var amps = new float[8];
                for (int h = 0; h < 8; h++) amps[h] = 1f / (h + 1);
                marcatoTable = Wavetable(amps);
            }
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.05f) * Rate);
            float pa = 0f, pb = 0f, step = f / Rate;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                pa += step; if (pa >= 1f) pa -= 1f;
                pb += step * 1.004f; if (pb >= 1f) pb -= 1f;
                float env = Mathf.Clamp01(t / 0.012f) * (0.6f + 0.4f * Mathf.Exp(-t * 14f)) * Mathf.Clamp01((dur + 0.05f - t) / 0.05f);
                Add(data, s0 + i, (Lookup(marcatoTable, pa) + Lookup(marcatoTable, pb)) * 0.4f * env * vol);
            }
        }

        // A cathedral choir: four voices a little apart, singing "ah" (or a darker "oh").
        protected static void AddChorus(float[] data, float start, float dur, float f, float vol, bool dark)
        {
            int s0 = Mathf.FloorToInt(start * Rate);
            int count = Mathf.CeilToInt((dur + 0.5f) * Rate);
            float f1 = dark ? 450f : 730f, f2 = dark ? 800f : 1090f, f3 = dark ? 2830f : 2440f;
            int nh = Mathf.Clamp(Mathf.FloorToInt(4500f / f), 1, 12);
            var amps = new float[nh];
            for (int h = 1; h <= nh; h++)
            {
                float fh = f * h, a = (fh - f1) / 180f, b = (fh - f2) / 220f, c = (fh - f3) / 350f;
                amps[h - 1] = (0.06f + Mathf.Exp(-a * a) + 0.6f * Mathf.Exp(-b * b) + 0.2f * Mathf.Exp(-c * c)) / Mathf.Pow(h, 0.6f);
            }
            var tab = Wavetable(amps);
            float[] det = { 0.996f, 0.999f, 1.002f, 1.005f };
            var phase = new float[4];
            uint noise = 5151u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float settle = Mathf.Clamp01(t / 0.4f);
                float w = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float vib = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * (4.4f + 0.4f * k) * t + k * 1.7f) * settle;
                    phase[k] += f * det[k] * vib / Rate;
                    if (phase[k] >= 1f) phase[k] -= 1f;
                    w += Lookup(tab, phase[k]);
                }
                noise = noise * 1664525u + 1013904223u;
                float breath = ((noise >> 9) / 4194304f - 1f) * 0.02f * Mathf.Exp(-t * 6f);
                float env = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((dur + 0.5f - t) / 0.5f);
                Add(data, s0 + i, (w * 0.22f + breath) * env * vol);
            }
        }

        // ------------------------------------------------------------------ Reverb
        //
        // A cathedral-sized reverb: eight damped comb filters feeding four allpasses (the
        // classic "Freeverb" design). It runs round the loop twice and only keeps the second
        // time, so the echo of the last bars rings on into the first.
        static readonly int[] CombTuning = { 1557, 1617, 1491, 1422, 1277, 1356, 1188, 1116 };
        static readonly int[] AllpassTuning = { 556, 441, 341, 225 };

        protected static void Reverb(float[] data, float size, float damp, float wet, float feedback = 0.9f)
        {
            int n = data.Length;
            float scale = Rate / 44100f;
            var echo = new float[n];
            foreach (int tuning in CombTuning)
            {
                int d = (int)(tuning * scale * size);
                var buf = new float[d];
                int idx = 0;
                float lp = 0f;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float o = buf[idx];
                        lp = (1f - damp) * o + damp * lp;
                        buf[idx] = data[i] + feedback * lp;
                        if (++idx >= d) idx = 0;
                        if (pass == 1) echo[i] += o * 0.04f;
                    }
            }
            foreach (int tuning in AllpassTuning)
            {
                int d = (int)(tuning * scale);
                var buf = new float[d];
                int idx = 0;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float x = echo[i], old = buf[idx];
                        buf[idx] = x + old * 0.5f;
                        if (++idx >= d) idx = 0;
                        if (pass == 1) echo[i] = old - x;
                    }
            }
            for (int i = 0; i < n; i++) data[i] += echo[i] * wet;
        }

        // Peak-normalises a set of stems together and turns them into looping clips.
        protected static AudioClip[] FinishStems(float[][] data, string prefix, string[] names, float cutoff)
        {
            int n = data[0].Length;
            for (int i = 0; i < data.Length; i++) LowPass(data[i], cutoff);
            float peak = 0.0001f;
            for (int s = 0; s < n; s++)
            {
                float sum = 0f;
                for (int i = 0; i < data.Length; i++) sum += Mathf.Abs(data[i][s]);
                peak = Mathf.Max(peak, sum);
            }
            float gain = 0.92f / peak;
            var result = new AudioClip[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                var d = data[i];
                for (int s = 0; s < n; s++)
                {
                    float x = d[s] * gain;
                    // Gentle soft-clip so busy moments don't poke out.
                    d[s] = x / (1f + Mathf.Abs(x) * 0.25f);
                }
                result[i] = AudioClip.Create(prefix + names[i], n, 1, Rate, false);
                result[i].SetData(d, 0);
            }
            return result;
        }
    }
}
