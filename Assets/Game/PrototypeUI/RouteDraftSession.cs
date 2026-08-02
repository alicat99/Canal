using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Routes;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftSession
    {
        readonly GridMapState map;
        readonly List<PortState> available_ports = new();
        readonly List<GridPosition> tiles = new();
        readonly List<PortState> encountered_ports = new();
        readonly int maximum_route_length;

        public RouteDraftSession(
            GridMapState grid_map,
            IEnumerable<PortState> ports,
            int route_length_limit = int.MaxValue)
        {
            map = grid_map;
            available_ports.AddRange(ports);
            maximum_route_length = route_length_limit;
        }

        public IReadOnlyList<GridPosition> Tiles => tiles;
        public IReadOnlyList<PortState> EncounteredPorts => encountered_ports;
        public bool IsClosed { get; private set; }
        public int MaximumRouteLength => maximum_route_length;
        public int TravelLength => RouteLength.Calculate(tiles, IsClosed);

        public bool TryAdd(GridPosition tile, out string error)
        {
            if (IsClosed)
            {
                error = "이미 닫힌 경로입니다. Z로 다시 열 수 있습니다.";
                return false;
            }

            if (!map.IsNavigable(tile))
            {
                error = "일반 수로 타일만 선택할 수 있습니다.";
                return false;
            }

            if (tiles.Count > 0)
            {
                var previous = tiles[tiles.Count - 1];
                var distance = Math.Abs(previous.X - tile.X)
                    + Math.Abs(previous.Y - tile.Y);

                if (distance != 1)
                {
                    error = "직전에 선택한 타일과 인접해야 합니다.";
                    return false;
                }
            }

            if (tiles.Count > 1 && tile.Equals(tiles[0]))
            {
                if (RouteLength.Calculate(tiles, true) > maximum_route_length)
                {
                    error = $"호선 왕복 길이는 최대 {maximum_route_length}칸입니다.";
                    return false;
                }

                IsClosed = true;
                error = string.Empty;
                return true;
            }

            if (tiles.Count + 1 > maximum_route_length)
            {
                error = $"호선 왕복 길이는 최대 {maximum_route_length}칸입니다.";
                return false;
            }

            tiles.Add(tile);
            RebuildEncounteredPorts();
            error = string.Empty;
            return true;
        }

        public bool Undo()
        {
            if (IsClosed)
            {
                IsClosed = false;
                return true;
            }

            if (tiles.Count == 0)
                return false;

            tiles.RemoveAt(tiles.Count - 1);
            RebuildEncounteredPorts();
            return true;
        }

        public bool TryValidateCompletion(out string error)
        {
            if (tiles.Count < 2)
            {
                error = "경로에 두 타일 이상을 추가하세요.";
                return false;
            }

            if (!IsClosed)
            {
                error = "시작점으로 되돌아가 경로를 닫으세요.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        void RebuildEncounteredPorts()
        {
            encountered_ports.Clear();
            var encountered_ids = new HashSet<string>();

            foreach (var tile in tiles)
            foreach (var port in available_ports)
            {
                if (port.DockingTile.Equals(tile)
                    && encountered_ids.Add(port.InstanceId))
                {
                    encountered_ports.Add(port);
                }
            }
        }
    }
}
