using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteOverlayView : MonoBehaviour
    {
        [SerializeField] RectTransform overlay_root;

        readonly List<RouteVisual> route_visuals = new();
        readonly List<DraftTile> draft_tiles = new();
        readonly RouteTileSelection tile_selection = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        PrototypeUiState state;
        Camera world_camera;
        Canvas canvas;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            state = ui_state;
            world_camera = Camera.main;
            canvas = GetComponentInParent<Canvas>();

            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.RoutesChanged += RebuildRoutes;

            RebuildRoutes();
            OnModeChanged(state.Mode);
        }

        public void RebuildRoutes()
        {
            ClearRoutes();

            foreach (var route in world.GameState.Routes)
                route_visuals.Add(CreateRoute(route));

            OnRouteSelected(state.SelectedRoute);
        }

        public void SetDraft(IReadOnlyList<GridPosition> tiles)
        {
            ClearDraft();

            for (var index = 0; index < tiles.Count; index++)
            {
                draft_tiles.Add(CreateDraftTile(
                    $"Draft {index}",
                    tiles[index]));
            }
        }

        public void SelectAt(GridPosition tile)
        {
            state.SelectRoute(
                tile_selection.SelectNext(world.GameState.Routes, tile));
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            state.ModeChanged -= OnModeChanged;
            state.RouteSelected -= OnRouteSelected;
            state.RoutesChanged -= RebuildRoutes;
        }

        void LateUpdate()
        {
            if (!overlay_root.gameObject.activeSelf)
                return;

            var cell_width = GetCellWidth();
            UpdateRoutes(cell_width);
            UpdateDraft(cell_width);
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            overlay_root.gameObject.SetActive(mode == PrototypeUiMode.Routes);
        }

        void OnRouteSelected(RouteDefinition route)
        {
            foreach (var visual in route_visuals)
            {
                var selected =
                    route != null && visual.Route.Id.Equals(route.Id);
                visual.Emphasis = route == null
                    ? 0.82f
                    : selected ? 1f : 0.18f;

                if (selected)
                    visual.Rect.SetAsLastSibling();
            }
        }

        RouteVisual CreateRoute(RouteDefinition route)
        {
            var route_object = new GameObject(
                $"Route {route.Id.Value}",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(RoutePathGraphic));
            var rect = (RectTransform)route_object.transform;
            rect.SetParent(overlay_root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var graphic = route_object.GetComponent<RoutePathGraphic>();
            graphic.raycastTarget = false;

            return new RouteVisual(
                rect,
                graphic,
                route,
                new RoutePathTopology(route.Tiles));
        }

        DraftTile CreateDraftTile(
            string name,
            GridPosition position)
        {
            var tile_object = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            var rect = (RectTransform)tile_object.transform;
            rect.SetParent(overlay_root, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);

            var image = tile_object.GetComponent<Image>();
            var color = PrototypeUiPalette.Gold;
            color.a = 0.78f;
            image.color = color;
            image.raycastTarget = false;

            return new DraftTile(rect, position);
        }

        float GetCellWidth()
        {
            var first = world_camera.WorldToScreenPoint(
                world_view.GridToWorldPosition(new GridPosition(0, 0)));
            var second = world_camera.WorldToScreenPoint(
                world_view.GridToWorldPosition(new GridPosition(1, 0)));
            return Vector2.Distance(first, second) / canvas.scaleFactor;
        }

        void UpdateRoutes(float cell_width)
        {
            foreach (var visual in route_visuals)
            {
                visual.Points.Clear();

                foreach (var tile in visual.Route.Tiles)
                {
                    var screen = world_camera.WorldToScreenPoint(
                        world_view.GridToWorldPosition(tile));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        overlay_root,
                        screen,
                        null,
                        out var local);
                    visual.Points.Add(local);
                }

                var color = RouteColorProvider.Get(visual.Route.Id);
                color = Color.Lerp(
                    PrototypeUiPalette.Surface,
                    color,
                    visual.Emphasis);
                visual.Graphic.SetPath(
                    visual.Points,
                    visual.Topology,
                    cell_width,
                    color);
            }
        }

        void UpdateDraft(float cell_width)
        {
            var size = Vector2.one * cell_width * 0.68f;

            foreach (var tile in draft_tiles)
            {
                var screen = world_camera.WorldToScreenPoint(
                    world_view.GridToWorldPosition(tile.Position));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    overlay_root,
                    screen,
                    null,
                    out var local);
                tile.Rect.anchoredPosition = local;
                tile.Rect.sizeDelta = size;
                tile.Rect.SetAsLastSibling();
            }
        }

        void ClearRoutes()
        {
            foreach (var visual in route_visuals)
                Destroy(visual.Rect.gameObject);

            route_visuals.Clear();
        }

        void ClearDraft()
        {
            foreach (var tile in draft_tiles)
                Destroy(tile.Rect.gameObject);

            draft_tiles.Clear();
        }

        sealed class RouteVisual
        {
            public RouteVisual(
                RectTransform rect,
                RoutePathGraphic graphic,
                RouteDefinition route,
                RoutePathTopology topology)
            {
                Rect = rect;
                Graphic = graphic;
                Route = route;
                Topology = topology;
            }

            public RectTransform Rect { get; }
            public RoutePathGraphic Graphic { get; }
            public RouteDefinition Route { get; }
            public RoutePathTopology Topology { get; }
            public List<Vector2> Points { get; } = new();
            public float Emphasis { get; set; }
        }

        sealed class DraftTile
        {
            public DraftTile(
                RectTransform rect,
                GridPosition position)
            {
                Rect = rect;
                Position = position;
            }

            public RectTransform Rect { get; }
            public GridPosition Position { get; }
        }
    }
}
