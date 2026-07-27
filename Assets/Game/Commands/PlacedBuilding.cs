using Canel.Game.GridMap;

namespace Canel.Game.Commands
{
    public sealed class PlacedBuilding
    {
        public PlacedBuilding(
            string instance_id,
            BuildingPlacementDefinition definition,
            GridPosition origin)
        {
            InstanceId = instance_id;
            Definition = definition;
            Origin = origin;
        }

        public string InstanceId { get; }
        public BuildingPlacementDefinition Definition { get; }
        public GridPosition Origin { get; }
    }
}
