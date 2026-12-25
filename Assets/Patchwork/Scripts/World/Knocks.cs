using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Hitting things that aren't the Fray. Every strike, spin and gust goes through here, so the
    // whole toybox answers when Patch has a swing at it: balls and blocks go flying, bushes and
    // lamps shudder, and townsfolk jump out of their skin (and say so). A really heavy landing
    // counts as a knock too, for everything close by. (The flowers, pots and signposts look
    // after themselves: see PropWobble.)
    public static class Knocks
    {
        static readonly List<ToyNpc> folk = new List<ToyNpc>();

        // Returns true if anything was in the way.
        public static bool Strike(FormType form, int move, Vector3 at, Vector3 aim)
        {
            int n = 0;
            float power = move == 2 ? 11f : move == 1 ? 8f : 7f;
            for (int i = 0; i < Grabbable.All.Count; i++)
            {
                var g = Grabbable.All[i];
                if (g == null || g.Body == null || g.Held) continue;
                Vector3 p = g.Body.worldCenterOfMass;
                if (!FormChore.Reaches(form, move, at, aim, p, 0.5f) || !Ahead(form, move, at, aim, p)) continue;
                Vector3 away = p - at;
                away.y = 0f;
                away = (away.normalized + aim * 1.2f).normalized;
                Send(g, away, power);
                n++;
            }
            for (int i = 0; i < PlayerVolume.All.Count; i++)
            {
                var j = PlayerVolume.All[i] as Jiggle;
                if (j == null || j.Body == null) continue;
                Vector3 p = j.transform.position;
                if (!FormChore.Reaches(form, move, at, aim, p, 0.6f) || !Ahead(form, move, at, aim, p)) continue;
                j.Knock(at);
                n++;
            }
            folk.Clear();
            folk.AddRange(ToyNpc.All);
            foreach (var f in folk)
            {
                if (f == null) continue;
                Vector3 p = f.transform.position + Vector3.up * 0.8f;
                if (!FormChore.Reaches(form, move, at, aim, p, 0.1f) || !Ahead(form, move, at, aim, p)) continue;
                if (f.Knocked(at, form)) n++;
            }
            return n > 0;
        }

        // Wind's gust. (It already blows loose toys along itself: see WindAbility.)
        public static void Gust(Vector3 at, Vector3 dir)
        {
            for (int i = 0; i < PlayerVolume.All.Count; i++)
            {
                var j = PlayerVolume.All[i] as Jiggle;
                if (j != null && j.Body != null && FormChore.GustReaches(at, dir, j.transform.position, 0.4f)) j.Knock(at);
            }
            folk.Clear();
            folk.AddRange(ToyNpc.All);
            foreach (var f in folk)
                if (f != null && FormChore.GustReaches(at, dir, f.transform.position + Vector3.up * 0.8f, 0.1f)) f.Knocked(at, FormType.Wind);
        }

        // A heavy landing: 'force' is 0.5 for a good drop, 1 for falling off a tower.
        public static void Thump(Vector3 at, float force)
        {
            float reach = 3f + force * 3f;
            for (int i = 0; i < Grabbable.All.Count; i++)
            {
                var g = Grabbable.All[i];
                if (g == null || g.Body == null || g.Held || g.NoGrab) continue;
                Vector3 d = g.Body.worldCenterOfMass - at;
                if (d.magnitude > reach) continue;
                float k = 1f - d.magnitude / reach;
                g.Body.AddForce(Vector3.up * (5f * force * k / Mathf.Sqrt(Mathf.Max(1f, g.Body.mass * 0.3f))), ForceMode.VelocityChange);
            }
            foreach (var f in ToyNpc.All)
                if (f != null && !f.Talking && (f.transform.position - at).sqrMagnitude < reach * reach) f.Hop(2.5f + force * 3f);
        }

        // Is it on the side he's hitting? (The third hit, and Wind's whirl, go all round him.)
        public static bool Ahead(FormType form, int move, Vector3 at, Vector3 aim, Vector3 target)
        {
            if (move == 2 || form == FormType.Wind && move == 1) return true;
            Vector3 d = target - at;
            d.y = 0f;
            return d.sqrMagnitude < 1f || Vector3.Dot(d.normalized, aim) > 0f;
        }

        // Light things fly, heavy ones scoot. The Tape Ball rolls and never hops.
        static void Send(Grabbable g, Vector3 away, float power)
        {
            float push = power / Mathf.Sqrt(Mathf.Max(1f, g.Body.mass * 0.6f));
            Vector3 v = away * push;
            if (!g.Rolls) v.y = push * 0.4f;
            g.Body.WakeUp();
            g.Body.AddForce(v, ForceMode.VelocityChange);
            if (!g.Rolls) g.Body.AddTorque(Vector3.Cross(Vector3.up, away) * push * 1.5f, ForceMode.VelocityChange);
            Sfx.PlayPitched(g.KickOnWalk ? SfxId.Boing : SfxId.Clack, 0.35f, Random.Range(0.9f, 1.15f));
        }
    }
}
