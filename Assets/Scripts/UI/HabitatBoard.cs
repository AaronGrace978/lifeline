using System;
using UnityEngine;
using UnityEngine.UI;
using static Lifeline.ConsoleSurface;
using static Lifeline.ActionType;

namespace Lifeline
{
    internal sealed class HabitatBoard
    {
        public readonly ConsoleSurface Surface;
        private readonly Key[] docks = new Key[8];
        private readonly RawImage[] pods = new RawImage[8];
        private readonly Image[] power = new Image[8], air = new Image[8];
        private readonly Key[] routes = new Key[6];
        private readonly Text[] status = new Text[8];
        private readonly Text message, inspector, title;
        private readonly Key mode, less, more;
        private readonly Texture2D[] icons = new Texture2D[6];
        private readonly Action<Command> edit;
        private Habitat state;
        public Module Selected { get; set; }
        public Texture2D SelectedIcon => icons[(int)Selected];

        public HabitatBoard(Transform parent, Action<Command> edit)
        {
            this.edit = edit;
            var s = Surface = new ConsoleSurface(parent, "Habitat", 0, 95, 1.85f, 920, 680);
            for (int i = 0; i < icons.Length; i++) icons[i] = Resources.Load<Texture2D>(((Module)i).ToString());
            s.Label("L I F E L I N E", 24, 7, 310, 50, 35, White);
            title = s.Label("", 336, 8, 560, 46, 25, Mint, TextAnchor.MiddleRight);
            s.Label("INNER    /    2x support", 24, 54, 340, 36, 22, Muted);
            s.Label("OUTER    /    1x support", 24, 394, 340, 36, 22, Muted);
            s.Label("PWR   /   MAIN + BYPASS", 480, 54, 416, 36, 21, Amber, TextAnchor.MiddleRight);
            s.Label("O2   /   MAIN + BYPASS", 480, 394, 416, 36, 21, Blue, TextAnchor.MiddleRight);

            // Shared trunks run between the rows. Each lead ends on its selected rail.
            for (int j = 0; j < 4; j++)
                s.Box(24, 226 + j * 10, 872, 4, j < 2 ? Amber : Blue).color *=
                    j % 2 == 0 ? Color.white : new Color(.6f, .6f, .6f);
            for (int i = 0; i < 8; i++)
            {
                float x = 24 + 220 * (i % 4), y = i < 4 ? 94 : 272;
                power[i] = s.Box(x + 55, 0, 6, 1, Amber);
                air[i] = s.Box(x + 148, 0, 6, 1, Blue);
                var dock = docks[i] = s.Button("", x, y, 212, 120, null);
                dock.Dock = i;
                dock.Label.alignment = TextAnchor.UpperLeft;
                dock.Label.rectTransform.anchoredPosition = new Vector2(x + 10, -y - 6);
                dock.Label.rectTransform.sizeDelta = new Vector2(196, 32);
                pods[i] = s.Art("Scrubber", x + 5, y + 40, 100, 72);
                status[i] = s.Label("", x + 109, y + 34, 100, 82, 21, White);
            }

            message = s.Label("", 24, 432, 872, 44, 23, White, TextAnchor.MiddleCenter);
            inspector = s.Label("", 24, 481, 376, 54, 27, White);
            less = s.Button("-", 412, 481, 74, 54, () => Allocate(-1), 34);
            more = s.Button("+", 496, 481, 74, 54, () => Allocate(1), 34);
            mode = s.Button("", 580, 481, 316, 54, () => edit(new Command(ToggleOperatingMode, Selected)));
            for (int i = 0; i < routes.Length; i++)
            {
                bool oxygen = i >= 3;
                Line line = (Line)(1 + i % 3);
                float x = 24 + (oxygen ? 444 : 0);
                if (i % 3 == 0) s.Label(oxygen ? "O2" : "PWR", x, 544, 424, 44, 22, oxygen ? Blue : Amber);
                routes[i] = s.Button(line.ToString(), x + (i % 3) * 146, 588, 136, 66,
                    () => Patch(oxygen, line));
            }
            s.Label("Select a bunk to patch its air line", 539, 544, 357, 44, 20, Muted);
        }

        private void Allocate(int delta) =>
            edit(new Command(SetPowerAllocation, Selected, state.Allocation(Selected) + delta));

        private void Patch(bool oxygen, Line line) =>
            edit(oxygen ? new Command(ToggleOperatingMode, Selected, 0, line)
                : new Command(SetPowerAllocation, Selected, state.Allocation(Selected), line));

        private static void Lead(Image cable, Line line, int top, int rail, bool online)
        {
            cable.enabled = line != Line.Off;
            if (!cable.enabled) return;
            int end = rail + (line == Line.Bypass ? 10 : 0);
            var r = cable.rectTransform;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, -Math.Min(top, end));
            r.sizeDelta = new Vector2(6, Math.Abs(end - top) + 2);
            cable.color = !online ? Red : rail == 226 ? Amber : Blue;
        }

        public void Hint(string text, Color color)
        {
            message.color = color;
            message.text = text;
        }

        public void Draw(Mission mission)
        {
            state = mission.Board;
            bool editing = !mission.Running;
            title.text = state.Scenario == Crisis.Dawn ? "01    /    DAWN     +     8 MIN"
                : "02    /    WHITEOUT     +     6 MIN";
            for (int i = 0; i < 8; i++)
            {
                var item = state.At(i);
                var key = docks[i];
                key.Enabled = editing;
                pods[i].enabled = item.HasValue;
                power[i].enabled = air[i].enabled = false;
                status[i].text = "";
                key.Fill = RGB(0x122737);
                key.Label.color = Muted;
                key.Label.text = $"0{i}    /    OPEN";
                if (!item.HasValue) continue;
                Module m = item.Value;
                bool on = state.Powered(m);
                key.Fill = editing && m == Selected ? RGB(0x146157) : Plate;
                key.Label.color = editing && m == Selected ? Mint : White;
                key.Label.text = $"0{i}   {m}";
                pods[i].texture = icons[(int)m];
                pods[i].color = on ? Color.white : new Color(.5f, .55f, .6f);
                Line feed = state.Feed(m);
                int edge = i < 4 ? 214 : 272;
                Lead(power[i], feed, edge, 226, state.Online(feed));
                status[i].color = on ? White : state.Standby(m) ? Muted : Red;
                status[i].text = (state.Standby(m) ? "IDLE" : on ? $"{state.Allocation(m)} PWR" : "DARK")
                    + "\n" + feed;
                if (Habitat.IsBunk(m))
                {
                    Line duct = state.Duct(m);
                    Lead(air[i], duct, edge, 246, state.Online(duct));
                    status[i].text += "\nO2 " + (state.Online(duct) ? duct.ToString() : "CUT");
                }
            }

            inspector.text = $"{Selected}    /    {state.Allocation(Selected)} PWR";
            mode.Label.text = state.Standby(Selected) ? "Idle  >  Activate" : "Active  >  Standby";
            mode.Enabled = less.Enabled = more.Enabled = editing;
            for (int i = 0; i < routes.Length; i++)
            {
                bool applicable = i < 3 || Habitat.IsBunk(Selected);
                var route = routes[i];
                route.Enabled = applicable && editing;
                var selected = applicable && (i < 3 ? state.Feed(Selected) : state.Duct(Selected)) == (Line)(1 + i % 3);
                route.Fill = selected ? (i < 3 ? Amber : Blue) : Plate;
                route.Label.color = selected ? Ink : applicable ? White : Muted;
                route.Label.text = applicable ? ((Line)(1 + i % 3)).ToString() : "-";
            }
        }
    }
}
