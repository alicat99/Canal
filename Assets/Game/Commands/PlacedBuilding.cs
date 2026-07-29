using Canel.Game.GridMap;

namespace Canel.Game.Commands
{
    public sealed class PlacedBuilding
    {
        public PlacedBuilding(
            string instance_id,
            BuildingPlacementDefinition definition,
            GridPosition origin)
            : this(
                instance_id,
                definition,
                origin,
                BuildingRotation.Degrees0)
        {
        }

        public PlacedBuilding(
            string instance_id,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation)
        {
            InstanceId = instance_id;
            Definition = definition;
            Origin = origin;
            Rotation = rotation;
        }

        public string InstanceId { get; }
        public BuildingPlacementDefinition Definition { get; }
        public GridPosition Origin { get; }
        public BuildingRotation Rotation { get; }
    }
}
