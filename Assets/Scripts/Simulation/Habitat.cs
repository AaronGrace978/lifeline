using System;

namespace Lifeline
{
    public enum Module { Scrubber, Heater, BunkA, BunkB, Lab, Relay }
    public enum ActionType { MoveModule = 1, SetPowerAllocation, ToggleOperatingMode }
    public enum Line { Keep, Main, Bypass, Off }
    public enum Crisis { Dawn, Whiteout }

    [Serializable]
    public sealed class Command
    {
        public ActionType type;
        public Module module;
        public int value;
        public Line line;

        public Command(ActionType type, Module module, int value = 0, Line line = Line.Keep)
        {
            this.type = type;
            this.module = module;
            this.value = value;
            this.line = line;
        }
    }

    public sealed class Habitat
    {
        public const int Dawn = 480, Capacity = 6000, StormStart = 90, StormEnd = 270;
        public Crisis Scenario { get; }
        public int Duration => Scenario == Crisis.Dawn ? Dawn : 360;
        public int Seconds { get; private set; }
        public int Power { get; private set; }
        public int Oxygen { get; private set; } = 300;
        public int Heat { get; private set; } = 300;
        public int Crew { get; private set; } = 6;
        public int FirstLoss { get; private set; }
        public int Blackout { get; private set; }
        public bool Storm => Scenario == Crisis.Whiteout && Seconds >= StormStart && Seconds < StormEnd;
        public bool Finished => Seconds >= Duration || Crew == 0;
        public int Score => Crew * 100 / 6;

        // A module carries its patch leads with it. Docks 0..3 insulate support equipment.
        private int[] docks = { 4, 5, 2, 3, 6, 7 };
        private int[] watts = { 2, 2, 1, 1, 1, 1 };
        private bool[] standby = new bool[6];
        private Line[] feeds = { Line.Main, Line.Main, Line.Main, Line.Main, Line.Main, Line.Main };
        private Line[] ducts = { Line.Main, Line.Main };
        private string cause;

        public Habitat(Crisis scenario = Crisis.Dawn)
        {
            Scenario = scenario;
            Power = scenario == Crisis.Dawn ? 2400 : 1800;
        }

        public int Dock(Module m) => docks[(int)m];
        public Module? At(int dock)
        {
            int index = Array.IndexOf(docks, dock);
            return index < 0 ? (Module?)null : (Module)index;
        }
        public int Allocation(Module m) => watts[(int)m];
        public bool Standby(Module m) => standby[(int)m];
        public Line Feed(Module m) => feeds[(int)m];
        public static bool IsBunk(Module m) => m == Module.BunkA || m == Module.BunkB;
        public Line Duct(Module m) => ducts[(int)m - (int)Module.BunkA];
        public bool Online(Line line) => line == Line.Bypass || (line == Line.Main && !Storm);

        public int Load(Line line)
        {
            int sum = 0;
            for (int i = 0; i < watts.Length; i++)
                if (!standby[i] && feeds[i] == line) sum += watts[i];
            return sum;
        }

        public int Draw => Load(Line.Bypass) + (Storm ? 0 : Load(Line.Main));
        public bool Powered(Module m) => Online(Feed(m)) && !Standby(m) && Allocation(m) > 0 && Power >= Draw;

        public Habitat Copy()
        {
            var copy = (Habitat)MemberwiseClone();
            copy.docks = (int[])docks.Clone();
            copy.watts = (int[])watts.Clone();
            copy.standby = (bool[])standby.Clone();
            copy.feeds = (Line[])feeds.Clone();
            copy.ducts = (Line[])ducts.Clone();
            return copy;
        }

        public bool TryApply(Command action) => TryApply(action, out _);

        public bool TryApply(Command action, out string error)
        {
            error = Rejection(action);
            if (error != null) return false;
            int i = (int)action.module;
            switch (action.type)
            {
                case ActionType.MoveModule:
                    docks[i] = action.value;
                    break;
                case ActionType.SetPowerAllocation:
                    watts[i] = action.value;
                    if (action.line != Line.Keep) feeds[i] = action.line;
                    break;
                case ActionType.ToggleOperatingMode:
                    if (action.line == Line.Keep) standby[i] = !standby[i];
                    else ducts[i - (int)Module.BunkA] = action.line;
                    break;
            }
            return true;
        }

        // Used for hover feedback as well as commit. Never test a drop by mutating the board.
        public string Rejection(Command action)
        {
            if (Finished) return "Flight locked";
            if (action == null || (uint)action.module >= docks.Length || (uint)action.line > (uint)Line.Off)
                return "Unknown module or line";

            Module m = action.module;
            int v = action.value;
            Line next = action.line == Line.Keep ? Feed(m) : action.line;
            int allocation = Allocation(m);
            bool idle = Standby(m);
            switch (action.type)
            {
                case ActionType.MoveModule:
                    if (action.line != Line.Keep || (uint)v >= 8) return "Outside dock";
                    return At(v).HasValue ? "Dock occupied" : null;
                case ActionType.SetPowerAllocation:
                    if ((uint)v > 3) return "Power range 0 - 3";
                    allocation = v;
                    break;
                case ActionType.ToggleOperatingMode:
                    if (v != 0) return "Mode needs value 0";
                    if (action.line != Line.Keep)
                        return IsBunk(m) ? null : "O2 lines serve bunks only";
                    idle = !idle;
                    break;
                default:
                    return "Unknown action";
            }
            // Check both limits even if the main trunk is currently offline.
            int oldLoad = Standby(m) || Feed(m) == Line.Off ? 0 : Allocation(m);
            int newLoad = idle || next == Line.Off ? 0 : allocation;
            int bypass = Load(Line.Bypass);
            if (bypass - (Feed(m) == Line.Bypass ? oldLoad : 0) +
                (next == Line.Bypass ? newLoad : 0) > 4) return "Bypass full (4)";
            return Load(Line.Main) + bypass - oldLoad + newLoad > 8 ? "Bus full (8)" : null;
        }

        private int Output(Module m, bool powered)
        {
            if (!powered || !Online(Feed(m)) || Standby(m)) return 0;
            return Allocation(m) * (Dock(m) < 4 ? 6 : 3);
        }

        public void Tick()
        {
            if (Finished) return;
            int draw = Draw;
            bool powered = Power >= draw;
            if (!powered && Blackout == 0) Blackout = Seconds + 1;
            Power = Math.Max(0, Power - draw);
            int exposed = 0, isolated = 0;
            foreach (var bunk in Bunks)
            {
                if (Output(bunk, powered) == 0) exposed++;
                if (!Online(Duct(bunk))) isolated++;
            }
            // An isolated bunk can breathe down the reserve but cannot receive new air.
            int air = Output(Module.Scrubber, powered);
            if (isolated > 0) air = Math.Min(air, 3 * (2 - isolated));
            Oxygen = Clamp(Oxygen + air - Crew);
            Heat = Clamp(Heat + Output(Module.Heater, powered) - Crew - exposed - (Storm ? 2 : 0));
            Seconds++;
            if (Seconds % 30 == 0 && (Oxygen == 0 || Heat == 0))
            {
                if (FirstLoss == 0)
                {
                    FirstLoss = Seconds;
                    cause = Oxygen == 0 ? (isolated > 0 ? "isolated bunk" : "oxygen loss") : "cold";
                }
                Crew--;
            }
        }

        private static int Clamp(int value) => Math.Max(0, Math.Min(600, value));
        private static readonly Module[] Bunks = { Module.BunkA, Module.BunkB };

        public string Debrief
        {
            get
            {
                int inner = (Dock(Module.Scrubber) < 4 ? 1 : 0) + (Dock(Module.Heater) < 4 ? 1 : 0);
                int protectedAir = (Duct(Module.BunkA) == Line.Bypass ? 1 : 0) +
                    (Duct(Module.BunkB) == Line.Bypass ? 1 : 0);
                string choice;
                if (Scenario == Crisis.Whiteout)
                {
                    if (protectedAir < 2) choice = $"Only {protectedAir}/2 bunk O2 lines bypassed";
                    else if (Feed(Module.Heater) != Line.Bypass || Standby(Module.Heater))
                        choice = "Heater outside active bypass";
                    else choice = $"Air protected, heater at {Allocation(Module.Heater)} on bypass";
                }
                else if (Duct(Module.BunkA) == Line.Off || Duct(Module.BunkB) == Line.Off)
                    choice = "Bunk air disconnected";
                else if (inner == 2) choice = $"Both supports moved inward. Draw {Draw}/8";
                else if (Draw > 5) choice = $"Draw {Draw}/8 exceeded the 5-unit budget";
                else choice = $"Inner support {inner}/2, draw {Draw}/8";
                string result = FirstLoss > 0 ? $"{cause} at {FirstLoss}s" : "No crew lost";
                if (Blackout > 0) result = $"Blackout {Blackout}s. " + result;
                return choice + "\n" + result;
            }
        }
    }
}
