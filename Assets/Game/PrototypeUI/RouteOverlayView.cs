using System.Collections;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteOverlayView : MonoBehaviour
    {
        public const float RouteAlpha = 1f;
        public const float IdleRouteBrightness = 0.75f;
        public const float UnselectedRouteBrightness = 0.45f;
        public const int CreationGridSortingOrder = 50;
        public const int RouteSortingOrder = 100;
        public const int SelectedRouteSortingOrder = 1000;
        public const int DraftRouteSortingOrder = 1001;
        public const int PortMarkerSortingOrder = 31000;
        public const float PortMarkerAnimationDuration = 0.24f;
        public const float DraftPathAnimationDuration = 0.2f;

        static readonly int TintProperty = Shader.PropertyToID("_Color");

        [SerializeField] RectTransform overlay_root;
        [SerializeField] RouteDraftBubbleView draft_bubble_prefab;

        readonly List<RouteVisual> route_visuals = new();
        readonly List<RouteDefinition> route_selection_order = new();
        readonly List<GridPosition> draft_tiles = new();
        readonly Queue<DraftUpdate> draft_updates = new();
        readonly List<Transform> port_markers = new();
        readonly Dictionary<string, DraftPortMarker> draft_port_markers = new();
        readonly Dictionary<DefinitionId, int> route_sort_ordinals = new();
        readonly RouteTileSelection tile_selection = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        PrototypeUiState state;
        Camera world_camera;
        Transform route_world_root;
        Transform draft_world_root;
        GameObject creation_grid_object;
        Material route_material;
        Mesh creation_grid_mesh;
        Mesh port_marker_mesh;
        Mesh draft_path_mesh;
        Mesh draft_port_marker_mesh;
        MeshFilter draft_path_filter;
        Coroutine port_marker_animation;
        Coroutine draft_path_animation;
        bool draft_animation_running;
        DefinitionId draft_route_id;
        Color draft_color;
        RouteDraftBubbleView draft_start_bubble;
        RouteDraftBubbleView draft_length_bubble;
        Vector3 draft_length_bubble_world_position;
        bool has_draft_length_bubble_position;
        bool draft_length_bubble_is_error;
        bool has_draft;
        bool draft_closed;
        DraftError pending_draft_error;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            state = ui_state;
            world_camera = Camera.main;
            route_world_root = new GameObject("Route Paths").transform;
            route_world_root.SetParent(world_view.transform, false);
            route_material = new Material(Shader.Find("Sprites/Default"))
            {
                name = "Route Path Material",
                hideFlags = HideFlags.HideAndDontSave
            };
            BuildCreationGrid();

            state.ModeChanged += OnModeChanged;
            state.RouteSelected += OnRouteSelected;
            state.RoutesChanged += RebuildRoutes;

            RebuildRoutes();
            OnModeChanged(state.Mode);
        }

        public void RebuildRoutes()
        {
            ClearPortMarkers();
            ClearRoutes();
            route_selection_order.Clear();

            foreach (var route in world.GameState.Routes)
            {
                if (!route_sort_ordinals.TryGetValue(
                        route.Id,
                        out var sort_ordinal))
                {
                    sort_ordinal = route_sort_ordinals.Count;
                    route_sort_ordinals.Add(route.Id, sort_ordinal);
                }

                route_visuals.Add(CreateRoute(route, sort_ordinal));
                route_selection_order.Add(route);
            }

            route_selection_order.Sort((left, right) =>
                route_sort_ordinals[right.Id].CompareTo(
                    route_sort_ordinals[left.Id]));
            tile_selection.Reset();
            OnRouteSelected(state.SelectedRoute);
        }

        public void BeginDraft(DefinitionId route_id)
        {
            EndDraft();
            draft_route_id = route_id;
            draft_color = RouteColorProvider.Get(route_id);
            draft_color.a = RouteAlpha;
            has_draft = true;

            draft_world_root = new GameObject(
                $"Route Draft {route_id.Value}").transform;
            draft_world_root.SetParent(route_world_root, false);

            var path_object = new GameObject(
                "Draft Path",
                typeof(MeshFilter),
                typeof(MeshRenderer));
            path_object.transform.SetParent(draft_world_root, false);
            draft_path_filter = path_object.GetComponent<MeshFilter>();
            var renderer = path_object.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = route_material;
            renderer.sortingOrder = DraftRouteSortingOrder;

            draft_port_marker_mesh = RoutePortMarkerMeshBuilder.Build(
                world_view.CellSize,
                draft_color);
            draft_port_marker_mesh.name =
                $"Draft Port Markers {route_id.Value}";
            draft_start_bubble = Instantiate(
                draft_bubble_prefab,
                overlay_root);
            draft_start_bubble.name = "Draft Start Bubble";
            draft_start_bubble.Hide();
            draft_length_bubble = Instantiate(
                draft_bubble_prefab,
                overlay_root);
            draft_length_bubble.name = "Draft Length Bubble";
            draft_length_bubble.Hide();
            OnRouteSelected(state.SelectedRoute);
        }

        public void SetDraft(
            IReadOnlyList<GridPosition> tiles,
            IReadOnlyList<PortState> ports,
            bool closed)
        {
            if (!has_draft)
                return;

            pending_draft_error = null;
            HideOverlappingDraftLengthBubble(tiles, closed);
            draft_updates.Enqueue(new DraftUpdate(tiles, ports, closed));

            if (!draft_animation_running)
            {
                draft_animation_running = true;
                draft_path_animation = StartCoroutine(AnimateDraftUpdates());
            }
        }

        void HideOverlappingDraftLengthBubble(
            IReadOnlyList<GridPosition> tiles,
            bool closed)
        {
            if (tiles.Count > 1 && !closed)
                return;

            draft_length_bubble_is_error = false;
            draft_length_bubble.Hide();
            has_draft_length_bubble_position = false;

            if (tiles.Count == 0)
                draft_start_bubble.Hide();
            else
                draft_start_bubble.Show("시작", false);
        }

        IEnumerator AnimateDraftUpdates()
        {
            while (draft_updates.Count > 0)
                yield return ApplyDraftUpdate(draft_updates.Dequeue());

            draft_animation_running = false;
            draft_path_animation = null;

            if (pending_draft_error != null)
                ApplyDraftError(pending_draft_error);
        }

        IEnumerator ApplyDraftUpdate(DraftUpdate update)
        {
            var previous_tiles = new List<GridPosition>(draft_tiles);
            var previous_closed = draft_closed;
            draft_tiles.Clear();
            draft_tiles.AddRange(update.Tiles);
            draft_closed = update.Closed;
            SyncDraftPortMarkers(update.Ports);
            var added = IsAddedStep(previous_tiles, draft_tiles);
            var undone = IsUndoneStep(previous_tiles, draft_tiles);
            var closing = IsClosingStep(
                previous_tiles,
                previous_closed,
                draft_tiles,
                draft_closed);
            var reopening = IsReopeningStep(
                previous_tiles,
                previous_closed,
                draft_tiles,
                draft_closed);
            RefreshDraftBubbles(
                !added && !undone && !closing && !reopening);

            if (added)
                yield return AnimateDraftAddition(previous_tiles);
            else if (undone)
                yield return AnimateDraftUndo(previous_tiles);
            else if (closing || reopening)
                yield return AnimateDraftClosure(reopening);
            else
            {
                ApplyDraftMesh(
                    draft_tiles,
                    draft_tiles,
                    draft_closed);
            }
        }

        public void EndDraft()
        {
            var was_drafting = has_draft;
            ClearDraft();
            has_draft = false;

            if (was_drafting)
                OnRouteSelected(state.SelectedRoute);
        }

        public void ShowDraftError(GridPosition tile, string message)
        {
            if (!has_draft)
                return;

            pending_draft_error = new DraftError(tile, message);

            if (draft_updates.Count == 0)
                ApplyDraftError(pending_draft_error);
        }

        void ApplyDraftError(DraftError error)
        {
            pending_draft_error = null;
            draft_length_bubble_is_error = true;
            draft_length_bubble_world_position =
                world_view.GridToWorldPosition(error.Tile);
            has_draft_length_bubble_position = true;

            if (draft_tiles.Count > 0
                && draft_tiles[0].Equals(error.Tile))
            {
                draft_start_bubble.Hide();
            }

            draft_length_bubble.Show(error.Message, true);
            UpdateDraftBubblePositions();
        }

        public void SetCreationGridVisible(bool visible)
        {
            creation_grid_object.SetActive(visible);
        }

        public RouteDefinition SelectAt(GridPosition tile)
        {
            return tile_selection.SelectNext(route_selection_order, tile);
        }

        void LateUpdate()
        {
            UpdateDraftBubblePositions();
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
            EndDraft();
            ClearPortMarkers();

            if (creation_grid_mesh != null)
                Destroy(creation_grid_mesh);

            if (route_world_root != null)
                Destroy(route_world_root.gameObject);

            if (route_material != null)
                Destroy(route_material);
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            var edit_mode = mode == PrototypeUiMode.Edit;
            overlay_root.gameObject.SetActive(edit_mode);
            route_world_root.gameObject.SetActive(edit_mode);
        }

        void OnRouteSelected(RouteDefinition route)
        {
            foreach (var visual in route_visuals)
            {
                var selected = route != null
                    && visual.Route.Id.Equals(route.Id);
                var replaced_by_draft = has_draft
                    && visual.Route.Id.Equals(draft_route_id);
                var brightness = replaced_by_draft
                    ? UnselectedRouteBrightness
                    : route == null
                    ? IdleRouteBrightness
                    : selected
                        ? 1f
                        : UnselectedRouteBrightness;
                visual.Renderer.sortingOrder = selected
                    && !replaced_by_draft
                    ? SelectedRouteSortingOrder
                    : visual.NormalSortingOrder;
                visual.SetBrightness(brightness);
            }

            ShowPortMarkers(
                has_draft
                    && route != null
                    && route.Id.Equals(draft_route_id)
                        ? null
                        : route);
        }

        void BuildCreationGrid()
        {
            creation_grid_object = new GameObject(
                "Route Creation Grid",
                typeof(MeshFilter),
                typeof(MeshRenderer));
            creation_grid_object.transform.SetParent(
                route_world_root,
                false);
            creation_grid_mesh = RouteCreationGridMeshBuilder.Build(
                world.Map.Width,
                world.Map.Height,
                world_view.CellSize);
            creation_grid_object.GetComponent<MeshFilter>().sharedMesh =
                creation_grid_mesh;
            var renderer =
                creation_grid_object.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = route_material;
            renderer.sortingOrder = CreationGridSortingOrder;
            creation_grid_object.SetActive(false);
        }

        RouteVisual CreateRoute(
            RouteDefinition route,
            int sort_ordinal)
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
            var normal_sorting_order =
                GetRouteSortingOrder(sort_ordinal);
            renderer.sortingOrder = normal_sorting_order;

            return new RouteVisual(
                route_object,
                mesh,
                renderer,
                route,
                normal_sorting_order);
        }

        public static int GetRouteSortingOrder(int sort_ordinal)
        {
            return Mathf.Min(
                RouteSortingOrder + sort_ordinal,
                SelectedRouteSortingOrder - 1);
        }

        void ShowPortMarkers(RouteDefinition route)
        {
            ClearPortMarkers();

            if (route == null)
                return;

            var route_color = RouteColorProvider.Get(route.Id);
            route_color.a = RouteAlpha;
            port_marker_mesh = RoutePortMarkerMeshBuilder.Build(
                world_view.CellSize,
                route_color);
            port_marker_mesh.name = $"Port Markers {route.Id.Value}";
            var marked_tiles = new HashSet<GridPosition>();
            foreach (var port_call in world.PortCalls)
            {
                if (!port_call.Route.Id.Equals(route.Id))
                    continue;

                if (!marked_tiles.Add(port_call.Port.DockingTile))
                    continue;

                port_markers.Add(CreatePortMarker(
                    route_world_root,
                    port_marker_mesh,
                    port_call.Port.DockingTile,
                    $"Port Marker {port_call.Port.DockingTile.X},"
                        + $"{port_call.Port.DockingTile.Y}"));
            }

            if (port_markers.Count == 0)
            {
                Destroy(port_marker_mesh);
                port_marker_mesh = null;
                return;
            }

            port_marker_animation = StartCoroutine(
                AnimatePortMarkers());
        }

        Transform CreatePortMarker(
            Transform parent,
            Mesh mesh,
            GridPosition position,
            string marker_name)
        {
            var marker = new GameObject(
                marker_name,
                typeof(MeshFilter),
                typeof(MeshRenderer));
            var marker_transform = marker.transform;
            marker_transform.SetParent(parent, false);
            marker_transform.localPosition =
                world_view.GridToWorldPosition(position);
            marker_transform.localScale = Vector3.zero;
            marker.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = route_material;
            renderer.sortingOrder = PortMarkerSortingOrder;
            return marker_transform;
        }

        IEnumerator AnimatePortMarkers()
        {
            var elapsed = 0f;
            yield return null;

            while (elapsed < PortMarkerAnimationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(
                    elapsed / PortMarkerAnimationDuration);
                var scale = 1f - Mathf.Pow(1f - progress, 3f);

                foreach (var marker in port_markers)
                    marker.localScale = Vector3.one * scale;

                yield return null;
            }

            foreach (var marker in port_markers)
                marker.localScale = Vector3.one;

            port_marker_animation = null;
        }

        IEnumerator AnimateDraftAddition(
            IReadOnlyList<GridPosition> previous_tiles)
        {
            if (previous_tiles.Count == 0)
            {
                ApplyDraftMesh(
                    draft_tiles,
                    draft_tiles,
                    draft_closed);
                yield break;
            }

            var points = ToWorldPoints(draft_tiles);
            var start = points[points.Count - 2];
            var end = points[points.Count - 1];
            SetDraftLengthBubblePosition(start);
            var elapsed = 0f;
            var duration = GetDraftAnimationDuration();

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = SmoothProgress(
                    elapsed / duration);
                points[points.Count - 1] =
                    Vector3.Lerp(start, end, progress);
                SetDraftLengthBubblePosition(points[points.Count - 1]);
                ApplyDraftMesh(
                    points,
                    draft_tiles,
                    false,
                    points.Count - 2);
                yield return null;
            }

            SetDraftLengthBubblePosition(end);
            ApplyDraftMesh(draft_tiles, draft_tiles, draft_closed);
        }

        IEnumerator AnimateDraftUndo(
            IReadOnlyList<GridPosition> previous_tiles)
        {
            if (draft_tiles.Count == 0)
            {
                ApplyDraftMesh(
                    draft_tiles,
                    draft_tiles,
                    draft_closed);
                yield break;
            }

            var points = ToWorldPoints(draft_tiles);
            var end = points[points.Count - 1];
            var start = world_view.GridToWorldPosition(
                previous_tiles[previous_tiles.Count - 1]);
            points.Add(start);
            SetDraftLengthBubblePosition(start);
            var elapsed = 0f;
            var duration = GetDraftAnimationDuration();

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = SmoothProgress(
                    elapsed / duration);
                points[points.Count - 1] =
                    Vector3.Lerp(start, end, progress);
                SetDraftLengthBubblePosition(points[points.Count - 1]);
                ApplyDraftMesh(
                    points,
                    previous_tiles,
                    false,
                    points.Count - 2);
                yield return null;
            }

            SetDraftLengthBubblePosition(end);
            ApplyDraftMesh(draft_tiles, draft_tiles, draft_closed);
        }

        IEnumerator AnimateDraftClosure(bool reopening)
        {
            var points = ToWorldPoints(draft_tiles);
            var topology_tiles = new List<GridPosition>(draft_tiles)
            {
                draft_tiles[0]
            };
            var first = points[0];
            var last = points[points.Count - 1];
            points.Add(reopening ? first : last);

            if (reopening)
                SetDraftLengthBubblePosition(first);

            var elapsed = 0f;
            var duration = GetDraftAnimationDuration();

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = SmoothProgress(
                    elapsed / duration);
                points[points.Count - 1] = reopening
                    ? Vector3.Lerp(first, last, progress)
                    : Vector3.Lerp(last, first, progress);

                if (reopening)
                {
                    SetDraftLengthBubblePosition(
                        points[points.Count - 1]);
                }

                ApplyDraftMesh(
                    points,
                    topology_tiles,
                    false,
                    points.Count - 2);
                yield return null;
            }

            if (reopening)
                SetDraftLengthBubblePosition(last);

            ApplyDraftMesh(draft_tiles, draft_tiles, draft_closed);
        }

        float GetDraftAnimationDuration()
        {
            return DraftPathAnimationDuration
                / Mathf.Clamp(draft_updates.Count + 1, 1, 3);
        }

        void ApplyDraftMesh(
            IReadOnlyList<GridPosition> point_tiles,
            IReadOnlyList<GridPosition> topology_tiles,
            bool closed,
            int growing_overlap_segment = -1)
        {
            ApplyDraftMesh(
                ToWorldPoints(point_tiles),
                topology_tiles,
                closed,
                growing_overlap_segment);
        }

        void ApplyDraftMesh(
            IReadOnlyList<Vector3> points,
            IReadOnlyList<GridPosition> topology_tiles,
            bool closed,
            int growing_overlap_segment = -1)
        {
            if (draft_path_mesh != null)
            {
                if (Application.isPlaying)
                    Destroy(draft_path_mesh);
                else
                    DestroyImmediate(draft_path_mesh);
            }

            if (points.Count == 0)
            {
                draft_path_mesh = null;
                draft_path_filter.sharedMesh = null;
                return;
            }

            var topology = new RoutePathTopology(
                topology_tiles,
                closed);
            draft_path_mesh = RoutePathMeshBuilder.Build(
                points,
                topology,
                world_view.CellSize,
                draft_color,
                closed,
                growing_overlap_segment);
            draft_path_mesh.name =
                $"Route Draft Path {draft_route_id.Value}";
            draft_path_filter.sharedMesh = draft_path_mesh;
        }

        List<Vector3> ToWorldPoints(
            IReadOnlyList<GridPosition> tiles)
        {
            var points = new List<Vector3>(tiles.Count);

            foreach (var tile in tiles)
                points.Add(world_view.GridToWorldPosition(tile));

            return points;
        }

        void SyncDraftPortMarkers(IReadOnlyList<PortState> ports)
        {
            foreach (var marker in draft_port_markers.Values)
                marker.IsPresent = false;

            for (var index = 0; index < ports.Count; index++)
            {
                var port = ports[index];

                if (!draft_port_markers.TryGetValue(
                        port.InstanceId,
                        out var marker))
                {
                    var marker_transform = CreatePortMarker(
                        draft_world_root,
                        draft_port_marker_mesh,
                        port.DockingTile,
                        $"Draft Port Marker {port.InstanceId}");
                    marker = new DraftPortMarker(
                        port.InstanceId,
                        marker_transform);
                    draft_port_markers.Add(port.InstanceId, marker);
                }

                marker.IsPresent = true;
                AnimateDraftPortMarker(marker, 1f, false);
            }

            var disappearing = new List<DraftPortMarker>();

            foreach (var marker in draft_port_markers.Values)
            {
                if (!marker.IsPresent)
                    disappearing.Add(marker);
            }

            foreach (var marker in disappearing)
                AnimateDraftPortMarker(marker, 0f, true);
        }

        void AnimateDraftPortMarker(
            DraftPortMarker marker,
            float target_scale,
            bool destroy_after)
        {
            if (marker.Animation != null)
                StopCoroutine(marker.Animation);

            marker.Animation = StartCoroutine(
                AnimateDraftPortMarkerRoutine(
                    marker,
                    target_scale,
                    destroy_after));
        }

        IEnumerator AnimateDraftPortMarkerRoutine(
            DraftPortMarker marker,
            float target_scale,
            bool destroy_after)
        {
            var start_scale = marker.Transform.localScale.x;
            var elapsed = 0f;

            while (elapsed < PortMarkerAnimationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = SmoothProgress(
                    elapsed / PortMarkerAnimationDuration);
                var scale = Mathf.Lerp(
                    start_scale,
                    target_scale,
                    progress);
                marker.Transform.localScale = Vector3.one * scale;
                yield return null;
            }

            marker.Transform.localScale = Vector3.one * target_scale;
            marker.Animation = null;

            if (!destroy_after || marker.IsPresent)
                yield break;

            draft_port_markers.Remove(marker.Id);
            Destroy(marker.Transform.gameObject);
        }

        static bool IsAddedStep(
            IReadOnlyList<GridPosition> previous,
            IReadOnlyList<GridPosition> current)
        {
            return current.Count == previous.Count + 1
                && HasPrefix(current, previous);
        }

        static bool IsUndoneStep(
            IReadOnlyList<GridPosition> previous,
            IReadOnlyList<GridPosition> current)
        {
            return previous.Count == current.Count + 1
                && HasPrefix(previous, current);
        }

        static bool IsClosingStep(
            IReadOnlyList<GridPosition> previous,
            bool previous_closed,
            IReadOnlyList<GridPosition> current,
            bool current_closed)
        {
            return !previous_closed
                && current_closed
                && HasSameTiles(previous, current);
        }

        static bool IsReopeningStep(
            IReadOnlyList<GridPosition> previous,
            bool previous_closed,
            IReadOnlyList<GridPosition> current,
            bool current_closed)
        {
            return previous_closed
                && !current_closed
                && HasSameTiles(previous, current);
        }

        static bool HasSameTiles(
            IReadOnlyList<GridPosition> first,
            IReadOnlyList<GridPosition> second)
        {
            return first.Count == second.Count
                && HasPrefix(first, second);
        }

        static bool HasPrefix(
            IReadOnlyList<GridPosition> longer,
            IReadOnlyList<GridPosition> prefix)
        {
            for (var index = 0; index < prefix.Count; index++)
            {
                if (!longer[index].Equals(prefix[index]))
                    return false;
            }

            return true;
        }

        static float SmoothProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            return progress * progress * (3f - 2f * progress);
        }

        void RefreshDraftBubbles(bool snap_length_position)
        {
            draft_length_bubble_is_error = false;

            if (draft_tiles.Count == 0)
            {
                draft_start_bubble.Hide();
                draft_length_bubble.Hide();
                has_draft_length_bubble_position = false;
                return;
            }

            draft_start_bubble.Show("시작", false);
            var travel_length = RouteLength.Calculate(
                draft_tiles,
                draft_closed);
            var maximum = world.GameState.Progression.MaximumRouteLength;
            var endpoint_overlaps_start = draft_tiles.Count == 1
                || draft_closed;
            var should_hide_length_bubble = endpoint_overlaps_start
                || maximum == int.MaxValue;

            if (should_hide_length_bubble)
            {
                draft_length_bubble.Hide();
                has_draft_length_bubble_position = false;
            }
            else
            {
                draft_length_bubble.Show(
                    $"{travel_length}/{maximum}",
                    false);
                var target = world_view.GridToWorldPosition(
                    draft_tiles[draft_tiles.Count - 1]);

                if (snap_length_position
                    || !has_draft_length_bubble_position)
                {
                    draft_length_bubble_world_position = target;
                }

                has_draft_length_bubble_position = true;
            }

            UpdateDraftBubblePositions();
        }

        void UpdateDraftBubblePositions()
        {
            if (!has_draft
                || world_camera == null
                || draft_start_bubble == null
                || draft_length_bubble == null)
            {
                return;
            }

            if (draft_tiles.Count > 0)
            {
                PositionDraftBubble(
                    draft_start_bubble,
                    world_view.GridToWorldPosition(draft_tiles[0]));
            }

            if (has_draft_length_bubble_position)
            {
                PositionDraftBubble(
                    draft_length_bubble,
                    draft_length_bubble_world_position);
            }
        }

        void PositionDraftBubble(
            RouteDraftBubbleView bubble,
            Vector3 world_position)
        {
            var screen_position = world_camera.WorldToScreenPoint(
                world_position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                overlay_root,
                screen_position,
                null,
                out var local_position);
            bubble.RectTransform.anchoredPosition = local_position;
        }

        void SetDraftLengthBubblePosition(Vector3 world_position)
        {
            if (!has_draft_length_bubble_position
                || draft_length_bubble_is_error)
            {
                return;
            }

            draft_length_bubble_world_position = world_position;
            UpdateDraftBubblePositions();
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
            if (draft_path_animation != null)
            {
                StopCoroutine(draft_path_animation);
                draft_path_animation = null;
            }

            draft_animation_running = false;
            draft_updates.Clear();
            pending_draft_error = null;
            draft_tiles.Clear();
            draft_closed = false;
            has_draft_length_bubble_position = false;
            draft_length_bubble_is_error = false;

            if (draft_start_bubble != null)
                Destroy(draft_start_bubble.gameObject);

            if (draft_length_bubble != null)
                Destroy(draft_length_bubble.gameObject);

            draft_start_bubble = null;
            draft_length_bubble = null;

            foreach (var marker in draft_port_markers.Values)
            {
                if (marker.Animation != null)
                    StopCoroutine(marker.Animation);
            }

            draft_port_markers.Clear();

            if (draft_world_root != null)
                Destroy(draft_world_root.gameObject);

            draft_world_root = null;
            draft_path_filter = null;

            if (draft_path_mesh != null)
                Destroy(draft_path_mesh);

            draft_path_mesh = null;

            if (draft_port_marker_mesh != null)
                Destroy(draft_port_marker_mesh);

            draft_port_marker_mesh = null;
        }

        sealed class DraftUpdate
        {
            public DraftUpdate(
                IReadOnlyList<GridPosition> tiles,
                IReadOnlyList<PortState> ports,
                bool closed)
            {
                Tiles = new List<GridPosition>(tiles);
                Ports = new List<PortState>(ports);
                Closed = closed;
            }

            public IReadOnlyList<GridPosition> Tiles { get; }
            public IReadOnlyList<PortState> Ports { get; }
            public bool Closed { get; }
        }

        sealed class DraftError
        {
            public DraftError(GridPosition tile, string message)
            {
                Tile = tile;
                Message = message;
            }

            public GridPosition Tile { get; }
            public string Message { get; }
        }

        void ClearPortMarkers()
        {
            if (port_marker_animation != null)
            {
                StopCoroutine(port_marker_animation);
                port_marker_animation = null;
            }

            foreach (var marker in port_markers)
            {
                if (marker != null)
                    Destroy(marker.gameObject);
            }

            port_markers.Clear();

            if (port_marker_mesh == null)
                return;

            Destroy(port_marker_mesh);
            port_marker_mesh = null;
        }

        sealed class RouteVisual
        {
            readonly MaterialPropertyBlock properties = new();

            public RouteVisual(
                GameObject game_object,
                Mesh mesh,
                MeshRenderer renderer,
                RouteDefinition route,
                int normal_sorting_order)
            {
                GameObject = game_object;
                Mesh = mesh;
                Renderer = renderer;
                Route = route;
                NormalSortingOrder = normal_sorting_order;
            }

            public GameObject GameObject { get; }
            public Mesh Mesh { get; }
            public MeshRenderer Renderer { get; }
            public RouteDefinition Route { get; }
            public int NormalSortingOrder { get; }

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

        sealed class DraftPortMarker
        {
            public DraftPortMarker(
                string id,
                Transform transform)
            {
                Id = id;
                Transform = transform;
            }

            public string Id { get; }
            public Transform Transform { get; }
            public Coroutine Animation { get; set; }
            public bool IsPresent { get; set; }
        }
    }
}
