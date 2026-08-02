using System;
using System.Collections.Generic;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Research
{
    [CreateAssetMenu(
        fileName = "ResearchCatalog",
        menuName = "Canel/Research/Catalog")]
    public sealed class ResearchCatalogAsset : ScriptableObject
    {
        [SerializeField] List<ResearchNodeAsset> nodes = new();
        [SerializeField] bool restrict_building_unlocks;
        [SerializeField] List<string> initially_unlocked_building_ids = new();
        [SerializeField] bool restrict_vessel_unlocks;
        [SerializeField] List<string> initially_unlocked_vessel_ids = new();
        [SerializeField, Min(0)] int initial_maximum_route_length;

        public IReadOnlyList<ResearchNodeAsset> Nodes => nodes;

        public ResearchCatalog ToCatalog()
        {
            var definitions = new ResearchDefinition[nodes.Count];

            for (var index = 0; index < nodes.Count; index++)
                definitions[index] = nodes[index].ToDefinition();

            return new ResearchCatalog(
                definitions,
                restrict_building_unlocks,
                ToIds(initially_unlocked_building_ids),
                restrict_vessel_unlocks,
                ToIds(initially_unlocked_vessel_ids),
                initial_maximum_route_length > 0
                    ? initial_maximum_route_length
                    : int.MaxValue);
        }

        public Sprite GetIcon(DefinitionId id)
        {
            foreach (var node in nodes)
            {
                if (node.Id == id.Value)
                    return node.Icon;
            }

            return null;
        }

        public ResearchNodeAsset AddNode()
        {
            var node = new ResearchNodeAsset();
            var suffix = 1;
            var id = "new_research";

            while (ContainsId(id))
                id = $"new_research_{suffix++}";

            node.SetId(id);
            nodes.Add(node);
            return node;
        }

        public void RemoveNode(ResearchNodeAsset node)
        {
            nodes.Remove(node);

            foreach (var other in nodes)
                other.RemovePrerequisite(node.Id);
        }

        public bool TryRenameNode(
            ResearchNodeAsset node,
            string new_id,
            out string error)
        {
            if (string.IsNullOrWhiteSpace(new_id))
            {
                error = "연구 ID는 비어 있을 수 없습니다.";
                return false;
            }

            foreach (var other in nodes)
            {
                if (!ReferenceEquals(other, node) && other.Id == new_id)
                {
                    error = $"이미 사용 중인 연구 ID입니다: {new_id}";
                    return false;
                }
            }

            var old_id = node.Id;
            node.SetId(new_id);

            foreach (var other in nodes)
                other.ReplacePrerequisiteId(old_id, new_id);

            if (!TryValidate(out error))
            {
                node.SetId(old_id);

                foreach (var other in nodes)
                    other.ReplacePrerequisiteId(new_id, old_id);

                return false;
            }

            return true;
        }

        public bool TryAddPrerequisite(
            ResearchNodeAsset node,
            ResearchNodeAsset prerequisite,
            out string error)
        {
            if (ReferenceEquals(node, prerequisite))
            {
                error = "연구가 자신을 선행 조건으로 가질 수 없습니다.";
                return false;
            }

            if (!node.AddPrerequisite(prerequisite.Id))
            {
                error = "이미 연결된 선행 연구입니다.";
                return false;
            }

            if (!TryValidate(out error))
            {
                node.RemovePrerequisite(prerequisite.Id);
                return false;
            }

            return true;
        }

        public bool TryValidate(out string error)
        {
            try
            {
                ToCatalog();
                error = string.Empty;
                return true;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }
        }

        bool ContainsId(string id)
        {
            foreach (var node in nodes)
            {
                if (node.Id == id)
                    return true;
            }

            return false;
        }

        static DefinitionId[] ToIds(IReadOnlyList<string> values)
        {
            var ids = new DefinitionId[values.Count];

            for (var index = 0; index < values.Count; index++)
                ids[index] = new DefinitionId(values[index]);

            return ids;
        }
    }
}
