using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingDetailCostView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text amount;

        public ItemIconView ItemIcon => item_icon;
        public TMP_Text Amount => amount;

        public void Bind(ItemAmount cost, int owned_amount)
        {
            item_icon.Bind(cost.ItemId);
            amount.text = $"{owned_amount} / {cost.Amount}";
            amount.color = owned_amount >= cost.Amount
                ? PrototypeUiPalette.Teal
                : PrototypeUiPalette.Coral;
        }
    }
}
