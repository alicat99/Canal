using System;
using UnityEngine;

namespace Canel.Game.Exports
{
    [CreateAssetMenu(fileName = "ExportCampaign", menuName = "Canel/Exports/Campaign")]
    public sealed class ExportCampaignDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] ExportOrderDefinitionAsset[] orders =
            Array.Empty<ExportOrderDefinitionAsset>();

        public ExportCampaignDefinition ToDefinition()
        {
            var definitions = new ExportOrderDefinition[orders.Length];

            for (var i = 0; i < orders.Length; i++)
                definitions[i] = orders[i].ToDefinition();

            return new ExportCampaignDefinition(id, definitions);
        }
    }
}
