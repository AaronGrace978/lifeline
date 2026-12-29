using System;

namespace Lifeline
{
    public enum Module { Scrubber, Heater, BunkA, BunkB, Lab, Relay }
    public enum ActionType { MoveModule = 1, SetPowerAllocation, ToggleOperatingMode }

    [Serializable]
    public sealed class Command
    {
        public ActionType type;
        public Module module;
        public int value;

        public Command(ActionType type, Module module, int value = 0)
        {
            this.type = type;
            this.module = module;
            this.value = value;
        }
    }

    public sealed class Habitat
    {
        public const int Dawn = 480;
        public const int Capacity = 6000;
        public int Seconds { get; private set; }
        public int Power { get; private set; } = 2400;
        public int Oxygen { get; private set; } = 300;
        public int Heat { get; private set; } = 300;
        public int Crew { get; private set; } = 6;
        public bool Finished => Seconds >= Dawn || Crew == 0;
        public int Score => Crew * 100 / 6;

        // Docks 0..3 share the insulated trunk. Docks 4..7 have line losses.
        private int[] docks = { 4, 5, 2, 3, 6, 7 };
        private int[] watts = { 2, 2, 1, 1, 1, 1 };
        private bool[] standby = new bool[6];
        public int Dock(Module m) => docks[(int)m];
        public int Allocation(Module m) => watts[(int)m];
        public bool Standby(Module m) => standby[(int)m];
        public int Draw
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < watts.Length; i++)
                    if (!standby[i]) sum += watts[i];
                return sum;
            }
        }

        public Habitat Copy()
        {
            var copy = (Habitat)MemberwiseClone();
            copy.docks = (int[])docks.Clone();
            copy.watts = (int[])watts.Clone();
            copy.standby = (bool[])standby.Clone();
            return copy;
        }

        public bool TryApply(Command action)
        {
            if (Finished || action == null) return false;
            int i = (int)action.module;
            int v = action.value;
            if (i < 0 || i >= docks.Length) return false;
            switch (action.type)
            {
                case ActionType.MoveModule:
                    if (v < 0 || v >= 8 || Array.IndexOf(docks, v) >= 0) return false;
                    docks[i] = v;
                    return true;
                case ActionType.SetPowerAllocation:
                    if (v < 0 || v > 3 || Draw + (standby[i] ? 0 : v - watts[i]) > 8)
                        return false;
                    watts[i] = v;
                    return true;
                case ActionType.ToggleOperatingMode:
                    if (v != 0 || (standby[i] && Draw + watts[i] > 8)) return false;
                    standby[i] = !standby[i];
                    return true;
                default: return false;
            }
        }

        private int Output(Module m, bool powered)
        {
            if (!powered || Standby(m)) return 0;
            return Allocation(m) * (Dock(m) < 4 ? 6 : 3);
        }

        public void Tick()
        {
            if (Finished) return;
            int draw = Draw;
            bool powered = Power >= draw;
            Power = Math.Max(0, Power - draw);
            Oxygen = Math.Max(0, Math.Min(600, Oxygen + Output(Module.Scrubber, powered) - Crew));
            int exposed = 0;
            foreach (var bunk in Bunks)
                if (Output(bunk, powered) == 0) exposed++;
            Heat = Math.Max(0, Math.Min(600, Heat + Output(Module.Heater, powered) - Crew - exposed));
            Seconds++;
            if (Seconds % 30 == 0 && (Oxygen == 0 || Heat == 0))
            {
                cause = cause ?? (Oxygen == 0 ? "oxygen loss" : "cold");
                Crew--;
            }
        }

        private static readonly Module[] Bunks = { Module.BunkA, Module.BunkB };

        public string Debrief =>
            (Power == 0 ? "Battery depleted. " : "Reduced draw preserved battery. ") +
            (Crew == 6 ? "Air and heat sustained all six." :
                "First loss from " + cause + ". Reduce draw or move support inward.");

        private string cause;
    }
}
