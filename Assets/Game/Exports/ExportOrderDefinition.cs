using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportOrderDefinition : IDefinition
    {
        public ExportOrderDefinition(
            string id,
            int shipment_interval_ticks,
            IReadOnlyList<ItemAmount> requirements_per_minute)
            : this(
                id,
                id,
                shipment_interval_ticks,
                3,
                requirements_per_minute)
        {
        }

        public ExportOrderDefinition(
            string id,
            string display_name,
            int shipment_interval_ticks,
            IReadOnlyList<ItemAmount> requirements_per_minute)
            : this(
                id,
                display_name,
                shipment_interval_ticks,
                3,
                requirements_per_minute)
        {
        }

        public ExportOrderDefinition(
            string id,
            string display_name,
            int shipment_interval_ticks,
            int maximum_failed_shipments,
            IReadOnlyList<ItemAmount> requirements_per_minute)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            ShipmentIntervalTicks = shipment_interval_ticks;
            MaximumFailedShipments = maximum_failed_shipments;
            RequirementsPerMinute = requirements_per_minute;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public int ShipmentIntervalTicks { get; }
        public int MaximumFailedShipments { get; }
        public IReadOnlyList<ItemAmount> RequirementsPerMinute { get; }
    }
}
