using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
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
        [SerializeField] GameObject draft_controls;
        [SerializeField] TMP_Text draft_status;
        [SerializeField] UiButtonView finish_button;
        [SerializeField] UiButtonView cancel_button;

        readonly List<RouteListRowView> rows = new();
        readonly List<GridPosition> draft_tiles = new();

        PrototypeWorld world;
        PrototypeUiState state;
        bool initialized;

        public bool IsCreating { get; private set; }

        public event Action<IReadOnlyList<GridPosition>> DraftChanged;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;

            search_field.onValueChanged.AddListener(_ => RebuildList());
            add_button.Button.onClick.AddListener(BeginCreate);
            finish_button.Button.onClick.AddListener(FinishCreate);
            cancel_button.Button.onClick.AddListener(CancelCreate);
            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.RoutesChanged += RebuildList;

            draft_controls.SetActive(false);
            OnModeChanged(state.Mode);
            RebuildList();
        }

        public void AddDraftTile(GridPosition tile)
        {
            if (!world.Map.IsNavigable(tile))
            {
                draft_status.text = "일반 수로 타일만 선택할 수 있습니다.";
                return;
            }

            if (draft_tiles.Count > 0)
            {
                var previous = draft_tiles[draft_tiles.Count - 1];
                var distance = Math.Abs(previous.X - tile.X)
                    + Math.Abs(previous.Y - tile.Y);

                if (distance != 1)
                {
                    draft_status.text = "직전에 선택한 타일과 인접해야 합니다.";
                    return;
                }
            }

            if (draft_tiles.Contains(tile))
            {
                draft_status.text = "이미 경로에 포함된 타일입니다.";
                return;
            }

            draft_tiles.Add(tile);
            draft_status.text = $"{draft_tiles.Count}개 타일 선택 / 시작점과 이어지면 완료";
            DraftChanged?.Invoke(draft_tiles);
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            state.ModeChanged -= OnModeChanged;
            state.RouteSelected -= OnRouteSelected;
            state.RoutesChanged -= RebuildList;
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            visibility.SetVisible(
                mode == PrototypeUiMode.Routes,
                !initialized);
            initialized = true;

            if (mode != PrototypeUiMode.Routes && IsCreating)
                CancelCreate();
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
            IsCreating = true;
            draft_tiles.Clear();
            draft_controls.SetActive(true);
            search_field.interactable = false;
            draft_status.text = "수로 타일을 순서대로 클릭하세요.";
            state.SelectRoute(null);
            DraftChanged?.Invoke(draft_tiles);
        }

        void FinishCreate()
        {
            var ordinal = world.GameState.Routes.Count + 1;
            var route_id = new DefinitionId($"player_route_{ordinal}");

            while (world.GameState.TryGetRoute(route_id, out _))
            {
                ordinal++;
                route_id = new DefinitionId($"player_route_{ordinal}");
            }

            var result = world.Application.Execute(
                new SetRouteCommand(
                    route_id.Value,
                    $"신규 호선 {ordinal}",
                    draft_tiles.ToArray()));

            if (!result.Succeeded)
            {
                draft_status.text = result.Message;
                return;
            }

            IsCreating = false;
            draft_controls.SetActive(false);
            search_field.interactable = true;
            DraftChanged?.Invoke(Array.Empty<GridPosition>());
            state.NotifyRoutesChanged();

            world.GameState.TryGetRoute(route_id, out var route);
            state.SelectRoute(route);
        }

        void CancelCreate()
        {
            IsCreating = false;
            draft_tiles.Clear();
            draft_controls.SetActive(false);
            search_field.interactable = true;
            DraftChanged?.Invoke(draft_tiles);
        }
    }
}
