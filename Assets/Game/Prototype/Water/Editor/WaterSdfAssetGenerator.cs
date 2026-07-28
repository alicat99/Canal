using System.IO;
using UnityEditor;
using UnityEngine;

namespace Canel.Game.Prototype.Water.Editor
{
    public static class WaterSdfAssetGenerator
    {
        public const string AtlasPath =
            "Assets/Game/Prototype/Water/Resources/WaterSdfAtlas.png";
        public const string TileSetPath =
            "Assets/Game/Prototype/Water/Resources/WaterSdfTileSet.asset";
        public const string TilePath =
            "Assets/Game/Prototype/Water/Resources/WaterSdfTile.asset";
        public const string LandTilePath =
            "Assets/Game/Prototype/Water/Resources/WaterSdfLandTile.asset";
        public const string MaterialPath =
            "Assets/Game/Prototype/Water/Resources/WaterSurfaceMaterial.mat";

        const string ShaderPath =
            "Assets/Game/Prototype/Water/Shaders/WaterSurface.shader";
        const int TileResolution = 64;
        const int Padding = 4;
        const int Columns = 32;
        const int NeighborMaskCount = 256;
        const float SdfRange = 0.5f;
        const float DistanceInfinity = 1e20f;
        const int SmoothingPassCount = 2;
        static readonly int BaseSmoothingBoxRadius = BoxRadius(
            WaterCornerRadiusPolicy.BaseRadius);
        static readonly int ExtendedCornerPixelRadius = Mathf.CeilToInt(
            WaterCornerRadiusPolicy.ExtendedRadius * TileResolution);

        [MenuItem("Canel/Prototype/Regenerate Water SDF Assets")]
        public static void Generate()
        {
            EnsureFolders();
            GenerateAtlas();
            AssetDatabase.ImportAsset(
                AtlasPath,
                ImportAssetOptions.ForceSynchronousImport);
            ConfigureAtlasImporter();
            AssetDatabase.ImportAsset(
                AtlasPath,
                ImportAssetOptions.ForceUpdate);

            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            var tile_set = LoadOrCreate<WaterSdfTileSet>(TileSetPath);
            tile_set.Configure(
                atlas,
                TileResolution,
                Padding,
                Columns,
                SdfRange,
                WaterCornerRadiusPolicy.BaseRadius,
                WaterCornerRadiusPolicy.ExtendedRadius);
            EditorUtility.SetDirty(tile_set);

            var tile = LoadOrCreate<WaterSdfTile>(TilePath);
            tile.Configure(tile_set);
            EditorUtility.SetDirty(tile);

            var land_tile = LoadOrCreate<WaterSdfLandTile>(LandTilePath);
            land_tile.Configure(tile_set);
            EditorUtility.SetDirty(land_tile);

            CreateOrUpdateMaterial();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void GenerateAtlas()
        {
            var slot_size = TileResolution + Padding * 2;
            var rows = Mathf.CeilToInt(
                (float)WaterSdfTileSet.SpriteCount / Columns);
            var atlas = new Texture2D(
                slot_size * Columns,
                slot_size * rows,
                TextureFormat.RGBA32,
                false,
                true);
            var pixels = new Color32[atlas.width * atlas.height];

            for (var mask = 0; mask < NeighborMaskCount; mask++)
            {
                WriteSlot(
                    pixels,
                    atlas.width,
                    slot_size,
                    mask,
                    (byte)mask,
                    true);
                WriteSlot(
                    pixels,
                    atlas.width,
                    slot_size,
                    NeighborMaskCount + mask,
                    (byte)mask,
                    false);
            }

            WriteConcaveVariants(pixels, atlas.width, slot_size, true);
            WriteConcaveVariants(pixels, atlas.width, slot_size, false);
            WriteElbowVariants(pixels, atlas.width, slot_size);

            atlas.SetPixels32(pixels);
            atlas.Apply(false, false);
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);
        }

        static void WriteConcaveVariants(
            Color32[] atlas_pixels,
            int atlas_width,
            int slot_size,
            bool center_is_water)
        {
            for (var corner = 0;
                 corner < WaterCornerRadiusPolicy.ElbowOrientationCount;
                 corner++)
            for (var mask = 0; mask < NeighborMaskCount; mask++)
            {
                if (!WaterCornerRadiusPolicy.IsConcaveWaterCorner(
                        center_is_water,
                        (byte)mask,
                        (WaterTileCorner)corner))
                {
                    continue;
                }

                var index = center_is_water
                    ? WaterSdfTileSet.GetWaterConcaveSpriteIndex(
                        (byte)mask,
                        (WaterTileCorner)corner)
                    : WaterSdfTileSet.GetLandConcaveSpriteIndex(
                        (byte)mask,
                        (WaterTileCorner)corner);
                WriteSlot(
                    atlas_pixels,
                    atlas_width,
                    slot_size,
                    index,
                    (byte)mask,
                    center_is_water,
                    (WaterTileCorner)corner);
            }
        }

        static void WriteElbowVariants(
            Color32[] atlas_pixels,
            int atlas_width,
            int slot_size)
        {
            for (var index = 0;
                 index < WaterCornerRadiusPolicy.ElbowOrientationCount;
                 index++)
            {
                var orientation = (WaterElbowOrientation)index;
                WriteSlot(
                    atlas_pixels,
                    atlas_width,
                    slot_size,
                    WaterSdfTileSet.GetElbowWaterSpriteIndex(orientation),
                    WaterCornerRadiusPolicy.GetSimpleElbowMask(orientation),
                    true,
                    WaterCornerRadiusPolicy.GetElbowInnerCorner(
                        orientation),
                    WaterCornerRadiusPolicy.GetElbowOuterCorner(
                        orientation));
            }
        }

        static void WriteSlot(
            Color32[] atlas_pixels,
            int atlas_width,
            int slot_size,
            int index,
            byte mask,
            bool center_is_water,
            WaterTileCorner? first_extended_corner = null,
            WaterTileCorner? second_extended_corner = null)
        {
            var column = index % Columns;
            var row = index / Columns;
            WriteMask(
                atlas_pixels,
                atlas_width,
                column * slot_size,
                row * slot_size,
                slot_size,
                mask,
                center_is_water,
                first_extended_corner,
                second_extended_corner);
        }

        static void WriteMask(
            Color32[] atlas_pixels,
            int atlas_width,
            int origin_x,
            int origin_y,
            int slot_size,
            byte mask,
            bool center_is_water,
            WaterTileCorner? first_extended_corner,
            WaterTileCorner? second_extended_corner)
        {
            var occupied = BuildOccupancy(mask, center_is_water);
            var margin =
                Mathf.CeilToInt(SdfRange * TileResolution)
                + Padding
                + ExtendedCornerPixelRadius
                + 2;
            var field_size = TileResolution + margin * 2;
            var raw_water = new float[field_size * field_size];

            for (var y = 0; y < field_size; y++)
            for (var x = 0; x < field_size; x++)
            {
                var point = new Vector2(
                    (x - margin + 0.5f) / TileResolution,
                    (y - margin + 0.5f) / TileResolution);
                raw_water[y * field_size + x] =
                    IsOccupied(point, occupied) ? 1f : 0f;
            }

            var base_water = Smooth(
                raw_water,
                field_size,
                BaseSmoothingBoxRadius,
                SmoothingPassCount);
            var water_mask = new bool[raw_water.Length];

            for (var index = 0; index < water_mask.Length; index++)
            {
                var field_x = index % field_size;
                var field_y = index / field_size;
                var point = new Vector2(
                    (field_x - margin + 0.5f) / TileResolution,
                    (field_y - margin + 0.5f) / TileResolution);
                water_mask[index] = TryEvaluateExtendedCorners(
                    point,
                    center_is_water,
                    mask,
                    first_extended_corner,
                    second_extended_corner,
                    out var extended_is_water)
                    ? extended_is_water
                    : base_water[index] >= 0.5f;
            }

            var distance_to_water =
                SquaredDistanceTransform(water_mask, field_size);
            var land_mask = new bool[water_mask.Length];

            for (var index = 0; index < water_mask.Length; index++)
                land_mask[index] = !water_mask[index];

            var distance_to_land =
                SquaredDistanceTransform(land_mask, field_size);

            for (var pixel_y = 0; pixel_y < slot_size; pixel_y++)
            for (var pixel_x = 0; pixel_x < slot_size; pixel_x++)
            {
                var field_x = margin - Padding + pixel_x;
                var field_y = margin - Padding + pixel_y;
                var field_index = field_y * field_size + field_x;
                var is_water = water_mask[field_index];
                var squared_distance = is_water
                    ? distance_to_land[field_index]
                    : distance_to_water[field_index];
                var pixel_distance =
                    Mathf.Sqrt(squared_distance) - 0.5f;
                var distance = (is_water ? pixel_distance : -pixel_distance)
                    / TileResolution;
                var encoded = Mathf.Clamp01(
                    0.5f + Mathf.Clamp(distance, -SdfRange, SdfRange)
                    / (2f * SdfRange));
                var channel = (byte)Mathf.RoundToInt(encoded * 255f);
                atlas_pixels[
                    (origin_y + pixel_y) * atlas_width
                    + origin_x + pixel_x] =
                    new Color32(channel, channel, channel, 255);
            }
        }

        static float[] SquaredDistanceTransform(
            bool[] features,
            int size)
        {
            var has_feature = false;

            foreach (var feature in features)
            {
                if (!feature)
                    continue;

                has_feature = true;
                break;
            }

            var result = new float[features.Length];

            if (!has_feature)
            {
                for (var index = 0; index < result.Length; index++)
                    result[index] = DistanceInfinity;

                return result;
            }

            var intermediate = new float[features.Length];
            var source = new float[size];
            var destination = new float[size];
            var envelope_indices = new int[size];
            var envelope_ranges = new float[size + 1];

            for (var x = 0; x < size; x++)
            {
                for (var y = 0; y < size; y++)
                {
                    source[y] = features[y * size + x]
                        ? 0f
                        : DistanceInfinity;
                }

                DistanceTransform1D(
                    source,
                    destination,
                    envelope_indices,
                    envelope_ranges,
                    size);

                for (var y = 0; y < size; y++)
                    intermediate[y * size + x] = destination[y];
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                    source[x] = intermediate[y * size + x];

                DistanceTransform1D(
                    source,
                    destination,
                    envelope_indices,
                    envelope_ranges,
                    size);

                for (var x = 0; x < size; x++)
                    result[y * size + x] = destination[x];
            }

            return result;
        }

        static void DistanceTransform1D(
            float[] source,
            float[] destination,
            int[] envelope_indices,
            float[] envelope_ranges,
            int length)
        {
            var first_feature = -1;

            for (var index = 0; index < length; index++)
            {
                if (source[index] >= DistanceInfinity * 0.5f)
                    continue;

                first_feature = index;
                break;
            }

            if (first_feature < 0)
            {
                for (var index = 0; index < length; index++)
                    destination[index] = DistanceInfinity;

                return;
            }

            var envelope_count = 0;
            envelope_indices[0] = first_feature;
            envelope_ranges[0] = float.NegativeInfinity;
            envelope_ranges[1] = float.PositiveInfinity;

            for (var candidate = first_feature + 1;
                 candidate < length;
                 candidate++)
            {
                if (source[candidate] >= DistanceInfinity * 0.5f)
                    continue;

                var intersection = Intersection(
                    source,
                    candidate,
                    envelope_indices[envelope_count]);

                while (intersection <= envelope_ranges[envelope_count])
                {
                    envelope_count--;
                    intersection = Intersection(
                        source,
                        candidate,
                        envelope_indices[envelope_count]);
                }

                envelope_count++;
                envelope_indices[envelope_count] = candidate;
                envelope_ranges[envelope_count] = intersection;
                envelope_ranges[envelope_count + 1] =
                    float.PositiveInfinity;
            }

            envelope_count = 0;

            for (var position = 0; position < length; position++)
            {
                while (envelope_ranges[envelope_count + 1] < position)
                    envelope_count++;

                var feature = envelope_indices[envelope_count];
                var offset = position - feature;
                destination[position] =
                    offset * offset + source[feature];
            }
        }

        static float Intersection(
            float[] source,
            int first,
            int second)
        {
            return (
                source[first] + first * first
                - source[second] - second * second)
                / (2f * first - 2f * second);
        }

        static bool[,] BuildOccupancy(
            byte mask,
            bool center_is_water)
        {
            var occupied = new bool[3, 3];
            occupied[1, 1] = center_is_water;

            for (var index = 0;
                 index < WaterCornerRadiusPolicy.NeighborCount;
                 index++)
            {
                if ((mask & (1 << index)) == 0)
                    continue;

                var offset =
                    WaterCornerRadiusPolicy.GetNeighborOffset(index);
                occupied[offset.x + 1, offset.y + 1] = true;
            }

            return occupied;
        }

        static bool TryEvaluateExtendedCorners(
            Vector2 point,
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner? first_corner,
            WaterTileCorner? second_corner,
            out bool is_water)
        {
            var first_water = false;
            var first = first_corner.HasValue
                && WaterCornerRadiusPolicy.TryEvaluateRoundedCorner(
                    center_is_water,
                    neighbor_mask,
                    first_corner.Value,
                    point,
                    WaterCornerRadiusPolicy.ExtendedRadius,
                    out first_water);
            var second_water = false;
            var second = second_corner.HasValue
                && WaterCornerRadiusPolicy.TryEvaluateRoundedCorner(
                    center_is_water,
                    neighbor_mask,
                    second_corner.Value,
                    point,
                    WaterCornerRadiusPolicy.ExtendedRadius,
                    out second_water);

            is_water = first && first_water
                || second && second_water;
            return first || second;
        }

        static int BoxRadius(float corner_radius)
        {
            return Mathf.CeilToInt(
                corner_radius
                * TileResolution
                / SmoothingPassCount);
        }

        static bool IsOccupied(Vector2 point, bool[,] occupied)
        {
            var cell_x = Mathf.FloorToInt(point.x);
            var cell_y = Mathf.FloorToInt(point.y);

            if (cell_x < -1
                || cell_x > 1
                || cell_y < -1
                || cell_y > 1)
            {
                return false;
            }

            return occupied[cell_x + 1, cell_y + 1];
        }

        static float[] Smooth(
            float[] source,
            int size,
            int radius,
            int pass_count)
        {
            var current = source;
            var horizontal = new float[source.Length];
            var vertical = new float[source.Length];

            for (var pass = 0; pass < pass_count; pass++)
            {
                BoxBlurHorizontal(current, horizontal, size, radius);
                BoxBlurVertical(horizontal, vertical, size, radius);

                if (pass < pass_count - 1)
                {
                    current = vertical;
                    vertical = new float[source.Length];
                }
            }

            return vertical;
        }

        static void BoxBlurHorizontal(
            float[] source,
            float[] destination,
            int size,
            int radius)
        {
            var window_size = radius * 2 + 1;

            for (var y = 0; y < size; y++)
            {
                var sum = 0f;

                for (var x = -radius; x <= radius; x++)
                {
                    if (x >= 0 && x < size)
                        sum += source[y * size + x];
                }

                for (var x = 0; x < size; x++)
                {
                    destination[y * size + x] = sum / window_size;
                    var leaving = x - radius;
                    var entering = x + radius + 1;

                    if (leaving >= 0)
                        sum -= source[y * size + leaving];

                    if (entering < size)
                        sum += source[y * size + entering];
                }
            }
        }

        static void BoxBlurVertical(
            float[] source,
            float[] destination,
            int size,
            int radius)
        {
            var window_size = radius * 2 + 1;

            for (var x = 0; x < size; x++)
            {
                var sum = 0f;

                for (var y = -radius; y <= radius; y++)
                {
                    if (y >= 0 && y < size)
                        sum += source[y * size + x];
                }

                for (var y = 0; y < size; y++)
                {
                    destination[y * size + x] = sum / window_size;
                    var leaving = y - radius;
                    var entering = y + radius + 1;

                    if (leaving >= 0)
                        sum -= source[leaving * size + x];

                    if (entering < size)
                        sum += source[entering * size + x];
                }
            }
        }

        static void ConfigureAtlasImporter()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        static void CreateOrUpdateMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            if (material == null)
            {
                material = new Material(shader)
                {
                    name = "Water Surface Material"
                };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_SdfRange", SdfRange);
            material.SetColor(
                "_BankColor",
                new Color(0.99f, 0.985f, 0.95f, 1f));
            material.SetColor(
                "_ShallowColor",
                new Color(0.43f, 0.75f, 0.96f, 1f));
            material.SetColor(
                "_DeepColor",
                new Color(0.17f, 0.43f, 0.79f, 1f));
            EditorUtility.SetDirty(material);
        }

        static T LoadOrCreate<T>(string path)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets/Game/Prototype/Water/Resources");
            EnsureFolder("Assets/Game/Prototype/Water/Shaders");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);

            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
