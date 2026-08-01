using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class InventoryTooltipItemView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text quantity;

        public void Bind(ItemDefinition item, int amount)
        {
            item_icon.Bind(item.Id);
            quantity.text = amount.ToString();
        }
    }
}
