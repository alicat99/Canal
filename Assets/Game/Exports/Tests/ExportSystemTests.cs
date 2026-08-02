using Canel.Game.Production;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Exports.Tests
{
    public sealed class ExportSystemTests
    {
        static readonly DefinitionId Copper = new("copper_ore");
        static readonly DefinitionId RefinedCopper = new("refined_copper");

        [Test]
        public void Campaign_ExposesDataDrivenInitialInventory()
        {
            var initial_inventory = new[]
            {
                new ItemAmount(Copper, 12),
                new ItemAmount(RefinedCopper, 3)
            };
            var campaign = new ExportCampaignDefinition(
                "prototype",
                new ExportOrderDefinition[0],
                initial_inventory);

            Assert.That(campaign.InitialInventory, Is.SameAs(initial_inventory));
            Assert.That(campaign.InitialInventory[0].ItemId, Is.EqualTo(Copper));
            Assert.That(campaign.InitialInventory[0].Amount, Is.EqualTo(12));
        }

        [Test]
        public void Shipment_ConsumesOneSixthOfPerMinuteRequirementRoundedUp()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 20);
            var exports = System(
                inventory,
                Order("copper", 1, 3, new ItemAmount(Copper, 61)));

            exports.Tick(1);

            Assert.That(exports.GetShipmentRequirement(Copper), Is.EqualTo(11));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(9));
            Assert.That(exports.SuccessfulShipmentStreak, Is.EqualTo(1));
            Assert.That(exports.FailedShipmentCount, Is.Zero);
            Assert.That(
                exports.Status,
                Is.EqualTo(ExportCampaignStatus.Running));
        }

        [Test]
        public void PartialShipment_ExportsAvailableCargoAndCountsFailure()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 7);
            var exports = System(
                inventory,
                Order("copper", 1, 3, new ItemAmount(Copper, 60)));

            exports.Tick(1);

            Assert.That(inventory.GetQuantity(Copper), Is.Zero);
            Assert.That(exports.SuccessfulShipmentStreak, Is.Zero);
            Assert.That(exports.FailedShipmentCount, Is.EqualTo(1));
            Assert.That(exports.RemainingTicks, Is.EqualTo(1));
        }

        [Test]
        public void ThreeConsecutiveSuccessfulShipments_AdvanceRound()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 30);
            var first = Order(
                "raw",
                1,
                3,
                new ItemAmount(Copper, 60));
            var second = Order(
                "refined",
                1,
                3,
                new ItemAmount(RefinedCopper, 6));
            var exports = System(inventory, first, second);

            exports.Tick(1);
            exports.Tick(2);
            exports.Tick(3);

            Assert.That(exports.CompletedOrderCount, Is.EqualTo(1));
            Assert.That(exports.CurrentOrder, Is.SameAs(second));
            Assert.That(exports.SuccessfulShipmentStreak, Is.Zero);
            Assert.That(exports.FailedShipmentCount, Is.Zero);
            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
        }

        [Test]
        public void FailedShipment_ResetsSuccessStreak()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 1, 3, new ItemAmount(Copper, 60)));
            exports.Tick(1);
            inventory.Add(Copper, 9);

            exports.Tick(2);

            Assert.That(exports.SuccessfulShipmentStreak, Is.Zero);
            Assert.That(exports.FailedShipmentCount, Is.EqualTo(1));
        }

        [Test]
        public void RoundFailsAfterConfiguredTotalFailedShipments()
        {
            var exports = System(
                new Inventory(100),
                Order("copper", 1, 2, new ItemAmount(Copper, 6)));

            exports.Tick(1);

            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
            Assert.That(exports.FailedShipmentCount, Is.EqualTo(1));
            Assert.That(exports.IsNextShipmentFailureFatal, Is.True);

            exports.Tick(2);

            Assert.That(
                exports.Status,
                Is.EqualTo(ExportCampaignStatus.Failed));
            Assert.That(exports.FailedShipmentCount, Is.EqualTo(2));
            Assert.That(exports.IsNextShipmentFailureFatal, Is.False);
        }

        [Test]
        public void DisabledCampaign_PreservesNextShipmentCountdown()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 5, 3, new ItemAmount(Copper, 60)));

            exports.SetEnabled(false);
            exports.Tick(1);

            Assert.That(exports.IsEnabled, Is.False);
            Assert.That(exports.RemainingTicks, Is.EqualTo(5));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(10));
        }

        [Test]
        public void FinalRoundSucceedsAfterThreeSuccessfulShipments()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 30);
            var exports = System(
                inventory,
                Order("copper", 1, 3, new ItemAmount(Copper, 60)));

            exports.Tick(1);
            exports.Tick(2);
            exports.Tick(3);

            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Succeeded));
            Assert.That(exports.CompletedOrderCount, Is.EqualTo(1));
            Assert.That(inventory.GetQuantity(Copper), Is.Zero);
        }

        [Test]
        public void ReadModel_ExposesDisplayAndShipmentProgressWithoutMutation()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 3);
            var order = new ExportOrderDefinition(
                "raw",
                "원료 구리",
                100,
                4,
                new[] { new ItemAmount(Copper, 60) });
            var exports = System(inventory, order);

            Assert.That(exports.CurrentOrder.DisplayName, Is.EqualTo("원료 구리"));
            Assert.That(exports.CurrentOrder.MaximumFailedShipments, Is.EqualTo(4));
            Assert.That(exports.OrderCount, Is.EqualTo(1));
            Assert.That(exports.GetQuantity(Copper), Is.EqualTo(3));
            Assert.That(exports.GetShipmentRequirement(Copper), Is.EqualTo(10));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(3));
        }

        static ExportSystem System(
            Inventory inventory,
            params ExportOrderDefinition[] orders)
        {
            return new ExportSystem(
                new ExportCampaignDefinition("prototype", orders),
                inventory);
        }

        static ExportOrderDefinition Order(
            string id,
            int shipment_interval_ticks,
            int maximum_failed_shipments,
            params ItemAmount[] requirements_per_minute)
        {
            return new ExportOrderDefinition(
                id,
                id,
                shipment_interval_ticks,
                maximum_failed_shipments,
                requirements_per_minute);
        }
    }
}
