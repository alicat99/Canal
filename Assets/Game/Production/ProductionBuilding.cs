namespace Canel.Game.Production
{
    public sealed class ProductionBuilding
    {
        public ProductionBuilding(
            string instance_id,
            ProductionBuildingDefinition definition,
            Inventory inventory)
        {
            InstanceId = instance_id;
            Definition = definition;
            Inventory = inventory;
        }

        public string InstanceId { get; }
        public ProductionBuildingDefinition Definition { get; }
        public Inventory Inventory { get; }
        public int RemainingTicks { get; private set; }
        public bool CanStartCycle =>
            Inventory.CanApply(
                Definition.Recipe.Inputs,
                Definition.Recipe.Outputs);
        public bool IsIdle => RemainingTicks == 0 && !CanStartCycle;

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

            if (!CanStartCycle)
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
