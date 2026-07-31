using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.Commands
{
    [CreateAssetMenu(
        fileName = "BuildingPlacementCatalog",
        menuName = "Canel/Commands/Building Placement Catalog")]
    public sealed class BuildingPlacementCatalogAsset : ScriptableObject
    {
        [SerializeField] BuildingPlacementDefinitionAsset[] buildings =
            Array.Empty<BuildingPlacementDefinitionAsset>();

        public IReadOnlyList<BuildingPlacementDefinition> ToDefinitions()
        {
            var definitions =
                new BuildingPlacementDefinition[buildings.Length];

            for (var index = 0; index < buildings.Length; index++)
                definitions[index] = buildings[index].ToDefinition();

            return definitions;
        }
    }
}
