using System;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleEditorRowView : MonoBehaviour
    {
        [SerializeField] CargoRuleBadgeView item_badge;
        [SerializeField] TMP_Text item_name;
        [SerializeField] UiButtonView operation_button;
        [SerializeField] Slider target_slider;
        [SerializeField] TMP_Text target_label;
        [SerializeField] UiButtonView remove_button;

        ItemDefinition item;
        CargoOperation operation;
        bool applies_to_all_items;
        bool can_change_operation;

        public event Action<CargoRuleEditorRowView> RemoveRequested;

        public bool AppliesToAllItems => applies_to_all_items;
        public DefinitionId ItemId => item.Id;

        public void BindItem(
            ItemDefinition item_definition,
            PortCargoPolicy cargo_policy,
            CargoRule cargo_rule,
            int maximum_capacity)
        {
            item = item_definition;
            applies_to_all_items = false;
            item_badge.gameObject.SetActive(true);
            item_name.text =
                $"{item.DisplayName}{ObjectParticle(item.DisplayName)}";
            Configure(
                cargo_rule,
                maximum_capacity,
                cargo_policy.CanChangeOperation);
        }

        public void BindAllItems(
            CargoRule cargo_rule,
            int maximum_capacity,
            bool can_change)
        {
            item = null;
            applies_to_all_items = true;
            item_badge.gameObject.SetActive(false);
            item_name.text = "모든 아이템을";
            Configure(cargo_rule, maximum_capacity, can_change);
        }

        public CargoRule BuildRule()
        {
            var target = Mathf.RoundToInt(target_slider.value);
            return applies_to_all_items
                ? CargoRule.AllItems(operation, target)
                : new CargoRule(item.Id, operation, target);
        }

        void Configure(
            CargoRule cargo_rule,
            int maximum_capacity,
            bool can_change)
        {
            operation = cargo_rule.Operation;
            can_change_operation = can_change;
            operation_button.Button.onClick.RemoveAllListeners();

            if (can_change_operation)
                operation_button.Button.onClick.AddListener(ToggleOperation);

            operation_button.Button.interactable = can_change_operation;
            remove_button.Button.onClick.RemoveAllListeners();
            remove_button.Button.onClick.AddListener(
                () => RemoveRequested?.Invoke(this));
            target_slider.onValueChanged.RemoveAllListeners();
            target_slider.minValue = 0f;
            target_slider.maxValue = maximum_capacity;
            target_slider.wholeNumbers = true;
            target_slider.value = Mathf.Clamp(
                cargo_rule.MaximumTransfer,
                0,
                maximum_capacity);
            target_slider.onValueChanged.AddListener(
                _ => RefreshTargetLabel());
            RefreshOperation();
            RefreshTargetLabel();
        }

        void ToggleOperation()
        {
            if (!can_change_operation)
                return;

            operation = operation == CargoOperation.Load
                ? CargoOperation.Unload
                : CargoOperation.Load;
            RefreshOperation();
        }

        void RefreshOperation()
        {
            if (!applies_to_all_items)
                item_badge.Bind(item.Id, operation);

            operation_button.SetLabel(
                operation == CargoOperation.Load
                    ? "선적"
                    : "하적");
            operation_button.SetSelected(
                operation == CargoOperation.Unload);
        }

        void RefreshTargetLabel()
        {
            var amount = Mathf.RoundToInt(target_slider.value);
            var maximum = Mathf.RoundToInt(target_slider.maxValue);
            target_label.text = maximum > 0 && amount == maximum
                ? "모두"
                : amount.ToString();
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
