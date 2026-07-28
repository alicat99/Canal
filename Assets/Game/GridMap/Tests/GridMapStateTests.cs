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

    }
}
