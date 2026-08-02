using System;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Production.Tests
{
    public sealed class ProductionSystemTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId Coal = new DefinitionId("coal");
        static readonly DefinitionId RefinedCopper = new DefinitionId("refined_copper");

        [Test]
        public void MiningRecipe_ProducesWithoutInput()
        {
            var building = CreateBuilding(
                Array.Empty<ItemAmount>(),
                new[] { new ItemAmount(Copper, 2) },
                duration_ticks: 2);

            building.Tick();
            building.Tick();

            Assert.That(building.Inventory.GetQuantity(Copper), Is.EqualTo(2));
        }

        [Test]
        public void SmeltingRecipe_ConsumesInputsAndProducesOutput()
        {
            var building = CreateBuilding(
                new[]
                {
                    new ItemAmount(Copper, 1),
                    new ItemAmount(Coal, 1)
                },
                new[] { new ItemAmount(RefinedCopper, 1) },
                duration_ticks: 2);
            building.Inventory.Add(Copper, 1);
            building.Inventory.Add(Coal, 1);

            building.Tick();
            building.Tick();

            Assert.That(building.Inventory.GetQuantity(Copper), Is.Zero);
            Assert.That(building.Inventory.GetQuantity(Coal), Is.Zero);
            Assert.That(building.Inventory.GetQuantity(RefinedCopper), Is.EqualTo(1));
        }

        [Test]
        public void InsufficientInventory_LeavesRecipeWaiting()
        {
            var building = CreateBuilding(
                new[]
                {
                    new ItemAmount(Copper, 1),
                    new ItemAmount(Coal, 1)
                },
                new[] { new ItemAmount(RefinedCopper, 1) },
                duration_ticks: 1);
            building.Inventory.Add(Copper, 1);

            building.Tick();

            Assert.That(building.RemainingTicks, Is.Zero);
            Assert.That(building.IsIdle, Is.True);
            Assert.That(building.Inventory.GetQuantity(Copper), Is.EqualTo(1));
            Assert.That(building.Inventory.GetQuantity(RefinedCopper), Is.Zero);
        }

        [Test]
        public void FullOutputInventory_LeavesRecipeWaiting()
        {
            var recipe = new RecipeDefinition(
                "smelt",
                1,
                new[] { new ItemAmount(Copper, 1) },
                new[] { new ItemAmount(RefinedCopper, 2) });
            var definition = new ProductionBuildingDefinition("smelter", recipe);
            var building = new ProductionBuilding(
                "smelter-1",
                definition,
                Inventory.CreatePerItemCapacity(2));
            building.Inventory.Add(Copper, 1);
            building.Inventory.Add(RefinedCopper, 1);

            building.Tick();

            Assert.That(building.Inventory.GetQuantity(Copper), Is.EqualTo(1));
            Assert.That(building.Inventory.GetQuantity(RefinedCopper), Is.EqualTo(1));
            Assert.That(building.IsIdle, Is.True);
        }

        [Test]
        public void AvailableRecipe_IsNotIdleBeforeCycleStarts()
        {
            var building = CreateBuilding(
                Array.Empty<ItemAmount>(),
                new[] { new ItemAmount(Copper, 1) },
                duration_ticks: 2);

            Assert.That(building.CanStartCycle, Is.True);
            Assert.That(building.IsIdle, Is.False);
        }

        [Test]
        public void BuildingInventory_AppliesCapacityToEachItem()
        {
            var building = CreateBuilding(
                Array.Empty<ItemAmount>(),
                Array.Empty<ItemAmount>(),
                duration_ticks: 1);

            building.Inventory.Add(Copper, 100);
            building.Inventory.Add(Coal, 100);

            Assert.That(building.Inventory.HasTotalCapacity, Is.False);
            Assert.That(building.Inventory.GetQuantity(Copper), Is.EqualTo(100));
            Assert.That(building.Inventory.GetQuantity(Coal), Is.EqualTo(100));
            Assert.That(building.Inventory.Total, Is.EqualTo(200));
        }

        static ProductionBuilding CreateBuilding(
            ItemAmount[] inputs,
            ItemAmount[] outputs,
            int duration_ticks)
        {
            var recipe = new RecipeDefinition("recipe", duration_ticks, inputs, outputs);
            var definition = new ProductionBuildingDefinition("building", recipe);
            return new ProductionBuilding(
                "building-1",
                definition,
                Inventory.CreatePerItemCapacity(100));
        }
    }
}
