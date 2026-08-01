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
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation,
            IReadOnlyList<BuildingPortDefinition> active_ports)
            : this(
                instance_id,
                definition.DisplayName,
                definition,
                origin,
                rotation,
                Inventory.CreatePerItemCapacity(
                    definition.InventoryCapacity),
                null,
                active_ports)
        {
        }

        public PlacedBuilding(
            string instance_id,
            string display_name,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation,
            Inventory inventory,
            ProductionBuildingDefinition production = null,
            IReadOnlyList<BuildingPortDefinition> active_ports = null)
        {
            InstanceId = instance_id;
            DisplayName = display_name;
            Definition = definition;
            Origin = origin;
            Rotation = rotation;
            Inventory = inventory;
            Ports = CreatePorts(
                production,
                active_ports ?? definition.Ports);
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public BuildingPlacementDefinition Definition { get; }
        public GridPosition Origin { get; }
        public BuildingRotation Rotation { get; }
        public Inventory Inventory { get; }
        public IReadOnlyList<PortState> Ports { get; }

        IReadOnlyList<PortState> CreatePorts(
            ProductionBuildingDefinition production,
            IReadOnlyList<BuildingPortDefinition> active_ports)
        {
            var ports = new List<PortState>();

            for (var index = 0; index < Definition.Ports.Count; index++)
            {
                var port_definition = Definition.Ports[index];

                if (!Contains(active_ports, port_definition))
                    continue;

                var display_name = Definition.Ports.Count == 1
                    ? DisplayName
                    : $"{DisplayName} {index + 1}";
                ports.Add(new PortState(
                    $"{InstanceId}-port-{index}",
                    display_name,
                    Definition.GetPortTile(
                        Origin,
                        port_definition,
                        Rotation),
                    Inventory,
                    port_definition.ResolveCargoPolicies(production),
                    port_definition.DiscardUnloadOverflow));
            }

            return ports;
        }

        static bool Contains(
            IReadOnlyList<BuildingPortDefinition> ports,
            BuildingPortDefinition candidate)
        {
            foreach (var port in ports)
            {
                if (object.ReferenceEquals(port, candidate))
                    return true;
            }

            return false;
        }
    }
}
