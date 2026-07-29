using System;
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
        [SerializeField] Port[] ports = Array.Empty<Port>();

        public BuildingPlacementDefinition ToDefinition()
        {
            var port_definitions =
                new BuildingPortDefinition[ports.Length];

            for (var index = 0; index < ports.Length; index++)
                port_definitions[index] = ports[index].ToDefinition();

            return new BuildingPlacementDefinition(
                id,
                display_name,
                category,
                width,
                height,
                allowed_surface,
                port_definitions);
        }

        [Serializable]
        sealed class Port
        {
            [SerializeField] int cell_x;
            [SerializeField] int cell_y;
            [SerializeField] BuildingPortDirection direction;

            public BuildingPortDefinition ToDefinition()
            {
                return new BuildingPortDefinition(
                    new GridPosition(cell_x, cell_y),
                    direction);
            }
        }
    }
}
