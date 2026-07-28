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

        readonly List<OverlayTile> route_tiles = new();
        readonly List<OverlayTile> draft_tiles = new();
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
            Clear(route_tiles);

            var route_positions = new Dictionary<GridPosition, List<RouteDefinition>>();

            foreach (var route in world.GameState.Routes)
            {
                var unique_tiles = new HashSet<GridPosition>(route.Tiles);

                foreach (var tile in unique_tiles)
                {
                    if (!route_positions.TryGetValue(tile, out var routes))
                    {
                        routes = new List<RouteDefinition>();
                        route_positions.Add(tile, routes);
                    }

                    routes.Add(route);
                }
            }

            foreach (var pair in route_positions)
            {
                pair.Value.Sort((left, right) =>
                    string.CompareOrdinal(left.Id.Value, right.Id.Value));

                for (var i = 0; i < pair.Value.Count; i++)
                {
                    var route = pair.Value[i];
                    route_tiles.Add(CreateTile(
                        $"Route {route.Id.Value} {pair.Key.X},{pair.Key.Y}",
                        pair.Key,
                        RouteColorProvider.Get(route.Id),
                        i,
                        pair.Value.Count,
                        route));
                }
            }

            OnRouteSelected(state.SelectedRoute);
        }

        public void SetDraft(IReadOnlyList<GridPosition> tiles)
        {
            Clear(draft_tiles);

            for (var i = 0; i < tiles.Count; i++)
            {
                draft_tiles.Add(CreateTile(
                    $"Draft {i}",
                    tiles[i],
                    PrototypeUiPalette.Gold,
                    0,
                    1,
                    null));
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

            UpdatePositions(route_tiles);
            UpdatePositions(draft_tiles);
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            overlay_root.gameObject.SetActive(mode == PrototypeUiMode.Routes);
        }

        void OnRouteSelected(RouteDefinition route)
        {
            foreach (var tile in route_tiles)
            {
                var selected = route != null && tile.Route.Id.Equals(route.Id);
                var color = tile.Image.color;
                color.a = route == null || selected ? 0.78f : 0.32f;
                tile.Image.color = color;
            }
        }

        OverlayTile CreateTile(
            string name,
            GridPosition position,
            Color color,
            int lane_index,
            int lane_count,
            RouteDefinition route)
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
            color.a = 0.78f;
            image.color = color;
            image.raycastTarget = false;

            return new OverlayTile(
                rect,
                image,
                position,
                lane_index,
                lane_count,
                route);
        }

        void UpdatePositions(IReadOnlyList<OverlayTile> tiles)
        {
            var scale = canvas.scaleFactor;
            var cell_pixels = Vector2.Distance(
                world_camera.WorldToScreenPoint(
                    world_view.GridToWorldPosition(new GridPosition(0, 0))),
                world_camera.WorldToScreenPoint(
                    world_view.GridToWorldPosition(new GridPosition(1, 0))));
            var lane_width = cell_pixels * 0.68f / scale;
            var height = cell_pixels * 0.68f / scale;

            foreach (var tile in tiles)
            {
                var screen = world_camera.WorldToScreenPoint(
                    world_view.GridToWorldPosition(tile.Position));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    overlay_root,
                    screen,
                    null,
                    out var local);
                var offset =
                    (tile.LaneIndex - (tile.LaneCount - 1) * 0.5f) * lane_width;
                tile.Rect.anchoredPosition = local + new Vector2(offset, 0f);
                tile.Rect.sizeDelta = new Vector2(lane_width, height);
            }
        }

        static void Clear(List<OverlayTile> tiles)
        {
            foreach (var tile in tiles)
                Destroy(tile.Rect.gameObject);

            tiles.Clear();
        }

        sealed class OverlayTile
        {
            public OverlayTile(
                RectTransform rect,
                Image image,
                GridPosition position,
                int lane_index,
                int lane_count,
                RouteDefinition route)
            {
                Rect = rect;
                Image = image;
                Position = position;
                LaneIndex = lane_index;
                LaneCount = lane_count;
                Route = route;
            }

            public RectTransform Rect { get; }
            public Image Image { get; }
            public GridPosition Position { get; }
            public int LaneIndex { get; }
            public int LaneCount { get; }
            public RouteDefinition Route { get; }
        }
    }
}
