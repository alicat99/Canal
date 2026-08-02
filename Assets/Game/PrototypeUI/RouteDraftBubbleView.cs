using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftBubbleView : MonoBehaviour
    {
        const float MinimumWidth = 58f;
        const float MaximumWidth = 300f;
        const float HorizontalPadding = 24f;

        [SerializeField] TMP_Text label;

        public RectTransform RectTransform => (RectTransform)transform;
        public float Width => RectTransform.sizeDelta.x;

        public void Show(string message, bool is_error)
        {
            label.text = message;
            label.color = is_error
                ? PrototypeUiPalette.Coral
                : PrototypeUiPalette.Ink;
            var preferred_width = label.GetPreferredValues(
                message,
                MaximumWidth - HorizontalPadding,
                32f).x;
            RectTransform.sizeDelta = new Vector2(
                Mathf.Clamp(
                    preferred_width + HorizontalPadding,
                    MinimumWidth,
                    MaximumWidth),
                50f);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
