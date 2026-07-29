using System.Collections.Generic;
using Canel.Game.GridMap;

namespace Canel.Game.Traffic
{
    public sealed class DockingRegistry
    {
        readonly Dictionary<GridPosition, string> vessels_by_tile = new();
        readonly Dictionary<string, GridPosition> tiles_by_vessel = new();

        public void Dock(string vessel_id, GridPosition tile)
        {
            vessels_by_tile.Add(tile, vessel_id);
            tiles_by_vessel.Add(vessel_id, tile);
        }

        public void Undock(string vessel_id)
        {
            var tile = tiles_by_vessel[vessel_id];
            tiles_by_vessel.Remove(vessel_id);
            vessels_by_tile.Remove(tile);
        }

        public bool IsDocked(string vessel_id)
        {
            return tiles_by_vessel.ContainsKey(vessel_id);
        }

        public bool IsOccupiedByOther(GridPosition tile, string vessel_id)
        {
            return vessels_by_tile.TryGetValue(tile, out var occupant)
                && occupant != vessel_id;
        }

        public void RemoveMissing(ISet<string> active_vessel_ids)
        {
            var missing = new List<string>();

            foreach (var vessel_id in tiles_by_vessel.Keys)
            {
                if (!active_vessel_ids.Contains(vessel_id))
                    missing.Add(vessel_id);
            }

            foreach (var vessel_id in missing)
                Undock(vessel_id);
        }
    }
}
