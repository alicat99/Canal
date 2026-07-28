using System.Collections.Generic;
using Canel.Game.Routes;

namespace Canel.Game.Logistics
{
    public sealed class RoutePortCall
    {
        public RoutePortCall(
            RouteDefinition route,
            PortState port,
            IReadOnlyList<CargoRule> cargo_rules)
        {
            Route = route;
            Port = port;
            CargoRules = cargo_rules;
        }

        public RouteDefinition Route { get; }
        public PortState Port { get; }
        public IReadOnlyList<CargoRule> CargoRules { get; private set; }

        public void SetCargoRules(IReadOnlyList<CargoRule> cargo_rules)
        {
            CargoRules = cargo_rules;
        }
    }
}
