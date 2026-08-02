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
            var validation = ValidateTiles(
                state.Map,
                tiles,
                state.Progression.MaximumRouteLength);

            if (!validation.Succeeded)
                return validation;

            var route = new RouteDefinition(route_id.Value, display_name, tiles);
            state.SetRoute(route);

            foreach (var vessel in state.Vessels)
            {
                if (!vessel.HasRoute
                    || !vessel.Route.Id.Equals(route_id))
                    continue;

                if (VesselRoutePlanner.TryPlan(
                        state,
                        vessel,
                        route,
                        out var path,
                        out var route_index))
                {
                    vessel.BeginRouteChange(route, route_index, path);
                }
                else
                {
                    vessel.SetRouteUnreachable(route);
                }
            }

            return new CommandResult(true, $"호선 '{display_name}'을 저장했습니다.");
        }

        internal static CommandResult ValidateTiles(
            GridMapState map,
            IReadOnlyList<GridPosition> route_tiles)
        {
            return ValidateTiles(map, route_tiles, int.MaxValue);
        }

        internal static CommandResult ValidateTiles(
            GridMapState map,
            IReadOnlyList<GridPosition> route_tiles,
            int maximum_route_length)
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

            var route_length = RouteLength.Calculate(route_tiles, true);

            if (route_length > maximum_route_length)
            {
                return new CommandResult(
                    false,
                    $"호선 왕복 길이는 최대 {maximum_route_length}칸입니다.");
            }

            return new CommandResult(true, string.Empty);
        }
    }
}
