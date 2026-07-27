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
            var definition = new ProductionBuildingDefinition("smelter", 2, recipe);
            var building = new ProductionBuilding("smelter-1", definition);
            building.Inventory.Add(Copper, 1);
            building.Inventory.Add(Coal, 1);

            building.Tick();

            Assert.That(building.Inventory.GetQuantity(Copper), Is.EqualTo(1));
            Assert.That(building.Inventory.GetQuantity(RefinedCopper), Is.Zero);
        }

        static ProductionBuilding CreateBuilding(
            ItemAmount[] inputs,
            ItemAmount[] outputs,
            int duration_ticks)
        {
            var recipe = new RecipeDefinition("recipe", duration_ticks, inputs, outputs);
            var definition = new ProductionBuildingDefinition("building", 100, recipe);
            return new ProductionBuilding("building-1", definition);
        }
    }
}
