using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI.Editor
{
    public static class PrototypeUiPrefabBuilder
    {
        const string FeatureFolder = "Assets/Game/PrototypeUI";
        const string PrefabFolder = FeatureFolder + "/Prefabs";
        const string ScenePath = "Assets/Game/Prototype/Prototype.unity";

        [MenuItem("Canel/Prototype UI/Rebuild Prefabs and Scene")]
        public static void Rebuild()
        {
            EnsureFolders();

            var panel_prefab = BuildPanelPrefab();
            var button_prefab = BuildButtonPrefab();
            var progress_prefab = BuildProgressPrefab();
            var requirement_prefab = BuildRequirementPrefab(progress_prefab);
            var hud_prefab = BuildHudPrefab(
                panel_prefab,
                button_prefab,
                progress_prefab,
                requirement_prefab);

            InstallScene(hud_prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static GameObject BuildPanelPrefab()
        {
            var root = CreateUiObject("UI Panel", null);
            SetRect(root, Vector2.zero, new Vector2(360f, 320f));

            var image = root.AddComponent<Image>();
            image.color = PrototypeUiPalette.Surface;
            image.raycastTarget = true;

            var outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(
                PrototypeUiPalette.Ink.r,
                PrototypeUiPalette.Ink.g,
                PrototypeUiPalette.Ink.b,
                0.16f);
            outline.effectDistance = new Vector2(1f, -1f);

            return SavePrefab(root, "UiPanel.prefab");
        }

        static GameObject BuildButtonPrefab()
        {
            var root = CreateUiObject("UI Button", null);
            SetRect(root, Vector2.zero, new Vector2(104f, 42f));

            var image = root.AddComponent<Image>();
            image.color = PrototypeUiPalette.Cream;

            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.82f);
            colors.pressedColor = new Color(0.92f, 0.82f, 0.65f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var label = CreateText(
                "Label",
                root.transform,
                "버튼",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                PrototypeUiPalette.Ink);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);

            var view = root.AddComponent<UiButtonView>();
            SetReference(view, "button", button);
            SetReference(view, "background", image);
            SetReference(view, "label", label);
            SetColor(view, "normal_color", PrototypeUiPalette.Cream);
            SetColor(view, "selected_color", PrototypeUiPalette.Teal);
            SetColor(view, "normal_text_color", PrototypeUiPalette.Ink);
            SetColor(view, "selected_text_color", Color.white);

            return SavePrefab(root, "UiButton.prefab");
        }

        static GameObject BuildProgressPrefab()
        {
            var root = CreateUiObject("UI Progress Bar", null);
            SetRect(root, Vector2.zero, new Vector2(320f, 8f));

            var track = root.AddComponent<Image>();
            track.color = PrototypeUiPalette.Track;
            track.raycastTarget = false;

            var fill_object = CreateUiObject("Fill", root.transform);
            Stretch((RectTransform)fill_object.transform, Vector2.zero, Vector2.one);
            var fill = fill_object.AddComponent<Image>();
            fill.color = PrototypeUiPalette.Teal;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;

            var progress = root.AddComponent<UiProgressBar>();
            SetReference(progress, "fill", fill);

            return SavePrefab(root, "UiProgressBar.prefab");
        }

        static GameObject BuildRequirementPrefab(GameObject progress_prefab)
        {
            var root = CreateUiObject("Export Requirement Row", null);
            var root_rect = (RectTransform)root.transform;
            SetRect(root, Vector2.zero, new Vector2(328f, 48f));
            root_rect.pivot = new Vector2(0.5f, 1f);

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "화물",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(item_name.gameObject, new Vector2(-84f, -11f), new Vector2(160f, 22f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0 / 0",
                14,
                FontStyle.Normal,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.MutedInk);
            SetRect(quantity.gameObject, new Vector2(94f, -11f), new Vector2(140f, 22f));

            var progress_instance = InstantiatePrefab(progress_prefab, root.transform);
            progress_instance.name = "Progress";
            SetRect(progress_instance, new Vector2(0f, -34f), new Vector2(328f, 8f));

            var view = root.AddComponent<ExportRequirementRowView>();
            SetReference(view, "item_name", item_name);
            SetReference(view, "quantity", quantity);
            SetReference(
                view,
                "progress",
                progress_instance.GetComponent<UiProgressBar>());

            return SavePrefab(root, "ExportRequirementRow.prefab");
        }

        static GameObject BuildHudPrefab(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject progress_prefab,
            GameObject requirement_prefab)
        {
            var root = CreateUiObject("Prototype HUD", null);
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one);

            var card = InstantiatePrefab(panel_prefab, root.transform);
            card.name = "Export Goal Card";
            AnchorTopLeft(
                (RectTransform)card.transform,
                new Vector2(24f, -24f),
                new Vector2(380f, 330f));

            var title = CreateText(
                "Title",
                card.transform,
                "수출 목표",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(title.rectTransform, new Vector2(18f, -14f), new Vector2(150f, 28f));

            var order_index = CreateText(
                "Order Index",
                card.transform,
                "1 / 3",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.MutedInk);
            AnchorTopRight(
                order_index.rectTransform,
                new Vector2(-18f, -14f),
                new Vector2(90f, 28f));

            var order_name = CreateText(
                "Order Name",
                card.transform,
                "원료 구리",
                21,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                order_name.rectTransform,
                new Vector2(18f, -46f),
                new Vector2(330f, 30f));

            var requirements_root = CreateUiObject("Requirements", card.transform);
            var requirements_rect = (RectTransform)requirements_root.transform;
            AnchorTopLeft(
                requirements_rect,
                new Vector2(26f, -88f),
                new Vector2(328f, 108f));

            var time_label = CreateText(
                "Time Label",
                card.transform,
                "제한 시간",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                time_label.rectTransform,
                new Vector2(18f, -205f),
                new Vector2(100f, 24f));

            var remaining_time = CreateText(
                "Remaining Time",
                card.transform,
                "00:30",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.Ink);
            AnchorTopRight(
                remaining_time.rectTransform,
                new Vector2(-18f, -205f),
                new Vector2(100f, 24f));

            var time_progress_object = InstantiatePrefab(progress_prefab, card.transform);
            time_progress_object.name = "Time Progress";
            AnchorTopLeft(
                (RectTransform)time_progress_object.transform,
                new Vector2(18f, -235f),
                new Vector2(344f, 10f));
            time_progress_object.transform.Find("Fill").GetComponent<Image>().color =
                PrototypeUiPalette.Gold;

            var separator = CreateUiObject("Separator", card.transform);
            var separator_image = separator.AddComponent<Image>();
            separator_image.color = new Color(
                PrototypeUiPalette.Track.r,
                PrototypeUiPalette.Track.g,
                PrototypeUiPalette.Track.b,
                0.85f);
            separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)separator.transform,
                new Vector2(18f, -260f),
                new Vector2(344f, 1f));

            var pause_button = CreateButton(
                button_prefab,
                card.transform,
                "Pause",
                "일시정지",
                new Vector2(18f, -275f),
                new Vector2(108f, 38f));
            var play_button = CreateButton(
                button_prefab,
                card.transform,
                "Play",
                "재생",
                new Vector2(136f, -275f),
                new Vector2(108f, 38f));
            var fast_button = CreateButton(
                button_prefab,
                card.transform,
                "Fast",
                "4×",
                new Vector2(254f, -275f),
                new Vector2(108f, 38f));

            var card_view = card.AddComponent<ExportGoalCardView>();
            SetReference(card_view, "order_name", order_name);
            SetReference(card_view, "order_index", order_index);
            SetReference(card_view, "requirements_root", requirements_rect);
            SetReference(
                card_view,
                "requirement_prefab",
                requirement_prefab.GetComponent<ExportRequirementRowView>());
            SetReference(
                card_view,
                "time_progress",
                time_progress_object.GetComponent<UiProgressBar>());
            SetReference(card_view, "remaining_time", remaining_time);
            SetReference(card_view, "pause_button", pause_button);
            SetReference(card_view, "play_button", play_button);
            SetReference(card_view, "fast_button", fast_button);

            var controller = root.AddComponent<PrototypeHudController>();
            SetReference(controller, "export_goal_card", card_view);

            return SavePrefab(root, "PrototypeHud.prefab");
        }

        static UiButtonView CreateButton(
            GameObject button_prefab,
            Transform parent,
            string name,
            string label,
            Vector2 position,
            Vector2 size)
        {
            var instance = InstantiatePrefab(button_prefab, parent);
            instance.name = name;
            AnchorTopLeft((RectTransform)instance.transform, position, size);

            var view = instance.GetComponent<UiButtonView>();
            view.SetLabel(label);
            return view;
        }

        static void InstallScene(GameObject hud_prefab)
        {
            var scene = SceneManager.GetActiveScene();

            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            DestroyRoot(scene, "Game UI");
            DestroyRoot(scene, "EventSystem");

            var canvas_object = new GameObject(
                "Game UI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvas_object, scene);

            var canvas = canvas_object.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvas_object.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            var hud_instance = InstantiatePrefab(hud_prefab, canvas_object.transform);
            hud_instance.name = "Prototype HUD";
            Stretch((RectTransform)hud_instance.transform, Vector2.zero, Vector2.one);

            var event_system = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(event_system, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void DestroyRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    Object.DestroyImmediate(root);
            }
        }

        static GameObject SavePrefab(GameObject root, string file_name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                $"{PrefabFolder}/{file_name}");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            return instance;
        }

        static GameObject CreateUiObject(string name, Transform parent)
        {
            var game_object = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer));
            game_object.transform.SetParent(parent, false);
            return game_object;
        }

        static Text CreateText(
            string name,
            Transform parent,
            string value,
            int font_size,
            FontStyle font_style,
            TextAnchor alignment,
            Color color)
        {
            var game_object = CreateUiObject(name, parent);
            var text = game_object.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = font_size;
            text.fontStyle = font_style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        static void SetRect(GameObject game_object, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)game_object.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void AnchorTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void AnchorTopRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect, Vector2 anchor_min, Vector2 anchor_max)
        {
            rect.anchorMin = anchor_min;
            rect.anchorMax = anchor_max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        static void SetReference(
            Object target,
            string property_name,
            Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property_name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(
            Object target,
            string property_name,
            Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property_name).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder(FeatureFolder, "Prefabs");
        }
    }
}
