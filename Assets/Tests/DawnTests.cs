using NUnit.Framework;
using static Lifeline.ActionType;
using static Lifeline.Module;

namespace Lifeline.Tests
{
    public class DawnTests
    {
        [Test]
        public void ReplayMatchesForecastAndStopsAtDawn()
        {
            var initial = new Habitat();
            var plans = new CachedCopilot().Propose(initial);
            Assert.IsTrue(plans.first.TryPreview(initial, out var flight, out var forecast));
            Assert.AreEqual(4, flight.Draw);
            Assert.AreEqual(8, initial.Draw);
            Assert.AreEqual(4, initial.Dock(Scrubber));
            Assert.AreEqual(0, initial.Seconds);
            for (int i = 0; i < 500; i++) flight.Tick();
            Assert.AreEqual(480, flight.Seconds);
            Assert.AreEqual(480, flight.Power);
            Assert.AreEqual(300, flight.Oxygen);
            Assert.AreEqual(300, flight.Heat);
            Assert.AreEqual(100, flight.Score);
            Assert.AreEqual(forecast.Score, flight.Score);
            Assert.IsFalse(flight.TryApply(new Command(ToggleOperatingMode, Lab)));
            Assert.IsTrue(plans.second.TryPreview(initial, out _, out var contact));
            Assert.AreEqual(0, contact.Power);
            Assert.AreEqual(2, contact.Crew);
            Assert.AreEqual(33, contact.Score);
        }

        [Test]
        public void BlackoutChillsBunksBeforeAirRunsOut()
        {
            var h = new Habitat();
            h.TryApply(new Command(ToggleOperatingMode, Lab));
            for (int i = 0; i < 390; i++) h.Tick();
            Assert.AreEqual(0, h.Heat);
            Assert.AreEqual(12, h.Oxygen);
            Assert.AreEqual(5, h.Crew);
        }

        [Test]
        public void InnerDockChangesOxygenProduction()
        {
            var h = new Habitat();
            h.Tick();
            Assert.AreEqual(2392, h.Power);
            Assert.AreEqual(300, h.Oxygen);
            Assert.IsTrue(h.TryApply(new Command(MoveModule, Scrubber, 0)));
            h.Tick();
            Assert.AreEqual(306, h.Oxygen);
        }

        [Test]
        public void InvalidSuffixDiscardsWholePlan()
        {
            var h = new Habitat();
            var plan = new Plan { actions = new[] {
                new Command(MoveModule, Heater, 0), new Command(MoveModule, Lab, 0)
            }};
            Assert.IsFalse(plan.TryPreview(h, out var start, out var result));
            Assert.IsNull(start);
            Assert.IsNull(result);
            Assert.AreEqual(5, h.Dock(Heater));
        }

        [Test]
        public void RejectsMalformedCommandsAndBusOverload()
        {
            var h = new Habitat();
            Assert.IsFalse(h.TryApply(null));
            Assert.IsFalse(h.TryApply(new Command((ActionType)99, Lab)));
            Assert.IsFalse(h.TryApply(new Command(MoveModule, (Module)99)));
            Assert.IsFalse(h.TryApply(new Command(MoveModule, Lab, 8)));
            Assert.IsFalse(h.TryApply(new Command(SetPowerAllocation, Lab, -1)));
            Assert.IsFalse(h.TryApply(new Command(SetPowerAllocation, Lab, 4)));
            Assert.IsFalse(h.TryApply(new Command(ToggleOperatingMode, Lab, 1)));
            Assert.IsFalse(h.TryApply(new Command(SetPowerAllocation, Lab, 2)));
            Assert.IsTrue(h.TryApply(new Command(ToggleOperatingMode, Lab)));
            Assert.IsTrue(h.TryApply(new Command(SetPowerAllocation, Lab, 2)));
            Assert.IsFalse(h.TryApply(new Command(ToggleOperatingMode, Lab)));
            Assert.AreEqual(7, h.Draw);
        }
    }
}
