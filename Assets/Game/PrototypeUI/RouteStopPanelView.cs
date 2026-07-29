using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteStopPanelView : MonoBehaviour
    {
        [SerializeField] Image route_color;
        [SerializeField] Image flow_line;
        [SerializeField] TMP_Text route_name;
        [SerializeField] TMP_Text status;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform stops_root;
        [SerializeField] PortStopButtonView stop_prefab;
        [SerializeField] UiButtonView reverse_button;
        [SerializeField] UiButtonView reset_route_button;
        [SerializeField] UiButtonView add_vessel_button;
        [SerializeField] UiButtonView delete_route_button;
        [SerializeField] CargoRuleModalView cargo_modal;

        readonly List<PortStopButtonView> stops = new();

        PrototypeWorld world;
        PrototypeUiState state;
        bool initialized;
        bool draft_active;

        public event Action<RouteDefinition> AddVesselRequested;
        public event Action<RouteDefinition> ResetRouteRequested;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            reverse_button.Button.onClick.AddListener(ReverseRoute);
            reset_route_button.Button.onClick.AddListener(RequestResetRoute);
            add_vessel_button.Button.onClick.AddListener(RequestAddVessel);
            delete_route_button.Button.onClick.AddListener(DeleteRoute);
            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.CargoRulesChanged += Refresh;
            state.RoutesChanged += RefreshSelectedRoute;
            state.VesselsChanged += Refresh;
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
            state.VesselsChanged -= Refresh;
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
            var visible = state.Mode == PrototypeUiMode.Routes
                && route != null
                && !draft_active;
            visibility.SetVisible(visible, !initialized);
            initialized = true;

            if (!visible)
                return;

            route_color.color = RouteColorProvider.Get(route.Id);
            flow_line.color = RouteColorProvider.Get(route.Id);
            route_name.text = route.DisplayName;
            RefreshVesselButton();

            foreach (var stop in stops)
                Destroy(stop.gameObject);

            stops.Clear();
            var index = 0;

            foreach (var call in world.PortCalls)
            {
                if (!call.Route.Id.Equals(route.Id))
                    continue;

                var stop = Instantiate(stop_prefab, stops_root);
                stop.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(stop.gameObject);
                stop.Bind(
                    index,
                    call,
                    RouteColorProvider.Get(route.Id),
                    cargo_modal.Open);
                stops.Add(stop);
                index++;
            }

            status.text = $"선박 {CountVessels(route)}척 / 항구 {stops.Count}곳";
            PositionStops();
        }

        public void SetStatus(string message)
        {
            status.text = message;
        }

        public void SetDraftActive(bool active)
        {
            draft_active = active;
            Refresh();
        }

        void PositionStops()
        {
            const float CardWidth = 136f;
            const float Gap = 18f;
            var total_width =
                stops.Count * CardWidth + Mathf.Max(0, stops.Count - 1) * Gap;
            var first_x = (stops_root.rect.width - total_width) * 0.5f;

            for (var i = 0; i < stops.Count; i++)
            {
                var rect = (RectTransform)stops[i].transform;
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition =
                    new Vector2(first_x + i * (CardWidth + Gap), 0f);
            }
        }

        int CountVessels(RouteDefinition route)
        {
            var count = 0;

            foreach (var vessel in world.Vessels)
            {
                if (vessel.Route.Id.Equals(route.Id))
                    count++;
            }

            return count;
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

        void RequestAddVessel()
        {
            AddVesselRequested?.Invoke(state.SelectedRoute);
        }

        void RequestResetRoute()
        {
            ResetRouteRequested?.Invoke(state.SelectedRoute);
        }

        void DeleteRoute()
        {
            var route = state.SelectedRoute;
            var result = world.Application.Execute(
                new DeleteRouteCommand(route.Id.Value));
            status.text = result.Message;

            if (!result.Succeeded)
                return;

            state.SelectRoute(null);
            state.NotifyRoutesChanged();
        }

        void RefreshVesselButton()
        {
            var purchase = world.GameState.VesselPurchase;

            if (purchase == null)
            {
                add_vessel_button.SetLabel("추가 불가");
                add_vessel_button.Button.interactable = false;
                return;
            }

            var cost = purchase.GetCost(
                world.GameState.PurchasedVesselCount);
            var label = "선박 추가";

            if (cost.Count > 0)
            {
                label += "\n";

                for (var index = 0; index < cost.Count; index++)
                {
                    if (index > 0)
                        label += " · ";

                    label += $"{GetItemName(cost[index].ItemId)} {cost[index].Amount}";
                }
            }

            add_vessel_button.SetLabel(label);
            add_vessel_button.Button.interactable = true;
        }

        string GetItemName(DefinitionId item_id)
        {
            foreach (var item in world.Items)
            {
                if (item.Id.Equals(item_id))
                    return item.DisplayName;
            }

            return item_id.Value;
        }
    }
}
