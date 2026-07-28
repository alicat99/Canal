using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;
using Canel.Game.Prototype.Water;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeWorldView : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float cell_size = 1f;
        [SerializeField, Range(0f, 0.2f)] float tile_gap = 0.04f;
        [SerializeField] Color land_color = new(0.68f, 0.77f, 0.52f);
        [SerializeField] Color alternate_land_color = new(0.62f, 0.72f, 0.47f);
        [SerializeField] Color water_color = new(0.42f, 0.72f, 0.7f);
        [SerializeField] Color sea_color = new(0.2f, 0.52f, 0.62f);
        [SerializeField] Color resource_color = new(0.9f, 0.44f, 0.32f);
        [SerializeField] Color terrain_color = new(0.43f, 0.42f, 0.34f);
        [SerializeField] Color building_color = new(0.91f, 0.77f, 0.42f);
        [SerializeField] Color vessel_color = new(0.97f, 0.94f, 0.83f);
        [SerializeField, Min(0.1f)] float vessel_move_speed = 7f;

        static Sprite white_sprite;

        readonly Dictionary<string, VesselVisual> vessel_visuals = new();

        PrototypeWorld world;
        SimulationRunner runner;
        Transform visual_root;
        Transform building_root;
        WaterSurfaceRenderer water_surface;

        public Bounds WorldBounds { get; private set; }
        public Vector2 FocusPoint { get; private set; }
        public float CellSize => cell_size;
        public int SurfaceObjectCount { get; private set; }
        public int LandObjectCount { get; private set; }
        public int WaterTileCount =>
            water_surface == null ? 0 : water_surface.WaterTileCount;
        public int BuildingObjectCount { get; private set; }
        public int VesselObjectCount => vessel_visuals.Count;

        public void Initialize(
            PrototypeWorld prototype_world,
            SimulationRunner simulation_runner = null)
        {
            world = prototype_world;
            runner = simulation_runner;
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
            FocusPoint = CalculateRouteFocus(world.Routes) * cell_size;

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
            CaptureVesselTargets();
            var speed_multiplier = runner == null ? 1f : runner.Clock.Speed;
            var movement_distance =
                vessel_move_speed * speed_multiplier * Time.unscaledDeltaTime;

            foreach (var vessel in world.Vessels)
            {
                var visual = vessel_visuals[vessel.InstanceId];
                visual.Motion.Advance(movement_distance);

                if (visual.Motion.Direction.sqrMagnitude > 0.001f)
                {
                    var angle = Mathf.Atan2(
                        visual.Motion.Direction.y,
                        visual.Motion.Direction.x) * Mathf.Rad2Deg;
                    visual.Root.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                visual.Root.localPosition = visual.Motion.Position;
                visual.Hull.color = VesselColor(world.Traffic.GetStatus(vessel.InstanceId));
            }
        }

        void OnTicked(long tick)
        {
            CaptureVesselTargets();
        }

        void CaptureVesselTargets()
        {
            foreach (var vessel in world.Vessels)
            {
                vessel_visuals[vessel.InstanceId].Motion.Enqueue(
                    GridToWorld(vessel.Position));
            }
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
            BuildingObjectCount = 0;

            foreach (var position in world.Map.Positions)
            {
                var building = world.Map.GetBuilding(position);

                if (building == null)
                    continue;

                CreateSpriteObject(
                    $"Building {building}",
                    building_root,
                    GridToWorld(position),
                    new Vector3(0.76f, 0.66f, 1f) * cell_size,
                    building_color,
                    3);
                BuildingObjectCount++;
            }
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
                if (world.Map.GetResource(position).HasValue)
                {
                    var marker = CreateSpriteObject(
                        $"Resource {world.Map.GetResource(position).Value.Value}",
                        detail_root,
                        GridToWorld(position) + new Vector3(-0.28f, 0.28f),
                        Vector3.one * cell_size * 0.3f,
                        resource_color,
                        2);
                    marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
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
            var vessel_root = CreateRoot("Vessels");

            foreach (var vessel in world.Vessels)
            {
                var root = new GameObject($"Vessel {vessel.InstanceId}").transform;
                root.SetParent(vessel_root, false);
                root.localPosition = GridToWorld(vessel.Position);

                var hull = CreateSpriteObject(
                    "Hull",
                    root,
                    Vector3.zero,
                    new Vector3(0.68f, 0.34f, 1f) * cell_size,
                    vessel_color,
                    5).GetComponent<SpriteRenderer>();
                CreateSpriteObject(
                    "Cabin",
                    root,
                    new Vector3(-0.08f, 0f),
                    new Vector3(0.2f, 0.2f, 1f) * cell_size,
                    sea_color,
                    6);

                vessel_visuals.Add(
                    vessel.InstanceId,
                    new VesselVisual(
                        root,
                        hull,
                        new VesselMotionPath(root.localPosition)));
            }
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
            int sorting_order)
        {
            var visual = new GameObject(name, typeof(SpriteRenderer));
            var visual_transform = visual.transform;
            visual_transform.SetParent(parent, false);
            visual_transform.localPosition = local_position;
            visual_transform.localScale = local_scale;

            var sprite_renderer = visual.GetComponent<SpriteRenderer>();
            sprite_renderer.sprite = WhiteSprite;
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

        Color VesselColor(TrafficStatus status)
        {
            switch (status)
            {
                case TrafficStatus.Following:
                    return new Color(0.91f, 0.77f, 0.42f);
                case TrafficStatus.OpposingTraffic:
                    return resource_color;
                case TrafficStatus.WaitingForMerge:
                case TrafficStatus.WaitingForOccupancy:
                    return new Color(0.88f, 0.56f, 0.34f);
                case TrafficStatus.Docked:
                    return new Color(0.56f, 0.58f, 0.52f);
                default:
                    return vessel_color;
            }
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
                SpriteRenderer hull,
                VesselMotionPath motion)
            {
                Root = root;
                Hull = hull;
                Motion = motion;
            }

            public Transform Root { get; }
            public SpriteRenderer Hull { get; }
            public VesselMotionPath Motion { get; }
        }
    }
}
