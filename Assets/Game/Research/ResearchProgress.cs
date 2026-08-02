using System;
using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Research
{
    public sealed class ResearchProgress
    {
        readonly HashSet<DefinitionId> completed_ids = new();

        public IReadOnlyCollection<DefinitionId> CompletedIds => completed_ids;

        public event Action Changed;

        public bool IsCompleted(DefinitionId id)
        {
            return completed_ids.Contains(id);
        }

        internal void Complete(DefinitionId id)
        {
            completed_ids.Add(id);
            Changed?.Invoke();
        }
    }
}
