using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportOrderDefinition : IDefinition
    {
        public ExportOrderDefinition(
            string id,
            int time_limit_ticks,
            IReadOnlyList<ItemAmount> requirements)
            : this(id, id, time_limit_ticks, requirements)
        {
        }

        public ExportOrderDefinition(
            string id,
            string display_name,
            int time_limit_ticks,
            IReadOnlyList<ItemAmount> requirements)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            TimeLimitTicks = time_limit_ticks;
            Requirements = requirements;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public int TimeLimitTicks { get; }
        public IReadOnlyList<ItemAmount> Requirements { get; }
    }
}
