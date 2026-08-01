using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Production;

namespace Canel.Game.Logistics
{
    public sealed class WarehouseState
    {
        public WarehouseState(
            string instance_id,
            GridPosition origin,
            WarehouseDefinition definition)
            : this(instance_id, instance_id, origin, definition)
        {
        }

        public WarehouseState(
            string instance_id,
            string display_name,
            GridPosition origin,
            WarehouseDefinition definition)
        {
            InstanceId = instance_id;
            Definition = definition;
            Inventory = Inventory.CreatePerItemCapacity(
                definition.InventoryCapacity);
            Ports = CreatePorts(
                instance_id,
                display_name,
                origin,
                definition.PortOffsets,
                Inventory);
        }

        public string InstanceId { get; }
        public WarehouseDefinition Definition { get; }
        public Inventory Inventory { get; }
        public IReadOnlyList<PortState> Ports { get; }

        static IReadOnlyList<PortState> CreatePorts(
            string warehouse_id,
            string display_name,
            GridPosition origin,
            IReadOnlyList<GridPosition> offsets,
            Inventory inventory)
        {
            var ports = new PortState[offsets.Count];

            for (var i = 0; i < offsets.Count; i++)
            {
                var tile = new GridPosition(
                    origin.X + offsets[i].X,
                    origin.Y + offsets[i].Y);
                ports[i] = new PortState(
                    $"{warehouse_id}-port-{i}",
                    $"{display_name} {i + 1}",
                    tile,
                    inventory);
            }

            return ports;
        }
    }
}
