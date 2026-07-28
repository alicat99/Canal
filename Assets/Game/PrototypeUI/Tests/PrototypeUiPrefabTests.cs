using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI.Tests
{
    public sealed class PrototypeUiPrefabTests
    {
        const string PrefabFolder = "Assets/Game/PrototypeUI/Prefabs";
        const string ScenePath = "Assets/Game/Prototype/Prototype.unity";

        [Test]
        public void CommonPrefabs_ContainReusableViewComponents()
        {
            var button = LoadPrefab("UiButton");
            var progress = LoadPrefab("UiProgressBar");
            var input = LoadPrefab("UiInputField");

            Assert.That(button.GetComponent<UiButtonView>(), Is.Not.Null);
            Assert.That(button.GetComponent<Button>(), Is.Not.Null);
            Assert.That(progress.GetComponent<UiProgressBar>(), Is.Not.Null);
            Assert.That(progress.transform.Find("Fill"), Is.Not.Null);
            Assert.That(input.GetComponent<UiInputFieldView>(), Is.Not.Null);
        }

        [Test]
        public void ProgressBar_ClampsFillAmount()
        {
            var instance = Object.Instantiate(LoadPrefab("UiProgressBar"));
            var progress = instance.GetComponent<UiProgressBar>();

            progress.SetProgress(2f);
            Assert.That(progress.Progress, Is.EqualTo(1f));

            progress.SetProgress(-1f);
            Assert.That(progress.Progress, Is.Zero);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CargoRuleRow_BuildsBoundRule()
        {
            var instance = Object.Instantiate(LoadPrefab("CargoRuleEditorRow"));
            var row = instance.GetComponent<CargoRuleEditorRowView>();
            var item = new ItemDefinition("copper", "구리");
            var source = new CargoRule(
                item.Id,
                CargoOperation.Unload,
                2,
                7);

            row.Bind(item, source);
            var succeeded = row.TryBuildRule(out var result, out var error);

            Assert.That(succeeded, Is.True, error);
            Assert.That(result.ItemId, Is.EqualTo(item.Id));
            Assert.That(result.Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(result.MinimumOnVessel, Is.EqualTo(2));
            Assert.That(result.MaximumOnVessel, Is.EqualTo(7));

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void BuildingCard_BindsCatalogDefinition()
        {
            var instance = Object.Instantiate(LoadPrefab("BuildingCard"));
            var card = instance.GetComponent<BuildingCardView>();
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                2,
                1,
                SurfaceType.Land);

            card.Bind(definition, PrototypeUiPalette.Teal, true, _ => { });

            Assert.That(card.Definition, Is.SameAs(definition));
            Assert.That(
                instance.transform.Find("Building Name").GetComponent<Text>().text,
                Is.EqualTo("창고"));
            Assert.That(instance.GetComponent<UiButtonView>(), Is.Not.Null);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void HudPrefab_UsesTopLeftCardAndCommonNestedPrefabs()
        {
            var hud = LoadPrefab("PrototypeHud");
            var card = hud.transform.Find("Export Goal Card");
            var pause = card.Find("Pause");
            var time_progress = card.Find("Time Progress");
            var requirements = (RectTransform)card.Find("Requirements");
            var mode_rail = hud.transform.Find("Mode Rail");
            var route_panel = hud.transform.Find("Route Panel");
            var stop_panel = hud.transform.Find("Route Stop Panel");
            var cargo_modal = hud.transform.Find("Cargo Rule Modal");
            var build_panel = hud.transform.Find("Build Panel");
            var card_rect = (RectTransform)card;

            Assert.That(card_rect.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(card_rect.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(requirements.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(card.gameObject), Is.True);
            Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(pause.gameObject), Is.True);
            Assert.That(
                PrefabUtility.IsAnyPrefabInstanceRoot(time_progress.gameObject),
                Is.True);
            Assert.That(mode_rail.GetComponent<ModeRailView>(), Is.Not.Null);
            Assert.That(route_panel.GetComponent<RoutePanelView>(), Is.Not.Null);
            Assert.That(
                route_panel.Find("Route Search").GetComponent<UiInputFieldView>(),
                Is.Not.Null);
            Assert.That(
                stop_panel.GetComponent<RouteStopPanelView>(),
                Is.Not.Null);
            Assert.That(
                cargo_modal.GetComponent<CargoRuleModalView>(),
                Is.Not.Null);
            Assert.That(build_panel.GetComponent<BuildPanelView>(), Is.Not.Null);
        }

        [Test]
        public void PrototypeScene_UsesResolutionAdaptiveCanvas()
        {
            var existing_scene = SceneManager.GetSceneByPath(ScenePath);
            var scene_was_loaded = existing_scene.IsValid() && existing_scene.isLoaded;
            var scene = scene_was_loaded
                ? existing_scene
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                var canvas = FindRoot(scene, "Game UI");
                var scaler = canvas.GetComponent<CanvasScaler>();

                Assert.That(
                    scaler.uiScaleMode,
                    Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
                Assert.That(
                    scaler.referenceResolution,
                    Is.EqualTo(new Vector2(1920f, 1080f)));
                Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));
                Assert.That(canvas.transform.Find("Prototype HUD"), Is.Not.Null);
                Assert.That(FindRoot(scene, "EventSystem"), Is.Not.Null);
            }
            finally
            {
                if (!scene_was_loaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static GameObject LoadPrefab(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{PrefabFolder}/{name}.prefab");
        }

        static GameObject FindRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }

            return null;
        }
    }
}
