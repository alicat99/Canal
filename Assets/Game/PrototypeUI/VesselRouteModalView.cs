using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselRouteModalView : MonoBehaviour
    {
        const float RowHeight = 58f;

        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text status;
        [SerializeField] RectTransform route_list_root;
        [SerializeField] RouteListRowView route_row_prefab;
        [SerializeField] UiButtonView close_button;

        readonly List<RouteListRowView> rows = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        PrototypeUiState state;
        VesselState vessel;
        bool initialized;

        public bool IsVisible => visibility.IsVisible;

        public event Action<VesselState> VesselAssigned;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            state = ui_state;
            close_button.Button.onClick.AddListener(Close);
            visibility.SetVisible(false, true);
            initialized = true;
        }

        public void Open(VesselState selected_vessel)
        {
            vessel = selected_vessel;
            title.text = $"{vessel.InstanceId} 호선 변경";
            status.text = vessel.HasRoute
                ? $"현재 호선: {vessel.Route.DisplayName}"
                : "현재 호선: 무소속";
            Rebuild();
            visibility.SetVisible(true, !initialized);
            initialized = true;
        }

        public void Close()
        {
            visibility.SetVisible(false);
            vessel = null;
        }

        void Rebuild()
        {
            foreach (var row in rows)
                Destroy(row.gameObject);

            rows.Clear();
            var index = 0;

            foreach (var route in world.Routes)
            {
                var row = Instantiate(route_row_prefab, route_list_root);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(
                    0f,
                    -index * RowHeight);
                rect.sizeDelta = new Vector2(0f, 52f);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                row.Bind(
                    route,
                    RouteColorProvider.Get(route.Id),
                    CountVessels(route),
                    CountPorts(route),
                    vessel.HasRoute
                        && vessel.Route.Id.Equals(route.Id),
                    Assign);
                rows.Add(row);
                index++;
            }

            route_list_root.sizeDelta = new Vector2(
                route_list_root.sizeDelta.x,
                index * RowHeight);
        }

        void Assign(RouteDefinition route)
        {
            var result = world.Application.Execute(
                new AssignVesselCommand(
                    vessel.InstanceId,
                    route.Id.Value));
            status.text = result.Message;

            if (!result.Succeeded)
                return;

            world_view.RefreshVessels();
            state.NotifyVesselsChanged();
            var assigned_vessel = vessel;
            Close();
            VesselAssigned?.Invoke(assigned_vessel);
        }

        int CountVessels(RouteDefinition route)
        {
            var count = 0;

            foreach (var candidate in world.Vessels)
            {
                if (candidate.HasRoute
                    && candidate.Route.Id.Equals(route.Id))
                    count++;
            }

            return count;
        }

        int CountPorts(RouteDefinition route)
        {
            var count = 0;

            foreach (var call in world.PortCalls)
            {
                if (call.Route.Id.Equals(route.Id))
                    count++;
            }

            return count;
        }
    }
}
