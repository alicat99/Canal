using System;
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
        [SerializeField] TMP_Text rule_count;

        public void Bind(
            int index,
            RoutePortCall port_call,
            Color route_color,
            Action<RoutePortCall> select)
        {
            route_node.color = route_color;
            order_number.text = (index + 1).ToString();
            port_name.text = port_call.Port.DisplayName;
            rule_count.text = $"규칙 {port_call.CargoRules.Count}";
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(port_call));
        }
    }
}
