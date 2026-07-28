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
            Assert.That(tile_set.Atlas.height, Is.EqualTo(1152));
            Assert.That(tile_set.Atlas.mipmapCount, Is.EqualTo(1));
            Assert.That(tile_set.Atlas.filterMode, Is.EqualTo(FilterMode.Bilinear));

            for (var mask = 0; mask < 256; mask++)
            {
                var sprite = tile_set.GetSprite((byte)mask);
                Assert.That(sprite, Is.Not.Null, $"Mask {mask}");
                texture_rects.Add(sprite.textureRect);
            }

            Assert.That(texture_rects, Has.Count.EqualTo(256));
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
