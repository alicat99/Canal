using Canel.Game.Logistics;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePortTooltipRowView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text amount;
        [SerializeField] Image operation_background;
        [SerializeField] TMP_Text operation;

        GameObject all_items_icon;

        public void Bind(
            DefinitionId item_id,
            CargoOperation cargo_operation,
            int maximum_transfer,
            int vessel_capacity)
        {
            SetAllItemsIconVisible(false);
            item_icon.Bind(item_id);
            BindTransfer(cargo_operation, maximum_transfer, vessel_capacity);
        }

        public void BindAllItems(
            CargoOperation cargo_operation,
            int maximum_transfer,
            int vessel_capacity)
        {
            item_icon.Image.enabled = false;
            SetAllItemsIconVisible(true);
            BindTransfer(cargo_operation, maximum_transfer, vessel_capacity);
        }

        void BindTransfer(
            CargoOperation cargo_operation,
            int maximum_transfer,
            int vessel_capacity)
        {
            amount.text = vessel_capacity > 0
                && maximum_transfer == vessel_capacity
                    ? "모두"
                    : maximum_transfer.ToString();
            var loads = cargo_operation == CargoOperation.Load;
            operation.text = loads ? "선적" : "하적";
            operation_background.color = loads
                ? PrototypeUiPalette.Teal
                : PrototypeUiPalette.Coral;
            operation.color = Color.white;
        }

        void SetAllItemsIconVisible(bool visible)
        {
            if (all_items_icon == null)
                all_items_icon = CreateAllItemsIcon();

            all_items_icon.SetActive(visible);
        }

        GameObject CreateAllItemsIcon()
        {
            var icon = new GameObject(
                "All Items Icon",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            icon.transform.SetParent(item_icon.transform, false);
            var rect = (RectTransform)icon.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var background = icon.GetComponent<Image>();
            background.sprite = operation_background.sprite;
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier =
                operation_background.pixelsPerUnitMultiplier;
            background.color = PrototypeUiPalette.Gold;
            background.raycastTarget = false;

            var label_object = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            label_object.transform.SetParent(icon.transform, false);
            var label_rect = (RectTransform)label_object.transform;
            label_rect.anchorMin = Vector2.zero;
            label_rect.anchorMax = Vector2.one;
            label_rect.offsetMin = Vector2.zero;
            label_rect.offsetMax = Vector2.zero;
            var label = label_object.GetComponent<TextMeshProUGUI>();
            label.text = "ALL";
            label.fontSize = 8f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = PrototypeUiPalette.Ink;
            label.raycastTarget = false;
            PrototypeUiFont.ApplyTo(icon);
            return icon;
        }
    }
}
