using Canel.Game.Production;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Logistics.Tests
{
    public sealed class CargoTransferTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");

        [Test]
        public void Load_DoesNotExceedMaximum()
        {
            var port = new Inventory(100);
            var vessel = new Inventory(100);
            port.Add(Copper, 80);
            vessel.Add(Copper, 25);
            var rule = new CargoRule(Copper, CargoOperation.Load, 50, 60);

            var transferred = CargoTransfer.Execute(port, vessel, rule);

            Assert.That(transferred, Is.EqualTo(35));
            Assert.That(vessel.GetQuantity(Copper), Is.EqualTo(60));
        }

        [Test]
        public void Load_WithShortageTransfersAvailableAmountAndDepartsBelowMinimum()
        {
            var port = new Inventory(100);
            var vessel = new Inventory(100);
            port.Add(Copper, 12);
            var rule = new CargoRule(Copper, CargoOperation.Load, 50, 60);

            var transferred = CargoTransfer.Execute(port, vessel, rule);

            Assert.That(transferred, Is.EqualTo(12));
            Assert.That(vessel.GetQuantity(Copper), Is.EqualTo(12));
        }

        [Test]
        public void Unload_LeavesMinimumOnVessel()
        {
            var port = new Inventory(100);
            var vessel = new Inventory(100);
            vessel.Add(Copper, 70);
            var rule = new CargoRule(Copper, CargoOperation.Unload, 20, 60);

            var transferred = CargoTransfer.Execute(port, vessel, rule);

            Assert.That(transferred, Is.EqualTo(50));
            Assert.That(vessel.GetQuantity(Copper), Is.EqualTo(20));
            Assert.That(port.GetQuantity(Copper), Is.EqualTo(50));
        }

        [Test]
        public void Unload_StopsAtDestinationItemCapacityWithoutLosingCargo()
        {
            var port = new Inventory(3000, 1000);
            var vessel = new Inventory(100);
            port.Add(Copper, 995);
            vessel.Add(Copper, 20);
            var rule = new CargoRule(Copper, CargoOperation.Unload, 0, 100);

            var transferred = CargoTransfer.Execute(port, vessel, rule);

            Assert.That(transferred, Is.EqualTo(5));
            Assert.That(port.GetQuantity(Copper), Is.EqualTo(1000));
            Assert.That(vessel.GetQuantity(Copper), Is.EqualTo(15));
        }

        [Test]
        public void Unload_WithDiscardOverflowEmptiesVesselAtItemCapacity()
        {
            var port = new Inventory(3000, 1000);
            var vessel = new Inventory(100);
            port.Add(Copper, 995);
            vessel.Add(Copper, 20);
            var rule = new CargoRule(Copper, CargoOperation.Unload, 0, 100);

            var unloaded = CargoTransfer.Execute(port, vessel, rule, true);

            Assert.That(unloaded, Is.EqualTo(20));
            Assert.That(port.GetQuantity(Copper), Is.EqualTo(1000));
            Assert.That(vessel.GetQuantity(Copper), Is.Zero);
        }
    }
}
