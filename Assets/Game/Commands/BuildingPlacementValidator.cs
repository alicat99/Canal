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

            var port_tiles = new HashSet<GridPosition>();
            var connected_port_count = 0;

            foreach (var port in definition.Ports)
            {
                var port_tile = definition.GetPortTile(
                    origin,
                    port,
                    rotation);

                if (!port_tiles.Add(port_tile))
                    return new CommandResult(false, "항구 위치가 서로 겹칩니다.");

                if (!Contains(map, port_tile))
                    return new CommandResult(false, "항구가 맵을 벗어납니다.");

                var surface = map.GetSurface(port_tile);

                if (surface == SurfaceType.Water
                    || surface == SurfaceType.Sea)
                    connected_port_count++;

                foreach (var existing_port in existing_ports)
                {
                    if (!existing_port.DockingTile.Equals(port_tile))
                        continue;

                    return new CommandResult(
                        false,
                        $"{port_tile}은 다른 항구가 사용 중입니다.");
                }
            }

            if (definition.Ports.Count > 0 && connected_port_count == 0)
            {
                return new CommandResult(
                    false,
                    "건물의 항구 중 하나 이상이 연결 가능한 수역을 향해야 합니다.");
            }

            return new CommandResult(true, string.Empty);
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
