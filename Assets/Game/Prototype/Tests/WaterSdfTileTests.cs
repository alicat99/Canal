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
            Assert.That(tile_set.Atlas.width, Is.EqualTo(2304));
            Assert.That(tile_set.Atlas.height, Is.EqualTo(2376));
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

            for (var corner = 0;
                 corner < WaterCornerRadiusPolicy.ElbowOrientationCount;
                 corner++)
            for (var mask = 0; mask < 256; mask++)
            {
                if (WaterCornerRadiusPolicy.IsConcaveWaterCorner(
                        true,
                        (byte)mask,
                        (WaterTileCorner)corner))
                {
                    texture_rects.Add(
                        tile_set.GetWaterConcaveSprite(
                            (byte)mask,
                            (WaterTileCorner)corner).textureRect);
                }

                if (WaterCornerRadiusPolicy.IsConcaveWaterCorner(
                        false,
                        (byte)mask,
                        (WaterTileCorner)corner))
                {
                    texture_rects.Add(
                        tile_set.GetLandConcaveSprite(
                            (byte)mask,
                            (WaterTileCorner)corner).textureRect);
                }
            }

            for (var orientation = 0;
                 orientation
                 < WaterCornerRadiusPolicy.ElbowOrientationCount;
                 orientation++)
            {
                texture_rects.Add(
                    tile_set.GetElbowWaterSprite(
                        (WaterElbowOrientation)orientation).textureRect);
            }

            Assert.That(
                texture_rects,
                Has.Count.EqualTo(WaterSdfTileSet.SpriteCount));
        }

        [Test]
        public void CornerRadius_ExtendsOnlyForSimpleElbowPattern()
        {
            var north_west_elbow =
                (byte)((1 << 0) | (1 << 6));
            var conflicting_pattern =
                (byte)((1 << 0)
                    | (1 << 2)
                    | (1 << 4)
                    | (1 << 5)
                    | (1 << 7));

            Assert.That(
                WaterCornerRadiusPolicy.TryGetSimpleElbow(
                    north_west_elbow,
                    out var orientation),
                Is.True);
            Assert.That(
                orientation,
                Is.EqualTo(WaterElbowOrientation.NorthWest));
            Assert.That(
                WaterCornerRadiusPolicy.TryGetSimpleElbow(
                    conflicting_pattern,
                    out _),
                Is.False);
        }

        [Test]
        public void ExtendedElbow_UsesExactInnerAndOuterRadius()
        {
            var inner_land_mask =
                (byte)((1 << 2) | (1 << 3) | (1 << 4));
            var elbow_mask = (byte)((1 << 0) | (1 << 6));

            Assert.That(
                WaterCornerRadiusPolicy.TryEvaluateRoundedCorner(
                    false,
                    inner_land_mask,
                    WaterTileCorner.SouthEast,
                    new Vector2(0.4f, 0.01f),
                    WaterCornerRadiusPolicy.ExtendedRadius,
                    out var is_water),
                Is.True);
            Assert.That(is_water, Is.True);

            Assert.That(
                WaterCornerRadiusPolicy.TryEvaluateRoundedCorner(
                    true,
                    elbow_mask,
                    WaterTileCorner.SouthEast,
                    new Vector2(0.6f, 0.05f),
                    WaterCornerRadiusPolicy.ExtendedRadius,
                    out is_water),
                Is.True);
            Assert.That(is_water, Is.False);
        }

        [Test]
        public void Tilemap_ExtendsSimpleElbowAsOneMatchedShape()
        {
            var water_tile =
                Resources.Load<WaterSdfTile>("WaterSdfTile");
            var land_tile =
                Resources.Load<WaterSdfLandTile>("WaterSdfLandTile");
            var root = new GameObject("Elbow Tile Test", typeof(Grid));
            var tilemap_object = new GameObject(
                "Tilemap",
                typeof(Tilemap),
                typeof(TilemapRenderer));
            tilemap_object.transform.SetParent(root.transform, false);
            var tilemap = tilemap_object.GetComponent<Tilemap>();

            tilemap.SetTile(Vector3Int.zero, water_tile);
            tilemap.SetTile(Vector3Int.up, water_tile);
            tilemap.SetTile(Vector3Int.left, water_tile);
            tilemap.SetTile(
                new Vector3Int(-1, 1, 0),
                land_tile);
            tilemap.RefreshAllTiles();

            Assert.That(
                tilemap.GetSprite(Vector3Int.zero),
                Is.SameAs(
                    water_tile.TileSet.GetElbowWaterSprite(
                        WaterElbowOrientation.NorthWest)));
            Assert.That(
                tilemap.GetSprite(Vector3Int.up),
                Is.SameAs(
                    water_tile.TileSet.GetWaterConcaveSprite(
                        (byte)((1 << 4) | (1 << 5)),
                        WaterTileCorner.SouthWest)));
            Assert.That(
                tilemap.GetSprite(Vector3Int.left),
                Is.SameAs(
                    water_tile.TileSet.GetWaterConcaveSprite(
                        (byte)((1 << 1) | (1 << 2)),
                        WaterTileCorner.NorthEast)));
            Assert.That(
                tilemap.GetSprite(new Vector3Int(-1, 1, 0)),
                Is.SameAs(
                    land_tile.TileSet.GetLandConcaveSprite(
                        (byte)((1 << 2) | (1 << 3) | (1 << 4)),
                        WaterTileCorner.SouthEast)));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void Tilemap_KeepsConflictingPatternAtBaseRadius()
        {
            var water_tile =
                Resources.Load<WaterSdfTile>("WaterSdfTile");
            var land_tile =
                Resources.Load<WaterSdfLandTile>("WaterSdfLandTile");
            var root = new GameObject(
                "Conflicting Pattern Test",
                typeof(Grid));
            var tilemap_object = new GameObject(
                "Tilemap",
                typeof(Tilemap),
                typeof(TilemapRenderer));
            tilemap_object.transform.SetParent(root.transform, false);
            var tilemap = tilemap_object.GetComponent<Tilemap>();
            var water_positions = new[]
            {
                new Vector3Int(-1, 1, 0),
                Vector3Int.up,
                Vector3Int.zero,
                Vector3Int.right,
                new Vector3Int(-1, -1, 0),
                Vector3Int.down
            };

            foreach (var position in water_positions)
                tilemap.SetTile(position, water_tile);

            var north_east = new Vector3Int(1, 1, 0);
            tilemap.SetTile(north_east, land_tile);
            tilemap.RefreshAllTiles();

            const byte center_mask =
                (1 << 0) | (1 << 2) | (1 << 4) | (1 << 5) | (1 << 7);
            const byte land_mask = (1 << 4) | (1 << 5) | (1 << 6);
            Assert.That(
                tilemap.GetSprite(Vector3Int.zero),
                Is.SameAs(
                    water_tile.TileSet.GetWaterSprite(center_mask)));
            Assert.That(
                tilemap.GetSprite(north_east),
                Is.SameAs(
                    land_tile.TileSet.GetLandSprite(land_mask)));

            Object.DestroyImmediate(root);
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
            tilemap.SetTile(new Vector3Int(1, 1, 0), tile);

            var expected_mask =
                (byte)((1 << 0) | (1 << 1) | (1 << 2));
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
            tilemap.SetTile(new Vector3Int(2, -1, 0), water_tile);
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
