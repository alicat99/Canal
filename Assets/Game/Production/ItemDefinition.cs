using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class ItemDefinition : IDefinition
    {
        public ItemDefinition(string id, string display_name)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
    }
}
