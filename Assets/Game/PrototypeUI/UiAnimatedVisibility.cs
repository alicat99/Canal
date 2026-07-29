using System.Collections;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public enum UiEntrance
    {
        Fade,
        SlideRight,
        SlideLeft,
        SlideUp,
        Scale
    }

    public sealed class UiAnimatedVisibility : MonoBehaviour
    {
        [SerializeField] CanvasGroup canvas_group;
        [SerializeField] UiEntrance entrance;
        [SerializeField, Min(0.01f)] float duration = 0.24f;
        [SerializeField, Min(0f)] float distance = 48f;

        RectTransform rect;
        Vector2 shown_position;
        Vector3 shown_scale;
        Coroutine transition;
        bool captured;

        public bool IsVisible { get; private set; }

        void Awake()
        {
            Capture();
        }

        public void SetVisible(bool visible, bool instant = false)
        {
            Capture();
            IsVisible = visible;

            if (transition != null)
                StopCoroutine(transition);

            if (instant)
            {
                Apply(visible ? 1f : 0f, visible);
                gameObject.SetActive(visible);
                return;
            }

            if (visible)
                gameObject.SetActive(true);
            else if (!gameObject.activeSelf)
                return;

            transition = StartCoroutine(Animate(visible));
        }

        IEnumerator Animate(bool visible)
        {
            var elapsed = 0f;
            var start = canvas_group.alpha;
            var end = visible ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                var eased = 1f - Mathf.Pow(1f - progress, 3f);
                Apply(Mathf.Lerp(start, end, eased), visible);
                yield return null;
            }

            Apply(end, visible);

            if (!visible)
                gameObject.SetActive(false);

            transition = null;
        }

        void Apply(float alpha, bool showing)
        {
            canvas_group.alpha = alpha;
            canvas_group.interactable = alpha >= 0.99f && showing;
            canvas_group.blocksRaycasts = alpha >= 0.99f && showing;

            switch (entrance)
            {
                case UiEntrance.SlideRight:
                    rect.anchoredPosition =
                        shown_position + Vector2.right * distance * (1f - alpha);
                    break;
                case UiEntrance.SlideLeft:
                    rect.anchoredPosition =
                        shown_position + Vector2.left * distance * (1f - alpha);
                    break;
                case UiEntrance.SlideUp:
                    rect.anchoredPosition =
                        shown_position + Vector2.down * distance * (1f - alpha);
                    break;
                case UiEntrance.Scale:
                    rect.localScale = shown_scale * Mathf.Lerp(0.96f, 1f, alpha);
                    break;
            }
        }

        void Capture()
        {
            if (captured)
                return;

            rect = (RectTransform)transform;
            shown_position = rect.anchoredPosition;
            shown_scale = rect.localScale;
            captured = true;
        }
    }
}
