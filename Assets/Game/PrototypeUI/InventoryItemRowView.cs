using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class InventoryItemRowView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text item_name;
        [SerializeField] TMP_Text quantity;

        public void Bind(ItemDefinition item, int amount, int capacity)
        {
            item_icon.Bind(item.Id);
            item_name.text = item.DisplayName;
            quantity.text = $"{amount} / {capacity}";
        }
    }
}
