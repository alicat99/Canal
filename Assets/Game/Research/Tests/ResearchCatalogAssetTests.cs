using Canel.Game.Production;
using Canel.Game.Simulation;
using UnityEditor;
using NUnit.Framework;

namespace Canel.Game.Research.Tests
{
    public sealed class ResearchCatalogAssetTests
    {
        const string CatalogPath =
            "Assets/Game/Research/Resources/PrototypeResearchCatalog.asset";

        [Test]
        public void PrototypeCatalog_HasValidPositionedIconNodes()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                CatalogPath);

            Assert.That(asset, Is.Not.Null);
            var catalog = asset.ToCatalog();

            Assert.That(asset.Nodes, Has.Count.EqualTo(4));
            Assert.That(catalog.Definitions, Has.Count.EqualTo(4));
            Assert.That(catalog.RestrictsBuildingUnlocks, Is.True);
            Assert.That(catalog.RestrictsVesselUnlocks, Is.True);
            Assert.That(catalog.InitialMaximumRouteLength, Is.EqualTo(9));
            Assert.That(
                catalog.IsBuildingInitiallyUnlocked(new DefinitionId("mine")),
                Is.True);
            Assert.That(
                catalog.IsBuildingInitiallyUnlocked(new DefinitionId("warehouse")),
                Is.False);
            Assert.That(
                catalog.IsVesselInitiallyUnlocked(
                    new DefinitionId("general_vessel")),
                Is.True);

            foreach (var node in asset.Nodes)
                Assert.That(node.Icon, Is.Not.Null, node.Id);
        }

        [Test]
        public void PrototypeCatalog_UsesRequestedCostsDependenciesAndEffects()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                CatalogPath);
            var catalog = asset.ToCatalog();
            var warehouse = catalog.Get(new DefinitionId("unlock_warehouse"));
            var smelter = catalog.Get(new DefinitionId("unlock_smelter"));
            var route_15 = catalog.Get(new DefinitionId("route_length_15"));
            var route_31 = catalog.Get(new DefinitionId("route_length_31"));

            AssertCost(warehouse, "copper_ore", 50);
            Assert.That(warehouse.PrerequisiteIds, Is.Empty);
            AssertEffect(
                warehouse,
                ResearchEffectType.UnlockBuilding,
                "warehouse",
                0);

            Assert.That(smelter.Costs.Count, Is.EqualTo(2));
            AssertCost(smelter, "copper_ore", 50);
            AssertCost(smelter, "coal", 50);
            Assert.That(
                smelter.PrerequisiteIds,
                Is.EquivalentTo(new[] { new DefinitionId("unlock_warehouse") }));
            AssertEffect(
                smelter,
                ResearchEffectType.UnlockBuilding,
                "smelter",
                0);

            AssertCost(route_15, "coal", 50);
            Assert.That(
                route_15.PrerequisiteIds,
                Is.EquivalentTo(new[] { new DefinitionId("unlock_warehouse") }));
            AssertEffect(
                route_15,
                ResearchEffectType.SetMaximumRouteLength,
                string.Empty,
                15);

            AssertCost(route_31, "refined_copper", 50);
            Assert.That(
                route_31.PrerequisiteIds,
                Is.EquivalentTo(new[] { new DefinitionId("route_length_15") }));
            AssertEffect(
                route_31,
                ResearchEffectType.SetMaximumRouteLength,
                string.Empty,
                31);
        }

        static void AssertCost(
            ResearchDefinition definition,
            string item_id,
            int amount)
        {
            Assert.That(
                definition.Costs,
                Has.Some.Matches<ItemAmount>(cost =>
                    cost.ItemId.Equals(new DefinitionId(item_id))
                    && cost.Amount == amount));
        }

        static void AssertEffect(
            ResearchDefinition definition,
            ResearchEffectType type,
            string target_id,
            int value)
        {
            Assert.That(
                definition.Effects,
                Has.Some.Matches<ResearchEffect>(effect =>
                    effect.Type == type
                    && effect.TargetId.Equals(new DefinitionId(target_id))
                    && effect.Value == value));
        }
    }
}
