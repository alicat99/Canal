using Canel.Game.GridMap;
using Canel.Game.Production;

namespace Canel.Game.Logistics
{
    public sealed class PortState
    {
        public PortState(
            string instance_id,
            GridPosition docking_tile,
            Inventory inventory)
            : this(instance_id, instance_id, docking_tile, inventory)
        {
        }

        public PortState(
            string instance_id,
            string display_name,
            GridPosition docking_tile,
            Inventory inventory)
        {
            InstanceId = instance_id;
            DisplayName = display_name;
            DockingTile = docking_tile;
            Inventory = inventory;
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public GridPosition DockingTile { get; }
        public Inventory Inventory { get; }
    }
}
