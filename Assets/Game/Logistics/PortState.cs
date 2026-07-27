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
        {
            InstanceId = instance_id;
            DockingTile = docking_tile;
            Inventory = inventory;
        }

        public string InstanceId { get; }
        public GridPosition DockingTile { get; }
        public Inventory Inventory { get; }
    }
}
