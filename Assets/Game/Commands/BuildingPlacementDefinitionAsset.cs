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
        [SerializeField, Min(1)] int width = 1;
        [SerializeField, Min(1)] int height = 1;
        [SerializeField] SurfaceType allowed_surface = SurfaceType.Land;

        public BuildingPlacementDefinition ToDefinition()
        {
            return new BuildingPlacementDefinition(id, width, height, allowed_surface);
        }
    }
}
