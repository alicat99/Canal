using System.Collections.Generic;
using NUnit.Framework;

namespace Canel.Game.Simulation.Tests
{
    public sealed class SimulationClockTests
    {
        [Test]
        public void Advance_UsesFixedTicks()
        {
            var system = new CountingSystem();
            var clock = new SimulationClock(0.1f, new List<ISimulationSystem> { system });

            var first_advance = clock.Advance(0.25f);
            var second_advance = clock.Advance(0.05f);

            Assert.That(first_advance, Is.EqualTo(2));
            Assert.That(second_advance, Is.EqualTo(1));
            Assert.That(system.Ticks, Is.EqualTo(new long[] { 1, 2, 3 }));
        }

        [Test]
        public void Pause_PreservesPendingTime()
        {
            var clock = new SimulationClock(0.1f, new List<ISimulationSystem>());
            clock.Advance(0.05f);
            clock.SetPaused(true);

            Assert.That(clock.Advance(1f), Is.Zero);

            clock.SetPaused(false);

            Assert.That(clock.Advance(0.05f), Is.EqualTo(1));
        }

        [Test]
        public void Speed_MultipliesElapsedTime()
        {
            var clock = new SimulationClock(0.1f, new List<ISimulationSystem>());
            clock.SetSpeed(4f);

            Assert.That(clock.Advance(0.05f), Is.EqualTo(2));
            Assert.That(clock.ElapsedSeconds, Is.EqualTo(0.2f));
        }

        [Test]
        public void Pause_FreezesElapsedTime()
        {
            var clock = new SimulationClock(0.1f, new List<ISimulationSystem>());
            clock.Advance(0.05f);
            clock.SetPaused(true);

            clock.Advance(1f);

            Assert.That(clock.ElapsedSeconds, Is.EqualTo(0.05f));

            clock.SetPaused(false);
            clock.Advance(0.05f);

            Assert.That(clock.ElapsedSeconds, Is.EqualTo(0.1f));
        }

        [Test]
        public void TickEvent_ObservesEveryIntermediateSystemState()
        {
            var system = new CountingSystem();
            var clock = new SimulationClock(
                0.1f,
                new List<ISimulationSystem> { system });
            var observed_counts = new List<int>();
            clock.Ticked += tick => observed_counts.Add(system.Ticks.Count);

            clock.Advance(0.4f);

            Assert.That(observed_counts, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }

        [Test]
        public void TickSeconds_ExposesConfiguredDuration()
        {
            var clock = new SimulationClock(0.25f, new List<ISimulationSystem>());

            Assert.That(clock.TickSeconds, Is.EqualTo(0.25f));
        }

        sealed class CountingSystem : ISimulationSystem
        {
            public List<long> Ticks { get; } = new();

            public void Tick(long tick)
            {
                Ticks.Add(tick);
            }
        }
    }
}
