using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Simulation;

namespace Canel.Game.Logistics
{
    public sealed class WarehouseDefinition : IDefinition
    {
        public WarehouseDefinition(
            string id,
            int inventory_capacity,
            IReadOnlyList<GridPosition> port_offsets)
        {
            Id = new DefinitionId(id);
            InventoryCapacity = inventory_capacity;
            PortOffsets = port_offsets;
        }

        public DefinitionId Id { get; }
        public int InventoryCapacity { get; }
        public IReadOnlyList<GridPosition> PortOffsets { get; }
    }
}
