using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Canel.Game.Prototype
{
    [RequireComponent(typeof(Camera))]
    public sealed class PrototypeMapCameraController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float minimum_orthographic_size = 4f;
        [SerializeField, Min(0.1f)] float initial_orthographic_size = 7.5f;
        [SerializeField, Min(0.1f)] float zoom_step = 1.25f;
        [SerializeField, Range(0.5f, 0.95f)] float maximum_map_coverage = 0.85f;

        Camera controlled_camera;
        Bounds map_bounds;

        public void Initialize(Bounds bounds, Vector2 focus_point)
        {
            controlled_camera = GetComponent<Camera>();
            controlled_camera.orthographic = true;
            controlled_camera.backgroundColor = new Color(0.2f, 0.52f, 0.62f);
            map_bounds = bounds;

            var maximum_size = CalculateMaximumOrthographicSize(
                map_bounds,
                controlled_camera.aspect,
                maximum_map_coverage);
            var minimum_size = Mathf.Min(minimum_orthographic_size, maximum_size);
            controlled_camera.orthographicSize = Mathf.Clamp(
                initial_orthographic_size,
                minimum_size,
                maximum_size);
            transform.position = ClampPosition(
                map_bounds,
                controlled_camera.orthographicSize,
                controlled_camera.aspect,
                new Vector3(focus_point.x, focus_point.y, transform.position.z));
        }

        void Update()
        {
            var mouse = Mouse.current;

            if (mouse == null)
                return;

            var pointer_over_ui =
                EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject();

            if (!pointer_over_ui)
            {
                if (mouse.rightButton.isPressed)
                    Pan(mouse.delta.ReadValue());

                var scroll = mouse.scroll.ReadValue().y;

                if (!Mathf.Approximately(scroll, 0f))
                    Zoom(scroll);
            }

            transform.position = ClampPosition(
                map_bounds,
                controlled_camera.orthographicSize,
                controlled_camera.aspect,
                transform.position);
        }

        void Pan(Vector2 pointer_delta)
        {
            transform.position += CalculatePanTranslation(
                pointer_delta,
                controlled_camera.orthographicSize,
                controlled_camera.pixelHeight);
        }

        void Zoom(float scroll)
        {
            var maximum_size = CalculateMaximumOrthographicSize(
                map_bounds,
                controlled_camera.aspect,
                maximum_map_coverage);
            var minimum_size = Mathf.Min(minimum_orthographic_size, maximum_size);
            controlled_camera.orthographicSize = Mathf.Clamp(
                controlled_camera.orthographicSize - Mathf.Sign(scroll) * zoom_step,
                minimum_size,
                maximum_size);
        }

        public static float CalculateMaximumOrthographicSize(
            Bounds bounds,
            float aspect,
            float maximum_coverage)
        {
            return Mathf.Min(bounds.extents.y, bounds.extents.x / aspect)
                * maximum_coverage;
        }

        public static Vector3 CalculatePanTranslation(
            Vector2 pointer_delta,
            float orthographic_size,
            int viewport_pixel_height)
        {
            var units_per_pixel =
                orthographic_size * 2f
                / Mathf.Max(viewport_pixel_height, 1);
            return new Vector3(
                -pointer_delta.x * units_per_pixel,
                -pointer_delta.y * units_per_pixel,
                0f);
        }

        public static Vector3 ClampPosition(
            Bounds bounds,
            float orthographic_size,
            float aspect,
            Vector3 position)
        {
            var horizontal_extent = orthographic_size * aspect;
            position.x = Mathf.Clamp(
                position.x,
                bounds.min.x + horizontal_extent,
                bounds.max.x - horizontal_extent);
            position.y = Mathf.Clamp(
                position.y,
                bounds.min.y + orthographic_size,
                bounds.max.y - orthographic_size);
            return position;
        }
    }
}
