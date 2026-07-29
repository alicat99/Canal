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

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePanelView : MonoBehaviour
    {
        [SerializeField] TMP_InputField search_field;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform route_list_root;
        [SerializeField] RouteListRowView route_row_prefab;
        [SerializeField] UiButtonView add_button;
        [SerializeField] ModeRailView mode_rail;
        [SerializeField] RouteNameModalView name_modal;
        [SerializeField] RouteDraftPanelView draft_panel;

        readonly List<RouteListRowView> rows = new();

        PrototypeWorld world;
        PrototypeUiState state;
        RouteDraftSession draft;
        DefinitionId draft_route_id;
        string draft_route_name;
        bool initialized;
        bool creation_flow_active;

        public bool IsCreating { get; private set; }

        public event Action CreationStarted;
        public event Action CreationEnded;
        public event Action<DefinitionId> DraftStarted;
        public event Action<
            IReadOnlyList<GridPosition>,
            IReadOnlyList<PortState>,
            bool> DraftChanged;
        public event Action DraftEnded;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;

            search_field.onValueChanged.AddListener(_ => RebuildList());
            add_button.Button.onClick.AddListener(BeginCreate);
            name_modal.Initialize();
            draft_panel.Initialize();
            name_modal.Confirmed += StartDraft;
            name_modal.Canceled += CancelCreate;
            draft_panel.CreateRequested += FinishCreate;
            draft_panel.CancelRequested += CancelCreate;
            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.RoutesChanged += RebuildList;
            state.VesselsChanged += RebuildList;

            OnModeChanged(state.Mode);
            RebuildList();
        }

        public void AddDraftTile(GridPosition tile)
        {
            if (!draft.TryAdd(tile, out var error))
            {
                draft_panel.SetError(error);
                return;
            }

            draft_panel.SetProgress(draft.Tiles.Count);
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
        }

        public void UndoDraftTile()
        {
            if (!IsCreating || !draft.Undo())
                return;

            draft_panel.SetProgress(draft.Tiles.Count);
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            name_modal.Confirmed -= StartDraft;
            name_modal.Canceled -= CancelCreate;
            draft_panel.CreateRequested -= FinishCreate;
            draft_panel.CancelRequested -= CancelCreate;
            state.ModeChanged -= OnModeChanged;
            state.RouteSelected -= OnRouteSelected;
            state.RoutesChanged -= RebuildList;
            state.VesselsChanged -= RebuildList;
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            visibility.SetVisible(
                mode == PrototypeUiMode.Routes,
                !initialized);
            initialized = true;

            if (mode != PrototypeUiMode.Routes
                && creation_flow_active)
            {
                CancelCreate();
            }
        }

        void OnRouteSelected(RouteDefinition route)
        {
            RebuildList();
        }

        void RebuildList()
        {
            foreach (var row in rows)
                Destroy(row.gameObject);

            rows.Clear();
            var search = search_field.text.Trim();
            var index = 0;

            foreach (var route in world.GameState.Routes)
            {
                if (search.Length > 0
                    && route.DisplayName.IndexOf(
                        search,
                        StringComparison.CurrentCultureIgnoreCase) < 0)
                {
                    continue;
                }

                var row = Instantiate(route_row_prefab, route_list_root);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -index * 58f);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                row.Bind(
                    route,
                    RouteColorProvider.Get(route.Id),
                    CountVessels(route),
                    CountPorts(route),
                    state.SelectedRoute != null
                        && state.SelectedRoute.Id.Equals(route.Id),
                    state.SelectRoute);
                rows.Add(row);
                index++;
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

        void BeginCreate()
        {
            if (creation_flow_active)
                return;

            creation_flow_active = true;
            state.SelectRoute(null);
            visibility.SetVisible(false);
            mode_rail.SetVisible(false);
            CreationStarted?.Invoke();
            name_modal.Open();
        }

        void StartDraft(string route_name)
        {
            draft_route_id = FindAvailableRouteId();
            draft_route_name = route_name;
            draft = new RouteDraftSession(
                world.Map,
                world.GameState.Ports);
            IsCreating = true;

            name_modal.Close();
            draft_panel.Show();
            DraftStarted?.Invoke(draft_route_id);
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
        }

        void FinishCreate()
        {
            var port_ids = new string[draft.EncounteredPorts.Count];

            for (var index = 0; index < port_ids.Length; index++)
                port_ids[index] = draft.EncounteredPorts[index].InstanceId;

            var result = world.Application.Execute(
                new CreateRouteCommand(
                    draft_route_id.Value,
                    draft_route_name,
                    draft.Tiles,
                    port_ids));

            if (!result.Succeeded)
            {
                draft_panel.SetError(result.Message);
                return;
            }

            var created_route_id = draft_route_id;
            EndCreate();
            state.NotifyRoutesChanged();

            world.GameState.TryGetRoute(created_route_id, out var route);
            state.SelectRoute(route);
        }

        void CancelCreate()
        {
            EndCreate();
        }

        void EndCreate()
        {
            if (!creation_flow_active)
                return;

            name_modal.Close();
            draft_panel.Hide();
            IsCreating = false;
            draft = null;
            DraftChanged?.Invoke(
                Array.Empty<GridPosition>(),
                Array.Empty<PortState>(),
                false);
            DraftEnded?.Invoke();
            mode_rail.SetVisible(true);
            visibility.SetVisible(state.Mode == PrototypeUiMode.Routes);
            creation_flow_active = false;
            CreationEnded?.Invoke();
        }

        DefinitionId FindAvailableRouteId()
        {
            var ordinal = world.GameState.Routes.Count + 1;
            var route_id = new DefinitionId($"player_route_{ordinal}");

            while (world.GameState.TryGetRoute(route_id, out _))
            {
                ordinal++;
                route_id = new DefinitionId($"player_route_{ordinal}");
            }

            return route_id;
        }
    }
}
