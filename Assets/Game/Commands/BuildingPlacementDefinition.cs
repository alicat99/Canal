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
            : this(
                id,
                id,
                BuildingCategory.Resource,
                width,
                height,
                allowed_surface)
        {
        }

        public BuildingPlacementDefinition(
            string id,
            string display_name,
            BuildingCategory category,
            int width,
            int height,
            SurfaceType allowed_surface)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            Category = category;
            Width = width;
            Height = height;
            AllowedSurface = allowed_surface;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public BuildingCategory Category { get; }
        public int Width { get; }
        public int Height { get; }
        public SurfaceType AllowedSurface { get; }
    }
}
