using System;
using Canel.Game.Routes;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeUiState
    {
        public PrototypeUiMode Mode { get; private set; }
        public RouteDefinition SelectedRoute { get; private set; }

        public event Action<PrototypeUiMode> ModeChanged;
        public event Action<RouteDefinition> RouteSelected;
        public event Action RoutesChanged;
        public event Action CargoRulesChanged;

        public void SetMode(PrototypeUiMode mode)
        {
            if (Mode == mode)
                return;

            Mode = mode;

            if (mode != PrototypeUiMode.Routes)
                SelectRoute(null);

            ModeChanged?.Invoke(mode);
        }

        public void SelectRoute(RouteDefinition route)
        {
            if (ReferenceEquals(SelectedRoute, route))
                return;

            SelectedRoute = route;
            RouteSelected?.Invoke(route);
        }

        public void NotifyRoutesChanged()
        {
            RoutesChanged?.Invoke();
        }

        public void NotifyCargoRulesChanged()
        {
            CargoRulesChanged?.Invoke();
        }
    }
}
