using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Production.Tests
{
    public sealed class InventoryTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");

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
    }
}
