using Canel.Game.Exports;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Prototype.Tests
{
    public sealed class PrototypeWorldTests
    {
        [Test]
        public void IntegratedWorld_AdvancesProductionTrafficAndExports()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            for (var tick = 0; tick < 500; tick++)
                clock.Advance(1f);

            Assert.That(world.Routes.Count, Is.EqualTo(4));
            Assert.That(world.Vessels.Count, Is.EqualTo(7));
            Assert.That(world.Exports.CompletedOrderCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Exports.Status, Is.Not.EqualTo(ExportCampaignStatus.Failed));
        }
    }
}
