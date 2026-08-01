namespace Canel.Game.Production
{
    public sealed class ProductionBuilding
    {
        public ProductionBuilding(string instance_id, ProductionBuildingDefinition definition)
        {
            InstanceId = instance_id;
            Definition = definition;
            Inventory = Inventory.CreatePerItemCapacity(
                definition.InventoryCapacity);
        }

        public string InstanceId { get; }
        public ProductionBuildingDefinition Definition { get; }
        public Inventory Inventory { get; }
        public int RemainingTicks { get; private set; }

        public void Tick()
        {
            if (RemainingTicks == 0 && !TryStartCycle())
                return;

            RemainingTicks--;

            if (RemainingTicks == 0)
                CompleteCycle();
        }

        bool TryStartCycle()
        {
            var recipe = Definition.Recipe;

            if (!Inventory.CanApply(recipe.Inputs, recipe.Outputs))
                return false;

            foreach (var input in recipe.Inputs)
                Inventory.Remove(input.ItemId, input.Amount);

            RemainingTicks = recipe.DurationTicks;
            return true;
        }

        void CompleteCycle()
        {
            foreach (var output in Definition.Recipe.Outputs)
                Inventory.Add(output.ItemId, output.Amount);
        }
    }
}
