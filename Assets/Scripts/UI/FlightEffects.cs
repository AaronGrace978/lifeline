using UnityEngine;
using UnityEngine.UI;
using static Lifeline.ConsoleSurface;

namespace Lifeline
{
    // All motion and sound follow the simulation. No visual effect can change flight state.
    internal sealed class FlightEffects
    {
        private readonly RawImage sky, sun;
        private readonly RawImage[] gusts = new RawImage[4];
        private readonly Image[] lamps = new Image[12];
        private readonly AudioSource left, right;
        private readonly AudioClip alarm, clear;
        private float storm, recovery, nextAlarm;
        private int crew = 6;
        private bool ended;

        public FlightEffects(Transform station)
        {
            var view = new ConsoleSurface(station, "Shackleton rim", 0, 0, 3.4f, 5040, 2835, backing: false);
            sky = view.Art("regolith", 0, 0, 5040, 2835);
            sun = view.Art("Sun", 2960, 760, 1450, 725);
            var weather = new ConsoleSurface(station, "Dust", 0, 0, 2.3f, 4000, 2400, backing: false);
            for (int i = 0; i < gusts.Length; i++) gusts[i] = weather.Art("Dust", 0, 0, 2300, 750);
            var strip = new ConsoleSurface(station, "Emergency lights", 0, 453, 1.85f, 920, 12, backing: false);
            for (int i = 0; i < lamps.Length; i++) lamps[i] = strip.Box(i * 77, 0, 72, 12, Mint);

            left = Speaker(station, "Port alarm", -1);
            right = Speaker(station, "Starboard alarm", 1);
            alarm = Sweep("Low reserves", 830, 520, .28f);
            clear = Sweep("Array restart", 240, 920, .55f);
        }

        private static AudioSource Speaker(Transform parent, string name, float x)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.transform.localPosition = new Vector3(x, .2f, 1.3f);
            source.spatialBlend = 1;
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.volume = .28f;
            return source;
        }

        // Short non-musical equipment chirps with a soft attack and release.
        private static AudioClip Sweep(string name, float start, float end, float seconds)
        {
            const int rate = 24000;
            var samples = new float[(int)(seconds * rate)];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += 2 * Mathf.PI * Mathf.Lerp(start, end, t) / rate;
                samples[i] = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * t);
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Update(Mission mission)
        {
            var h = mission.Board;
            bool success = h.Finished && h.Crew > 0;
            bool alert = mission.Running && !h.Finished &&
                (h.Storm || h.Blackout > 0 || h.Oxygen < 90 || h.Heat < 90);
            if (!mission.Running)
            {
                recovery = storm = nextAlarm = 0;
                ended = false;
            }
            if (h.Finished && !ended)
            {
                ended = true;
                right.PlayOneShot(success ? clear : alarm);
            }
            else if (alert && (Time.time >= nextAlarm || crew > h.Crew))
            {
                (h.Oxygen < h.Heat ? left : right).PlayOneShot(alarm);
                nextAlarm = Time.time + 3;
            }
            crew = h.Crew;
            storm = Mathf.MoveTowards(storm, h.Storm && !h.Finished ? 1 : 0, Time.deltaTime);
            if (success) recovery = Mathf.MoveTowards(recovery, 1, .35f * Time.deltaTime);
            sun.color = new Color(1, 1, 1, recovery);
            sun.rectTransform.anchoredPosition = new Vector2(2930, -1050 + recovery * 1040);
            sky.color = Color.Lerp(new Color(.6f, .74f, .86f), Color.white, recovery);
            for (int i = 0; i < gusts.Length; i++)
            {
                var gust = gusts[i];
                gust.enabled = storm > 0;
                if (!gust.enabled) continue;
                gust.color = new Color(1, 1, 1, storm);
                float offset = Mathf.Repeat(Time.time * (1100 + i * 120) + i * 1450, 6100);
                gust.rectTransform.anchoredPosition = new Vector2(offset - 2200, -i * 540);
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                bool lit = Mathf.PerlinNoise(i * .8f, Time.time * 3) > .42f;
                lamps[i].color = h.Finished ? (i < recovery * 12 ? Mint : Plate)
                    : alert ? (lit ? Red : Plate) : mission.Running ? Mint : Plate;
            }
        }

        public void Dispose()
        {
            Object.Destroy(alarm);
            Object.Destroy(clear);
        }
    }
}
