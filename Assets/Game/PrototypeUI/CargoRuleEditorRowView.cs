using Canel.Game.Logistics;
using Canel.Game.Production;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleEditorRowView : MonoBehaviour
    {
        [SerializeField] Toggle enabled_toggle;
        [SerializeField] CargoRuleBadgeView item_badge;
        [SerializeField] TMP_Text item_name;
        [SerializeField] UiButtonView operation_button;
        [SerializeField] TMP_InputField minimum_input;
        [SerializeField] TMP_InputField maximum_input;

        ItemDefinition item;
        CargoOperation operation;

        public void Bind(ItemDefinition item_definition, CargoRule cargo_rule)
        {
            item = item_definition;
            enabled_toggle.isOn = cargo_rule != null;
            item_name.text = item.DisplayName;
            operation = cargo_rule?.Operation ?? CargoOperation.Load;
            minimum_input.text = (cargo_rule?.MinimumOnVessel ?? 0).ToString();
            maximum_input.text = (cargo_rule?.MaximumOnVessel ?? 0).ToString();
            operation_button.Button.onClick.RemoveAllListeners();
            operation_button.Button.onClick.AddListener(ToggleOperation);
            RefreshOperation();
        }

        public bool TryBuildRule(out CargoRule rule, out string error)
        {
            rule = null;
            error = string.Empty;

            if (!enabled_toggle.isOn)
                return true;

            if (!int.TryParse(minimum_input.text, out var minimum)
                || !int.TryParse(maximum_input.text, out var maximum))
            {
                error = $"{item.DisplayName}: 최소/최대량은 정수여야 합니다.";
                return false;
            }

            if (minimum < 0 || maximum < minimum)
            {
                error = $"{item.DisplayName}: 0 ≤ 최소량 ≤ 최대량이어야 합니다.";
                return false;
            }

            rule = new CargoRule(item.Id, operation, minimum, maximum);
            return true;
        }

        void ToggleOperation()
        {
            operation = operation == CargoOperation.Load
                ? CargoOperation.Unload
                : CargoOperation.Load;
            RefreshOperation();
        }

        void RefreshOperation()
        {
            item_badge.Bind(item.Id, operation);
            operation_button.SetLabel(
                operation == CargoOperation.Load ? "적재" : "하역");
            operation_button.SetSelected(operation == CargoOperation.Unload);
        }
    }
}
