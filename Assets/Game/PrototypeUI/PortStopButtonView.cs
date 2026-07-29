using System;
using System.Collections.Generic;
using Canel.Game.Logistics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class PortStopButtonView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image route_node;
        [SerializeField] TMP_Text order_number;
        [SerializeField] TMP_Text port_name;
        [SerializeField] RectTransform rules_root;
        [SerializeField] CargoRuleBadgeView rule_badge_prefab;
        [SerializeField] TMP_Text empty_rules;

        readonly List<CargoRuleBadgeView> rule_badges = new();

        public void Bind(
            int index,
            RoutePortCall port_call,
            Color route_color,
            Action<RoutePortCall> select)
        {
            route_node.color = route_color;
            order_number.text = (index + 1).ToString();
            port_name.text = port_call.Port.DisplayName;
            RefreshRules(port_call.CargoRules);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(port_call));
        }

        void RefreshRules(IReadOnlyList<CargoRule> rules)
        {
            while (rule_badges.Count < rules.Count)
            {
                var badge = Instantiate(rule_badge_prefab, rules_root);
                badge.gameObject.SetActive(true);
                rule_badges.Add(badge);
            }

            for (var i = 0; i < rule_badges.Count; i++)
            {
                var active = i < rules.Count;
                rule_badges[i].gameObject.SetActive(active);

                if (active)
                    rule_badges[i].Bind(rules[i].ItemId, rules[i].Operation);
            }

            empty_rules.gameObject.SetActive(rules.Count == 0);
        }
    }
}
