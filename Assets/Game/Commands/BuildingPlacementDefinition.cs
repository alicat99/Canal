using Canel.Game.GridMap;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class BuildingPlacementDefinition : IDefinition
    {
        public BuildingPlacementDefinition(
            string id,
            int width,
            int height,
            SurfaceType allowed_surface)
        {
            Id = new DefinitionId(id);
            Width = width;
            Height = height;
            AllowedSurface = allowed_surface;
        }

        public DefinitionId Id { get; }
        public int Width { get; }
        public int Height { get; }
        public SurfaceType AllowedSurface { get; }
    }
}
