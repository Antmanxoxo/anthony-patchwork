using UnityEngine;

namespace Patchwork
{
    // Small bits of everyday life round Toybox Town's barony (see Level1Barony): a smith's
    // hammer that rises slowly and comes down with a clang and a spray of sparks, the town clock
    // striking the hours as you play, and farmyard noises that carry when you're near.

    // A hammer on a pivot: lifted slowly, struck fast. Clangs (and sparks) only when Patch is close
    // enough to hear it.
    public class SmithHammer : MonoBehaviour
    {
        public Transform Anvil;
        public float Period = 1.5f, Lift = 70f, Hearing = 32f;
        float t;

        void Start() { t = Random.value * Period; }

        void Update()
        {
            float before = t;
            t = Mathf.Repeat(t + Time.deltaTime, Period);
            float k = t / Period;
            // 0 to 0.75: up, slowly. 0.75 to 0.85: down hard. Then a rest on the anvil.
            float a = k < 0.75f ? Mathf.SmoothStep(0f, 1f, k / 0.75f) : k < 0.85f ? 1f - (k - 0.75f) / 0.1f : 0f;
            transform.localRotation = Quaternion.Euler(a * Lift, 0f, 0f);
            if (before < 0.85f * Period && t >= 0.85f * Period) Strike();
        }

        void Strike()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null || game.Mode != UIMode.Gameplay) return;
            Vector3 at = Anvil != null ? Anvil.position : transform.position;
            float d = Vector3.Distance(game.Player.transform.position, at);
            if (d > Hearing) return;
            float v = Mathf.Lerp(0.42f, 0f, d / Hearing);
            Sfx.PlayPitched(SfxId.Clack, v, 1.75f + Random.Range(-0.08f, 0.08f));
            Sfx.PlayPitched(SfxId.Chime, v * 0.5f, 2.4f);
            if (d < 20f) FxBurst.Spawn(FxBurst.Kind.Sparkle, at + Vector3.up * 0.15f, new Color(1f, 0.7f, 0.3f));
        }
    }

    // The clock tower strikes the hour every couple of minutes of play (a toybox day goes by
    // quickly), starting from nine on the morning of the wedding; St. Stitch's answers with a
    // little run of chimes now and then.
    public class TownBells : MonoBehaviour
    {
        public float HourLength = 150f;
        int hour = 9, strikesLeft;
        float clock, strikeTimer, chimeTimer = 70f;

        void Update()
        {
            var game = PatchworkGame.Instance;
            if (game == null || game.Mode != UIMode.Gameplay) return;
            float dt = Time.deltaTime;
            clock += dt;
            if (clock >= HourLength)
            {
                clock = 0f;
                hour = hour % 12 + 1;
                strikesLeft = hour;
                strikeTimer = 0f;
            }
            if (strikesLeft > 0)
            {
                strikeTimer -= dt;
                if (strikeTimer <= 0f)
                {
                    Sfx.PlayPitched(SfxId.BigBell, 0.2f, 0.72f);
                    strikesLeft--;
                    strikeTimer = 1.7f;
                }
            }
            chimeTimer -= dt;
            if (chimeTimer <= 0f)
            {
                chimeTimer = Random.Range(90f, 160f);
                StartCoroutine(Chimes());
            }
        }

        System.Collections.IEnumerator Chimes()
        {
            float[] tune = { 1.5f, 1.335f, 1.19f, 1f };
            foreach (float p in tune)
            {
                Sfx.PlayPitched(SfxId.BigBell, 0.1f, p);
                yield return new WaitForSeconds(0.55f);
            }
        }
    }

    // A noise now and then from somewhere (hens, pigs, bees, a cart's creak), louder the closer
    // Patch is, silent when he's far off.
    public class AmbientCalls : MonoBehaviour
    {
        public SfxId Sound = SfxId.Critter;
        public float MinPitch = 1f, MaxPitch = 1.2f, MinGap = 3f, MaxGap = 8f, Volume = 0.3f, Hearing = 22f;
        float timer;

        void Start() { timer = Random.Range(MinGap, MaxGap); }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(MinGap, MaxGap);
            var game = PatchworkGame.Instance;
            if (game == null || game.Player == null || game.Mode != UIMode.Gameplay) return;
            float d = Vector3.Distance(game.Player.transform.position, transform.position);
            if (d > Hearing) return;
            Sfx.PlayPitched(Sound, Volume * (1f - d / Hearing), Random.Range(MinPitch, MaxPitch));
        }
    }
}
