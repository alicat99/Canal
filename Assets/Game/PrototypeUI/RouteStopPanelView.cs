using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteStopPanelView : MonoBehaviour
    {
        [SerializeField] Image route_color;
        [SerializeField] Text route_name;
        [SerializeField] Text status;
        [SerializeField] RectTransform stops_root;
        [SerializeField] PortStopButtonView stop_prefab;
        [SerializeField] UiButtonView reverse_button;
        [SerializeField] CargoRuleModalView cargo_modal;

        readonly List<PortStopButtonView> stops = new();

        PrototypeWorld world;
        PrototypeUiState state;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            reverse_button.Button.onClick.AddListener(ReverseRoute);
            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.CargoRulesChanged += Refresh;
            state.RoutesChanged += RefreshSelectedRoute;
            Refresh();
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            state.ModeChanged -= OnModeChanged;
            state.RouteSelected -= OnRouteSelected;
            state.CargoRulesChanged -= Refresh;
            state.RoutesChanged -= RefreshSelectedRoute;
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            Refresh();
        }

        void OnRouteSelected(RouteDefinition route)
        {
            Refresh();
        }

        void RefreshSelectedRoute()
        {
            if (state.SelectedRoute == null)
                return;

            world.GameState.TryGetRoute(
                state.SelectedRoute.Id,
                out var updated_route);
            state.SelectRoute(updated_route);
            Refresh();
        }

        void Refresh()
        {
            var route = state.SelectedRoute;
            var visible = state.Mode == PrototypeUiMode.Routes && route != null;
            gameObject.SetActive(visible);

            if (!visible)
                return;

            route_color.color = RouteColorProvider.Get(route.Id);
            route_name.text = route.DisplayName;
            status.text = string.Empty;

            foreach (var stop in stops)
                Destroy(stop.gameObject);

            stops.Clear();
            var index = 0;

            foreach (var call in world.PortCalls)
            {
                if (!call.Route.Id.Equals(route.Id))
                    continue;

                var stop = Instantiate(stop_prefab, stops_root);
                var rect = (RectTransform)stop.transform;
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(index * 148f, 0f);
                stop.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(stop.gameObject);
                stop.Bind(index, call, cargo_modal.Open);
                stops.Add(stop);
                index++;
            }
        }

        void ReverseRoute()
        {
            var route = state.SelectedRoute;
            var reversed = new GridPosition[route.Tiles.Count];

            for (var i = 0; i < route.Tiles.Count; i++)
                reversed[i] = route.Tiles[route.Tiles.Count - 1 - i];

            var result = world.Application.Execute(
                new SetRouteCommand(
                    route.Id.Value,
                    route.DisplayName,
                    reversed));
            status.text = result.Message;

            if (result.Succeeded)
                state.NotifyRoutesChanged();
        }
    }
}
