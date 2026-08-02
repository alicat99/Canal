using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Prototype.Water;
using UnityEngine;
using UnityEngine.Rendering;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeWorldView : MonoBehaviour
    {
        public const int VesselFillSortingOrder = 2000;
        public const int VesselCargoSortingOrder = 2001;
        public const int VesselOutlineSortingOrder = 2002;
        public const int VesselGroupSortingOrder = 3000;
        public const int BuildingSortingOrder = 3;
        public const int BuildingPortSortingOrder = 4;

        [SerializeField, Min(0.1f)] float cell_size = 1f;
        [SerializeField] Color land_color =
            new Color32(0x9C, 0xD7, 0x7E, 0xFF);
        [SerializeField] Color water_color = new(0.42f, 0.72f, 0.7f);
        [SerializeField] Color sea_color = new(0.2f, 0.52f, 0.62f);
        [SerializeField] Color resource_color = new(0.9f, 0.44f, 0.32f);
        [SerializeField] Color terrain_color = new(0.43f, 0.42f, 0.34f);
        [SerializeField] Color building_color = new(0.91f, 0.77f, 0.42f);
        [SerializeField] PrototypeTileVisualCatalog tile_visuals;

        const float VesselCornerRadius = 0.28f;
        const int VesselInterpolationDelayTicks = 1;
        const float IdleBuildingDarkening = 0.18f;

        static Sprite white_sprite;

        readonly Dictionary<string, VesselVisual> vessel_visuals = new();
        readonly Dictionary<string, List<BuildingCellVisual>>
            building_visuals = new();

        PrototypeWorld world;
        SimulationRunner runner;
        Transform visual_root;
        Transform building_root;
        Transform vessel_root;
        WaterSurfaceRenderer water_surface;
        float vessel_alpha = 1f;
        int next_vessel_sorting_order = VesselGroupSortingOrder;

        public Bounds WorldBounds { get; private set; }
        public Vector2 FocusPoint { get; private set; }
        public float CellSize => cell_size;
        public int SurfaceObjectCount { get; private set; }
        public int LandObjectCount { get; private set; }
        public int WaterTileCount =>
            water_surface == null ? 0 : water_surface.WaterTileCount;
        public int BuildingObjectCount { get; private set; }
        public int VesselObjectCount => vessel_visuals.Count;
        public float VesselAlpha => vessel_alpha;

        public void Initialize(
            PrototypeWorld prototype_world,
            SimulationRunner simulation_runner = null)
        {
            world = prototype_world;
            runner = simulation_runner;
            tile_visuals ??= Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            visual_root = CreateRoot("World");

            BuildSurfaces();
            BuildDetails();
            RefreshBuildings();
            BuildVessels();

            WorldBounds = new Bounds(
                new Vector3(
                    (world.Map.Width - 1) * cell_size * 0.5f,
                    (world.Map.Height - 1) * cell_size * 0.5f,
                    0f),
                new Vector3(
                    world.Map.Width * cell_size,
                    world.Map.Height * cell_size,
                    0f));
            FocusPoint = world.Routes.Count == 0
                ? (Vector2)WorldBounds.center
                : CalculateRouteFocus(world.Routes) * cell_size;

            if (runner != null)
                runner.Ticked += OnTicked;
        }

        void OnDestroy()
        {
            if (runner != null)
                runner.Ticked -= OnTicked;
        }

        void LateUpdate()
        {
            if (water_surface != null && runner != null)
                water_surface.SetSimulationTime(
                    runner.Clock.ElapsedSeconds);

            var simulation_seconds =
                runner == null || runner.Clock.IsPaused
                    ? 0f
                    : Time.unscaledDeltaTime * runner.Clock.Speed;

            foreach (var vessel in world.Vessels)
            {
                if (!vessel_visuals.TryGetValue(
                        vessel.InstanceId,
                        out var visual))
                {
                    continue;
                }

                if (visual.NavigationRevision
                    != vessel.NavigationRevision)
                {
                    visual.ResetMotion(
                        vessel.NavigationRevision,
                        CreateVesselMotion(vessel));
                }

                visual.Motion.Advance(simulation_seconds);

                if (visual.Motion.Direction.sqrMagnitude > 0.001f)
                {
                    var angle = Mathf.Atan2(
                        visual.Motion.Direction.y,
                        visual.Motion.Direction.x) * Mathf.Rad2Deg;
                    visual.Root.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                visual.Root.localPosition = visual.Motion.Position;
                visual.CargoIcons.FaceCamera();
                visual.CargoIcons.Refresh();
                var fill_color = VesselAppearance.ResolveFillColor(
                    world.Traffic.GetStatus(vessel.InstanceId),
                    Time.unscaledTime);
                fill_color.a = vessel_alpha;
                visual.Fill.color = fill_color;
            }

            RefreshBuildingAppearance();
        }

        void OnTicked(long tick)
        {
            CaptureVesselTargets();
        }

        void CaptureVesselTargets()
        {
            foreach (var vessel in world.Vessels)
            {
                if (!vessel_visuals.TryGetValue(
                        vessel.InstanceId,
                        out var visual))
                {
                    continue;
                }

                if (visual.NavigationRevision
                    != vessel.NavigationRevision
                    || vessel.TotalTravelDistance
                    < visual.Motion.LastEnqueuedDistance)
                {
                    visual.ResetMotion(
                        vessel.NavigationRevision,
                        CreateVesselMotion(vessel));
                }

                visual.Motion.Enqueue(
                    vessel.TotalTravelDistance,
                    runner.Clock.TickSeconds);
            }
        }

        public void SetVesselAlpha(float alpha)
        {
            vessel_alpha = Mathf.Clamp01(alpha);

            foreach (var visual in vessel_visuals.Values)
                visual.SetAlpha(vessel_alpha);
        }

        public bool TryWorldToGrid(Vector3 world_position, out GridPosition position)
        {
            var x = Mathf.RoundToInt(world_position.x / cell_size);
            var y = Mathf.RoundToInt(world_position.y / cell_size);

            if (x < 0 || x >= world.Map.Width || y < 0 || y >= world.Map.Height)
            {
                position = default;
                return false;
            }

            position = new GridPosition(x, y);
            return true;
        }

        public Vector3 GridToWorldPosition(GridPosition position)
        {
            return GridToWorld(position);
        }

        public bool TryGetVesselAtWorld(
            Vector3 world_position,
            out VesselState vessel)
        {
            var hit_radius = cell_size * 0.45f;
            var hit_radius_squared = hit_radius * hit_radius;
            VesselState closest = null;
            var closest_distance = float.MaxValue;

            foreach (var candidate in world.Vessels)
            {
                var visual = vessel_visuals[candidate.InstanceId];
                var distance = (
                    visual.Root.position
                    - world_position).sqrMagnitude;

                if (distance > hit_radius_squared
                    || distance >= closest_distance)
                {
                    continue;
                }

                closest = candidate;
                closest_distance = distance;
            }

            vessel = closest;
            return vessel != null;
        }

        public bool TryGetVesselWorldPosition(
            string instance_id,
            out Vector3 world_position)
        {
            if (vessel_visuals.TryGetValue(instance_id, out var visual))
            {
                world_position = visual.Root.position;
                return true;
            }

            world_position = default;
            return false;
        }

        public Vector3 GetBuildingPopupAnchor(string instance_id)
        {
            var minimum_x = int.MaxValue;
            var maximum_x = int.MinValue;
            var maximum_y = int.MinValue;

            foreach (var position in world.Map.Positions)
            {
                if (world.Map.GetBuilding(position) != instance_id)
                    continue;

                minimum_x = Mathf.Min(minimum_x, position.X);
                maximum_x = Mathf.Max(maximum_x, position.X);
                maximum_y = Mathf.Max(maximum_y, position.Y);
            }

            return new Vector3(
                (minimum_x + maximum_x) * cell_size * 0.5f,
                (maximum_y + 0.55f) * cell_size,
                -0.1f);
        }

        public Sprite GetBuildingSprite(string id)
        {
            return tile_visuals == null
                ? null
                : tile_visuals.GetBuilding(id);
        }

        public void RefreshBuildings()
        {
            if (building_root != null)
            {
                if (Application.isPlaying)
                    Destroy(building_root.gameObject);
                else
                    DestroyImmediate(building_root.gameObject);
            }

            building_root = CreateRoot("Buildings");
            building_visuals.Clear();
            BuildingObjectCount = 0;
            var rendered_buildings = new HashSet<string>();

            foreach (var position in world.Map.Positions)
            {
                var instance_id = world.Map.GetBuilding(position);

                if (instance_id == null
                    || !rendered_buildings.Add(instance_id))
                {
                    continue;
                }

                CreateBuildingVisual(instance_id);
            }
        }

        void CreateBuildingVisual(string instance_id)
        {
            var placement = FindBuildingPlacement(instance_id);
            var sprite = GetBuildingSprite(instance_id);

            if (sprite == null && placement != null)
                sprite = GetBuildingSprite(placement.Definition.Id.Value);

            var instance_root = new GameObject(
                $"Building {instance_id}").transform;
            instance_root.SetParent(building_root, false);
            var rotation = placement == null
                ? BuildingRotation.Degrees0
                : placement.Rotation;
            var cells = new List<BuildingCellVisual>();

            foreach (var position in world.Map.Positions)
            {
                if (world.Map.GetBuilding(position) != instance_id)
                    continue;

                var cell_color = sprite == null
                    ? building_color
                    : Color.white;
                var cell = CreateSpriteObject(
                    $"Cell {position.X} {position.Y}",
                    instance_root,
                    GridToWorld(position),
                    Vector3.one * cell_size,
                    cell_color,
                    BuildingSortingOrder,
                    sprite);
                cell.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    BuildingAppearance.RotationAngle(rotation));
                cells.Add(new BuildingCellVisual(
                    cell.GetComponent<SpriteRenderer>(),
                    cell_color));
                BuildingObjectCount++;
            }

            building_visuals.Add(instance_id, cells);

            if (placement != null)
                CreateBuildingPortMarkers(instance_root, placement);
        }

        void RefreshBuildingAppearance()
        {
            foreach (var pair in building_visuals)
            {
                var idle = IsBuildingIdle(pair.Key);

                foreach (var cell in pair.Value)
                    cell.SetIdle(idle);
            }
        }

        bool IsBuildingIdle(string instance_id)
        {
            foreach (var production in world.GameState.ProductionBuildings)
            {
                if (production.InstanceId == instance_id)
                    return production.IsIdle;
            }

            if (!world.GameState.TryGetBuilding(
                    instance_id,
                    out var building)
                || !world.GameState.TryGetBuildingDefinition(
                    building.Definition.Id,
                    out _))
            {
                return false;
            }

            return building.Inventory.Total == 0;
        }

        void CreateBuildingPortMarkers(
            Transform instance_root,
            PlacedBuilding placement)
        {
            var definition = placement.Definition;

            for (var index = 0; index < definition.Ports.Count; index++)
            {
                if (!HasActivePort(placement, index))
                    continue;

                var port = definition.Ports[index];
                var cell_offset = definition.RotateCellOffset(
                    port.CellOffset,
                    placement.Rotation);
                var direction = definition.RotateDirection(
                    port.Direction,
                    placement.Rotation);
                var cell = new GridPosition(
                    placement.Origin.X + cell_offset.X,
                    placement.Origin.Y + cell_offset.Y);
                var marker_position =
                    GridToWorld(cell)
                    + new Vector3(direction.X, direction.Y)
                    * cell_size
                    * BuildingAppearance.PortMarkerEdgeOffset;
                var marker = CreateSpriteObject(
                    $"Port {index + 1}",
                    instance_root,
                    marker_position,
                    Vector3.one
                    * cell_size
                    * BuildingAppearance.PortMarkerSize,
                    Color.black,
                    BuildingPortSortingOrder,
                    BuildingAppearance.PortMarkerSprite);
                marker.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    BuildingAppearance.DirectionAngle(direction));
            }
        }

        static bool HasActivePort(
            PlacedBuilding placement,
            int definition_index)
        {
            var port_id =
                $"{placement.InstanceId}-port-{definition_index}";

            foreach (var port in placement.Ports)
            {
                if (port.InstanceId == port_id)
                    return true;
            }

            return false;
        }

        PlacedBuilding FindBuildingPlacement(string instance_id)
        {
            foreach (var building in world.GameState.Buildings)
            {
                if (building.InstanceId == instance_id)
                    return building;
            }

            return null;
        }

        void BuildSurfaces()
        {
            var surface_root = CreateRoot("Surfaces");
            var map_center = new Vector3(
                (world.Map.Width - 1) * cell_size * 0.5f,
                (world.Map.Height - 1) * cell_size * 0.5f,
                0f);
            var map_size = new Vector3(
                world.Map.Width * cell_size,
                world.Map.Height * cell_size,
                1f);

            CreateSpriteObject(
                "Land",
                surface_root,
                map_center,
                map_size,
                land_color,
                0);
            LandObjectCount = 1;

            var water_object = new GameObject(
                "Water Surface",
                typeof(Grid),
                typeof(WaterSurfaceRenderer));
            water_object.transform.SetParent(surface_root, false);
            water_surface =
                water_object.GetComponent<WaterSurfaceRenderer>();
            water_surface.Initialize(world.Map, cell_size);
            SurfaceObjectCount = 2;
        }

        void BuildDetails()
        {
            var detail_root = CreateRoot("Details");

            foreach (var position in world.Map.Positions)
            {
                var resource = world.Map.GetResource(position);

                if (resource.HasValue)
                {
                    var sprite = tile_visuals == null
                        ? null
                        : tile_visuals.GetResource(resource.Value.Value);
                    CreateSpriteObject(
                        $"Resource {resource.Value.Value}",
                        detail_root,
                        GridToWorld(position),
                        Vector3.one * cell_size,
                        sprite == null ? resource_color : Color.white,
                        2,
                        sprite);
                }

                if (world.Map.GetTerrain(position).HasValue)
                {
                    var marker = CreateSpriteObject(
                        $"Terrain {world.Map.GetTerrain(position).Value.Value}",
                        detail_root,
                        GridToWorld(position),
                        new Vector3(0.48f, 0.48f, 1f) * cell_size,
                        terrain_color,
                        2);
                    marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }

            }
        }

        void BuildVessels()
        {
            vessel_root = CreateRoot("Vessels");
            RefreshVessels();
        }

        public void RefreshVessels()
        {
            var active_ids = new HashSet<string>();

            foreach (var vessel in world.Vessels)
            {
                active_ids.Add(vessel.InstanceId);

                if (!vessel_visuals.ContainsKey(vessel.InstanceId))
                    CreateVesselVisual(vessel);
            }

            var removed_ids = new List<string>();

            foreach (var vessel_id in vessel_visuals.Keys)
            {
                if (!active_ids.Contains(vessel_id))
                    removed_ids.Add(vessel_id);
            }

            foreach (var vessel_id in removed_ids)
            {
                var visual = vessel_visuals[vessel_id];
                vessel_visuals.Remove(vessel_id);

                if (Application.isPlaying)
                    Destroy(visual.Root.gameObject);
                else
                    DestroyImmediate(visual.Root.gameObject);
            }
        }

        void CreateVesselVisual(VesselState vessel)
        {
            var root = new GameObject($"Vessel {vessel.InstanceId}").transform;
            root.SetParent(vessel_root, false);
            var sorting_group =
                root.gameObject.AddComponent<SortingGroup>();
            sorting_group.sortingOrder = next_vessel_sorting_order++;
            var motion = CreateVesselMotion(vessel);
            root.localPosition = motion.Position;

            var outline = CreateSpriteObject(
                "Outline",
                root,
                Vector3.zero,
                new Vector3(cell_size, cell_size, 1f),
                Color.black,
                VesselOutlineSortingOrder,
                VesselAppearance.OutlineSprite).GetComponent<SpriteRenderer>();
            var fill = CreateSpriteObject(
                "Fill",
                root,
                Vector3.zero,
                new Vector3(cell_size, cell_size, 1f),
                Color.white,
                VesselFillSortingOrder,
                VesselAppearance.FillSprite).GetComponent<SpriteRenderer>();
            var cargo_icons_object = new GameObject(
                "Cargo Icons",
                typeof(VesselCargoIconView));
            cargo_icons_object.transform.SetParent(root, false);
            var cargo_icons =
                cargo_icons_object.GetComponent<VesselCargoIconView>();
            cargo_icons.Initialize(vessel.Cargo, world.Items, cell_size);

            var visual = new VesselVisual(
                root,
                outline,
                fill,
                cargo_icons,
                vessel.NavigationRevision,
                motion);
            visual.SetAlpha(vessel_alpha);
            vessel_visuals.Add(vessel.InstanceId, visual);
        }

        VesselMotionPath CreateVesselMotion(VesselState vessel)
        {
            var points = new Vector3[vessel.NavigationTiles.Count];

            for (var index = 0; index < points.Length; index++)
                points[index] = GridToWorld(vessel.NavigationTiles[index]);

            return new VesselMotionPath(
                points,
                vessel.NavigationIndex,
                vessel.TravelProgress,
                vessel.TotalTravelDistance,
                VesselCornerRadius * cell_size,
                VesselInterpolationDelayTicks,
                vessel.IsNavigationClosed);
        }

        Transform CreateRoot(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(visual_root != null ? visual_root : transform, false);
            return root;
        }

        Transform CreateSpriteObject(
            string name,
            Transform parent,
            Vector3 local_position,
            Vector3 local_scale,
            Color color,
            int sorting_order,
            Sprite sprite = null)
        {
            var visual = new GameObject(name, typeof(SpriteRenderer));
            var visual_transform = visual.transform;
            visual_transform.SetParent(parent, false);
            visual_transform.localPosition = local_position;
            visual_transform.localScale = local_scale;

            var sprite_renderer = visual.GetComponent<SpriteRenderer>();
            sprite_renderer.sprite = sprite != null ? sprite : WhiteSprite;
            sprite_renderer.color = color;
            sprite_renderer.sortingOrder = sorting_order;

            return visual_transform;
        }

        Vector3 GridToWorld(GridPosition position)
        {
            return new Vector3(position.X * cell_size, position.Y * cell_size, 0f);
        }

        static Vector2 CalculateRouteFocus(IReadOnlyList<RouteDefinition> routes)
        {
            var first = routes[0].Tiles[0];
            var minimum = new Vector2(first.X, first.Y);
            var maximum = minimum;

            foreach (var route in routes)
            foreach (var tile in route.Tiles)
            {
                minimum = Vector2.Min(minimum, new Vector2(tile.X, tile.Y));
                maximum = Vector2.Max(maximum, new Vector2(tile.X, tile.Y));
            }

            return (minimum + maximum) * 0.5f;
        }

        static Sprite WhiteSprite
        {
            get
            {
                if (white_sprite != null)
                    return white_sprite;

                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "Prototype White Pixel",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();

                white_sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);
                white_sprite.name = "Prototype White Sprite";
                white_sprite.hideFlags = HideFlags.HideAndDontSave;
                return white_sprite;
            }
        }

        sealed class VesselVisual
        {
            public VesselVisual(
                Transform root,
                SpriteRenderer outline,
                SpriteRenderer fill,
                VesselCargoIconView cargo_icons,
                int navigation_revision,
                VesselMotionPath motion)
            {
                Root = root;
                Outline = outline;
                Fill = fill;
                CargoIcons = cargo_icons;
                NavigationRevision = navigation_revision;
                Motion = motion;
            }

            public Transform Root { get; }
            public SpriteRenderer Outline { get; }
            public SpriteRenderer Fill { get; }
            public VesselCargoIconView CargoIcons { get; }
            public int NavigationRevision { get; private set; }
            public VesselMotionPath Motion { get; private set; }

            public void SetAlpha(float alpha)
            {
                var outline_color = Outline.color;
                outline_color.a = alpha;
                Outline.color = outline_color;

                var fill_color = Fill.color;
                fill_color.a = alpha;
                Fill.color = fill_color;
                CargoIcons.SetAlpha(alpha);
            }

            public void ResetMotion(
                int navigation_revision,
                VesselMotionPath motion)
            {
                NavigationRevision = navigation_revision;
                Motion = motion;
                Root.localPosition = motion.Position;
            }
        }

        readonly struct BuildingCellVisual
        {
            readonly SpriteRenderer renderer;
            readonly Color base_color;

            public BuildingCellVisual(
                SpriteRenderer renderer,
                Color base_color)
            {
                this.renderer = renderer;
                this.base_color = base_color;
            }

            public void SetIdle(bool idle)
            {
                renderer.color = idle
                    ? Color.Lerp(
                        base_color,
                        Color.black,
                        IdleBuildingDarkening)
                    : base_color;
            }
        }
    }
}
