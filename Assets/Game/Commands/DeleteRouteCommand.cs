using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class DeleteRouteCommand : IGameCommand
    {
        readonly DefinitionId route_id;

        public DeleteRouteCommand(string route_id)
        {
            this.route_id = new DefinitionId(route_id);
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetRoute(route_id, out var route))
                return new CommandResult(false, $"호선 '{route_id}'을 찾을 수 없습니다.");

            foreach (var vessel in state.Vessels)
            {
                if (vessel.HasRoute
                    && vessel.Route.Id.Equals(route_id))
                {
                    vessel.DetachRoute();
                }
            }

            state.RemoveRoute(route);
            return new CommandResult(
                true,
                $"호선 '{route.DisplayName}'을 삭제하고 배정 선박을 정지했습니다.");
        }
    }
}
