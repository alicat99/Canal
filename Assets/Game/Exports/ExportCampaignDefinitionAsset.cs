using System;
using Canel.Game.Production;
using UnityEngine;

namespace Canel.Game.Exports
{
    [CreateAssetMenu(fileName = "ExportCampaign", menuName = "Canel/Exports/Campaign")]
    public sealed class ExportCampaignDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] ExportOrderDefinitionAsset[] orders =
            Array.Empty<ExportOrderDefinitionAsset>();
        [SerializeField] InitialInventoryItem[] initial_inventory =
            Array.Empty<InitialInventoryItem>();

        public ExportCampaignDefinition ToDefinition()
        {
            var definitions = new ExportOrderDefinition[orders.Length];

            for (var i = 0; i < orders.Length; i++)
                definitions[i] = orders[i].ToDefinition();

            var initial_amounts = new ItemAmount[initial_inventory.Length];

            for (var i = 0; i < initial_inventory.Length; i++)
                initial_amounts[i] = initial_inventory[i].ToAmount();

            return new ExportCampaignDefinition(
                id,
                definitions,
                initial_amounts);
        }

        [Serializable]
        sealed class InitialInventoryItem
        {
            [SerializeField] ItemDefinitionAsset item;
            [SerializeField, Min(0)] int amount;

            public ItemAmount ToAmount()
            {
                return new ItemAmount(item.Id, amount);
            }
        }
    }
}
