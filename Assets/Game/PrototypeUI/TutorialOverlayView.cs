using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        const float CalloutAnimationDuration = 0.24f;
        const float CalloutExitDuration = 0.18f;
        const float CompletionEnterDuration = 0.32f;
        const float CompletionHoldDuration = 0.7f;
        const float CompletionExitDuration = 0.32f;

        static readonly Color FocusColor =
            new Color32(0x22, 0x9D, 0x8F, 0xFF);
        static readonly Color LandColor =
            new Color32(0x9C, 0xD7, 0x7E, 0xFF);

        RectTransform root;
        RectTransform focus;
        TutorialFocusGraphic focus_graphic;
        RectTransform callout;
        CanvasGroup callout_group;
        TMP_Text callout_text;
        UiButtonView acknowledge_button;
        GameObject warehouse_backdrop;
        CanvasGroup warehouse_group;
        RectTransform warehouse_panel;
        RectTransform completion_overlay;
        Image completion_image;
        CanvasGroup completion_group;
        TMP_Text completion_text;
        RectTransform tracked_target;
        RectTransform completion_target;
        Vector2 tracked_offset;
        float tracked_corner_radius;
        float callout_started_at = float.NegativeInfinity;
        float callout_hide_started_at = float.NegativeInfinity;
        float callout_hide_start_alpha;
        Vector3 callout_hide_start_scale;
        float warehouse_started_at = float.NegativeInfinity;
        float completion_started_at = float.NegativeInfinity;
        string callout_signature;
        bool callout_hiding;

        public bool IsCelebrating => completion_overlay.gameObject.activeSelf;

        public event Action Acknowledged;
        public event Action CameraControlsAcknowledged;
        public event Action CelebrationFinished;
        public event Action WarehouseExplanationDismissed;

        public static TutorialOverlayView Create(
            Transform parent,
            Sprite rounded_sprite,
            UiButtonView button_template)
        {
            var game_object = CreateObject("Tutorial Overlay", parent);
            var view = game_object.AddComponent<TutorialOverlayView>();
            view.root = (RectTransform)game_object.transform;
            Stretch(view.root);
            view.Build(rounded_sprite, button_template);
            PrototypeUiFont.ApplyTo(game_object);
            return view;
        }

        public void ShowCallout(
            string message,
            RectTransform target,
            Vector2 offset,
            bool can_acknowledge = false,
            float corner_radius = 10f)
        {
            tracked_target = target;
            tracked_offset = offset;
            tracked_corner_radius = corner_radius;
            callout_text.text = message;
            acknowledge_button.gameObject.SetActive(can_acknowledge);
            acknowledge_button.Button.interactable = true;
            SetAcknowledgeAction(true);
            callout.sizeDelta = new Vector2(330f, can_acknowledge ? 112f : 86f);
            callout_text.rectTransform.offsetMin = new Vector2(
                18f,
                can_acknowledge ? 50f : 18f);
            focus_graphic.CornerRadius = corner_radius + 6f;
            focus_graphic.color = FocusColor;
            focus.gameObject.SetActive(target != null);
            ShowAnimatedCallout(
                $"{message}|{target?.GetInstanceID()}|{can_acknowledge}");
            SyncTrackedTarget();
        }

        public void ShowCenteredCallout(
            string message,
            bool show_acknowledge,
            bool uses_standard_acknowledgement = true)
        {
            tracked_target = null;
            callout_text.text = message;
            acknowledge_button.gameObject.SetActive(show_acknowledge);
            acknowledge_button.Button.interactable = show_acknowledge;
            SetAcknowledgeAction(uses_standard_acknowledgement);
            callout.sizeDelta = new Vector2(
                480f,
                show_acknowledge ? 126f : 96f);
            callout_text.rectTransform.offsetMin = new Vector2(
                22f,
                show_acknowledge ? 52f : 22f);
            focus.gameObject.SetActive(false);
            ShowAnimatedCallout(
                $"center|{message}|{show_acknowledge}"
                + $"|{uses_standard_acknowledgement}");
            callout.anchoredPosition = Vector2.zero;
        }

        public void ShowWorldCallout(
            string message,
            Vector2 screen_point,
            Vector2 offset,
            bool show_focus = true)
        {
            tracked_target = null;
            tracked_offset = offset;
            tracked_corner_radius = 26f;
            callout_text.text = message;
            callout_text.rectTransform.offsetMin = new Vector2(18f, 18f);
            acknowledge_button.gameObject.SetActive(false);
            callout.sizeDelta = new Vector2(350f, 92f);
            focus_graphic.CornerRadius = 26f;
            focus_graphic.color = FocusColor;
            focus.gameObject.SetActive(show_focus);
            ShowAnimatedCallout($"world|{message}");
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                root,
                screen_point,
                null,
                out var local_point);
            focus.anchoredPosition = local_point;
            focus.sizeDelta = Vector2.one * 52f;
            PositionCallout(local_point + offset);
        }

        public void HideCallout()
        {
            tracked_target = null;
            callout_signature = null;
            focus.gameObject.SetActive(false);

            if (!callout.gameObject.activeSelf || callout_hiding)
                return;

            callout_hiding = true;
            callout_hide_started_at = Time.unscaledTime;
            callout_hide_start_alpha = callout_group.alpha;
            callout_hide_start_scale = callout.localScale;
            callout_group.blocksRaycasts = false;
            callout_group.interactable = false;
        }

        public void ShowWarehouseExplanation()
        {
            HideCallout();

            if (!warehouse_backdrop.activeSelf)
            {
                warehouse_started_at = Time.unscaledTime;
                warehouse_group.alpha = 0f;
                warehouse_panel.localScale = Vector3.one * 0.92f;
            }

            warehouse_backdrop.SetActive(true);
            warehouse_backdrop.transform.SetAsLastSibling();
        }

        public void HideWarehouseExplanation()
        {
            warehouse_backdrop.SetActive(false);
        }

        public void ShowCelebration(RectTransform target, string message)
        {
            completion_target = target;
            completion_text.text = message;
            completion_started_at = Time.unscaledTime;
            completion_group.alpha = 0f;
            completion_overlay.gameObject.SetActive(true);
            completion_overlay.SetAsLastSibling();
            SyncCompletion();
        }

        void Build(Sprite rounded_sprite, UiButtonView button_template)
        {
            focus = (RectTransform)CreateObject("Focus", transform).transform;
            focus_graphic = focus.gameObject.AddComponent<TutorialFocusGraphic>();
            focus_graphic.color = FocusColor;
            focus_graphic.Thickness = 4f;
            focus_graphic.raycastTarget = false;
            focus.gameObject.SetActive(false);

            callout = CreateImage(
                "Callout",
                transform,
                rounded_sprite,
                new Color(0.18f, 0.2f, 0.2f, 0.91f));
            callout.GetComponent<Image>().raycastTarget = false;
            callout_group = callout.gameObject.AddComponent<CanvasGroup>();
            callout_group.blocksRaycasts = true;
            callout_group.interactable = true;
            callout_text = CreateText(
                "Message",
                callout,
                17f,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                Color.white);
            SetOffsets(callout_text.rectTransform, 18f, 18f, 18f, 18f);
            callout_text.textWrappingMode = TextWrappingModes.Normal;
            acknowledge_button = Instantiate(button_template, callout);
            acknowledge_button.name = "Acknowledge";
            acknowledge_button.Button.onClick.RemoveAllListeners();
            acknowledge_button.Button.onClick.AddListener(
                () => Acknowledged?.Invoke());
            acknowledge_button.SetLabel("확인");
            var acknowledge_rect = (RectTransform)acknowledge_button.transform;
            acknowledge_rect.anchorMin = new Vector2(1f, 0f);
            acknowledge_rect.anchorMax = new Vector2(1f, 0f);
            acknowledge_rect.pivot = new Vector2(1f, 0f);
            acknowledge_rect.anchoredPosition = new Vector2(-14f, 12f);
            acknowledge_rect.sizeDelta = new Vector2(76f, 34f);
            callout.gameObject.SetActive(false);

            BuildWarehouseExplanation(rounded_sprite, button_template);
            BuildCompletionOverlay(rounded_sprite);
        }

        void BuildWarehouseExplanation(
            Sprite rounded_sprite,
            UiButtonView button_template)
        {
            var backdrop = CreateImage(
                "Warehouse Explanation",
                transform,
                null,
                new Color(0.12f, 0.14f, 0.14f, 0.56f));
            Stretch(backdrop);
            backdrop.GetComponent<Image>().raycastTarget = true;
            warehouse_backdrop = backdrop.gameObject;
            warehouse_group = warehouse_backdrop.AddComponent<CanvasGroup>();

            warehouse_panel = CreateImage(
                "Panel",
                backdrop,
                rounded_sprite,
                PrototypeUiPalette.Surface);
            warehouse_panel.anchorMin = warehouse_panel.anchorMax =
                warehouse_panel.pivot = new Vector2(0.5f, 0.5f);
            warehouse_panel.sizeDelta = new Vector2(600f, 370f);

            var title = CreateText(
                "Title",
                warehouse_panel,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(28f, -22f),
                new Vector2(500f, 34f));
            title.text = "창고 연구 완료";

            var body = CreateText(
                "Body",
                warehouse_panel,
                17f,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                body.rectTransform,
                new Vector2(28f, -64f),
                new Vector2(544f, 52f));
            body.text = "창고를 통해 선박 간 아이템을 교환할 수 있습니다.";

            var diagram = CreateImage(
                "Diagram",
                warehouse_panel,
                rounded_sprite,
                LandColor);
            AnchorTopLeft(
                diagram,
                new Vector2(28f, -126f),
                new Vector2(544f, 154f));
            BuildWarehouseDiagram(diagram);

            var close = Instantiate(button_template, warehouse_panel);
            close.name = "Close";
            close.Button.onClick.RemoveAllListeners();
            close.Button.onClick.AddListener(() =>
            {
                HideWarehouseExplanation();
                WarehouseExplanationDismissed?.Invoke();
            });
            close.SetLabel("확인");
            AnchorTopLeft(
                (RectTransform)close.transform,
                new Vector2(458f, -306f),
                new Vector2(114f, 42f));
            warehouse_backdrop.SetActive(false);
        }

        void BuildWarehouseDiagram(RectTransform diagram)
        {
            var display_object = CreateObject("World Render", diagram);
            var display_rect = (RectTransform)display_object.transform;
            Stretch(display_rect);
            var display = display_object.AddComponent<RawImage>();
            display.raycastTarget = false;
            display.color = Color.white;
            display_object.AddComponent<TutorialWarehouseDiagramRenderer>()
                .Initialize(display);
        }

        void BuildCompletionOverlay(Sprite rounded_sprite)
        {
            completion_overlay = CreateImage(
                "Completion Overlay",
                transform,
                rounded_sprite,
                new Color32(0x22, 0x9D, 0x8F, 0xD8));
            completion_image = completion_overlay.GetComponent<Image>();
            completion_image.raycastTarget = false;
            completion_group = completion_overlay.gameObject.AddComponent<
                CanvasGroup>();
            completion_group.blocksRaycasts = false;
            completion_text = CreateText(
                "Message",
                completion_overlay,
                27f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Color.white);
            Stretch(completion_text.rectTransform);
            completion_overlay.gameObject.SetActive(false);
        }

        void Update()
        {
            SyncTrackedTarget();
            UpdateCalloutAnimation();
            UpdateWarehouseAnimation();
            UpdateCompletion();

            if (focus.gameObject.activeSelf)
            {
                var wave = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
                focus.localScale = Vector3.one * Mathf.Lerp(1f, 1.035f, wave);
            }
        }

        void ShowAnimatedCallout(string signature)
        {
            callout_hiding = false;
            callout_group.blocksRaycasts = true;
            callout_group.interactable = true;

            if (!callout.gameObject.activeSelf || callout_signature != signature)
            {
                callout_signature = signature;
                callout_started_at = Time.unscaledTime;
                callout_group.alpha = 0f;
                callout.localScale = Vector3.one * 0.94f;
            }

            callout.gameObject.SetActive(true);
        }

        void SetAcknowledgeAction(bool uses_standard_acknowledgement)
        {
            acknowledge_button.Button.onClick.RemoveAllListeners();
            acknowledge_button.Button.onClick.AddListener(
                uses_standard_acknowledgement
                    ? () => Acknowledged?.Invoke()
                    : () => CameraControlsAcknowledged?.Invoke());
        }

        void UpdateCalloutAnimation()
        {
            if (!callout.gameObject.activeSelf)
                return;

            if (callout_hiding)
            {
                var exit_progress = Mathf.Clamp01(
                    (Time.unscaledTime - callout_hide_started_at)
                    / CalloutExitDuration);
                var exit_eased = InExpo(exit_progress);
                callout_group.alpha = Mathf.Lerp(
                    callout_hide_start_alpha,
                    0f,
                    exit_eased);
                callout.localScale = Vector3.Lerp(
                    callout_hide_start_scale,
                    Vector3.one * 0.96f,
                    exit_eased);

                if (exit_progress >= 1f)
                {
                    callout_hiding = false;
                    callout.gameObject.SetActive(false);
                }

                return;
            }

            var progress = Mathf.Clamp01(
                (Time.unscaledTime - callout_started_at)
                / CalloutAnimationDuration);
            var eased = OutExpo(progress);
            callout_group.alpha = eased;
            callout.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, eased);
        }

        void UpdateWarehouseAnimation()
        {
            if (!warehouse_backdrop.activeSelf)
                return;

            var entrance = Mathf.Clamp01(
                (Time.unscaledTime - warehouse_started_at) / 0.3f);
            var entrance_eased = OutExpo(entrance);
            warehouse_group.alpha = entrance_eased;
            warehouse_panel.localScale = Vector3.one
                * Mathf.Lerp(0.92f, 1f, entrance_eased);

        }

        void UpdateCompletion()
        {
            if (!completion_overlay.gameObject.activeSelf)
                return;

            SyncCompletion();
            var elapsed = Time.unscaledTime - completion_started_at;
            var exit_start = CompletionEnterDuration + CompletionHoldDuration;
            var end = exit_start + CompletionExitDuration;

            if (elapsed >= end)
            {
                completion_overlay.gameObject.SetActive(false);
                completion_target = null;
                CelebrationFinished?.Invoke();
                return;
            }

            if (elapsed < CompletionEnterDuration)
            {
                var eased = OutExpo(elapsed / CompletionEnterDuration);
                completion_group.alpha = eased;
                completion_text.rectTransform.localPosition =
                    new Vector3(Mathf.Lerp(-34f, 0f, eased), 0f);
                return;
            }

            if (elapsed < exit_start)
            {
                completion_group.alpha = 1f;
                completion_text.rectTransform.localPosition = Vector3.zero;
                return;
            }

            var exit = Mathf.Clamp01(
                (elapsed - exit_start) / CompletionExitDuration);
            var exit_eased = InExpo(exit);
            completion_group.alpha = 1f - exit_eased;
            completion_text.rectTransform.localPosition =
                new Vector3(Mathf.Lerp(0f, 34f, exit_eased), 0f);
        }

        void SyncTrackedTarget()
        {
            if (tracked_target == null || !callout.gameObject.activeSelf)
                return;

            var corners = new Vector3[4];
            tracked_target.GetWorldCorners(corners);
            var minimum = (Vector2)root.InverseTransformPoint(corners[0]);
            var maximum = (Vector2)root.InverseTransformPoint(corners[2]);
            var center = (minimum + maximum) * 0.5f;
            focus.anchoredPosition = center;
            focus.sizeDelta = maximum - minimum + Vector2.one * 12f;
            focus_graphic.CornerRadius = tracked_corner_radius + 6f;
            PositionCallout(center + tracked_offset);
        }

        void SyncCompletion()
        {
            if (completion_target == null)
                return;

            var corners = new Vector3[4];
            completion_target.GetWorldCorners(corners);
            var minimum = (Vector2)root.InverseTransformPoint(corners[0]);
            var maximum = (Vector2)root.InverseTransformPoint(corners[2]);
            completion_overlay.anchoredPosition = (minimum + maximum) * 0.5f;
            completion_overlay.sizeDelta = maximum - minimum;
            var target_image = completion_target.GetComponent<Image>();

            if (target_image != null)
                completion_image.pixelsPerUnitMultiplier =
                    target_image.pixelsPerUnitMultiplier;
        }

        void PositionCallout(Vector2 desired)
        {
            var half = callout.sizeDelta * 0.5f;
            var bounds = root.rect;
            callout.anchoredPosition = new Vector2(
                Mathf.Clamp(
                    desired.x,
                    bounds.xMin + half.x + 12f,
                    bounds.xMax - half.x - 12f),
                Mathf.Clamp(
                    desired.y,
                    bounds.yMin + half.y + 12f,
                    bounds.yMax - half.y - 12f));
        }

        static float OutExpo(float value)
        {
            value = Mathf.Clamp01(value);
            return value >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * value);
        }

        static float InExpo(float value)
        {
            value = Mathf.Clamp01(value);
            return value <= 0f ? 0f : Mathf.Pow(2f, 10f * value - 10f);
        }

        static GameObject CreateObject(string name, Transform parent)
        {
            var result = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer));
            result.transform.SetParent(parent, false);
            return result;
        }

        static RectTransform CreateImage(
            string name,
            Transform parent,
            Sprite sprite,
            Color color)
        {
            var result = CreateObject(name, parent);
            var image = result.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite == null ? Image.Type.Simple : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.color = color;
            return (RectTransform)result.transform;
        }

        static TMP_Text CreateText(
            string name,
            Transform parent,
            float size,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color)
        {
            var result = CreateObject(name, parent);
            var text = result.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void SetOffsets(
            RectTransform rect,
            float left,
            float bottom,
            float right,
            float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        static void AnchorTopLeft(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
