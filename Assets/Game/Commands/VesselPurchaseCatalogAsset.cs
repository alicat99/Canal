using System;
using UnityEngine;

namespace Canel.Game.Commands
{
    [CreateAssetMenu(
        fileName = "VesselPurchaseCatalog",
        menuName = "Canel/Commands/Vessel Purchase Catalog")]
    public sealed class VesselPurchaseCatalogAsset : ScriptableObject
    {
        [SerializeField] VesselPurchaseDefinitionAsset[] vessels =
            Array.Empty<VesselPurchaseDefinitionAsset>();

        public VesselPurchaseDefinition[] ToDefinitions()
        {
            var definitions = new VesselPurchaseDefinition[vessels.Length];

            for (var index = 0; index < definitions.Length; index++)
                definitions[index] = vessels[index].ToDefinition();

            return definitions;
        }
    }
}
