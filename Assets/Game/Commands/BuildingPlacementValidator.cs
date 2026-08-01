using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;

namespace Canel.Game.Commands
{
    public static class BuildingPlacementValidator
    {
        public static CommandResult Validate(
            GridMapState map,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation)
        {
            return Validate(
                map,
                definition,
                origin,
                rotation,
                new PortState[0]);
        }

        public static CommandResult Validate(
            GridMapState map,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation,
            IEnumerable<PortState> existing_ports)
        {
            var width = definition.GetWidth(rotation);
            var height = definition.GetHeight(rotation);

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var tile = new GridPosition(origin.X + x, origin.Y + y);

                if (!Contains(map, tile))
                    return new CommandResult(false, "건물 영역이 맵을 벗어납니다.");

                if (map.GetSurface(tile) != definition.AllowedSurface)
                    return new CommandResult(false, $"{tile}의 표면에 건설할 수 없습니다.");

                if (map.GetTerrain(tile).HasValue || map.GetBuilding(tile) != null)
                    return new CommandResult(false, $"{tile}이 이미 점유되어 있습니다.");
            }

            var active_ports = ResolveActivePorts(
                map,
                definition,
                origin,
                rotation,
                existing_ports);

            if (definition.Ports.Count > 0 && active_ports.Count == 0)
            {
                return new CommandResult(
                    false,
                    "건물의 항구 중 하나 이상이 비어 있는 수역을 향해야 합니다.");
            }

            return new CommandResult(true, string.Empty);
        }

        public static IReadOnlyList<BuildingPortDefinition> ResolveActivePorts(
            GridMapState map,
            BuildingPlacementDefinition definition,
            GridPosition origin,
            BuildingRotation rotation,
            IEnumerable<PortState> existing_ports)
        {
            var occupied_tiles = new HashSet<GridPosition>();

            foreach (var existing_port in existing_ports)
                occupied_tiles.Add(existing_port.DockingTile);

            var active_ports = new List<BuildingPortDefinition>();

            foreach (var port in definition.Ports)
            {
                var port_tile = definition.GetPortTile(
                    origin,
                    port,
                    rotation);

                if (!Contains(map, port_tile))
                    continue;

                var surface = map.GetSurface(port_tile);

                if (surface != SurfaceType.Water
                    && surface != SurfaceType.Sea)
                {
                    continue;
                }

                if (!occupied_tiles.Add(port_tile))
                    continue;

                active_ports.Add(port);
            }

            return active_ports;
        }

        static bool Contains(GridMapState map, GridPosition tile)
        {
            return tile.X >= 0
                && tile.X < map.Width
                && tile.Y >= 0
                && tile.Y < map.Height;
        }
    }
}
