using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class ProductionSystem : ISimulationSystem
    {
        readonly IReadOnlyList<ProductionBuilding> buildings;

        public ProductionSystem(IReadOnlyList<ProductionBuilding> buildings)
        {
            this.buildings = buildings;
        }

        public void Tick(long tick)
        {
            foreach (var building in buildings)
                building.Tick();
        }
    }
}
