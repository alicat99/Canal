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
        [SerializeField] Slider target_slider;
        [SerializeField] TMP_Text target_label;

        ItemDefinition item;
        PortCargoPolicy policy;
        CargoOperation operation;

        public void Bind(
            ItemDefinition item_definition,
            PortCargoPolicy cargo_policy,
            CargoRule cargo_rule,
            int maximum_capacity)
        {
            item = item_definition;
            policy = cargo_policy;
            enabled_toggle.isOn = cargo_rule != null;
            item_name.text =
                $"{item.DisplayName}{ObjectParticle(item.DisplayName)}";
            operation = cargo_rule?.Operation ?? policy.DefaultOperation;
            operation_button.Button.onClick.RemoveAllListeners();

            if (policy.CanChangeOperation)
                operation_button.Button.onClick.AddListener(ToggleOperation);

            operation_button.Button.interactable = policy.CanChangeOperation;
            target_slider.onValueChanged.RemoveAllListeners();
            target_slider.minValue = 0f;
            target_slider.maxValue = maximum_capacity;
            target_slider.wholeNumbers = true;
            target_slider.value = cargo_rule == null
                ? DefaultTarget(maximum_capacity)
                : Mathf.Clamp(
                    TargetAmount(cargo_rule),
                    0,
                    maximum_capacity);
            target_slider.onValueChanged.AddListener(_ => RefreshTargetLabel());
            RefreshOperation();
            RefreshTargetLabel();
        }

        public bool TryBuildRule(out CargoRule rule, out string error)
        {
            rule = null;
            error = string.Empty;

            if (!enabled_toggle.isOn)
                return true;

            var target = Mathf.RoundToInt(target_slider.value);

            rule = operation == CargoOperation.Load
                ? new CargoRule(item.Id, operation, 0, target)
                : new CargoRule(item.Id, operation, target, target);
            return true;
        }

        void ToggleOperation()
        {
            if (!policy.CanChangeOperation)
                return;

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

        void RefreshTargetLabel()
        {
            var amount = Mathf.RoundToInt(target_slider.value);
            var maximum = Mathf.RoundToInt(target_slider.maxValue);
            target_label.text = maximum > 0 && amount == maximum
                ? "모두"
                : amount.ToString();
        }

        int DefaultTarget(int maximum_capacity)
        {
            return operation == CargoOperation.Load
                ? maximum_capacity
                : 0;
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
