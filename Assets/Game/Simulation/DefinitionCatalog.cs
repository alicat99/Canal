using System.Collections.Generic;

namespace Canel.Game.Simulation
{
    public sealed class DefinitionCatalog<T> where T : IDefinition
    {
        readonly Dictionary<DefinitionId, T> definitions = new();

        public DefinitionCatalog(IEnumerable<T> definitions)
        {
            foreach (var definition in definitions)
                this.definitions.Add(definition.Id, definition);
        }

        public IReadOnlyCollection<T> All => definitions.Values;

        public T this[DefinitionId id] => definitions[id];
    }
}
