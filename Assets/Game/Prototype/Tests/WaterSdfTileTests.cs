using System.Collections.Generic;
using Canel.Game.Prototype.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Canel.Game.Prototype.Tests
{
    public sealed class WaterSdfTileTests
    {
        [Test]
        public void TileSet_ProvidesEveryEightNeighborMaskFromOneAtlas()
        {
            var tile_set = Resources.Load<WaterSdfTileSet>("WaterSdfTileSet");
            var texture_rects = new HashSet<Rect>();

            Assert.That(tile_set, Is.Not.Null);
            Assert.That(tile_set.Atlas, Is.Not.Null);
            Assert.That(tile_set.Atlas.width, Is.EqualTo(1152));
            Assert.That(tile_set.Atlas.height, Is.EqualTo(2304));
            Assert.That(tile_set.Atlas.mipmapCount, Is.EqualTo(1));
            Assert.That(tile_set.Atlas.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(tile_set.CornerRadius, Is.EqualTo(0.5f));
            Assert.That(tile_set.ExtendedCornerRadius, Is.EqualTo(0.8f));

            for (var mask = 0; mask < 256; mask++)
            {
                var sprite = tile_set.GetSprite((byte)mask);
                Assert.That(sprite, Is.Not.Null, $"Mask {mask}");
                texture_rects.Add(sprite.textureRect);
                var land_sprite = tile_set.GetLandSprite((byte)mask);
                Assert.That(land_sprite, Is.Not.Null, $"Land mask {mask}");
                texture_rects.Add(land_sprite.textureRect);
            }

            Assert.That(texture_rects, Has.Count.EqualTo(512));
        }

        [Test]
        public void CornerRadius_ExtendsOnlyForThreeWaterConcaveCorner()
        {
            var concave_mask =
                (byte)((1 << 2) | (1 << 3) | (1 << 4));
            var two_water_mask = (byte)((1 << 2) | (1 << 4));

            Assert.That(
                WaterCornerRadiusPolicy.CanUseExtendedRadius(
                    false,
                    concave_mask,
                    WaterTileCorner.SouthEast),
                Is.True);
            Assert.That(
                WaterCornerRadiusPolicy.CanUseExtendedRadius(
                    false,
                    two_water_mask,
                    WaterTileCorner.SouthEast),
                Is.False);
            Assert.That(
                WaterCornerRadiusPolicy.HasExtendedCorner(
                    true,
                    0),
                Is.False);
        }

        [Test]
        public void ExtendedCorner_UsesExactRadiusForLShapedWater()
        {
            var concave_mask =
                (byte)((1 << 2) | (1 << 3) | (1 << 4));

            Assert.That(
                WaterCornerRadiusPolicy.TryEvaluateExtendedCorner(
                    false,
                    concave_mask,
                    WaterTileCorner.SouthEast,
                    new Vector2(0.4f, 0.01f),
                    out var is_water),
                Is.True);
            Assert.That(is_water, Is.True);

            Assert.That(
                WaterCornerRadiusPolicy.TryEvaluateExtendedCorner(
                    false,
                    concave_mask,
                    WaterTileCorner.SouthEast,
                    new Vector2(0.2f, 0.01f),
                    out is_water),
                Is.True);
            Assert.That(is_water, Is.False);
        }

        [Test]
        public void Tile_UsesClockwiseEightNeighborMask()
        {
            var tile = Resources.Load<WaterSdfTile>("WaterSdfTile");
            var root = new GameObject("Water Tile Test", typeof(Grid));
            var tilemap_object = new GameObject(
                "Tilemap",
                typeof(Tilemap),
                typeof(TilemapRenderer));
            tilemap_object.transform.SetParent(root.transform, false);
            var tilemap = tilemap_object.GetComponent<Tilemap>();

            tilemap.SetTile(Vector3Int.zero, tile);
            tilemap.SetTile(Vector3Int.up, tile);
            tilemap.SetTile(new Vector3Int(1, 0, 0), tile);

            var expected_mask = (byte)((1 << 0) | (1 << 2));
            Assert.That(
                tilemap.GetSprite(Vector3Int.zero),
                Is.SameAs(tile.TileSet.GetSprite(expected_mask)));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void LandTile_UsesOnlyActualWaterTilesForItsMask()
        {
            var water_tile = Resources.Load<WaterSdfTile>("WaterSdfTile");
            var land_tile =
                Resources.Load<WaterSdfLandTile>("WaterSdfLandTile");
            var root = new GameObject("Land Tile Test", typeof(Grid));
            var tilemap_object = new GameObject(
                "Tilemap",
                typeof(Tilemap),
                typeof(TilemapRenderer));
            tilemap_object.transform.SetParent(root.transform, false);
            var tilemap = tilemap_object.GetComponent<Tilemap>();

            tilemap.SetTile(Vector3Int.zero, land_tile);
            tilemap.SetTile(new Vector3Int(1, 0, 0), water_tile);
            tilemap.SetTile(new Vector3Int(1, -1, 0), water_tile);
            tilemap.SetTile(new Vector3Int(0, -1, 0), water_tile);
            tilemap.SetTile(new Vector3Int(-1, 0, 0), land_tile);

            var expected_mask =
                (byte)((1 << 2) | (1 << 3) | (1 << 4));
            Assert.That(
                tilemap.GetSprite(Vector3Int.zero),
                Is.SameAs(land_tile.TileSet.GetLandSprite(expected_mask)));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WaterMaterial_ExposesDistanceAndReflectionControls()
        {
            var material = Resources.Load<Material>("WaterSurfaceMaterial");

            Assert.That(material, Is.Not.Null);
            Assert.That(
                material.shader.name,
                Is.EqualTo("Canel/Prototype/Water Surface"));
            Assert.That(material.HasProperty("_SdfRange"), Is.True);
            Assert.That(material.HasProperty("_BankWidth"), Is.True);
            Assert.That(material.HasProperty("_ShallowWidth"), Is.True);
            Assert.That(material.HasProperty("_ReflectionStrength"), Is.True);
            Assert.That(material.HasProperty("_ReflectionScale"), Is.True);
            Assert.That(material.HasProperty("_ReflectionSpeed"), Is.True);
        }
    }
}
