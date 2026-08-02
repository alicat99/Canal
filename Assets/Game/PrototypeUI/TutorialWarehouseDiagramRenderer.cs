using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Prototype.Water;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialWarehouseDiagramRenderer : MonoBehaviour
    {
        const int TextureWidth = 1088;
        const int TextureHeight = 308;
        const float CargoScale = 0.76f;
        const string RenderWorldName = "Tutorial Warehouse Render World";

        RawImage display;
        RenderTexture render_texture;
        Material water_material;
        GameObject scene_root;
        Camera render_camera;
        WaterSurfaceRenderer water_surface;
        SpriteRenderer cargo;
        float animation_started_at;

        public Sprite WarehouseSprite { get; private set; }
        public Sprite CargoSprite { get; private set; }
        public bool UsesWaterMaterial => water_material != null;
        public int WaterTileCount =>
            water_surface == null ? 0 : water_surface.WaterTileCount;
        public bool UsesSdfWaterRenderer => water_surface != null;
        public float CameraOrthographicSize => render_camera == null
            ? 0f
            : render_camera.orthographicSize;
        public float CargoIconScale => CargoScale;

        public void Initialize(RawImage raw_image)
        {
            display = raw_image;
            var catalog = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            WarehouseSprite = catalog.GetBuilding("warehouse");
            CargoSprite = catalog.GetItem("coal");
            render_texture = new RenderTexture(
                TextureWidth,
                TextureHeight,
                16,
                RenderTextureFormat.ARGB32)
            {
                name = "Tutorial Warehouse Diagram",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            render_texture.Create();
            display.texture = render_texture;

            BuildScene();
        }

        void OnEnable()
        {
            animation_started_at = Time.unscaledTime;

            if (display != null && scene_root == null)
                BuildScene();
        }

        void OnDisable()
        {
            ReleaseScene();
        }

        void LateUpdate()
        {
            if (render_camera == null)
                return;

            AnimateCargo();
            water_surface.SetSimulationTime(Time.unscaledTime);
            render_camera.Render();
        }

        void OnDestroy()
        {
            if (display != null)
                display.texture = null;

            ReleaseScene();

            if (render_texture != null)
            {
                render_texture.Release();
                DestroyObject(render_texture);
            }

        }

        void BuildScene()
        {
            DestroyStaleRenderWorlds();
            scene_root = new GameObject(RenderWorldName)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            scene_root.transform.position = new Vector3(10000f, 10000f, 0f);

            var camera_object = new GameObject("Camera", typeof(Camera));
            camera_object.transform.SetParent(scene_root.transform, false);
            camera_object.transform.localPosition = new Vector3(3f, 1f, -10f);
            render_camera = camera_object.GetComponent<Camera>();
            render_camera.enabled = false;
            render_camera.orthographic = true;
            render_camera.orthographicSize = 1.08f;
            render_camera.clearFlags = CameraClearFlags.SolidColor;
            render_camera.backgroundColor =
                new Color32(0x9C, 0xD7, 0x7E, 0xFF);
            render_camera.nearClipPlane = 0.1f;
            render_camera.farClipPlane = 20f;
            render_camera.targetTexture = render_texture;

            water_material = new Material(
                Resources.Load<Material>("WaterSurfaceMaterial"))
            {
                name = "Tutorial Water Surface Material",
                hideFlags = HideFlags.HideAndDontSave
            };

            var map = new GridMapState(7, 3);

            for (var x = 0; x < map.Width; x++)
            {
                if (x != 3)
                    map.SetSurface(new GridPosition(x, 1), SurfaceType.Water);
            }

            var water_object = new GameObject(
                "Water Surface",
                typeof(Grid),
                typeof(WaterSurfaceRenderer));
            water_object.transform.SetParent(scene_root.transform, false);
            water_surface = water_object.GetComponent<WaterSurfaceRenderer>();
            water_surface.Initialize(map, 1f, material: water_material);

            CreateSprite(
                "Warehouse",
                WarehouseSprite,
                new Vector3(3f, 1f, 0f),
                Vector3.one,
                Color.white,
                3);
            BuildVessel(new Vector3(2f, 1f, 0f));
            BuildVessel(new Vector3(4f, 1f, 0f));
            cargo = CreateSprite(
                "Coal Transfer",
                CargoSprite,
                new Vector3(4f, 1f, 0f),
                Vector3.zero,
                Color.white,
                8);
        }

        void BuildVessel(Vector3 position)
        {
            CreateSprite(
                "Vessel Fill",
                VesselAppearance.FillSprite,
                position,
                Vector3.one,
                Color.white,
                5);
            CreateSprite(
                "Vessel Outline",
                VesselAppearance.OutlineSprite,
                position,
                Vector3.one,
                Color.black,
                7);
        }

        SpriteRenderer CreateSprite(
            string object_name,
            Sprite sprite,
            Vector3 position,
            Vector3 scale,
            Color color,
            int sorting_order,
            Material material = null)
        {
            var visual = new GameObject(object_name, typeof(SpriteRenderer));
            visual.transform.SetParent(scene_root.transform, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = scale;
            var renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sorting_order;

            if (material != null)
                renderer.sharedMaterial = material;

            return renderer;
        }

        void AnimateCargo()
        {
            var phase = Mathf.Repeat(
                (Time.unscaledTime - animation_started_at) / 4.6f,
                1f);

            if (phase < 0.08f)
            {
                SetCargo(
                    new Vector3(4f, 1f, 0f),
                    Smooth(phase / 0.08f));
            }
            else if (phase < 0.28f)
            {
                SetCargo(
                    Vector3.Lerp(
                        new Vector3(4f, 1f, 0f),
                        new Vector3(3f, 1f, 0f),
                        Smooth((phase - 0.08f) / 0.2f)),
                    1f);
            }
            else if (phase < 0.36f)
            {
                SetCargo(
                    new Vector3(3f, 1f, 0f),
                    1f - Smooth((phase - 0.28f) / 0.08f));
            }
            else if (phase < 0.5f)
            {
                SetCargo(new Vector3(3f, 1f, 0f), 0f);
            }
            else if (phase < 0.58f)
            {
                SetCargo(
                    new Vector3(3f, 1f, 0f),
                    Smooth((phase - 0.5f) / 0.08f));
            }
            else if (phase < 0.78f)
            {
                SetCargo(
                    Vector3.Lerp(
                        new Vector3(3f, 1f, 0f),
                        new Vector3(2f, 1f, 0f),
                        Smooth((phase - 0.58f) / 0.2f)),
                    1f);
            }
            else if (phase < 0.86f)
            {
                SetCargo(
                    new Vector3(2f, 1f, 0f),
                    1f - Smooth((phase - 0.78f) / 0.08f));
            }
            else
            {
                SetCargo(new Vector3(2f, 1f, 0f), 0f);
            }
        }

        void SetCargo(Vector3 position, float scale)
        {
            cargo.transform.localPosition = position;
            cargo.transform.localScale = Vector3.one * CargoScale * scale;
        }

        void ReleaseScene()
        {
            if (scene_root != null)
            {
                scene_root.SetActive(false);
                DestroyObject(scene_root);
            }

            if (water_material != null)
                DestroyObject(water_material);

            scene_root = null;
            render_camera = null;
            water_surface = null;
            water_material = null;
            cargo = null;
        }

        static void DestroyStaleRenderWorlds()
        {
            foreach (var candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.name != RenderWorldName)
                    continue;

                candidate.SetActive(false);
                DestroyObject(candidate);
            }
        }

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        static void DestroyObject(Object target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
