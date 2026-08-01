using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Production.Tests
{
    public sealed class InventoryTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId Coal = new DefinitionId("coal");

        [Test]
        public void AddAndRemove_ReturnActualTransferredAmount()
        {
            var inventory = new Inventory(10);

            var added = inventory.Add(Copper, 12);
            var removed = inventory.Remove(Copper, 4);

            Assert.That(added, Is.EqualTo(10));
            Assert.That(removed, Is.EqualTo(4));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(6));
            Assert.That(inventory.Total, Is.EqualTo(6));
        }

        [Test]
        public void Changed_FiresImmediatelyForActualQuantityChanges()
        {
            var inventory = new Inventory(2);
            var change_count = 0;
            inventory.Changed += () => change_count++;

            inventory.Add(Copper, 1);
            inventory.Add(Copper, 0);
            inventory.Remove(Copper, 1);
            inventory.Remove(Copper, 1);

            Assert.That(change_count, Is.EqualTo(2));
        }

        [Test]
        public void Add_WithPerItemCapacityLimitsItemsIndependently()
        {
            var inventory = new Inventory(3000, 1000);

            var copper_added = inventory.Add(Copper, 1200);
            var coal_added = inventory.Add(Coal, 1200);

            Assert.That(copper_added, Is.EqualTo(1000));
            Assert.That(coal_added, Is.EqualTo(1000));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(1000));
            Assert.That(inventory.GetQuantity(Coal), Is.EqualTo(1000));
            Assert.That(inventory.Total, Is.EqualTo(2000));
        }

        [Test]
        public void CanApply_RejectsPerItemOverflowWhenTotalSpaceRemains()
        {
            var inventory = new Inventory(3000, 1000);
            inventory.Add(Copper, 999);

            var can_apply = inventory.CanApply(
                System.Array.Empty<ItemAmount>(),
                new[] { new ItemAmount(Copper, 2) });

            Assert.That(can_apply, Is.False);
        }

        [Test]
        public void PerItemCapacity_AllowsEveryItemToReachTheSharedLimit()
        {
            var inventory = Inventory.CreatePerItemCapacity(2);

            inventory.Add(Copper, 3);
            inventory.Add(Coal, 3);

            Assert.That(inventory.HasTotalCapacity, Is.False);
            Assert.That(inventory.PerItemCapacity, Is.EqualTo(2));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(2));
            Assert.That(inventory.GetQuantity(Coal), Is.EqualTo(2));
            Assert.That(inventory.Total, Is.EqualTo(4));
        }
    }
}
