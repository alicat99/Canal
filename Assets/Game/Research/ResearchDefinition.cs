using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Research
{
    public sealed class ResearchDefinition
    {
        readonly ItemAmount[] costs;
        readonly DefinitionId[] prerequisite_ids;

        public ResearchDefinition(
            string id,
            string display_name,
            string description,
            ResearchNodePosition position,
            IReadOnlyList<ItemAmount> costs,
            IReadOnlyList<DefinitionId> prerequisite_ids)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            Description = description;
            Position = position;
            this.costs = Copy(costs);
            this.prerequisite_ids = Copy(prerequisite_ids);
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public ResearchNodePosition Position { get; }
        public IReadOnlyList<ItemAmount> Costs => costs;
        public IReadOnlyList<DefinitionId> PrerequisiteIds =>
            prerequisite_ids;

        static T[] Copy<T>(IReadOnlyList<T> source)
        {
            var result = new T[source.Count];

            for (var index = 0; index < source.Count; index++)
                result[index] = source[index];

            return result;
        }
    }
}
