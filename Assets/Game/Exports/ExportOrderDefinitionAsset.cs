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
        [SerializeField, Min(1)] int shipment_interval_ticks = 100;
        [SerializeField, Min(1)] int maximum_failed_shipments = 3;
        [SerializeField] Requirement[] requirements_per_minute =
            Array.Empty<Requirement>();

        public ExportOrderDefinition ToDefinition()
        {
            var amounts = new ItemAmount[requirements_per_minute.Length];

            for (var i = 0; i < requirements_per_minute.Length; i++)
                amounts[i] = requirements_per_minute[i].ToAmount();

            return new ExportOrderDefinition(
                id,
                display_name,
                shipment_interval_ticks,
                maximum_failed_shipments,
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
