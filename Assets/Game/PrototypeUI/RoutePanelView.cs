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
    public sealed class RoutePanelView : MonoBehaviour
    {
        [SerializeField] TMP_InputField search_field;
        [SerializeField] RectTransform route_list_root;
        [SerializeField] RouteListRowView route_row_prefab;
        [SerializeField] UiButtonView add_button;
        [SerializeField] RouteNameModalView name_modal;
        [SerializeField] RouteDraftPanelView draft_panel;
        [SerializeField] GameObject selected_actions;
        [SerializeField] Image selected_route_color;
        [SerializeField] TMP_Text selected_route_name;
        [SerializeField] TMP_Text selected_route_status;
        [SerializeField] UiButtonView reset_route_button;
        [SerializeField] UiButtonView add_vessel_button;
        [SerializeField] UiButtonView delete_route_button;

        readonly List<RouteListRowView> rows = new();

        PrototypeWorld world;
        PrototypeUiState state;
        RouteDraftSession draft;
        DefinitionId draft_route_id;
        string draft_route_name;
        bool creation_flow_active;
        DraftPurpose draft_purpose;
        RouteIdSequence route_id_sequence;

        public bool IsCreating { get; private set; }
        public bool IsEditing => creation_flow_active;
        public RectTransform AddRouteButtonRect =>
            (RectTransform)add_button.transform;
        public RectTransform AddVesselButtonRect =>
            (RectTransform)add_vessel_button.transform;
        public RectTransform DraftPanelRect =>
            (RectTransform)draft_panel.transform;

        public event Action<RouteDefinition> AddVesselRequested;
        public event Action<RouteDefinition> ResetRouteRequested;
        public event Action CreationStarted;
        public event Action CreationEnded;
        public event Action<DefinitionId> DraftStarted;
        public event Action<
            IReadOnlyList<GridPosition>,
            IReadOnlyList<PortState>,
            bool> DraftChanged;
        public event Action<GridPosition, string> DraftError;
        public event Action DraftEnded;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            EnsureSearchIcon();
            route_id_sequence = new RouteIdSequence(
                world.GameState.Routes.Count + 1);

            search_field.onValueChanged.AddListener(_ => RebuildList());
            add_button.Button.onClick.AddListener(BeginCreate);
            reset_route_button.Button.onClick.AddListener(RequestResetRoute);
            add_vessel_button.Button.onClick.AddListener(RequestAddVessel);
            delete_route_button.Button.onClick.AddListener(DeleteRoute);
            name_modal.Initialize();
            draft_panel.Initialize();
            name_modal.Confirmed += StartDraft;
            name_modal.Canceled += CancelCreate;
            draft_panel.CreateRequested += FinishCreate;
            draft_panel.CancelRequested += CancelCreate;
            state.ModeChanged += OnModeChanged;
            state.EditTabChanged += OnEditTabChanged;
            state.RouteSelected += OnRouteSelected;
            state.RoutesChanged += RebuildList;
            state.VesselsChanged += RebuildList;

            RebuildList();
        }

        public void SetStatus(string message)
        {
            selected_route_status.text = message;
        }

        public bool AddDraftTile(GridPosition tile)
        {
            if (!draft.TryAdd(tile, out var error))
            {
                DraftError?.Invoke(
                    draft.Tiles.Count > 0
                        ? draft.Tiles[draft.Tiles.Count - 1]
                        : tile,
                    error);
                return false;
            }

            UpdateDraftProgress();
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
            return true;
        }

        public void BeginReset(RouteDefinition route)
        {
            if (creation_flow_active || route == null)
                return;

            draft_purpose = DraftPurpose.Reset;
            draft_route_id = route.Id;
            draft_route_name = route.DisplayName;
            BeginDraftFlow(false);
            StartDraftSession();
        }

        public void UndoDraftTile()
        {
            if (!IsCreating || !draft.Undo())
                return;

            UpdateDraftProgress();
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
        }

        public void CancelEditing()
        {
            if (creation_flow_active)
                CancelCreate();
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
            state.EditTabChanged -= OnEditTabChanged;
            state.RouteSelected -= OnRouteSelected;
            state.RoutesChanged -= RebuildList;
            state.VesselsChanged -= RebuildList;
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            if (mode == PrototypeUiMode.Edit
                && state.EditTab == PrototypeEditTab.Routes)
            {
                ClearSearch();
            }

            if (mode != PrototypeUiMode.Edit
                && creation_flow_active)
            {
                CancelCreate();
            }
        }

        void OnEditTabChanged(PrototypeEditTab tab)
        {
            if (tab == PrototypeEditTab.Routes
                && state.Mode == PrototypeUiMode.Edit)
            {
                ClearSearch();
            }

            if (tab != PrototypeEditTab.Routes
                && creation_flow_active)
            {
                CancelCreate();
            }
        }

        void OnRouteSelected(RouteDefinition route)
        {
            RebuildList();
        }

        void ClearSearch()
        {
            search_field.SetTextWithoutNotify(string.Empty);
            RebuildList();
        }

        void EnsureSearchIcon()
        {
            var icon = search_field.transform.Find("Search Icon");

            if (icon == null)
            {
                var icon_object = new GameObject(
                    "Search Icon",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(SearchIconGraphic));
                icon = icon_object.transform;
                icon.SetParent(search_field.transform, false);
            }

            var icon_rect = (RectTransform)icon;
            icon_rect.anchorMin = new Vector2(0f, 0.5f);
            icon_rect.anchorMax = new Vector2(0f, 0.5f);
            icon_rect.pivot = new Vector2(0.5f, 0.5f);
            icon_rect.anchoredPosition = new Vector2(18f, 0f);
            icon_rect.sizeDelta = new Vector2(18f, 18f);
            var graphic = icon.GetComponent<SearchIconGraphic>();
            graphic.color = PrototypeUiPalette.MutedInk;
            graphic.raycastTarget = false;
            search_field.textViewport.offsetMin = new Vector2(
                36f,
                search_field.textViewport.offsetMin.y);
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

            RefreshSelectedActions();
        }

        void RefreshSelectedActions()
        {
            var route = state.SelectedRoute;
            selected_actions.SetActive(route != null);

            if (route == null)
                return;

            selected_route_color.color = RouteColorProvider.Get(route.Id);
            selected_route_name.text = route.DisplayName;
            selected_route_status.text =
                $"선박 {CountVessels(route)}척 / 항구 {CountPorts(route)}곳";
            add_vessel_button.Button.interactable =
                world.GameState.VesselPurchases.Count > 0;
            add_vessel_button.SetLabel(
                add_vessel_button.Button.interactable
                    ? "선박 추가"
                    : "추가 불가");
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
            selected_route_status.text = result.Message;

            if (!result.Succeeded)
                return;

            state.SelectRoute(null);
            state.NotifyRoutesChanged();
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

            draft_purpose = DraftPurpose.Create;
            BeginDraftFlow(true);
            name_modal.Open(search_field.text.Trim());
        }

        void StartDraft(string route_name)
        {
            draft_route_id = FindAvailableRouteId();
            draft_route_name = route_name;
            StartDraftSession();
        }

        void BeginDraftFlow(bool clear_selection)
        {
            creation_flow_active = true;

            if (clear_selection)
                state.SelectRoute(null);

            CreationStarted?.Invoke();
        }

        void StartDraftSession()
        {
            draft = new RouteDraftSession(
                world.Map,
                world.GameState.Ports,
                world.GameState.Progression.MaximumRouteLength);
            IsCreating = true;

            name_modal.Close();

            if (draft_purpose == DraftPurpose.Reset)
                draft_panel.ShowReset(draft.MaximumRouteLength);
            else
                draft_panel.ShowCreate(draft.MaximumRouteLength);

            DraftStarted?.Invoke(draft_route_id);
            DraftChanged?.Invoke(
                draft.Tiles,
                draft.EncounteredPorts,
                draft.IsClosed);
        }

        void UpdateDraftProgress()
        {
            draft_panel.SetProgress(
                draft.TravelLength,
                draft.MaximumRouteLength,
                draft.IsClosed);
        }

        void FinishCreate()
        {
            if (!draft.TryValidateCompletion(out var completion_error))
            {
                DraftError?.Invoke(
                    draft.Tiles.Count > 0
                        ? draft.Tiles[draft.Tiles.Count - 1]
                        : default,
                    completion_error);
                return;
            }

            var port_ids = new string[draft.EncounteredPorts.Count];

            for (var index = 0; index < port_ids.Length; index++)
                port_ids[index] = draft.EncounteredPorts[index].InstanceId;

            var result = draft_purpose == DraftPurpose.Reset
                ? world.Application.Execute(
                    new ResetRouteCommand(
                        draft_route_id.Value,
                        draft_route_name,
                        draft.Tiles,
                        port_ids))
                : world.Application.Execute(
                    new CreateRouteCommand(
                        draft_route_id.Value,
                        draft_route_name,
                        draft.Tiles,
                        port_ids));

            if (!result.Succeeded)
            {
                DraftError?.Invoke(
                    draft.Tiles.Count > 0
                        ? draft.Tiles[draft.Tiles.Count - 1]
                        : default,
                    result.Message);
                return;
            }

            var completed_route_id = draft_route_id;
            EndCreate();
            state.NotifyRoutesChanged();

            world.GameState.TryGetRoute(completed_route_id, out var route);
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
            creation_flow_active = false;
            CreationEnded?.Invoke();
        }

        DefinitionId FindAvailableRouteId()
        {
            return route_id_sequence.Next(world.GameState);
        }

        enum DraftPurpose
        {
            Create,
            Reset
        }
    }
}
