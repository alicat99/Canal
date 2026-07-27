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
        {
            Id = new DefinitionId(id);
            TimeLimitTicks = time_limit_ticks;
            Requirements = requirements;
        }

        public DefinitionId Id { get; }
        public int TimeLimitTicks { get; }
        public IReadOnlyList<ItemAmount> Requirements { get; }
    }
}
