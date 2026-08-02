using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Logistics.Tests
{
    public sealed class PortCargoPolicyTests
    {
        static readonly DefinitionId Copper = new("copper");

        [Test]
        public void LoadPolicy_DefaultsToMaximumTransfer()
        {
            var policy = new PortCargoPolicy(
                Copper,
                CargoOperationAvailability.Load,
                CargoOperation.Load);

            var rule = policy.CreateDefaultRule(18);

            Assert.That(rule.Operation, Is.EqualTo(CargoOperation.Load));
            Assert.That(rule.MaximumTransfer, Is.EqualTo(18));
            Assert.That(policy.CanChangeOperation, Is.False);
        }

        [Test]
        public void UnloadPolicy_DefaultsToMaximumTransfer()
        {
            var policy = new PortCargoPolicy(
                Copper,
                CargoOperationAvailability.Unload,
                CargoOperation.Unload);

            var rule = policy.CreateDefaultRule(18);

            Assert.That(rule.Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(rule.MaximumTransfer, Is.EqualTo(18));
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

        [Test]
        public void AllItemsDefaultRule_UsesConfiguredOperation()
        {
            var port = new PortState(
                "warehouse-port",
                "창고",
                new GridPosition(0, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Load)
                },
                false,
                true,
                CargoOperation.Load);

            var rules = port.CreateDefaultCargoRules(18);

            Assert.That(rules.Count, Is.EqualTo(1));
            Assert.That(rules[0].AppliesToAllItems, Is.True);
            Assert.That(rules[0].Operation, Is.EqualTo(CargoOperation.Load));
            Assert.That(rules[0].MaximumTransfer, Is.EqualTo(18));
        }
    }
}
