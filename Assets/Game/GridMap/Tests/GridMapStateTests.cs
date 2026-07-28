using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.GridMap.Tests
{
    public sealed class GridMapStateTests
    {
        [Test]
        public void Layers_StoreIndependentState()
        {
            var map = new GridMapState(2, 2);
            var position = new GridPosition(1, 1);

            map.SetSurface(position, SurfaceType.Water);
            map.SetResource(position, new DefinitionId("copper_ore"));
            map.SetTerrain(position, new DefinitionId("rock"));
            map.SetBuilding(position, "warehouse-1");
            map.SetVessel(position, "vessel-1");

            Assert.That(map.GetSurface(position), Is.EqualTo(SurfaceType.Water));
            Assert.That(map.GetResource(position).Value.Value, Is.EqualTo("copper_ore"));
            Assert.That(map.GetTerrain(position).Value.Value, Is.EqualTo("rock"));
            Assert.That(map.GetBuilding(position), Is.EqualTo("warehouse-1"));
            Assert.That(map.GetVessel(position), Is.EqualTo("vessel-1"));
        }

        [Test]
        public void Navigation_AllowsWaterButNotSea()
        {
            var map = new GridMapState(2, 1);
            map.SetSurface(new GridPosition(0, 0), SurfaceType.Water);
            map.SetSurface(new GridPosition(1, 0), SurfaceType.Sea);

            Assert.That(map.IsNavigable(new GridPosition(0, 0)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(1, 0)), Is.False);
        }

        [Test]
        public void PrototypeMap_ContainsLoopBranchesAndResources()
        {
            var map = PrototypeMapFactory.Create();

            Assert.That(map.Width, Is.EqualTo(36));
            Assert.That(map.Height, Is.EqualTo(24));
            Assert.That(map.IsNavigable(new GridPosition(4, 3)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(10, 7)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(1, 4)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(1, 6)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(13, 5)), Is.True);
            Assert.That(map.GetResource(new GridPosition(0, 4)).Value.Value,
                Is.EqualTo("copper_ore"));
            Assert.That(map.GetResource(new GridPosition(14, 5)).Value.Value,
                Is.EqualTo("coal"));
            Assert.That(map.GetBuilding(new GridPosition(7, 2)), Is.EqualTo("export_port"));
            Assert.That(map.GetSurface(new GridPosition(0, 0)), Is.EqualTo(SurfaceType.Sea));
            Assert.That(map.GetSurface(new GridPosition(35, 1)), Is.EqualTo(SurfaceType.Sea));
            Assert.That(map.GetSurface(new GridPosition(7, 2)), Is.EqualTo(SurfaceType.Land));
        }
    }
}
