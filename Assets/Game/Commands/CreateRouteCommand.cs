using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class CreateRouteCommand : IGameCommand
    {
        readonly DefinitionId route_id;
        readonly string display_name;
        readonly IReadOnlyList<GridPosition> tiles;
        readonly IReadOnlyList<string> port_ids;

        public CreateRouteCommand(
            string route_id,
            string display_name,
            IReadOnlyList<GridPosition> tiles,
            IReadOnlyList<string> port_ids)
        {
            this.route_id = new DefinitionId(route_id);
            this.display_name = display_name;
            this.tiles = tiles;
            this.port_ids = port_ids;
        }

        public CommandResult Execute(GameState state)
        {
            if (string.IsNullOrWhiteSpace(display_name))
                return new CommandResult(false, "호선 이름을 입력하세요.");

            if (state.TryGetRoute(route_id, out _))
                return new CommandResult(false, "이미 사용 중인 호선 ID입니다.");

            var validation = SetRouteCommand.ValidateTiles(
                state.Map,
                tiles,
                state.Progression.MaximumRouteLength);

            if (!validation.Succeeded)
                return validation;

            var port_validation = ResolvePorts(state, out var ports);

            if (!port_validation.Succeeded)
                return port_validation;

            var route = new RouteDefinition(
                route_id.Value,
                display_name.Trim(),
                tiles);
            state.SetRoute(route);

            foreach (var port in ports)
            {
                state.AddPortCall(
                    new RoutePortCall(
                        route,
                        port,
                        port.CreateDefaultCargoRules(
                            state.GetMaximumCargoCapacity(route.Id))));
            }

            return new CommandResult(
                true,
                $"호선 '{route.DisplayName}'을 생성했습니다.");
        }

        CommandResult ResolvePorts(
            GameState state,
            out List<PortState> ports)
        {
            ports = new List<PortState>(port_ids.Count);
            var registered_ids = new HashSet<string>();

            foreach (var port_id in port_ids)
            {
                if (!registered_ids.Add(port_id))
                    continue;

                if (!state.TryGetPort(port_id, out var port))
                {
                    return new CommandResult(
                        false,
                        $"항구 '{port_id}'을 찾을 수 없습니다.");
                }

                if (!ContainsTile(port.DockingTile))
                {
                    return new CommandResult(
                        false,
                        $"항구 '{port.DisplayName}'이 호선 경로에 없습니다.");
                }

                ports.Add(port);
            }

            return new CommandResult(true, string.Empty);
        }

        bool ContainsTile(GridPosition tile)
        {
            foreach (var route_tile in tiles)
            {
                if (route_tile.Equals(tile))
                    return true;
            }

            return false;
        }
    }
}
