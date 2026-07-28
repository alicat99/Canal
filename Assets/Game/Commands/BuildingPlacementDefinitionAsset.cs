using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Commands
{
    [CreateAssetMenu(
        fileName = "BuildingPlacement",
        menuName = "Canel/Commands/Building Placement")]
    public sealed class BuildingPlacementDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;
        [SerializeField] BuildingCategory category;
        [SerializeField, Min(1)] int width = 1;
        [SerializeField, Min(1)] int height = 1;
        [SerializeField] SurfaceType allowed_surface = SurfaceType.Land;

        public BuildingPlacementDefinition ToDefinition()
        {
            return new BuildingPlacementDefinition(
                id,
                display_name,
                category,
                width,
                height,
                allowed_surface);
        }
    }
}
