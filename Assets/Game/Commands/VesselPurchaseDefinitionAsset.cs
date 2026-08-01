using System;
using Canel.Game.Production;
using Canel.Game.Routes;
using UnityEngine;

namespace Canel.Game.Commands
{
    [CreateAssetMenu(
        fileName = "VesselPurchase",
        menuName = "Canel/Commands/Vessel Purchase")]
    public sealed class VesselPurchaseDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;
        [SerializeField, TextArea] string description;
        [SerializeField] string category_id;
        [SerializeField] string category_name;
        [SerializeField] VesselDefinitionAsset vessel;
        [SerializeField] Cost[] base_cost = Array.Empty<Cost>();
        [SerializeField] Cost[] additional_cost = Array.Empty<Cost>();

        public VesselPurchaseDefinition ToDefinition()
        {
            return new VesselPurchaseDefinition(
                id,
                display_name,
                description,
                category_id,
                category_name,
                vessel.ToDefinition(),
                Convert(base_cost),
                Convert(additional_cost));
        }

        static ItemAmount[] Convert(Cost[] costs)
        {
            var amounts = new ItemAmount[costs.Length];

            for (var index = 0; index < amounts.Length; index++)
                amounts[index] = costs[index].ToAmount();

            return amounts;
        }

        [Serializable]
        sealed class Cost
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
