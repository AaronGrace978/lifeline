using System;
using UnityEngine;
using UnityEngine.UI;
using static Lifeline.ConsoleSurface;

namespace Lifeline
{
    internal sealed class Instruments
    {
        public readonly ConsoleSurface Telemetry, Crew, Copilot, Timeline;
        private readonly Text[] gauges = new Text[3];
        private readonly Image[] bars = new Image[3], seats = new Image[6];
        private readonly Text load, count, warning, clock, prediction, source, eventLog;
        private readonly Image progress, outage, casualty, battery;
        private readonly Key[] proposals = new Key[2];
        private readonly Key run, reset, swap;

        public Instruments(Transform parent, Action<int> stage, Action commit, Action restart, Action change)
        {
            var t = Telemetry = new ConsoleSurface(parent, "Telemetry", -680, 213, 1.74f, 376, 420, -19);
            t.Label("01   /   TELEMETRY", 20, 12, 336, 54, 27, Mint);
            for (int i = 0; i < bars.Length; i++)
            {
                int y = 72 + 80 * i;
                gauges[i] = t.Label("", 20, y, 336, 46, 28, White);
                t.Box(20, y + 50, 336, 11, Plate);
                bars[i] = t.Box(20, y + 50, 336, 11, White);
            }
            load = t.Label("", 20, 316, 336, 90, 25, Muted);

            var c = Crew = new ConsoleSurface(parent, "Crew", -680, -223, 1.74f, 376, 416, -19);
            count = c.Label("", 20, 12, 336, 62, 34, White);
            for (int i = 0; i < 6; i++)
            {
                int x = 20 + i * 57;
                seats[i] = c.Box(x, 84, 48, 58, Mint);
                c.Label((i + 1).ToString(), x, 84, 48, 58, 26, Ink, TextAnchor.MiddleCenter);
            }
            warning = c.Label("", 20, 146, 336, 106, 25, Amber);
            eventLog = c.Label("", 20, 254, 336, 146, 24, Muted);

            var p = Copilot = new ConsoleSurface(parent, "Copilot", 680, 0, 1.74f, 376, 856, 19);
            p.Label("02   /   COPILOT", 20, 14, 336, 48, 28, Mint);
            source = p.Label("", 20, 64, 336, 66, 23, Amber);
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                proposals[i] = p.Button("", 18, 146 + i * 190, 340, 174, () => stage(index), 25);
            }
            p.Label("Stage a plan to inspect or edit.\nOnly RUN applies the draft.",
                22, 532, 332, 110, 22, Muted);
            reset = p.Button("Clear draft", 18, 656, 340, 74, restart);
            swap = p.Button("", 18, 750, 340, 78, change);

            var l = Timeline = new ConsoleSurface(parent, "Timeline", 0, -352, 1.82f, 920, 174, 0, -8);
            clock = l.Label("", 22, 8, 604, 45, 26, Mint);
            l.Box(22, 58, 600, 9, Plate);
            outage = l.Box(172, 54, 300, 15, Amber);
            progress = l.Box(22, 58, 600, 9, Mint);
            battery = l.Box(0, 49, 5, 25, Amber);
            casualty = l.Box(0, 49, 5, 25, Red);
            prediction = l.Label("", 22, 76, 608, 88, 24, White);
            run = l.Button("", 650, 20, 248, 134, commit, 31);
            run.Label.color = Ink;
            run.Fill = Mint;
        }

        private void Meter(int index, string label, int amount, int max, Color color)
        {
            gauges[index].text = label + "     " + amount + " / " + max;
            bars[index].rectTransform.sizeDelta = new Vector2(336f * amount / max, 11);
            bars[index].color = amount < max / 6 ? Red : color;
        }

        private static void Mark(Image marker, int second, int duration)
        {
            marker.enabled = second > 0;
            marker.rectTransform.anchoredPosition = new Vector2(22 + 600f * second / duration, -49);
        }

        private static string Timecode(int s) => $"{s / 60:00}:{s % 60:00}";

        public void Draw(Mission m, string network)
        {
            var h = m.Board;
            bool flight = m.Running, done = h.Finished, storm = h.Scenario == Crisis.Whiteout;
            Meter(0, $"PWR {h.Power * 100 / Habitat.Capacity}%", h.Power, Habitat.Capacity, Amber);
            Meter(1, "OXYGEN", h.Oxygen, 600, Blue);
            Meter(2, "HEAT", h.Heat, 600, Red);
            load.text = $"Bus   {h.Draw} / 8\nBypass   {h.Load(Line.Bypass)} / 4";
            count.text = $"CREW    {h.Crew} / 6";
            for (int i = 0; i < 6; i++) seats[i].color = i < h.Crew ? Mint : Red;
            warning.text = done ? (h.Crew == 0 ? "SIGNAL LOST" : storm ? "STORM CLEARED" : "SUNRISE")
                : h.Storm ? "MAIN LINES DOWN\nBypass only  /  Heat -2"
                : flight && h.Blackout > 0 ? "POWER LOST\nReserves draining"
                : flight && storm && h.Seconds >= Habitat.StormEnd ? "MAIN RESTORED\nDust front passed"
                : flight && (h.Heat < 90 || h.Oxygen < 90) ? "WARNING\nLow reserves"
                : flight && !storm ? $"In flight\n{Timecode(h.Duration - h.Seconds)} to sunrise"
                : storm ? "Dust front  01:30 - 04:30\nProtect both lines"
                : "Six crew. 40% power.\nDawn in eight minutes.";
            eventLog.text = flight ? h.Debrief : storm
                ? "Main power and O2 fail in the storm. Route support and bunk air to bypass."
                : "Move support inward. Trim power to 5 or less. Keep both bunks on air.";
            source.text = m.Source + (string.IsNullOrEmpty(network) ? "" : "\n" + network);
            for (int i = 0; i < 2; i++)
            {
                var o = m.Outcomes[i];
                var key = proposals[i];
                key.Enabled = !flight;
                key.Fill = m.Selected == i ? RGB(0x146157) : Plate;
                key.Label.text = (i == 0 ? "A" : "B") + $"   /   {o.Crew} survive\n{m.Tradeoffs[i]}\n" +
                    (o.FirstLoss > 0 ? "First loss " + Timecode(o.FirstLoss) : $"{o.Power} power left");
            }
            swap.Label.text = storm ? "Open Dawn" : "Open Whiteout";
            swap.Enabled = reset.Enabled = !flight || done;
            reset.Label.text = done ? "Retry" : flight ? "Replay locked" : "Clear draft";
            if (flight && !done) swap.Label.text = "In flight";
            var f = m.Forecast;
            string phase = done ? "SURVIVAL   " + h.Score + "/100" : flight ? "LIVE   /   12x" : "DRAFT PREVIEW";
            clock.text = $"{phase}      {Timecode(h.Seconds)}  /  {Timecode(h.Duration)}";
            outage.enabled = storm;
            Mark(battery, f.Blackout, h.Duration);
            Mark(casualty, f.FirstLoss, h.Duration);
            progress.rectTransform.sizeDelta = new Vector2(600f * h.Seconds / h.Duration, 9);
            prediction.text = done ? h.Debrief : flight
                ? $"T minus {Timecode(h.Duration - h.Seconds)}     /     {h.Crew} aboard\n" +
                    (h.FirstLoss > 0 ? "First loss " + Timecode(h.FirstLoss) : h.Blackout > 0 ? "Battery exhausted" : "Tracking vital signs")
                : $"{f.Crew} survive    /    {f.Score} pts    /    {f.Power} power left\n" +
                    (f.FirstLoss == 0 ? "No casualties predicted" : "First loss " + Timecode(f.FirstLoss));
            run.Enabled = !flight || done;
            run.Fill = run.Enabled ? Mint : Muted;
            run.Label.text = done ? "RETRY" : flight ? "IN FLIGHT" : "APPLY\n+ RUN";
        }
    }
}
