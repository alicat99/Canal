using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;

namespace Canel.Game.Commands
{
    public sealed class PlacedBuilding
    {
        readonly List<PortState> ports;
        readonly ProductionBuildingDefinition production;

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
            this.production = production;
            ports = CreatePorts(
                production,
                active_ports ?? definition.Ports);
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public BuildingPlacementDefinition Definition { get; }
        public GridPosition Origin { get; }
        public BuildingRotation Rotation { get; }
        public Inventory Inventory { get; }
        public IReadOnlyList<PortState> Ports => ports;

        internal IReadOnlyList<PortState> ActivatePorts(
            IReadOnlyList<BuildingPortDefinition> definitions)
        {
            var activated = new List<PortState>();

            for (var index = 0; index < Definition.Ports.Count; index++)
            {
                var definition = Definition.Ports[index];

                if (!Contains(definitions, definition)
                    || ContainsPort(index))
                {
                    continue;
                }

                var port = CreatePort(index, definition, production);
                ports.Add(port);
                activated.Add(port);
            }

            return activated;
        }

        List<PortState> CreatePorts(
            ProductionBuildingDefinition production,
            IReadOnlyList<BuildingPortDefinition> active_ports)
        {
            var ports = new List<PortState>();

            for (var index = 0; index < Definition.Ports.Count; index++)
            {
                var port_definition = Definition.Ports[index];

                if (!Contains(active_ports, port_definition))
                    continue;

                ports.Add(CreatePort(index, port_definition, production));
            }

            return ports;
        }

        PortState CreatePort(
            int index,
            BuildingPortDefinition definition,
            ProductionBuildingDefinition production_definition)
        {
            var display_name = Definition.Ports.Count == 1
                ? DisplayName
                : $"{DisplayName} {index + 1}";
            return new PortState(
                $"{InstanceId}-port-{index}",
                display_name,
                Definition.GetPortTile(
                    Origin,
                    definition,
                    Rotation),
                Inventory,
                definition.ResolveCargoPolicies(production_definition),
                definition.DiscardUnloadOverflow,
                definition.UsesAllItemsDefaultRule);
        }

        bool ContainsPort(int definition_index)
        {
            var port_id = $"{InstanceId}-port-{definition_index}";

            foreach (var port in ports)
            {
                if (port.InstanceId == port_id)
                    return true;
            }

            return false;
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
