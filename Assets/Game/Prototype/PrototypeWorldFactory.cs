using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Research;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class PrototypeWorldFactory
    {
        public const string ExportCampaignResourcePath =
            "PrototypeExportCampaign";
        public const string BuildingCatalogResourcePath =
            "PrototypeBuildingCatalog";
        public const string VesselPurchaseCatalogResourcePath =
            "PrototypeVesselPurchaseCatalog";
        public const string TrafficSettingsResourcePath =
            "PrototypeTrafficSettings";
        public const string ResearchCatalogResourcePath =
            "PrototypeResearchCatalog";
        public const int PlayerInventoryCapacityPerItem = 1000;

        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId Coal = new DefinitionId("coal");
        static readonly DefinitionId RefinedCopper = new DefinitionId("refined_copper");

        public static PrototypeWorld Create()
        {
            var map = PrototypeMapFactory.Create();
            var items = CreateItemDefinitions();
            var production_buildings = new List<ProductionBuilding>();
            var routes = new List<RouteDefinition>();
            var vessels = new List<VesselState>();
            var building_definitions = CreateBuildingDefinitions();
            var docking = new DockingRegistry();
            var campaign = CreateCampaign();
            var export_inventory = CreateInitialInventory(campaign);
            var research = CreateResearch(export_inventory);
            var game_state = new GameState(
                map,
                building_definitions,
                routes,
                vessels,
                System.Array.Empty<RoutePortCall>(),
                export_inventory,
                CreateVesselPurchaseDefinitions(),
                production_buildings,
                research);
            var production = new ProductionSystem(
                game_state.ProductionBuildings);

            game_state.AddBuilding(CreateExportPort(export_inventory));

            var service = new PortServiceSystem(
                game_state.Vessels,
                game_state.PortCalls,
                docking);
            var traffic = new TrafficSystem(
                map,
                game_state.Vessels,
                docking,
                new MergeRoundRobin(),
                CreateTrafficSettings());
            var exports = new ExportSystem(campaign, export_inventory);
            var progression = new PrototypeCampaignProgression(
                research,
                exports);
            var systems = new ISimulationSystem[]
            {
                production,
                service,
                traffic,
                exports
            };
            return new PrototypeWorld(
                map,
                items,
                systems,
                service,
                traffic,
                exports,
                research,
                progression,
                game_state,
                new GameApplication(game_state));
        }

        static Inventory CreateInitialInventory(
            ExportCampaignDefinition campaign)
        {
            var inventory = Inventory.CreatePerItemCapacity(
                PlayerInventoryCapacityPerItem);

            foreach (var item in campaign.InitialInventory)
                inventory.Add(item.ItemId, item.Amount);

            return inventory;
        }

        static ResearchApplication CreateResearch(Inventory inventory)
        {
            var asset = Resources.Load<ResearchCatalogAsset>(
                ResearchCatalogResourcePath);

            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    $"Resources/{ResearchCatalogResourcePath} 연구 카탈로그 에셋을 찾을 수 없습니다.");
            }

            return new ResearchApplication(
                asset.ToCatalog(),
                new ResearchProgress(),
                inventory);
        }

        static PlacedBuilding CreateExportPort(Inventory inventory)
        {
            var policies = new[]
            {
                UnloadOnly(Copper),
                UnloadOnly(Coal),
                UnloadOnly(RefinedCopper)
            };
            var definition = new BuildingPlacementDefinition(
                "export_port",
                "수출항",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                OnePort(
                    new GridPosition(0, 0),
                    PrototypeMapFactory.ExportPortDirection,
                    policies,
                    true));

            return new PlacedBuilding(
                "export_port",
                "수출항",
                definition,
                PrototypeMapFactory.ExportPortPosition,
                BuildingRotation.Degrees0,
                inventory);
        }

        static IReadOnlyList<VesselPurchaseDefinition>
            CreateVesselPurchaseDefinitions()
        {
            var asset = Resources.Load<VesselPurchaseCatalogAsset>(
                VesselPurchaseCatalogResourcePath);

            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    $"Resources/{VesselPurchaseCatalogResourcePath} 선박 구매 카탈로그 에셋을 찾을 수 없습니다.");
            }

            return asset.ToDefinitions();
        }

        static TrafficSettings CreateTrafficSettings()
        {
            var asset = Resources.Load<TrafficSettingsAsset>(
                TrafficSettingsResourcePath);

            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    $"Resources/{TrafficSettingsResourcePath} 교통 설정 에셋을 찾을 수 없습니다.");
            }

            return asset.ToSettings();
        }

        static ExportCampaignDefinition CreateCampaign()
        {
            var asset = Resources.Load<ExportCampaignDefinitionAsset>(
                ExportCampaignResourcePath);

            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    $"Resources/{ExportCampaignResourcePath} 수출 캠페인 에셋을 찾을 수 없습니다.");
            }

            return asset.ToDefinition();
        }

        static IReadOnlyList<ItemDefinition> CreateItemDefinitions()
        {
            return new[]
            {
                new ItemDefinition("copper_ore", "구리 원석"),
                new ItemDefinition("coal", "석탄"),
                new ItemDefinition("refined_copper", "제련 구리")
            };
        }

        static IReadOnlyList<BuildingPlacementDefinition> CreateBuildingDefinitions()
        {
            var asset = Resources.Load<BuildingPlacementCatalogAsset>(
                BuildingCatalogResourcePath);

            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    $"Resources/{BuildingCatalogResourcePath} 건물 카탈로그 에셋을 찾을 수 없습니다.");
            }

            return asset.ToDefinitions();
        }

        static IReadOnlyList<BuildingPortDefinition> OnePort(
            GridPosition cell_offset,
            BuildingPortDirection direction,
            IReadOnlyList<PortCargoPolicy> cargo_policies,
            bool discard_unload_overflow)
        {
            return new[]
            {
                new BuildingPortDefinition(
                    cell_offset,
                    direction,
                    false,
                    cargo_policies,
                    discard_unload_overflow)
            };
        }

        static PortCargoPolicy UnloadOnly(DefinitionId item_id)
        {
            return new PortCargoPolicy(
                item_id,
                CargoOperationAvailability.Unload,
                CargoOperation.Unload);
        }

    }
}
