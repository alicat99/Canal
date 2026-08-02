using Canel.Game.Production;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Exports.Tests
{
    public sealed class ExportSystemTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId RefinedCopper = new DefinitionId("refined_copper");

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
        public void ManualExport_ConsumesAllRequirementsAndSucceeds()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 5, new ItemAmount(Copper, 10)));

            var exported = exports.TryExportCurrentOrder();

            Assert.That(exported, Is.True);
            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Succeeded));
            Assert.That(exports.CompletedOrderCount, Is.EqualTo(1));
            Assert.That(inventory.GetQuantity(Copper), Is.Zero);
        }

        [Test]
        public void ManualExport_RejectsPartialInventoryWithoutConsumption()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 9);
            var exports = System(
                inventory,
                Order("copper", 5, new ItemAmount(Copper, 10)));

            var exported = exports.TryExportCurrentOrder();

            Assert.That(exported, Is.False);
            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(9));
            Assert.That(exports.RemainingTicks, Is.EqualTo(5));
        }

        [Test]
        public void ReadyOrder_WaitsForManualExportWhileTimeRemains()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 5, new ItemAmount(Copper, 10)));

            exports.Tick(1);

            Assert.That(exports.CanExportCurrentOrder, Is.True);
            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
            Assert.That(exports.CompletedOrderCount, Is.Zero);
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(10));
            Assert.That(exports.RemainingTicks, Is.EqualTo(4));
        }

        [Test]
        public void DisabledCampaign_PreservesDeadlineAndRejectsManualExport()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 5, new ItemAmount(Copper, 10)));

            exports.SetEnabled(false);
            exports.Tick(1);

            Assert.That(exports.IsEnabled, Is.False);
            Assert.That(exports.CanExportCurrentOrder, Is.False);
            Assert.That(exports.TryExportCurrentOrder(), Is.False);
            Assert.That(exports.RemainingTicks, Is.EqualTo(5));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(10));
        }

        [Test]
        public void TimeLimitExpires_FailsCampaign()
        {
            var inventory = new Inventory(100);
            var exports = System(
                inventory,
                Order("copper", 2, new ItemAmount(Copper, 1)));

            exports.Tick(1);
            exports.Tick(2);

            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Failed));
        }

        [Test]
        public void TimeLimitExpires_AutomaticallyExportsReadyOrder()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var exports = System(
                inventory,
                Order("copper", 2, new ItemAmount(Copper, 10)));

            exports.Tick(1);
            exports.Tick(2);

            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Succeeded));
            Assert.That(exports.CompletedOrderCount, Is.EqualTo(1));
            Assert.That(inventory.GetQuantity(Copper), Is.Zero);
        }

        [Test]
        public void ManualExport_AdvancesToHigherDataDrivenDemand()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 5);
            var first = Order("raw", 5, new ItemAmount(Copper, 5));
            var second = Order(
                "refined",
                10,
                new ItemAmount(Copper, 10),
                new ItemAmount(RefinedCopper, 4));
            var exports = System(inventory, first, second);

            exports.TryExportCurrentOrder();

            Assert.That(exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
            Assert.That(exports.CurrentOrder, Is.SameAs(second));
            Assert.That(exports.CurrentOrder.Requirements[0].Amount, Is.EqualTo(10));
            Assert.That(exports.RemainingTicks, Is.EqualTo(10));
        }

        [Test]
        public void ReadModel_ExposesDisplayProgressWithoutInventoryMutation()
        {
            var inventory = new Inventory(100);
            inventory.Add(Copper, 3);
            var order = new ExportOrderDefinition(
                "raw",
                "원료 구리",
                5,
                new[] { new ItemAmount(Copper, 10) });
            var exports = System(inventory, order);

            Assert.That(exports.CurrentOrder.DisplayName, Is.EqualTo("원료 구리"));
            Assert.That(exports.OrderCount, Is.EqualTo(1));
            Assert.That(exports.GetQuantity(Copper), Is.EqualTo(3));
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
            int time_limit,
            params ItemAmount[] requirements)
        {
            return new ExportOrderDefinition(id, time_limit, requirements);
        }
    }
}
