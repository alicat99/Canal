using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchCostView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text quantity;

        ItemAmount cost;
        Inventory inventory;

        public ItemIconView ItemIcon => item_icon;
        public TMP_Text Quantity => quantity;

        public void Bind(ItemAmount value, Inventory source)
        {
            cost = value;
            inventory = source;
            item_icon.Bind(cost.ItemId);
            Refresh();
        }

        public void Refresh()
        {
            var owned = inventory.GetQuantity(cost.ItemId);
            quantity.text = $"{owned}/{cost.Amount}";
            quantity.color = owned >= cost.Amount
                ? PrototypeUiPalette.Teal
                : PrototypeUiPalette.Coral;
        }
    }
}
