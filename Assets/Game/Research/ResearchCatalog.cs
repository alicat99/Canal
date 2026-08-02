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
        readonly HashSet<DefinitionId> initially_unlocked_buildings;
        readonly HashSet<DefinitionId> initially_unlocked_vessels;

        public ResearchCatalog(IEnumerable<ResearchDefinition> definitions)
            : this(
                definitions,
                false,
                Array.Empty<DefinitionId>(),
                false,
                Array.Empty<DefinitionId>(),
                int.MaxValue)
        {
        }

        public ResearchCatalog(
            IEnumerable<ResearchDefinition> definitions,
            bool restrict_building_unlocks,
            IEnumerable<DefinitionId> initial_buildings,
            bool restrict_vessel_unlocks,
            IEnumerable<DefinitionId> initial_vessels,
            int initial_maximum_route_length)
        {
            if (initial_maximum_route_length <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initial_maximum_route_length));
            }

            RestrictsBuildingUnlocks = restrict_building_unlocks;
            RestrictsVesselUnlocks = restrict_vessel_unlocks;
            InitialMaximumRouteLength = initial_maximum_route_length;
            initially_unlocked_buildings = new HashSet<DefinitionId>(
                initial_buildings);
            initially_unlocked_vessels = new HashSet<DefinitionId>(
                initial_vessels);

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
        public bool RestrictsBuildingUnlocks { get; }
        public bool RestrictsVesselUnlocks { get; }
        public int InitialMaximumRouteLength { get; }

        public bool IsBuildingInitiallyUnlocked(DefinitionId id)
        {
            return initially_unlocked_buildings.Contains(id);
        }

        public bool IsVesselInitiallyUnlocked(DefinitionId id)
        {
            return initially_unlocked_vessels.Contains(id);
        }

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
