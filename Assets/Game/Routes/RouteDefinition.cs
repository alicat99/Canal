using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Simulation;

namespace Canel.Game.Routes
{
    public sealed class RouteDefinition : IDefinition
    {
        public RouteDefinition(
            string id,
            string display_name,
            IReadOnlyList<GridPosition> tiles)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            Tiles = tiles;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public IReadOnlyList<GridPosition> Tiles { get; }
    }
}
