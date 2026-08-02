using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class ResetRouteCommand : IGameCommand
    {
        readonly DefinitionId route_id;
        readonly string display_name;
        readonly IReadOnlyList<GridPosition> tiles;
        readonly IReadOnlyList<string> port_ids;

        public ResetRouteCommand(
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
            if (!state.TryGetRoute(route_id, out _))
                return new CommandResult(false, $"호선 '{route_id}'을 찾을 수 없습니다.");

            var validation = SetRouteCommand.ValidateTiles(
                state.Map,
                tiles,
                state.Progression.MaximumRouteLength);

            if (!validation.Succeeded)
                return validation;

            var port_validation = ResolvePorts(state, out var ports);

            if (!port_validation.Succeeded)
                return port_validation;

            var preserved_rules =
                new Dictionary<string, IReadOnlyList<CargoRule>>();

            foreach (var call in state.PortCalls)
            {
                if (call.Route.Id.Equals(route_id))
                {
                    preserved_rules[call.Port.InstanceId] =
                        call.CargoRules;
                }
            }

            var route = new RouteDefinition(
                route_id.Value,
                display_name,
                tiles);
            var port_calls = new List<RoutePortCall>(ports.Count);

            foreach (var port in ports)
            {
                port_calls.Add(
                    new RoutePortCall(
                        route,
                        port,
                        preserved_rules.TryGetValue(
                            port.InstanceId,
                            out var rules)
                                ? rules
                                : port.CreateDefaultCargoRules(
                                    state.GetMaximumCargoCapacity(route.Id))));
            }

            state.SetRoute(route);
            state.ReplaceRoutePortCalls(route_id, port_calls);
            ReassignVessels(state, route);
            return new CommandResult(
                true,
                $"호선 '{display_name}'의 경로를 교체했습니다.");
        }

        void ReassignVessels(
            GameState state,
            RouteDefinition route)
        {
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
                    vessel.BeginRouteChange(
                        route,
                        route_index,
                        path);
                }
                else
                {
                    vessel.SetRouteUnreachable(route);
                }
            }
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
