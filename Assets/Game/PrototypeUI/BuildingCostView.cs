using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingCostView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text amount;

        public ItemIconView ItemIcon => item_icon;
        public TMP_Text Amount => amount;

        public void Bind(ItemAmount cost)
        {
            item_icon.Bind(cost.ItemId);
            amount.text = cost.Amount.ToString();
        }
    }
}
