using System;
using Canel.Game.Routes;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteListRowView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image color_swatch;
        [SerializeField] Text route_name;
        [SerializeField] Text vessel_count;

        public void Bind(
            RouteDefinition route,
            Color color,
            int vessels,
            bool is_selected,
            Action<RouteDefinition> select)
        {
            color_swatch.color = color;
            route_name.text = route.DisplayName;
            vessel_count.text = $"선박 {vessels}";
            button.SetSelected(is_selected);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(route));
        }
    }
}
