using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Logistics.Tests
{
    public sealed class PortCargoPolicyTests
    {
        static readonly DefinitionId Copper = new("copper");

        [Test]
        public void LoadPolicy_DefaultsToFullVesselCapacity()
        {
            var policy = new PortCargoPolicy(
                Copper,
                CargoOperationAvailability.Load,
                CargoOperation.Load);

            var rule = policy.CreateDefaultRule(18);

            Assert.That(rule.Operation, Is.EqualTo(CargoOperation.Load));
            Assert.That(rule.MinimumOnVessel, Is.Zero);
            Assert.That(rule.MaximumOnVessel, Is.EqualTo(18));
            Assert.That(policy.CanChangeOperation, Is.False);
        }

        [Test]
        public void UnloadPolicy_DefaultsToEmptyVessel()
        {
            var policy = new PortCargoPolicy(
                Copper,
                CargoOperationAvailability.Unload,
                CargoOperation.Unload);

            var rule = policy.CreateDefaultRule(18);

            Assert.That(rule.Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(rule.MinimumOnVessel, Is.Zero);
            Assert.That(rule.MaximumOnVessel, Is.Zero);
            Assert.That(policy.CanChangeOperation, Is.False);
        }

        [Test]
        public void BidirectionalPolicy_AllowsOperationChange()
        {
            var policy = new PortCargoPolicy(
                Copper,
                CargoOperationAvailability.LoadAndUnload,
                CargoOperation.Unload);

            Assert.That(policy.Allows(CargoOperation.Load), Is.True);
            Assert.That(policy.Allows(CargoOperation.Unload), Is.True);
            Assert.That(policy.CanChangeOperation, Is.True);
        }
    }
}
