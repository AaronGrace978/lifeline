using System;
using static Lifeline.ActionType;
using static Lifeline.Module;

namespace Lifeline
{
    [Serializable]
    public sealed class Plan
    {
        public string tradeoff;
        public Command[] actions;

        public bool TryPreview(Habitat source, out Habitat start, out Habitat outcome)
        {
            start = outcome = null;
            if (source == null || source.Finished || actions == null ||
                actions.Length == 0 || actions.Length > 16) return false;
            var draft = source.Copy();
            foreach (var action in actions)
                if (!draft.TryApply(action)) return false;
            start = draft;
            outcome = draft.Copy();
            while (!outcome.Finished) outcome.Tick();
            return true;
        }
    }

    public interface ICopilot
    {
        string Source { get; }
        (Plan first, Plan second) Propose(Habitat state);
    }

    // Authored opening moves. A player can always start editing immediately.
    public sealed class CachedCopilot : ICopilot
    {
        public string Source { get; }
        public CachedCopilot(string reason = null)
        {
            Source = "OFFLINE / CACHED" + (reason == null ? "" : "\n" + reason);
        }

        public (Plan first, Plan second) Propose(Habitat state)
        {
            if (state.Scenario == Crisis.Whiteout)
                return (Shelter(true), Shelter(false));
            return (
                new Plan {
                    tradeoff = "Cut lab and relay to save power",
                    actions = new[] {
                        new Command(ToggleOperatingMode, Lab),
                        new Command(ToggleOperatingMode, Relay),
                        new Command(MoveModule, Scrubber, 0),
                        new Command(MoveModule, Heater, 1),
                        new Command(SetPowerAllocation, Scrubber, 1),
                        new Command(SetPowerAllocation, Heater, 1)
                    }
                },
                new Plan {
                    tradeoff = "Keep relay but risk blackout",
                    actions = new[] { new Command(ToggleOperatingMode, Lab) }
                });
        }

        private static Plan Shelter(bool prioritizeHeat)
        {
            return new Plan {
                tradeoff = prioritizeHeat ? "Idle bunk B for extra heat" : "Power both bunks but risk cold",
                actions = new[] {
                    new Command(ToggleOperatingMode, Lab),
                    new Command(ToggleOperatingMode, Relay),
                    new Command(MoveModule, Scrubber, 0),
                    new Command(MoveModule, Heater, 1),
                    new Command(SetPowerAllocation, Scrubber, 1, Line.Bypass),
                    new Command(SetPowerAllocation, Heater, prioritizeHeat ? 2 : 1, Line.Bypass),
                    new Command(SetPowerAllocation, BunkA, 1, Line.Bypass),
                    prioritizeHeat ? new Command(ToggleOperatingMode, BunkB)
                        : new Command(SetPowerAllocation, BunkB, 1, Line.Bypass),
                    new Command(ToggleOperatingMode, BunkA, 0, Line.Bypass),
                    new Command(ToggleOperatingMode, BunkB, 0, Line.Bypass)
                }
            };
        }
    }
}
