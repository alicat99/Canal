using System;
using Canel.Game.Logistics;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class PortStopButtonView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Text order_number;
        [SerializeField] Text port_name;
        [SerializeField] Text rule_count;

        public void Bind(
            int index,
            RoutePortCall port_call,
            Action<RoutePortCall> select)
        {
            order_number.text = (index + 1).ToString();
            port_name.text = port_call.Port.DisplayName;
            rule_count.text = $"규칙 {port_call.CargoRules.Count}";
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(port_call));
        }
    }
}
