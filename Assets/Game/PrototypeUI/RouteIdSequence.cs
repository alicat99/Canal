using Canel.Game.Commands;
using Canel.Game.Simulation;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteIdSequence
    {
        int next_ordinal;

        public RouteIdSequence(int first_ordinal)
        {
            next_ordinal = first_ordinal;
        }

        public DefinitionId Next(GameState state)
        {
            var route_id = new DefinitionId(
                $"player_route_{next_ordinal}");

            while (state.TryGetRoute(route_id, out _))
            {
                next_ordinal++;
                route_id = new DefinitionId(
                    $"player_route_{next_ordinal}");
            }

            next_ordinal++;
            return route_id;
        }
    }
}
