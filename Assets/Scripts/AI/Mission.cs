using System;

namespace Lifeline
{
    // Opening proposals, editable draft and committed flight never share mutable arrays.
    public sealed class Mission
    {
        private readonly Habitat opening;
        private readonly Habitat[] starts = new Habitat[2];
        public readonly Habitat[] Outcomes = new Habitat[2];
        public readonly string[] Tradeoffs = new string[2];
        public string Source { get; private set; }
        public bool Edited { get; private set; }
        public bool Running { get; private set; }
        public Habitat Board { get; private set; }
        public Habitat Forecast { get; private set; }
        public int Selected { get; private set; } = -1;

        public Mission(Crisis scenario)
        {
            opening = new Habitat(scenario);
            Board = opening.Copy();
            if (!Offer(new CachedCopilot())) throw new InvalidOperationException("Invalid cache");
            Predict();
        }

        // A late provider answer must never replace a pilot's work, even partially.
        public bool Offer(ICopilot pilot)
        {
            if (Edited || Running) return false;
            var pair = pilot.Propose(opening.Copy());
            if (pair.first == null || pair.second == null ||
                !pair.first.TryPreview(opening, out var a, out var resultA) ||
                !pair.second.TryPreview(opening, out var b, out var resultB)) return false;
            starts[0] = a;
            starts[1] = b;
            Outcomes[0] = resultA;
            Outcomes[1] = resultB;
            Tradeoffs[0] = pair.first.tradeoff;
            Tradeoffs[1] = pair.second.tradeoff;
            Source = pilot.Source;
            return true;
        }

        public void Stage(int index)
        {
            if (Running || index < -1 || index > 1) return;
            Selected = index;
            Board = (index == -1 ? opening : starts[index]).Copy();
            Predict();
            Edited = true;
        }

        public string Edit(Command action)
        {
            if (Running) return "Flight locked";
            if (!Board.TryApply(action, out var error)) return error;
            Edited = true;
            Selected = -1;
            Predict();
            return null;
        }

        private void Predict()
        {
            Forecast = Board.Copy();
            while (!Forecast.Finished) Forecast.Tick();
        }

        public void Commit()
        {
            if (Running) return;
            Board = Board.Copy();
            Running = true;
        }

        public void Tick()
        {
            if (Running) Board.Tick();
        }
    }
}
