using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class SetRouteCommand : IGameCommand
    {
        readonly DefinitionId route_id;
        readonly string display_name;
        readonly IReadOnlyList<GridPosition> tiles;

        public SetRouteCommand(
            string route_id,
            string display_name,
            IReadOnlyList<GridPosition> tiles)
        {
            this.route_id = new DefinitionId(route_id);
            this.display_name = display_name;
            this.tiles = tiles;
        }

        public CommandResult Execute(GameState state)
        {
            var validation = ValidateTiles(state.Map, tiles);

            if (!validation.Succeeded)
                return validation;

            var route = new RouteDefinition(route_id.Value, display_name, tiles);
            state.SetRoute(route);

            foreach (var vessel in state.Vessels)
            {
                if (!vessel.Route.Id.Equals(route_id))
                    continue;

                vessel.AssignRoute(route, FindNearestTile(vessel.Position));
            }

            return new CommandResult(true, $"호선 '{display_name}'을 저장했습니다.");
        }

        internal static CommandResult ValidateTiles(
            GridMapState map,
            IReadOnlyList<GridPosition> route_tiles)
        {
            if (route_tiles.Count < 2)
                return new CommandResult(false, "호선에는 두 타일 이상이 필요합니다.");

            for (var i = 0; i < route_tiles.Count; i++)
            {
                if (!map.IsNavigable(route_tiles[i]))
                {
                    return new CommandResult(
                        false,
                        $"{route_tiles[i]}은 일반 수로가 아닙니다.");
                }

                var next = route_tiles[(i + 1) % route_tiles.Count];
                var distance = System.Math.Abs(route_tiles[i].X - next.X)
                    + System.Math.Abs(route_tiles[i].Y - next.Y);

                if (distance != 1)
                    return new CommandResult(false, "호선 타일은 인접한 폐쇄 경로여야 합니다.");
            }

            return new CommandResult(true, string.Empty);
        }

        int FindNearestTile(GridPosition position)
        {
            var nearest_index = 0;
            var nearest_distance = int.MaxValue;

            for (var i = 0; i < tiles.Count; i++)
            {
                var distance = System.Math.Abs(position.X - tiles[i].X)
                    + System.Math.Abs(position.Y - tiles[i].Y);

                if (distance >= nearest_distance)
                    continue;

                nearest_index = i;
                nearest_distance = distance;
            }

            return nearest_index;
        }
    }
}
