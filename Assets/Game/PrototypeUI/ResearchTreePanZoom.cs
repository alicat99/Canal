using UnityEngine;
using UnityEngine.EventSystems;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchTreePanZoom : MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IScrollHandler
    {
        [SerializeField] RectTransform viewport;
        [SerializeField] RectTransform content;
        [SerializeField, Min(0.1f)] float minimum_zoom = 0.55f;
        [SerializeField, Min(0.1f)] float maximum_zoom = 1.6f;

        Vector2 drag_start;
        Vector2 content_start;

        public void Frame(Rect bounds)
        {
            var available = viewport.rect.size - new Vector2(120f, 100f);
            var width = Mathf.Max(1f, bounds.width + 180f);
            var height = Mathf.Max(1f, bounds.height + 180f);
            var scale = Mathf.Clamp(
                Mathf.Min(available.x / width, available.y / height),
                minimum_zoom,
                1.05f);
            content.localScale = Vector3.one * scale;
            content.anchoredPosition = -bounds.center * scale;
        }

        public void OnBeginDrag(PointerEventData event_data)
        {
            drag_start = event_data.position;
            content_start = content.anchoredPosition;
        }

        public void OnDrag(PointerEventData event_data)
        {
            content.anchoredPosition = content_start
                + (event_data.position - drag_start) / CanvasScale();
        }

        public void OnScroll(PointerEventData event_data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewport,
                event_data.position,
                event_data.pressEventCamera,
                out var pointer);
            var old_scale = content.localScale.x;
            var new_scale = Mathf.Clamp(
                old_scale * (event_data.scrollDelta.y > 0f ? 1.1f : 0.9f),
                minimum_zoom,
                maximum_zoom);

            if (Mathf.Approximately(old_scale, new_scale))
                return;

            var offset = pointer - content.anchoredPosition;
            content.localScale = Vector3.one * new_scale;
            content.anchoredPosition = pointer - offset * (new_scale / old_scale);
        }

        float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas == null ? 1f : canvas.scaleFactor;
        }
    }
}
