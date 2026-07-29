using Canel.Game.GridMap;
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

            if (vessel.Route.Id.Equals(route_id))
                return new CommandResult(true, $"선박 '{vessel_id}'은 이미 해당 호선에 있습니다.");

            var previous_position = vessel.Position;
            var nearest_index = -1;
            var nearest_distance = int.MaxValue;

            for (var i = 0; i < route.Tiles.Count; i++)
            {
                if (IsOccupiedByOther(
                        state,
                        route.Tiles[i],
                        vessel.InstanceId))
                {
                    continue;
                }

                var distance = System.Math.Abs(vessel.Position.X - route.Tiles[i].X)
                    + System.Math.Abs(vessel.Position.Y - route.Tiles[i].Y);

                if (distance >= nearest_distance)
                    continue;

                nearest_index = i;
                nearest_distance = distance;
            }

            if (nearest_index < 0)
                return new CommandResult(false, "새 호선에 비어 있는 선박 타일이 없습니다.");

            if (state.Map.GetVessel(previous_position) == vessel.InstanceId)
                state.Map.SetVessel(previous_position, null);

            vessel.AssignRoute(route, nearest_index);
            state.Map.SetVessel(vessel.Position, vessel.InstanceId);
            return new CommandResult(true, $"선박 '{vessel_id}'을 배정했습니다.");
        }

        static bool IsOccupiedByOther(
            GameState state,
            GridPosition position,
            string vessel_id)
        {
            foreach (var vessel in state.Vessels)
            {
                if (vessel.InstanceId != vessel_id
                    && vessel.Position.Equals(position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
