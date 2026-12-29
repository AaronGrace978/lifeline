using NUnit.Framework;
using static Lifeline.ActionType;
using static Lifeline.Module;

namespace Lifeline.Tests
{
    public class MissionTests
    {
        [TestCase(Crisis.Dawn, 0, 6)]
        [TestCase(Crisis.Dawn, 1, 2)]
        [TestCase(Crisis.Whiteout, 0, 6)]
        [TestCase(Crisis.Whiteout, 1, 4)]
        public void CachedForecastPlaysToSameOutcome(Crisis crisis, int index, int crew)
        {
            var mission = new Mission(crisis);
            StringAssert.Contains("CACHED", mission.Source);
            mission.Stage(index);
            mission.Tick();
            Assert.AreEqual(0, mission.Board.Seconds);
            Assert.AreEqual(crew, mission.Outcomes[index].Crew);
            mission.Commit();
            Assert.IsNotNull(mission.Edit(new Command(ToggleOperatingMode, Lab)));
            mission.Stage(1 - index);
            for (int i = 0; i < 480; i++) mission.Tick();
            Assert.AreEqual(crew, mission.Board.Crew);
            Assert.AreEqual(mission.Forecast.Power, mission.Board.Power);
            Assert.AreEqual(mission.Forecast.Heat, mission.Board.Heat);
            Assert.AreEqual(mission.Forecast.Oxygen, mission.Board.Oxygen);
            Assert.AreEqual(mission.Forecast.Debrief, mission.Board.Debrief);
        }

        [Test]
        public void PatchingBothBunksProtectsAirAndDoesNotChangeOriginalPlan()
        {
            var m = new Mission(Crisis.Whiteout);
            m.Stage(0);
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkA, 0, Line.Main)));
            Assert.Less(m.Forecast.Crew, 6);
            Assert.AreEqual(6, m.Outcomes[0].Crew);
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkA, 0, Line.Bypass)));
            Assert.AreEqual(6, m.Forecast.Crew);
            m.Stage(-1);
            Assert.AreEqual(Line.Main, m.Board.Duct(BunkA));
            Assert.AreEqual(4, m.Board.Dock(Scrubber));
        }

        [Test]
        public void BypassLimitAppliesToReactivationAndAllocation()
        {
            var m = new Mission(Crisis.Whiteout);
            m.Stage(0);
            Assert.IsNotNull(m.Edit(new Command(SetPowerAllocation, Heater, 3)));
            Assert.AreEqual(2, m.Board.Allocation(Heater));
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, BunkB, 1, Line.Bypass)));
            Assert.IsNotNull(m.Edit(new Command(ToggleOperatingMode, BunkB)));
            Assert.IsTrue(m.Board.Standby(BunkB));
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, BunkA, 1, Line.Off)));
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkB)));
            Assert.AreEqual(4, m.Board.Draw);
        }

        [Test]
        public void RejectsInvalidRoutesWithoutChangingTheForecast()
        {
            var m = new Mission(Crisis.Dawn);
            var prediction = m.Forecast;
            Assert.IsNotNull(m.Edit(new Command(MoveModule, Lab, 0, Line.Main)));
            Assert.IsNotNull(m.Edit(new Command(ToggleOperatingMode, Lab, 0, Line.Main)));
            Assert.IsNotNull(m.Edit(new Command(SetPowerAllocation, Lab, 1, (Line)42)));
            Assert.AreSame(prediction, m.Forecast);
            Assert.IsFalse(m.Edited);
        }

        [Test]
        public void StormDisconnectsMainForExactly180Ticks()
        {
            var h = new Habitat(Crisis.Whiteout);
            for (int i = 0; i < 90; i++) h.Tick();
            Assert.IsTrue(h.Storm);
            Assert.AreEqual(0, h.Draw);
            int power = h.Power;
            for (int i = 0; i < 180; i++) h.Tick();
            Assert.AreEqual(270, h.Seconds);
            Assert.AreEqual(power, h.Power);
            Assert.IsFalse(h.Storm);
            Assert.AreEqual(8, h.Draw);
        }

        [Test]
        public void PilotCanRepairContactByMovingSupportAndAdjustingPower()
        {
            var m = new Mission(Crisis.Dawn);
            m.Stage(1);
            Assert.AreEqual(2, m.Forecast.Crew);
            StringAssert.Contains("exceeded", m.Forecast.Debrief);
            var before = m.Forecast;
            var blocked = new Command(MoveModule, Scrubber, 5);
            Assert.AreEqual("Dock occupied", m.Board.Rejection(blocked));
            Assert.AreEqual("Dock occupied", m.Edit(blocked));
            Assert.AreSame(before, m.Forecast);
            Assert.AreEqual(4, m.Board.Dock(Scrubber));
            Assert.IsNull(m.Edit(new Command(MoveModule, Scrubber, 0)));
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, Scrubber, 1)));
            Assert.IsNull(m.Edit(new Command(MoveModule, Heater, 1)));
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, Heater, 1)));
            Assert.AreEqual(5, m.Board.Draw);
            Assert.IsFalse(m.Board.Standby(Relay));
            Assert.AreEqual(6, m.Forecast.Crew);
            Assert.AreEqual(0, m.Forecast.Power);
            Assert.AreEqual(0, m.Forecast.Blackout);
            m.Commit();
            for (int i = 0; i < 480; i++) m.Tick();
            Assert.AreEqual(100, m.Board.Score);
            StringAssert.Contains("moved inward", m.Board.Debrief);
        }

        [Test]
        public void PilotCanRepairWhiteoutWithoutReloadingProposal()
        {
            var m = new Mission(Crisis.Whiteout);
            m.Stage(1);
            Assert.AreEqual(4, m.Forecast.Crew);
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkB)));
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, Heater, 2)));
            Assert.AreEqual(6, m.Forecast.Crew);
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, Heater, 2, Line.Main)));
            Assert.Less(m.Forecast.Crew, 6);
            Assert.IsNull(m.Edit(new Command(SetPowerAllocation, Heater, 2, Line.Bypass)));
            Assert.AreEqual(6, m.Forecast.Crew);
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkA, 0, Line.Off)));
            StringAssert.Contains("isolated bunk", m.Forecast.Debrief);
            Assert.IsNull(m.Edit(new Command(ToggleOperatingMode, BunkA, 0, Line.Bypass)));
            Assert.AreEqual(6, m.Forecast.Crew);
            Assert.AreEqual(4, m.Outcomes[1].Crew);
        }
    }
}
