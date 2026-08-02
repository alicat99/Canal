using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        RectTransform root;
        RectTransform focus;
        RectTransform callout;
        TMP_Text callout_text;
        UiButtonView acknowledge_button;
        GameObject warehouse_backdrop;
        RectTransform cargo_left;
        RectTransform cargo_right;
        TMP_Text celebration;
        RectTransform tracked_target;
        RectTransform celebration_target;
        Vector2 tracked_offset;
        float celebration_started_at = float.NegativeInfinity;

        public event Action Acknowledged;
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
            bool can_acknowledge = false)
        {
            tracked_target = target;
            tracked_offset = offset;
            callout_text.text = message;
            acknowledge_button.gameObject.SetActive(can_acknowledge);
            callout.sizeDelta = new Vector2(330f, can_acknowledge ? 112f : 86f);
            callout_text.rectTransform.offsetMin = new Vector2(
                18f,
                can_acknowledge ? 50f : 18f);
            callout.gameObject.SetActive(true);
            focus.gameObject.SetActive(target != null);
            SyncTrackedTarget();
        }

        public void ShowWorldCallout(
            string message,
            Vector2 screen_point,
            Vector2 offset)
        {
            tracked_target = null;
            tracked_offset = offset;
            callout_text.text = message;
            callout_text.rectTransform.offsetMin = new Vector2(18f, 18f);
            acknowledge_button.gameObject.SetActive(false);
            callout.sizeDelta = new Vector2(350f, 92f);
            callout.gameObject.SetActive(true);
            focus.gameObject.SetActive(true);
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
            callout.gameObject.SetActive(false);
            focus.gameObject.SetActive(false);
        }

        public void ShowWarehouseExplanation()
        {
            HideCallout();
            warehouse_backdrop.SetActive(true);
            warehouse_backdrop.transform.SetAsLastSibling();
        }

        public void HideWarehouseExplanation()
        {
            warehouse_backdrop.SetActive(false);
        }

        public void ShowCelebration(RectTransform target, string message)
        {
            celebration_target = target;
            celebration.text = message;
            celebration_started_at = Time.unscaledTime;
            celebration.gameObject.SetActive(true);
            SyncCelebration();
        }

        void Build(Sprite rounded_sprite, UiButtonView button_template)
        {
            focus = (RectTransform)CreateObject(
                "Focus",
                transform).transform;
            BuildFocusBorder(focus);
            focus.gameObject.SetActive(false);

            callout = CreateImage(
                "Callout",
                transform,
                rounded_sprite,
                new Color(0.18f, 0.2f, 0.2f, 0.91f));
            callout.GetComponent<Image>().raycastTarget = false;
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
            celebration = CreateText(
                "Goal Celebration",
                transform,
                28f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.TealInk);
            celebration.rectTransform.sizeDelta = new Vector2(340f, 52f);
            celebration.gameObject.SetActive(false);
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

            var panel = CreateImage(
                "Panel",
                backdrop,
                rounded_sprite,
                PrototypeUiPalette.Surface);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(600f, 350f);

            var title = CreateText(
                "Title",
                panel,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(title.rectTransform, new Vector2(28f, -22f), new Vector2(500f, 34f));
            title.text = "창고 연구 완료";

            var body = CreateText(
                "Body",
                panel,
                17f,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(body.rectTransform, new Vector2(28f, -64f), new Vector2(544f, 52f));
            body.text = "창고를 통해 선박 간 아이템을 교환할 수 있습니다.";

            var diagram = CreateImage(
                "Diagram",
                panel,
                rounded_sprite,
                new Color(0.88f, 0.87f, 0.8f, 0.58f));
            AnchorTopLeft(diagram, new Vector2(28f, -126f), new Vector2(544f, 132f));
            BuildDiagramNode(diagram, rounded_sprite, new Vector2(72f, -66f), "선박");
            BuildDiagramNode(diagram, rounded_sprite, new Vector2(272f, -66f), "창고");
            BuildDiagramNode(diagram, rounded_sprite, new Vector2(472f, -66f), "선박");
            cargo_left = BuildCargo(diagram, rounded_sprite, new Vector2(132f, -66f));
            cargo_right = BuildCargo(diagram, rounded_sprite, new Vector2(332f, -66f));

            var close = Instantiate(button_template, panel);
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
                new Vector2(458f, -286f),
                new Vector2(114f, 42f));
            warehouse_backdrop.SetActive(false);
        }

        void Update()
        {
            SyncTrackedTarget();
            AnimateWarehouseDiagram();
            UpdateCelebration();

            if (focus.gameObject.activeSelf)
            {
                var wave = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
                focus.localScale = Vector3.one * Mathf.Lerp(1f, 1.045f, wave);
            }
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
            PositionCallout(center + tracked_offset);
        }

        void PositionCallout(Vector2 desired)
        {
            var half = callout.sizeDelta * 0.5f;
            var bounds = root.rect;
            callout.anchoredPosition = new Vector2(
                Mathf.Clamp(desired.x, bounds.xMin + half.x + 12f, bounds.xMax - half.x - 12f),
                Mathf.Clamp(desired.y, bounds.yMin + half.y + 12f, bounds.yMax - half.y - 12f));
        }

        void AnimateWarehouseDiagram()
        {
            if (!warehouse_backdrop.activeSelf)
                return;

            var phase = Mathf.Repeat(Time.unscaledTime * 0.32f, 1f);
            cargo_left.anchoredPosition = new Vector2(
                Mathf.Lerp(132f, 260f, Smooth(phase)),
                -66f);
            cargo_right.anchoredPosition = new Vector2(
                Mathf.Lerp(412f, 284f, Smooth(phase)),
                -66f);
        }

        void UpdateCelebration()
        {
            if (!celebration.gameObject.activeSelf)
                return;

            var elapsed = Time.unscaledTime - celebration_started_at;

            if (elapsed >= 1.8f)
            {
                celebration.gameObject.SetActive(false);
                celebration_target = null;
                return;
            }

            SyncCelebration();
            var fade = elapsed < 0.2f
                ? elapsed / 0.2f
                : Mathf.Clamp01((1.8f - elapsed) / 0.4f);
            celebration.alpha = fade;
            celebration.rectTransform.localScale = Vector3.one
                * Mathf.Lerp(0.82f, 1f, Smooth(Mathf.Clamp01(elapsed / 0.25f)));
        }

        void SyncCelebration()
        {
            if (celebration_target == null)
                return;

            var corners = new Vector3[4];
            celebration_target.GetWorldCorners(corners);
            var top = (Vector2)root.InverseTransformPoint(
                (corners[1] + corners[2]) * 0.5f);
            celebration.rectTransform.anchoredPosition = top + new Vector2(0f, -36f);
        }

        static RectTransform BuildCargo(
            Transform parent,
            Sprite rounded_sprite,
            Vector2 position)
        {
            var cargo = CreateImage(
                "Cargo",
                parent,
                rounded_sprite,
                PrototypeUiPalette.Coral);
            cargo.anchorMin = cargo.anchorMax = new Vector2(0f, 1f);
            cargo.pivot = new Vector2(0.5f, 0.5f);
            cargo.anchoredPosition = position;
            cargo.sizeDelta = Vector2.one * 24f;
            cargo.GetComponent<Image>().raycastTarget = false;
            return cargo;
        }

        static void BuildFocusBorder(Transform parent)
        {
            AddFocusEdge(parent, "Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -3f));
            AddFocusEdge(parent, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 3f));
            AddFocusEdge(parent, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(3f, 0f));
            AddFocusEdge(parent, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-3f, 0f));
        }

        static void AddFocusEdge(
            Transform parent,
            string name,
            Vector2 anchor_min,
            Vector2 anchor_max,
            Vector2 anchored_position)
        {
            var edge = CreateImage(
                name,
                parent,
                null,
                new Color(1f, 1f, 1f, 0.9f));
            edge.anchorMin = anchor_min;
            edge.anchorMax = anchor_max;
            edge.pivot = (anchor_min + anchor_max) * 0.5f;
            edge.anchoredPosition = anchored_position;
            edge.sizeDelta = anchor_min.x == anchor_max.x
                ? new Vector2(6f, 0f)
                : new Vector2(0f, 6f);
            edge.GetComponent<Image>().raycastTarget = false;
        }

        static void BuildDiagramNode(
            Transform parent,
            Sprite rounded_sprite,
            Vector2 position,
            string label)
        {
            var node = CreateImage(
                label,
                parent,
                rounded_sprite,
                label == "창고" ? PrototypeUiPalette.Teal : Color.white);
            node.anchorMin = node.anchorMax = new Vector2(0f, 1f);
            node.pivot = new Vector2(0.5f, 0.5f);
            node.anchoredPosition = position;
            node.sizeDelta = new Vector2(86f, 58f);
            var text = CreateText(
                "Label",
                node,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                label == "창고" ? Color.white : PrototypeUiPalette.Ink);
            Stretch(text.rectTransform);
        }

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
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
