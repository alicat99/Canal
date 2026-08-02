using System;
using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Research
{
    [Serializable]
    public sealed class ResearchNodeAsset
    {
        [SerializeField] string id = "new_research";
        [SerializeField] string display_name = "새 연구";
        [SerializeField, TextArea] string description;
        [SerializeField] Sprite icon;
        [SerializeField] Vector2 position;
        [SerializeField] List<ResearchCostAsset> costs = new();
        [SerializeField] List<string> prerequisite_ids = new();

        public string Id => id;
        public string DisplayName => display_name;
        public string Description => description;
        public Sprite Icon => icon;
        public Vector2 Position => position;
        public IReadOnlyList<string> PrerequisiteIds => prerequisite_ids;

        public ResearchDefinition ToDefinition()
        {
            var amounts = new ItemAmount[costs.Count];
            var prerequisites = new DefinitionId[prerequisite_ids.Count];

            for (var index = 0; index < costs.Count; index++)
                amounts[index] = costs[index].ToAmount();

            for (var index = 0; index < prerequisite_ids.Count; index++)
                prerequisites[index] = new DefinitionId(prerequisite_ids[index]);

            return new ResearchDefinition(
                id,
                display_name,
                description,
                new ResearchNodePosition(position.x, position.y),
                amounts,
                prerequisites);
        }

        public void SetPosition(Vector2 value)
        {
            position = value;
        }

        public void SetId(string value)
        {
            id = value;
        }

        public bool AddPrerequisite(string prerequisite_id)
        {
            if (prerequisite_ids.Contains(prerequisite_id))
                return false;

            prerequisite_ids.Add(prerequisite_id);
            return true;
        }

        public void RemovePrerequisite(string prerequisite_id)
        {
            prerequisite_ids.Remove(prerequisite_id);
        }

        public void ReplacePrerequisiteId(string old_id, string new_id)
        {
            for (var index = 0; index < prerequisite_ids.Count; index++)
            {
                if (prerequisite_ids[index] == old_id)
                    prerequisite_ids[index] = new_id;
            }
        }
    }

    [Serializable]
    public sealed class ResearchCostAsset
    {
        [SerializeField] ItemDefinitionAsset item;
        [SerializeField, Min(1)] int amount = 1;

        public ItemAmount ToAmount()
        {
            return new ItemAmount(item.Id, amount);
        }
    }
}
