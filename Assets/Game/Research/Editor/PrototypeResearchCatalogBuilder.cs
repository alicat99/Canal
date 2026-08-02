using Canel.Game.Production;
using UnityEditor;
using UnityEngine;

namespace Canel.Game.Research.Editor
{
    public static class PrototypeResearchCatalogBuilder
    {
        public const string CatalogPath =
            "Assets/Game/Research/Resources/PrototypeResearchCatalog.asset";

        [MenuItem("Canel/Research/Create Prototype Catalog")]
        public static void Create()
        {
            EnsureResourcesFolder();
            var catalog = AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                CatalogPath);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ResearchCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var serialized = new SerializedObject(catalog);
            ConfigureInitialProgression(serialized);
            var nodes = serialized.FindProperty("nodes");
            nodes.arraySize = 4;
            ConfigureNode(
                nodes.GetArrayElementAtIndex(0),
                "unlock_warehouse",
                "창고",
                "여러 종류의 화물을 보관하고 환적할 수 있는 창고를 해금합니다.",
                new Vector2(0f, -300f),
                "CopperOre",
                new[] { "CopperOre" },
                new[] { 20 },
                System.Array.Empty<string>(),
                new[] { "warehouse" },
                0);
            ConfigureNode(
                nodes.GetArrayElementAtIndex(1),
                "unlock_smelter",
                "제련소",
                "구리 원석과 석탄으로 제련 구리를 생산하는 제련소를 해금합니다.",
                new Vector2(-240f, 0f),
                "CopperOre",
                new[] { "CopperOre", "Coal" },
                new[] { 50, 50 },
                new[] { "unlock_warehouse" },
                new[] { "smelter" },
                0);
            ConfigureNode(
                nodes.GetArrayElementAtIndex(2),
                "route_length_15",
                "호선 길이 15칸",
                "호선의 최대 왕복 길이를 15칸으로 늘립니다.",
                new Vector2(240f, 0f),
                "Coal",
                new[] { "Coal" },
                new[] { 20 },
                new[] { "unlock_warehouse" },
                System.Array.Empty<string>(),
                15);
            ConfigureNode(
                nodes.GetArrayElementAtIndex(3),
                "route_length_unlimited",
                "호선 길이 무제한",
                "호선의 최대 왕복 길이 제한을 해제합니다.",
                new Vector2(240f, 300f),
                "CopperOre",
                new[] { "CopperOre" },
                new[] { 20 },
                new[] { "route_length_15" },
                System.Array.Empty<string>(),
                int.MaxValue);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Selection.activeObject = catalog;
        }

        static void ConfigureNode(
            SerializedProperty node,
            string id,
            string display_name,
            string description,
            Vector2 position,
            string icon_item_name,
            string[] cost_item_names,
            int[] cost_amounts,
            string[] prerequisites,
            string[] unlocked_building_ids,
            int maximum_route_length)
        {
            node.FindPropertyRelative("id").stringValue = id;
            node.FindPropertyRelative("display_name").stringValue = display_name;
            node.FindPropertyRelative("description").stringValue = description;
            node.FindPropertyRelative("position").vector2Value = position;
            node.FindPropertyRelative("icon").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Game/Prototype/TileVisuals/Resources/PrototypeTileVisuals/"
                    + $"Item{icon_item_name}.png");
            var costs = node.FindPropertyRelative("costs");
            costs.arraySize = cost_item_names.Length;

            for (var index = 0; index < cost_item_names.Length; index++)
            {
                var cost = costs.GetArrayElementAtIndex(index);
                cost.FindPropertyRelative("item").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ItemDefinitionAsset>(
                        "Assets/Game/Production/Definitions/Items/"
                        + $"{cost_item_names[index]}.asset");
                cost.FindPropertyRelative("amount").intValue =
                    cost_amounts[index];
            }

            var prerequisite_ids = node.FindPropertyRelative("prerequisite_ids");
            prerequisite_ids.arraySize = prerequisites.Length;

            for (var index = 0; index < prerequisites.Length; index++)
            {
                prerequisite_ids.GetArrayElementAtIndex(index).stringValue =
                    prerequisites[index];
            }

            SetStringArray(
                node.FindPropertyRelative("unlock_building_ids"),
                unlocked_building_ids);
            node.FindPropertyRelative("unlock_vessel_ids").arraySize = 0;
            node.FindPropertyRelative("maximum_route_length").intValue =
                maximum_route_length;
        }

        static void ConfigureInitialProgression(SerializedObject catalog)
        {
            catalog.FindProperty("restrict_building_unlocks").boolValue = true;
            SetStringArray(
                catalog.FindProperty("initially_unlocked_building_ids"),
                new[] { "mine" });
            catalog.FindProperty("restrict_vessel_unlocks").boolValue = true;
            SetStringArray(
                catalog.FindProperty("initially_unlocked_vessel_ids"),
                new[] { "general_vessel" });
            catalog.FindProperty("initial_maximum_route_length").intValue = 9;
        }

        static void SetStringArray(
            SerializedProperty property,
            string[] values)
        {
            property.arraySize = values.Length;

            for (var index = 0; index < values.Length; index++)
                property.GetArrayElementAtIndex(index).stringValue = values[index];
        }

        static void EnsureResourcesFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/Research/Resources"))
            {
                AssetDatabase.CreateFolder(
                    "Assets/Game/Research",
                    "Resources");
            }
        }
    }
}
