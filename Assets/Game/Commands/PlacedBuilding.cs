using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;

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
                definition.DisplayName,
                definition,
                origin,
                BuildingRotation.Degrees0,
                Inventory.CreatePerItemCapacity(
                    definition.InventoryCapacity))
        {
        }

        public PlacedBuilding(
                string instance_id,
                BuildingPlacementDefinition definition,
                GridPosition origin,
                BuildingRotation rotation)
            : this(
                instance_id,
                definition.DisplayName,
                definition,
                origin,
                rotation,
                Inventory.CreatePerItemCapacity(
                    definition.InventoryCapacity))
        {
        }

        public PlacedBuilding(
            string instance_id,
            string display_name,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation,
            Inventory inventory,
            ProductionBuildingDefinition production = null)
        {
            InstanceId = instance_id;
            DisplayName = display_name;
            Definition = definition;
            Origin = origin;
            Rotation = rotation;
            Inventory = inventory;
            Ports = CreatePorts(production);
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public BuildingPlacementDefinition Definition { get; }
        public GridPosition Origin { get; }
        public BuildingRotation Rotation { get; }
        public Inventory Inventory { get; }
        public IReadOnlyList<PortState> Ports { get; }

        IReadOnlyList<PortState> CreatePorts(
            ProductionBuildingDefinition production)
        {
            var ports = new PortState[Definition.Ports.Count];

            for (var index = 0; index < ports.Length; index++)
            {
                var display_name = ports.Length == 1
                    ? DisplayName
                    : $"{DisplayName} {index + 1}";
                ports[index] = new PortState(
                    $"{InstanceId}-port-{index}",
                    display_name,
                    Definition.GetPortTile(
                        Origin,
                        Definition.Ports[index],
                        Rotation),
                    Inventory,
                    Definition.Ports[index].ResolveCargoPolicies(production),
                    Definition.Ports[index].DiscardUnloadOverflow);
            }

            return ports;
        }
    }
}
