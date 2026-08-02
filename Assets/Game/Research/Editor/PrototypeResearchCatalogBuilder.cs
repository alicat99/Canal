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
            var nodes = serialized.FindProperty("nodes");
            nodes.arraySize = 7;
            ConfigureNode(
                nodes.GetArrayElementAtIndex(0),
                "basic_logistics",
                "기초 물류",
                "기본적인 화물 운송 체계를 연구합니다.",
                new Vector2(0f, -360f),
                "CopperOre",
                2);
            ConfigureNode(
                nodes.GetArrayElementAtIndex(1),
                "ore_handling",
                "광석 취급",
                "구리 원석 운송과 보관 기술을 개선합니다.",
                new Vector2(-270f, -100f),
                "CopperOre",
                4,
                "basic_logistics");
            ConfigureNode(
                nodes.GetArrayElementAtIndex(2),
                "coal_handling",
                "석탄 취급",
                "석탄 운송과 보관 기술을 개선합니다.",
                new Vector2(270f, -100f),
                "Coal",
                4,
                "basic_logistics");
            ConfigureNode(
                nodes.GetArrayElementAtIndex(3),
                "copper_smelting",
                "구리 제련",
                "구리 원석과 석탄을 제련하는 기술을 연구합니다.",
                new Vector2(0f, 170f),
                "RefinedCopper",
                3,
                "ore_handling",
                "coal_handling");
            ConfigureNode(
                nodes.GetArrayElementAtIndex(4),
                "warehouse_operations",
                "창고 운영",
                "여러 화물을 한 거점에서 다루는 운영 방식을 연구합니다.",
                new Vector2(-380f, 190f),
                "CopperOre",
                6,
                "ore_handling");
            ConfigureNode(
                nodes.GetArrayElementAtIndex(5),
                "vessel_capacity",
                "대형 화물칸",
                "선박 한 척이 더 많은 화물을 운반할 수 있게 합니다.",
                new Vector2(-80f, 440f),
                "RefinedCopper",
                6,
                "copper_smelting");
            ConfigureNode(
                nodes.GetArrayElementAtIndex(6),
                "traffic_control",
                "교통 관제",
                "복잡한 수로의 선박 흐름을 관리하는 기술을 연구합니다.",
                new Vector2(300f, 450f),
                "RefinedCopper",
                8,
                "copper_smelting");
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
            string item_name,
            int amount,
            params string[] prerequisites)
        {
            node.FindPropertyRelative("id").stringValue = id;
            node.FindPropertyRelative("display_name").stringValue = display_name;
            node.FindPropertyRelative("description").stringValue = description;
            node.FindPropertyRelative("position").vector2Value = position;
            node.FindPropertyRelative("icon").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Game/Prototype/TileVisuals/Resources/PrototypeTileVisuals/"
                    + $"Item{item_name}.png");
            var costs = node.FindPropertyRelative("costs");
            costs.arraySize = 1;
            var cost = costs.GetArrayElementAtIndex(0);
            cost.FindPropertyRelative("item").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemDefinitionAsset>(
                    $"Assets/Game/Production/Definitions/Items/{item_name}.asset");
            cost.FindPropertyRelative("amount").intValue = amount;
            var prerequisite_ids = node.FindPropertyRelative("prerequisite_ids");
            prerequisite_ids.arraySize = prerequisites.Length;

            for (var index = 0; index < prerequisites.Length; index++)
            {
                prerequisite_ids.GetArrayElementAtIndex(index).stringValue =
                    prerequisites[index];
            }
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
