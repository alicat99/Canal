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
        public const string MaterialPath =
            "Assets/Game/Prototype/Water/Resources/WaterSurfaceMaterial.mat";

        const string ShaderPath =
            "Assets/Game/Prototype/Water/Shaders/WaterSurface.shader";
        const int TileResolution = 64;
        const int Padding = 4;
        const int Columns = 16;
        const int MaskCount = 256;
        const float ChannelRadius = 0.46f;
        const float SdfRange = 0.5f;

        static readonly Vector2Int[] NeighborOffsets =
        {
            new(0, 1),
            new(1, 1),
            new(1, 0),
            new(1, -1),
            new(0, -1),
            new(-1, -1),
            new(-1, 0),
            new(-1, 1)
        };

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
                SdfRange);
            EditorUtility.SetDirty(tile_set);

            var tile = LoadOrCreate<WaterSdfTile>(TilePath);
            tile.Configure(tile_set);
            EditorUtility.SetDirty(tile);

            CreateOrUpdateMaterial();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void GenerateAtlas()
        {
            var slot_size = TileResolution + Padding * 2;
            var rows = Mathf.CeilToInt((float)MaskCount / Columns);
            var atlas = new Texture2D(
                slot_size * Columns,
                slot_size * rows,
                TextureFormat.RGBA32,
                false,
                true);
            var pixels = new Color32[atlas.width * atlas.height];

            for (var mask = 0; mask < MaskCount; mask++)
            {
                var column = mask % Columns;
                var row = mask / Columns;
                WriteMask(
                    pixels,
                    atlas.width,
                    column * slot_size,
                    row * slot_size,
                    slot_size,
                    (byte)mask);
            }

            atlas.SetPixels32(pixels);
            atlas.Apply(false, false);
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);
        }

        static void WriteMask(
            Color32[] atlas_pixels,
            int atlas_width,
            int origin_x,
            int origin_y,
            int slot_size,
            byte mask)
        {
            var occupied = BuildOccupancy(mask);

            for (var pixel_y = 0; pixel_y < slot_size; pixel_y++)
            for (var pixel_x = 0; pixel_x < slot_size; pixel_x++)
            {
                var point = new Vector2(
                    (pixel_x - Padding + 0.5f) / TileResolution,
                    (pixel_y - Padding + 0.5f) / TileResolution);
                var distance = EvaluateWaterDistance(point, occupied);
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

        static bool[,] BuildOccupancy(byte mask)
        {
            var occupied = new bool[3, 3];
            occupied[1, 1] = true;

            for (var index = 0; index < NeighborOffsets.Length; index++)
            {
                if ((mask & (1 << index)) == 0)
                    continue;

                var offset = NeighborOffsets[index];
                occupied[offset.x + 1, offset.y + 1] = true;
            }

            return occupied;
        }

        static float EvaluateWaterDistance(Vector2 point, bool[,] occupied)
        {
            var distance = -SdfRange;

            for (var y = 0; y < 3; y++)
            for (var x = 0; x < 3; x++)
            {
                if (!occupied[x, y])
                    continue;

                var center = new Vector2(x - 0.5f, y - 0.5f);
                distance = Mathf.Max(
                    distance,
                    ChannelRadius - Vector2.Distance(point, center));

                if (x < 2 && occupied[x + 1, y])
                {
                    distance = Mathf.Max(
                        distance,
                        CapsuleDistance(
                            point,
                            center,
                            center + Vector2.right));
                }

                if (y < 2 && occupied[x, y + 1])
                {
                    distance = Mathf.Max(
                        distance,
                        CapsuleDistance(
                            point,
                            center,
                            center + Vector2.up));
                }

                if (x < 2
                    && y < 2
                    && occupied[x + 1, y]
                    && occupied[x, y + 1]
                    && occupied[x + 1, y + 1])
                {
                    var face_center = center + Vector2.one * 0.5f;
                    distance = Mathf.Max(
                        distance,
                        BoxDistance(
                            point,
                            face_center,
                            Vector2.one * 0.5f));
                }
            }

            return distance;
        }

        static float CapsuleDistance(
            Vector2 point,
            Vector2 start,
            Vector2 end)
        {
            var segment = end - start;
            var projection = Mathf.Clamp01(
                Vector2.Dot(point - start, segment)
                / segment.sqrMagnitude);
            var nearest = start + segment * projection;
            return ChannelRadius - Vector2.Distance(point, nearest);
        }

        static float BoxDistance(
            Vector2 point,
            Vector2 center,
            Vector2 half_size)
        {
            var offset = new Vector2(
                Mathf.Abs(point.x - center.x),
                Mathf.Abs(point.y - center.y)) - half_size;
            var outside = new Vector2(
                Mathf.Max(offset.x, 0f),
                Mathf.Max(offset.y, 0f));
            var signed_outside = outside.magnitude;
            var signed_inside = Mathf.Min(
                Mathf.Max(offset.x, offset.y),
                0f);
            return -(signed_outside + signed_inside);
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
            importer.maxTextureSize = 2048;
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
