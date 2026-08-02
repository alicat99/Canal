using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class AssignVesselCommand : IGameCommand
    {
        readonly string vessel_id;
        readonly DefinitionId route_id;

        public AssignVesselCommand(string vessel_id, string route_id)
        {
            this.vessel_id = vessel_id;
            this.route_id = new DefinitionId(route_id);
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetVessel(vessel_id, out var vessel))
                return new CommandResult(false, $"선박 '{vessel_id}'을 찾을 수 없습니다.");

            if (!state.TryGetRoute(route_id, out var route))
                return new CommandResult(false, $"호선 '{route_id}'을 찾을 수 없습니다.");

            if (vessel.HasRoute && vessel.Route.Id.Equals(route_id))
                return new CommandResult(true, $"선박 '{vessel_id}'은 이미 해당 호선에 있습니다.");

            if (!VesselRoutePlanner.TryPlan(
                    state,
                    vessel,
                    route,
                    out var path,
                    out var route_index))
            {
                vessel.SetRouteUnreachable(route);
                return new CommandResult(
                    true,
                    $"선박 '{vessel_id}'의 새 호선 접근 경로가 없어 정지했습니다.");
            }

            vessel.BeginRouteChange(route, route_index, path);
            return new CommandResult(true, $"선박 '{vessel_id}'을 배정했습니다.");
        }
    }
}
