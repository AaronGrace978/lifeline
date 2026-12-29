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

    // Authored for the initial crisis only. Never present these as a live response.
    public sealed class CachedCopilot : ICopilot
    {
        public string Source => "OFFLINE  /  CACHED PLANS";

        public (Plan first, Plan second) Propose(Habitat state)
        {
            return (
                new Plan {
                    tradeoff = "Reserve   /   Lab and relay offline, support on inner docks",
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
                    tradeoff = "Contact   /   Keep relay, avoid moves, risk blackout",
                    actions = new[] { new Command(ToggleOperatingMode, Lab) }
                });
        }
    }
}
