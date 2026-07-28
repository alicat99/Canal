using System;
using Canel.Game.Routes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteListRowView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image color_swatch;
        [SerializeField] TMP_Text route_name;
        [SerializeField] TMP_Text route_meta;
        [SerializeField] TMP_Text port_count;

        public void Bind(
            RouteDefinition route,
            Color color,
            int vessels,
            int ports,
            bool is_selected,
            Action<RouteDefinition> select)
        {
            color_swatch.color = color;
            route_name.text = route.DisplayName;
            route_meta.text = $"운행 / 선박 {vessels}척";
            port_count.text = $"{ports}항구";
            button.SetSelected(is_selected);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(route));
        }
    }
}
