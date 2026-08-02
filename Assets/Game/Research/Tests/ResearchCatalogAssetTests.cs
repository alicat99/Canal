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
        public void PrototypeCatalog_ProvidesUnlocksAndRouteLengthProgression()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                CatalogPath);
            var catalog = asset.ToCatalog();
            var warehouse = catalog.Get(new DefinitionId("unlock_warehouse"));
            var smelter = catalog.Get(new DefinitionId("unlock_smelter"));
            var unlimited_route = catalog.Get(
                new DefinitionId("route_length_unlimited"));
            Assert.That(unlimited_route.PrerequisiteIds.Count, Is.EqualTo(1));
            var finite_route = catalog.Get(
                unlimited_route.PrerequisiteIds[0]);

            AssertHasPositiveCost(warehouse, "copper_ore");
            Assert.That(warehouse.PrerequisiteIds, Is.Empty);
            AssertEffect(
                warehouse,
                ResearchEffectType.UnlockBuilding,
                "warehouse",
                0);

            Assert.That(smelter.Costs.Count, Is.EqualTo(2));
            AssertHasPositiveCost(smelter, "copper_ore");
            AssertHasPositiveCost(smelter, "coal");
            Assert.That(
                smelter.PrerequisiteIds,
                Is.EquivalentTo(new[] { new DefinitionId("unlock_warehouse") }));
            AssertEffect(
                smelter,
                ResearchEffectType.UnlockBuilding,
                "smelter",
                0);

            Assert.That(finite_route.Costs, Is.Not.Empty);

            foreach (var cost in finite_route.Costs)
                Assert.That(cost.Amount, Is.GreaterThan(0));

            Assert.That(
                finite_route.Effects,
                Has.Some.Matches<ResearchEffect>(effect =>
                    effect.Type
                        == ResearchEffectType.SetMaximumRouteLength
                    && effect.Value > catalog.InitialMaximumRouteLength
                    && effect.Value < int.MaxValue));

            Assert.That(unlimited_route.DisplayName, Does.Contain("무제한"));
            Assert.That(unlimited_route.Costs.Count, Is.EqualTo(1));
            Assert.That(unlimited_route.Costs[0].Amount, Is.GreaterThan(0));
            Assert.That(
                unlimited_route.PrerequisiteIds,
                Is.EquivalentTo(new[] { finite_route.Id }));
            AssertEffect(
                unlimited_route,
                ResearchEffectType.SetMaximumRouteLength,
                string.Empty,
                int.MaxValue);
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

        static void AssertHasPositiveCost(
            ResearchDefinition definition,
            string item_id)
        {
            Assert.That(
                definition.Costs,
                Has.Some.Matches<ItemAmount>(cost =>
                    cost.ItemId.Equals(new DefinitionId(item_id))
                    && cost.Amount > 0));
        }
    }
}
