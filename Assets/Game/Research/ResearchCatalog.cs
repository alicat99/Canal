using System;
using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Research
{
    public sealed class ResearchCatalog
    {
        readonly Dictionary<DefinitionId, ResearchDefinition> definitions_by_id =
            new();
        readonly List<ResearchDefinition> definitions = new();

        public ResearchCatalog(IEnumerable<ResearchDefinition> definitions)
        {
            foreach (var definition in definitions)
            {
                if (!definitions_by_id.TryAdd(definition.Id, definition))
                {
                    throw new ArgumentException(
                        $"중복 연구 ID입니다: {definition.Id}");
                }

                this.definitions.Add(definition);
            }

            ValidatePrerequisites();
            ValidateAcyclic();
        }

        public IReadOnlyList<ResearchDefinition> Definitions => definitions;

        public ResearchDefinition Get(DefinitionId id)
        {
            return definitions_by_id[id];
        }

        public bool TryGet(
            DefinitionId id,
            out ResearchDefinition definition)
        {
            return definitions_by_id.TryGetValue(id, out definition);
        }

        void ValidatePrerequisites()
        {
            foreach (var definition in definitions)
            foreach (var prerequisite_id in definition.PrerequisiteIds)
            {
                if (prerequisite_id.Equals(definition.Id))
                {
                    throw new ArgumentException(
                        $"연구가 자신을 선행 조건으로 가질 수 없습니다: {definition.Id}");
                }

                if (!definitions_by_id.ContainsKey(prerequisite_id))
                {
                    throw new ArgumentException(
                        $"존재하지 않는 선행 연구입니다: {prerequisite_id}");
                }
            }
        }

        void ValidateAcyclic()
        {
            var visiting = new HashSet<DefinitionId>();
            var visited = new HashSet<DefinitionId>();

            foreach (var definition in definitions)
                Visit(definition, visiting, visited);
        }

        void Visit(
            ResearchDefinition definition,
            HashSet<DefinitionId> visiting,
            HashSet<DefinitionId> visited)
        {
            if (visited.Contains(definition.Id))
                return;

            if (!visiting.Add(definition.Id))
            {
                throw new ArgumentException(
                    $"연구 선후관계에 순환이 있습니다: {definition.Id}");
            }

            foreach (var prerequisite_id in definition.PrerequisiteIds)
                Visit(Get(prerequisite_id), visiting, visited);

            visiting.Remove(definition.Id);
            visited.Add(definition.Id);
        }
    }
}
