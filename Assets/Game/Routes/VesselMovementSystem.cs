using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Routes
{
    public sealed class VesselMovementSystem : ISimulationSystem
    {
        readonly IReadOnlyList<VesselState> vessels;

        public VesselMovementSystem(IReadOnlyList<VesselState> vessels)
        {
            this.vessels = vessels;
        }

        public void Tick(long tick)
        {
            foreach (var vessel in vessels)
                vessel.Advance();
        }
    }
}
