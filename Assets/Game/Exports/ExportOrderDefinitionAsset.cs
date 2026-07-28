using System;
using Canel.Game.Production;
using UnityEngine;

namespace Canel.Game.Exports
{
    [CreateAssetMenu(fileName = "ExportOrder", menuName = "Canel/Exports/Order")]
    public sealed class ExportOrderDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;
        [SerializeField, Min(1)] int time_limit_ticks = 600;
        [SerializeField] Requirement[] requirements = Array.Empty<Requirement>();

        public ExportOrderDefinition ToDefinition()
        {
            var amounts = new ItemAmount[requirements.Length];

            for (var i = 0; i < requirements.Length; i++)
                amounts[i] = requirements[i].ToAmount();

            return new ExportOrderDefinition(
                id,
                display_name,
                time_limit_ticks,
                amounts);
        }

        [Serializable]
        sealed class Requirement
        {
            [SerializeField] ItemDefinitionAsset item;
            [SerializeField, Min(1)] int amount = 1;

            public ItemAmount ToAmount()
            {
                return new ItemAmount(item.Id, amount);
            }
        }
    }
}
