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
        public const float RouteAlpha = 1f;
        public const float IdleRouteBrightness = 0.75f;
        public const float UnselectedRouteBrightness = 0.45f;
        public const int RouteSortingOrder =
            PrototypeWorldView.VesselOutlineSortingOrder - 1;

        static readonly int TintProperty = Shader.PropertyToID("_Color");

        [SerializeField] RectTransform overlay_root;

        readonly List<RouteVisual> route_visuals = new();
        readonly List<DraftTile> draft_tiles = new();
        readonly RouteTileSelection tile_selection = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        PrototypeUiState state;
        Camera world_camera;
        Canvas canvas;
        Transform route_world_root;
        Material route_material;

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
            route_world_root = new GameObject("Route Paths").transform;
            route_world_root.SetParent(world_view.transform, false);
            route_material = new Material(Shader.Find("Sprites/Default"))
            {
                name = "Route Path Material",
                hideFlags = HideFlags.HideAndDontSave
            };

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
            if (state != null)
            {
                state.ModeChanged -= OnModeChanged;
                state.RouteSelected -= OnRouteSelected;
                state.RoutesChanged -= RebuildRoutes;
            }

            ClearRoutes();
            ClearDraft();

            if (route_world_root != null)
                Destroy(route_world_root.gameObject);

            if (route_material != null)
                Destroy(route_material);
        }

        void LateUpdate()
        {
            if (!overlay_root.gameObject.activeSelf)
                return;

            UpdateDraft(GetCellWidth());
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            var route_mode = mode == PrototypeUiMode.Routes;
            overlay_root.gameObject.SetActive(route_mode);
            route_world_root.gameObject.SetActive(route_mode);
        }

        void OnRouteSelected(RouteDefinition route)
        {
            foreach (var visual in route_visuals)
            {
                var brightness = route == null
                    ? IdleRouteBrightness
                    : visual.Route.Id.Equals(route.Id)
                        ? 1f
                        : UnselectedRouteBrightness;
                visual.SetBrightness(brightness);
            }
        }

        RouteVisual CreateRoute(RouteDefinition route)
        {
            var route_object = new GameObject(
                $"Route {route.Id.Value}",
                typeof(MeshFilter),
                typeof(MeshRenderer));
            route_object.transform.SetParent(route_world_root, false);

            var points = new List<Vector3>();

            foreach (var tile in route.Tiles)
                points.Add(world_view.GridToWorldPosition(tile));

            var topology = new RoutePathTopology(route.Tiles);
            var color = RouteColorProvider.Get(route.Id);
            color.a = RouteAlpha;
            var mesh = RoutePathMeshBuilder.Build(
                points,
                topology,
                world_view.CellSize,
                color);
            mesh.name = $"Route Path {route.Id.Value}";

            route_object.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = route_object.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = route_material;
            renderer.sortingOrder = RouteSortingOrder;

            return new RouteVisual(route_object, mesh, renderer, route);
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
            {
                Destroy(visual.Mesh);
                Destroy(visual.GameObject);
            }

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
            readonly MaterialPropertyBlock properties = new();

            public RouteVisual(
                GameObject game_object,
                Mesh mesh,
                MeshRenderer renderer,
                RouteDefinition route)
            {
                GameObject = game_object;
                Mesh = mesh;
                Renderer = renderer;
                Route = route;
            }

            public GameObject GameObject { get; }
            public Mesh Mesh { get; }
            public MeshRenderer Renderer { get; }
            public RouteDefinition Route { get; }

            public void SetBrightness(float brightness)
            {
                properties.Clear();
                properties.SetColor(
                    TintProperty,
                    new Color(
                        brightness,
                        brightness,
                        brightness,
                        1f));
                Renderer.SetPropertyBlock(properties);
            }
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
