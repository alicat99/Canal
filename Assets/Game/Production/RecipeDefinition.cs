using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class RecipeDefinition : IDefinition
    {
        public RecipeDefinition(
            string id,
            int duration_ticks,
            IReadOnlyList<ItemAmount> inputs,
            IReadOnlyList<ItemAmount> outputs)
        {
            Id = new DefinitionId(id);
            DurationTicks = duration_ticks;
            Inputs = inputs;
            Outputs = outputs;
        }

        public DefinitionId Id { get; }
        public int DurationTicks { get; }
        public IReadOnlyList<ItemAmount> Inputs { get; }
        public IReadOnlyList<ItemAmount> Outputs { get; }
    }
}
