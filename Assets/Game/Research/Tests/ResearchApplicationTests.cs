using Canel.Game.Production;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Research.Tests
{
    public sealed class ResearchApplicationTests
    {
        static readonly DefinitionId Copper = new("copper");

        [Test]
        public void Visibility_RevealsOnlyRootsAndDirectSuccessors()
        {
            var application = CreateApplication(20);

            Assert.That(
                application.GetNodeState(new DefinitionId("root")),
                Is.EqualTo(ResearchNodeState.Available));
            Assert.That(
                application.GetNodeState(new DefinitionId("branch")),
                Is.EqualTo(ResearchNodeState.Hidden));
            Assert.That(
                application.GetNodeState(new DefinitionId("leaf")),
                Is.EqualTo(ResearchNodeState.Hidden));

            application.Research(new DefinitionId("root"));

            Assert.That(
                application.GetNodeState(new DefinitionId("branch")),
                Is.EqualTo(ResearchNodeState.Available));
            Assert.That(
                application.GetNodeState(new DefinitionId("leaf")),
                Is.EqualTo(ResearchNodeState.Hidden));
        }

        [Test]
        public void Research_DeductsCostsAndCompletesNode()
        {
            var application = CreateApplication(20);

            var result = application.Research(new DefinitionId("root"));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(application.Inventory.GetQuantity(Copper), Is.EqualTo(15));
            Assert.That(
                application.GetNodeState(new DefinitionId("root")),
                Is.EqualTo(ResearchNodeState.Completed));
        }

        [Test]
        public void Research_WithInsufficientInventoryChangesNothing()
        {
            var application = CreateApplication(4);

            var result = application.Research(new DefinitionId("root"));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(application.Inventory.GetQuantity(Copper), Is.EqualTo(4));
            Assert.That(application.Progress.CompletedIds, Is.Empty);
        }

        [Test]
        public void ConvergingNode_IsVisibleButLockedUntilAllParentsComplete()
        {
            var catalog = new ResearchCatalog(new[]
            {
                Definition("left", 1),
                Definition("right", 1),
                Definition("join", 1, "left", "right")
            });
            var inventory = new Inventory(20);
            inventory.Add(Copper, 20);
            var application = new ResearchApplication(
                catalog,
                new ResearchProgress(),
                inventory);

            application.Research(new DefinitionId("left"));

            Assert.That(
                application.GetNodeState(new DefinitionId("join")),
                Is.EqualTo(ResearchNodeState.Locked));

            application.Research(new DefinitionId("right"));

            Assert.That(
                application.GetNodeState(new DefinitionId("join")),
                Is.EqualTo(ResearchNodeState.Available));
        }

        [Test]
        public void Catalog_RejectsCycles()
        {
            Assert.That(
                () => new ResearchCatalog(new[]
                {
                    Definition("first", 1, "second"),
                    Definition("second", 1, "first")
                }),
                Throws.ArgumentException);
        }

        [Test]
        public void CompletedEffects_UnlockContentAndExtendRouteLength()
        {
            var definition = new ResearchDefinition(
                "warehouse_research",
                "창고 연구",
                string.Empty,
                new ResearchNodePosition(0f, 0f),
                new[] { new ItemAmount(Copper, 5) },
                System.Array.Empty<DefinitionId>(),
                new[]
                {
                    ResearchEffect.UnlockBuilding(
                        new DefinitionId("warehouse")),
                    ResearchEffect.SetMaximumRouteLength(15)
                });
            var catalog = new ResearchCatalog(
                new[] { definition },
                true,
                new[] { new DefinitionId("miner") },
                true,
                new[] { new DefinitionId("general_vessel") },
                9);
            var inventory = new Inventory(100);
            inventory.Add(Copper, 10);
            var application = new ResearchApplication(
                catalog,
                new ResearchProgress(),
                inventory);

            Assert.That(
                application.IsBuildingUnlocked(new DefinitionId("miner")),
                Is.True);
            Assert.That(
                application.IsBuildingUnlocked(new DefinitionId("warehouse")),
                Is.False);
            Assert.That(
                application.IsVesselUnlocked(new DefinitionId("general_vessel")),
                Is.True);
            Assert.That(
                application.IsVesselUnlocked(new DefinitionId("barge")),
                Is.False);
            Assert.That(application.MaximumRouteLength, Is.EqualTo(9));

            application.Research(definition.Id);

            Assert.That(
                application.IsBuildingUnlocked(new DefinitionId("warehouse")),
                Is.True);
            Assert.That(application.MaximumRouteLength, Is.EqualTo(15));
        }

        static ResearchApplication CreateApplication(int copper)
        {
            var catalog = new ResearchCatalog(new[]
            {
                Definition("root", 5),
                Definition("branch", 5, "root"),
                Definition("leaf", 5, "branch")
            });
            var inventory = new Inventory(100);
            inventory.Add(Copper, copper);
            return new ResearchApplication(
                catalog,
                new ResearchProgress(),
                inventory);
        }

        static ResearchDefinition Definition(
            string id,
            int cost,
            params string[] prerequisites)
        {
            var prerequisite_ids = new DefinitionId[prerequisites.Length];

            for (var index = 0; index < prerequisites.Length; index++)
                prerequisite_ids[index] = new DefinitionId(prerequisites[index]);

            return new ResearchDefinition(
                id,
                id,
                string.Empty,
                new ResearchNodePosition(0f, 0f),
                new[] { new ItemAmount(Copper, cost) },
                prerequisite_ids);
        }
    }
}
