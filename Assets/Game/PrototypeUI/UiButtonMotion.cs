using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiButtonMotion :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [SerializeField, Min(0.01f)] float duration = 0.1f;
        [SerializeField, Range(0.9f, 1f)] float pressed_scale = 0.97f;
        [SerializeField, Range(1f, 1.05f)] float hovered_scale = 1.015f;

        Coroutine transition;
        bool hovered;

        public void OnPointerEnter(PointerEventData event_data)
        {
            hovered = true;
            AnimateTo(hovered_scale);
        }

        public void OnPointerExit(PointerEventData event_data)
        {
            hovered = false;
            AnimateTo(1f);
        }

        public void OnPointerDown(PointerEventData event_data)
        {
            AnimateTo(pressed_scale);
        }

        public void OnPointerUp(PointerEventData event_data)
        {
            AnimateTo(hovered ? hovered_scale : 1f);
        }

        void OnDisable()
        {
            transform.localScale = Vector3.one;
        }

        void AnimateTo(float target)
        {
            if (transition != null)
                StopCoroutine(transition);

            transition = StartCoroutine(Animate(target));
        }

        IEnumerator Animate(float target)
        {
            var start = transform.localScale.x;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                var value = Mathf.Lerp(start, target, progress);
                transform.localScale = Vector3.one * value;
                yield return null;
            }

            transform.localScale = Vector3.one * target;
            transition = null;
        }
    }
}
