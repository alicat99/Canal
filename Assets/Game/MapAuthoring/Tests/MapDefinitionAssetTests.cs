using Canel.Game.MapAuthoring.Editor;
using Canel.Game.GridMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Canel.Game.MapAuthoring.Tests
{
    public sealed class MapDefinitionAssetTests
    {
        [Test]
        public void CreateMapState_CopiesPaintedDataAndExportPort()
        {
            var definition = ScriptableObject.CreateInstance<MapDefinitionAsset>();
            definition.Resize(4, 3);
            definition.SetSurface(new GridPosition(0, 0), SurfaceType.Sea);
            definition.SetSurface(new GridPosition(1, 0), SurfaceType.Sea);
            definition.SetSurface(new GridPosition(1, 2), SurfaceType.Water);
            definition.SetResource(new GridPosition(3, 2), "copper_ore");
            definition.SetTerrain(new GridPosition(3, 1), "rock");
            definition.SetExportPort(
                new GridPosition(1, 1),
                MapDirection.North);

            var map = definition.CreateMapState();

            Assert.That(map.Width, Is.EqualTo(4));
            Assert.That(map.Height, Is.EqualTo(3));
            Assert.That(
                map.GetSurface(new GridPosition(0, 0)),
                Is.EqualTo(SurfaceType.Sea));
            Assert.That(
                map.GetResource(new GridPosition(3, 2)).Value.Value,
                Is.EqualTo("copper_ore"));
            Assert.That(
                map.GetTerrain(new GridPosition(3, 1)).Value.Value,
                Is.EqualTo("rock"));
            Assert.That(
                map.GetBuilding(new GridPosition(1, 1)),
                Is.EqualTo("export_port"));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Resize_PreservesOverlappingPaintedTiles()
        {
            var definition = ScriptableObject.CreateInstance<MapDefinitionAsset>();
            definition.Resize(2, 2);
            definition.SetSurface(new GridPosition(1, 1), SurfaceType.Water);

            definition.Resize(3, 3);

            Assert.That(
                definition.GetSurface(new GridPosition(1, 1)),
                Is.EqualTo(SurfaceType.Water));
            Assert.That(
                definition.GetSurface(new GridPosition(2, 2)),
                Is.EqualTo(SurfaceType.Land));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Validation_RequiresCanalAndSeaOnExportPortBoundary()
        {
            var definition = ScriptableObject.CreateInstance<MapDefinitionAsset>();
            definition.Resize(3, 3);
            definition.SetExportPort(
                new GridPosition(1, 1),
                MapDirection.North);
            definition.SetSurface(new GridPosition(1, 2), SurfaceType.Water);

            Assert.That(definition.TryValidate(out var message), Is.False);
            Assert.That(message, Does.Contain("바다"));

            definition.SetSurface(new GridPosition(1, 0), SurfaceType.Sea);

            Assert.That(definition.TryValidate(out message), Is.True, message);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void InitialCamera_CanBeConfiguredPerMap()
        {
            var definition = ScriptableObject.CreateInstance<MapDefinitionAsset>();

            definition.ConfigureInitialCamera(
                true,
                new Vector2(9.5f, 6.25f),
                5.5f);

            Assert.That(definition.OverridesInitialCamera, Is.True);
            Assert.That(
                definition.InitialCameraPosition,
                Is.EqualTo(new Vector2(9.5f, 6.25f)));
            Assert.That(
                definition.InitialCameraOrthographicSize,
                Is.EqualTo(5.5f));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void SceneMenu_TargetScenesExist()
        {
            Assert.That(
                AssetDatabase.LoadAssetAtPath<SceneAsset>(
                    CanalSceneMenu.PrototypeScenePath),
                Is.Not.Null);
            Assert.That(
                AssetDatabase.LoadAssetAtPath<SceneAsset>(
                    CanalSceneMenu.MapEditorScenePath),
                Is.Not.Null);
        }
    }
}
