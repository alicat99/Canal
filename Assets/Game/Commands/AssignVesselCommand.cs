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

            var nearest_index = 0;
            var nearest_distance = int.MaxValue;

            for (var i = 0; i < route.Tiles.Count; i++)
            {
                var distance = System.Math.Abs(vessel.Position.X - route.Tiles[i].X)
                    + System.Math.Abs(vessel.Position.Y - route.Tiles[i].Y);

                if (distance >= nearest_distance)
                    continue;

                nearest_index = i;
                nearest_distance = distance;
            }

            vessel.AssignRoute(route, nearest_index);
            return new CommandResult(true, $"선박 '{vessel_id}'을 배정했습니다.");
        }
    }
}
