using System;
using Canel.Game.Commands;
using Canel.Game.Routes;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeUiState
    {
        public PrototypeUiMode Mode { get; private set; }
        public PrototypeEditTab EditTab { get; private set; }
        public RouteDefinition SelectedRoute { get; private set; }
        public BuildingPlacementDefinition SelectedBuilding { get; private set; }
        public bool IsBuildingTab => EditTab != PrototypeEditTab.Routes;

        public event Action<PrototypeUiMode> ModeChanged;
        public event Action<PrototypeEditTab> EditTabChanged;
        public event Action<RouteDefinition> RouteSelected;
        public event Action RoutesChanged;
        public event Action VesselsChanged;
        public event Action CargoRulesChanged;
        public event Action<BuildingPlacementDefinition> BuildingSelected;

        public void SetMode(PrototypeUiMode mode)
        {
            if (Mode == mode)
                return;

            Mode = mode;

            if (mode != PrototypeUiMode.Edit)
            {
                SelectRoute(null);
                SelectBuilding(null);
            }

            ModeChanged?.Invoke(mode);
        }

        public void SetEditTab(PrototypeEditTab tab)
        {
            if (EditTab == tab)
                return;

            EditTab = tab;

            if (tab == PrototypeEditTab.Routes)
                SelectBuilding(null);
            else
                SelectRoute(null);

            EditTabChanged?.Invoke(tab);
        }

        public void SelectRoute(RouteDefinition route)
        {
            if (ReferenceEquals(SelectedRoute, route))
                return;

            SelectedRoute = route;
            RouteSelected?.Invoke(route);
        }

        public void SelectBuilding(BuildingPlacementDefinition definition)
        {
            if (ReferenceEquals(SelectedBuilding, definition))
                return;

            SelectedBuilding = definition;
            BuildingSelected?.Invoke(definition);
        }

        public void NotifyRoutesChanged()
        {
            RoutesChanged?.Invoke();
        }

        public void NotifyVesselsChanged()
        {
            VesselsChanged?.Invoke();
        }

        public void NotifyCargoRulesChanged()
        {
            CargoRulesChanged?.Invoke();
        }
    }
}
