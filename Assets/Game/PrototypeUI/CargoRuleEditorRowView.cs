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
        [SerializeField] TMP_InputField target_input;

        ItemDefinition item;
        CargoOperation operation;

        public void Bind(ItemDefinition item_definition, CargoRule cargo_rule)
        {
            item = item_definition;
            enabled_toggle.isOn = cargo_rule != null;
            item_name.text =
                $"{item.DisplayName}{ObjectParticle(item.DisplayName)}";
            operation = cargo_rule?.Operation ?? CargoOperation.Load;
            target_input.text = cargo_rule == null
                ? "0"
                : TargetAmount(cargo_rule).ToString();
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

            if (!int.TryParse(target_input.text, out var target)
                || target < 0)
            {
                error = $"{item.DisplayName}: 목표량은 0 이상의 정수여야 합니다.";
                return false;
            }

            rule = operation == CargoOperation.Load
                ? new CargoRule(item.Id, operation, 0, target)
                : new CargoRule(item.Id, operation, target, target);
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
                operation == CargoOperation.Load
                    ? "선적"
                    : "남기고 하적");
            operation_button.SetSelected(operation == CargoOperation.Unload);
        }

        static int TargetAmount(CargoRule rule)
        {
            return rule.Operation == CargoOperation.Load
                ? rule.MaximumOnVessel
                : rule.MinimumOnVessel;
        }

        static string ObjectParticle(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "을";

            var last = text[text.Length - 1];

            if (last < 0xAC00 || last > 0xD7A3)
                return "을";

            return (last - 0xAC00) % 28 == 0
                ? "를"
                : "을";
        }
    }
}
