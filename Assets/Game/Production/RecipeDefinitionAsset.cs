using System;
using UnityEngine;

namespace Canel.Game.Production
{
    [CreateAssetMenu(fileName = "Recipe", menuName = "Canel/Production/Recipe")]
    public sealed class RecipeDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField, Min(1)] int duration_ticks = 1;
        [SerializeField] ItemAmountReference[] inputs = Array.Empty<ItemAmountReference>();
        [SerializeField] ItemAmountReference[] outputs = Array.Empty<ItemAmountReference>();

        public RecipeDefinition ToDefinition()
        {
            return new RecipeDefinition(
                id,
                duration_ticks,
                Convert(inputs),
                Convert(outputs));
        }

        static ItemAmount[] Convert(ItemAmountReference[] references)
        {
            var amounts = new ItemAmount[references.Length];

            for (var i = 0; i < references.Length; i++)
                amounts[i] = references[i].ToAmount();

            return amounts;
        }

        [Serializable]
        sealed class ItemAmountReference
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
