using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class PlacementShortcutHintView : MonoBehaviour
    {
        const float ShownY = 28f;
        const float HiddenOffset = 26f;
        const float AnimationDuration = 0.22f;

        RectTransform rect;
        CanvasGroup group;
        TMP_Text message;
        float transition_started_at;
        float start_alpha;
        float start_y;
        bool target_visible;

        public bool IsVisible => target_visible;

        public static PlacementShortcutHintView Create(
            Transform parent,
            Sprite rounded_sprite)
        {
            var root = new GameObject(
                "Placement Shortcut Hint",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline),
                typeof(CanvasGroup),
                typeof(PlacementShortcutHintView));
            root.transform.SetParent(parent, false);
            var view = root.GetComponent<PlacementShortcutHintView>();
            view.Build(rounded_sprite);
            PrototypeUiFont.ApplyTo(root);
            return view;
        }

        public void ShowBuilding()
        {
            Show("R키를 눌러 회전 | Esc로 건설 취소", 370f);
        }

        public void ShowVessel()
        {
            Show("Esc로 배치 취소", 210f);
        }

        public void Hide(bool instant = false)
        {
            if (!target_visible)
                return;

            target_visible = false;

            if (instant)
            {
                Apply(0f, ShownY - HiddenOffset);
                gameObject.SetActive(false);
                return;
            }

            BeginTransition();
        }

        void Build(Sprite rounded_sprite)
        {
            rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, ShownY - HiddenOffset);
            rect.sizeDelta = new Vector2(370f, 46f);
            var image = GetComponent<Image>();
            image.sprite = rounded_sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.color = PrototypeUiPalette.Surface;
            image.raycastTarget = false;
            var outline = GetComponent<Outline>();
            outline.effectColor = new Color(
                PrototypeUiPalette.Ink.r,
                PrototypeUiPalette.Ink.g,
                PrototypeUiPalette.Ink.b,
                0.16f);
            outline.effectDistance = new Vector2(1f, -1f);
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;

            var text_object = new GameObject(
                "Message",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            text_object.transform.SetParent(transform, false);
            var text_rect = (RectTransform)text_object.transform;
            text_rect.anchorMin = Vector2.zero;
            text_rect.anchorMax = Vector2.one;
            text_rect.offsetMin = new Vector2(16f, 7f);
            text_rect.offsetMax = new Vector2(-16f, -7f);
            message = text_object.GetComponent<TextMeshProUGUI>();
            message.fontSize = 15f;
            message.fontStyle = FontStyles.Bold;
            message.alignment = TextAlignmentOptions.Center;
            message.color = PrototypeUiPalette.Ink;
            message.raycastTarget = false;
            gameObject.SetActive(false);
        }

        void Show(string text, float width)
        {
            message.text = text;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

            if (target_visible)
                return;

            target_visible = true;
            gameObject.SetActive(true);
            BeginTransition();
        }

        void BeginTransition()
        {
            transition_started_at = Time.unscaledTime;
            start_alpha = group.alpha;
            start_y = rect.anchoredPosition.y;
        }

        void Update()
        {
            var progress = Mathf.Clamp01(
                (Time.unscaledTime - transition_started_at)
                / AnimationDuration);
            var eased = 1f - Mathf.Pow(1f - progress, 3f);
            var target_alpha = target_visible ? 1f : 0f;
            var target_y = target_visible
                ? ShownY
                : ShownY - HiddenOffset;
            Apply(
                Mathf.Lerp(start_alpha, target_alpha, eased),
                Mathf.Lerp(start_y, target_y, eased));

            if (!target_visible && progress >= 1f)
                gameObject.SetActive(false);
        }

        void Apply(float alpha, float y)
        {
            group.alpha = alpha;
            rect.anchoredPosition = new Vector2(0f, y);
        }
    }
}
