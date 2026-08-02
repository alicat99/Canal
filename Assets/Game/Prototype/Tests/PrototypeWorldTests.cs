using System.Collections.Generic;
using Canel.Game.Exports;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;
using Canel.Game.Prototype.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace Canel.Game.Prototype.Tests
{
    public sealed class PrototypeWorldTests
    {
        [Test]
        public void IntegratedWorld_StartsWithoutPrebuiltLogistics()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            clock.Advance(1f);

            Assert.That(world.Routes, Is.Empty);
            Assert.That(world.Vessels, Is.Empty);
            Assert.That(world.Items.Count, Is.EqualTo(3));
            Assert.That(world.PortCalls, Is.Empty);
            Assert.That(world.GameState.Buildings, Has.Count.EqualTo(1));
            Assert.That(world.GameState.Ports, Has.Count.EqualTo(1));
            var export_port = world.GameState.Buildings[0];

            Assert.That(export_port.InstanceId, Is.EqualTo("export_port"));
            Assert.That(export_port.Origin, Is.EqualTo(
                PrototypeMapFactory.ExportPortPosition));
            Assert.That(export_port.Inventory, Is.SameAs(world.PlayerInventory));
            Assert.That(
                export_port.Ports[0].DockingTile,
                Is.EqualTo(PrototypeMapFactory.ExportPortDockingTile));
            Assert.That(world.Items[2].DisplayName, Is.EqualTo("제련 구리"));
            Assert.That(world.GameState.BuildingDefinitions, Has.Count.EqualTo(3));
            Assert.That(world.Exports.Status, Is.EqualTo(ExportCampaignStatus.Running));
            Assert.That(world.Exports.IsEnabled, Is.False);
            Assert.That(
                world.Campaign.Phase,
                Is.EqualTo(PrototypeCampaignPhase.WarehouseResearch));
        }

        [Test]
        public void ResearchGoals_GateExistingExportCampaignInOrder()
        {
            var world = PrototypeWorldFactory.Create();
            var initial_deadline = world.Exports.RemainingTicks;
            var clock = new SimulationClock(1f, world.Systems);

            clock.Advance(2f);

            Assert.That(world.Exports.RemainingTicks, Is.EqualTo(initial_deadline));
            Assert.That(
                world.Campaign.CurrentResearch.Id,
                Is.EqualTo(PrototypeCampaignProgression.WarehouseResearchId));

            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 1000);
            Assert.That(
                world.Research.Research(
                    PrototypeCampaignProgression.WarehouseResearchId).Succeeded,
                Is.True);
            Assert.That(
                world.Campaign.Phase,
                Is.EqualTo(PrototypeCampaignPhase.SmelterResearch));
            Assert.That(world.Exports.IsEnabled, Is.False);

            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 1000);
            world.PlayerInventory.Add(new DefinitionId("coal"), 1000);
            Assert.That(
                world.Research.Research(
                    PrototypeCampaignProgression.SmelterResearchId).Succeeded,
                Is.True);
            Assert.That(
                world.Campaign.Phase,
                Is.EqualTo(PrototypeCampaignPhase.Exports));
            Assert.That(world.Campaign.CurrentResearch, Is.Null);
            Assert.That(world.Exports.IsEnabled, Is.True);

            clock.Advance(1f);

            Assert.That(world.Exports.RemainingTicks, Is.EqualTo(initial_deadline - 1));
        }

        [Test]
        public void PrototypeMap_UsesAuthoredExportPortWithoutExtraBuildings()
        {
            var map = PrototypeMapFactory.Create();

            Assert.That(map.Width, Is.EqualTo(PrototypeMapFactory.Width));
            Assert.That(map.Height, Is.EqualTo(PrototypeMapFactory.Height));
            Assert.That(
                map.GetBuilding(PrototypeMapFactory.ExportPortPosition),
                Is.EqualTo("export_port"));
            Assert.That(
                map.GetSurface(PrototypeMapFactory.ExportPortPosition),
                Is.EqualTo(SurfaceType.Land));
            Assert.That(
                map.IsNavigable(PrototypeMapFactory.ExportPortDockingTile),
                Is.True);

            foreach (var position in map.Positions)
            {
                if (position.Equals(PrototypeMapFactory.ExportPortPosition))
                    continue;

                Assert.That(map.GetBuilding(position), Is.Null, position.ToString());
            }
        }

        [Test]
        public void PrototypeBuildingCatalog_LoadsEditableConstructionCosts()
        {
            var asset = Resources.Load<BuildingPlacementCatalogAsset>(
                PrototypeWorldFactory.BuildingCatalogResourcePath);

            Assert.That(asset, Is.Not.Null);
            var definitions = asset.ToDefinitions();
            var mine = FindBuildingDefinition(definitions, "mine");
            var smelter = FindBuildingDefinition(definitions, "smelter");
            var warehouse = FindBuildingDefinition(definitions, "warehouse");

            Assert.That(mine.ConstructionCost, Is.Not.Empty);
            Assert.That(smelter.ConstructionCost, Is.Not.Empty);
            Assert.That(warehouse.ConstructionCost, Is.Not.Empty);

            foreach (var definition in definitions)
            foreach (var cost in definition.ConstructionCost)
            {
                Assert.That(cost.ItemId.Value, Is.Not.Empty);
                Assert.That(cost.Amount, Is.GreaterThan(0));
            }

            Assert.That(mine.ProductionVariants.Count, Is.EqualTo(2));
            Assert.That(smelter.ProductionVariants.Count, Is.EqualTo(1));
            Assert.That(warehouse.Ports.Count, Is.EqualTo(4));
            Assert.That(warehouse.ConstructionCost.Count, Is.EqualTo(1));
            Assert.That(
                warehouse.ConstructionCost[0].ItemId.Value,
                Is.EqualTo("copper_ore"));

            var world_mine = FindBuildingDefinition(
                new List<BuildingPlacementDefinition>(
                    PrototypeWorldFactory.Create()
                        .GameState.BuildingDefinitions),
                "mine");
            Assert.That(
                world_mine.ConstructionCost.Count,
                Is.EqualTo(mine.ConstructionCost.Count));

            for (var index = 0; index < mine.ConstructionCost.Count; index++)
            {
                Assert.That(
                    world_mine.ConstructionCost[index].ItemId,
                    Is.EqualTo(mine.ConstructionCost[index].ItemId));
                Assert.That(
                    world_mine.ConstructionCost[index].Amount,
                    Is.EqualTo(mine.ConstructionCost[index].Amount));
            }
        }

        [Test]
        public void PrototypePorts_LoadEditableCargoPolicies()
        {
            var asset = Resources.Load<BuildingPlacementCatalogAsset>(
                PrototypeWorldFactory.BuildingCatalogResourcePath);
            var definitions = asset.ToDefinitions();
            var mine = FindBuildingDefinition(definitions, "mine");
            var smelter = FindBuildingDefinition(definitions, "smelter");
            var warehouse = FindBuildingDefinition(definitions, "warehouse");

            Assert.That(mine.Ports[0].UseProductionRecipe, Is.True);
            Assert.That(smelter.Ports[0].UseProductionRecipe, Is.True);
            Assert.That(
                mine.Ports[0].ResolveCargoPolicies(
                    mine.ProductionVariants[0].Production)[0]
                    .DefaultOperation,
                Is.EqualTo(CargoOperation.Load));
            Assert.That(
                smelter.Ports[0].ResolveCargoPolicies(
                    smelter.ProductionVariants[0].Production).Count,
                Is.EqualTo(3));

            foreach (var port in warehouse.Ports)
            {
                Assert.That(port.CargoPolicies.Count, Is.EqualTo(3));

                foreach (var policy in port.CargoPolicies)
                    Assert.That(policy.CanChangeOperation, Is.True);
            }

            var export_port = PrototypeWorldFactory.Create()
                .GameState.Buildings[0].Ports[0];
            Assert.That(export_port.CargoPolicies.Count, Is.EqualTo(3));

            foreach (var policy in export_port.CargoPolicies)
            {
                Assert.That(policy.DefaultOperation, Is.EqualTo(CargoOperation.Unload));
                Assert.That(policy.CanChangeOperation, Is.False);
            }

            Assert.That(export_port.DiscardUnloadOverflow, Is.True);
        }

        [Test]
        public void PrototypeLoadsEditableVesselAndTrafficBalanceAssets()
        {
            var vessel_catalog = Resources.Load<VesselPurchaseCatalogAsset>(
                PrototypeWorldFactory.VesselPurchaseCatalogResourcePath);
            var traffic_asset = Resources.Load<TrafficSettingsAsset>(
                PrototypeWorldFactory.TrafficSettingsResourcePath);

            Assert.That(vessel_catalog, Is.Not.Null);
            Assert.That(traffic_asset, Is.Not.Null);

            var expected_vessels = vessel_catalog.ToDefinitions();
            var expected_traffic = traffic_asset.ToSettings();
            var world = PrototypeWorldFactory.Create();

            Assert.That(expected_vessels, Is.Not.Empty);
            Assert.That(
                world.GameState.VesselPurchases.Count,
                Is.EqualTo(expected_vessels.Length));
            Assert.That(
                world.GameState.VesselPurchases[0].Vessel.TilesPerTick,
                Is.EqualTo(expected_vessels[0].Vessel.TilesPerTick));
            Assert.That(
                world.GameState.VesselPurchases[0].Vessel.CargoCapacity,
                Is.EqualTo(expected_vessels[0].Vessel.CargoCapacity));
            var expected_cost = expected_vessels[0].GetCost(2);
            var actual_cost = world.GameState.VesselPurchases[0].GetCost(2);
            Assert.That(actual_cost.Count, Is.EqualTo(expected_cost.Count));

            for (var index = 0; index < expected_cost.Count; index++)
            {
                Assert.That(
                    actual_cost[index].ItemId,
                    Is.EqualTo(expected_cost[index].ItemId));
                Assert.That(
                    actual_cost[index].Amount,
                    Is.EqualTo(expected_cost[index].Amount));
            }

            Assert.That(
                world.Traffic.Settings.OpposingSpeedMultiplier,
                Is.EqualTo(expected_traffic.OpposingSpeedMultiplier));
            Assert.That(
                world.Traffic.Settings.SpacingResponsePerTile,
                Is.EqualTo(expected_traffic.SpacingResponsePerTile));
            Assert.That(expected_traffic.EnableRouteSpacing, Is.False);
            Assert.That(world.Traffic.Settings.EnableRouteSpacing, Is.False);
        }

        [Test]
        public void PrototypeExportCampaign_LoadsEditableOrderSequence()
        {
            var asset = Resources.Load<ExportCampaignDefinitionAsset>(
                PrototypeWorldFactory.ExportCampaignResourcePath);
            Assert.That(asset, Is.Not.Null);
            var campaign = asset.ToDefinition();

            Assert.That(campaign.Id.Value, Is.EqualTo("prototype_campaign"));
            Assert.That(campaign.Orders.Count, Is.EqualTo(3));
            Assert.That(campaign.Orders[0].Id.Value, Is.EqualTo("raw_copper"));
            Assert.That(
                campaign.Orders[0].ShipmentIntervalTicks,
                Is.EqualTo(100));
            Assert.That(
                campaign.Orders[0].MaximumFailedShipments,
                Is.GreaterThan(0));
            Assert.That(
                campaign.Orders[0].RequirementsPerMinute,
                Is.Not.Empty);
            Assert.That(campaign.Orders[1].Id.Value, Is.EqualTo("first_refined"));
            Assert.That(campaign.Orders[2].Id.Value, Is.EqualTo("scaled_refined"));
            Assert.That(campaign.InitialInventory.Count, Is.EqualTo(3));
            Assert.That(
                campaign.InitialInventory[0].ItemId.Value,
                Is.EqualTo("copper_ore"));
            Assert.That(
                campaign.InitialInventory[1].ItemId.Value,
                Is.EqualTo("coal"));
            Assert.That(
                campaign.InitialInventory[2].ItemId.Value,
                Is.EqualTo("refined_copper"));

            var world = PrototypeWorldFactory.Create();

            foreach (var initial_item in campaign.InitialInventory)
            {
                Assert.That(
                    world.PlayerInventory.GetQuantity(initial_item.ItemId),
                    Is.EqualTo(initial_item.Amount));
            }
        }

        [Test]
        public void PlayerInventory_LimitsEveryItemToOneThousand()
        {
            var world = PrototypeWorldFactory.Create();

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 2000);

            Assert.That(
                world.PlayerInventory.PerItemCapacity,
                Is.EqualTo(PrototypeWorldFactory.PlayerInventoryCapacityPerItem));
            Assert.That(
                world.PlayerInventory.HasTotalCapacity,
                Is.False);

            foreach (var item in world.Items)
            {
                Assert.That(
                    world.PlayerInventory.GetQuantity(item.Id),
                    Is.EqualTo(1000),
                    item.Id.Value);
            }
        }

        [Test]
        public void WorldView_CreatesUnifiedLandWaterAndVesselObjects()
        {
            var world = PrototypeWorldFactory.Create();
            CreateTestRoute(world);
            world.PlayerInventory.Add(world.Items[0].Id, 20);
            world.PlayerInventory.Add(world.Items[1].Id, 20);
            Assert.That(
                world.Application.Execute(
                    new AddVesselCommand("test-route", new GridPosition(5, 5)))
                    .Succeeded,
                Is.True);
            Assert.That(
                world.Application.Execute(
                    new AddVesselCommand("test-route", new GridPosition(6, 5)))
                    .Succeeded,
                Is.True);
            world.Vessels[0].Cargo.Add(world.Items[0].Id, 2);
            world.Vessels[0].Cargo.Add(world.Items[1].Id, 1);
            world.Vessels[0].Cargo.Add(world.Items[2].Id, 3);
            var root = new GameObject("World View Test");
            var view = root.AddComponent<PrototypeWorldView>();

            view.Initialize(world);

            Assert.That(view.SurfaceObjectCount, Is.EqualTo(2));
            Assert.That(view.LandObjectCount, Is.EqualTo(1));
            Assert.That(view.WaterTileCount, Is.GreaterThan(0));
            Assert.That(view.VesselObjectCount, Is.EqualTo(2));
            Assert.That(
                root.GetComponentsInChildren<SpriteRenderer>().Length,
                Is.LessThan(PrototypeMapFactory.Width * 2));
            Assert.That(
                root.GetComponentsInChildren<TilemapRenderer>().Length,
                Is.EqualTo(1));
            Assert.That(view.WorldBounds.size.x, Is.EqualTo(PrototypeMapFactory.Width));
            Assert.That(view.WorldBounds.size.y, Is.EqualTo(PrototypeMapFactory.Height));

            var vessel = root.transform.Find(
                "World/Vessels/Vessel player-vessel-1");
            var outline = vessel.Find("Outline").GetComponent<SpriteRenderer>();
            var fill = vessel.Find("Fill").GetComponent<SpriteRenderer>();
            var cargo_icons = vessel.Find("Cargo Icons")
                .GetComponent<VesselCargoIconView>();
            var sorting_group = vessel.GetComponent<SortingGroup>();
            var next_vessel = root.transform.Find(
                "World/Vessels/Vessel player-vessel-2");
            var next_sorting_group =
                next_vessel.GetComponent<SortingGroup>();

            Assert.That(outline.color, Is.EqualTo(Color.black));
            Assert.That(sorting_group, Is.Not.Null);
            Assert.That(
                sorting_group.sortingOrder,
                Is.EqualTo(PrototypeWorldView.VesselGroupSortingOrder));
            Assert.That(
                next_sorting_group.sortingOrder,
                Is.GreaterThan(sorting_group.sortingOrder));
            Assert.That(
                fill.color,
                Is.EqualTo(Color.white));
            Assert.That(
                outline.sprite.bounds.size.y
                / outline.sprite.bounds.size.x,
                Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(
                (outline.sprite.bounds.size.x - fill.sprite.bounds.size.x) * 0.5f,
                Is.EqualTo(VesselAppearance.OutlineThickness).Within(0.001f));
            Assert.That(
                (outline.sprite.bounds.size.y - fill.sprite.bounds.size.y) * 0.5f,
                Is.EqualTo(VesselAppearance.OutlineThickness).Within(0.001f));
            Assert.That(
                outline.sprite.texture.GetPixel(0, 0).a,
                Is.LessThan(0.01f));
            Assert.That(
                outline.sprite.texture.GetPixel(
                    outline.sprite.texture.width / 2,
                    outline.sprite.texture.height / 2).a,
                Is.LessThan(0.01f));
            Assert.That(cargo_icons.VisibleIconCount, Is.EqualTo(3));
            var icon_renderers = vessel.Find("Cargo Icons")
                .GetComponentsInChildren<SpriteRenderer>();
            Assert.That(icon_renderers, Has.Length.EqualTo(3));
            System.Array.Sort(
                icon_renderers,
                (left, right) => left.transform.localPosition.x.CompareTo(
                    right.transform.localPosition.x));

            foreach (var icon in icon_renderers)
            {
                Assert.That(
                    icon.transform.localScale.x,
                    Is.EqualTo(VesselCargoIconView.IconSize)
                        .Within(0.001f));
                Assert.That(
                    icon.sortingOrder,
                    Is.EqualTo(
                        PrototypeWorldView.VesselCargoSortingOrder));
                Assert.That(
                    Mathf.Abs(icon.transform.localPosition.x)
                    + VesselCargoIconView.IconSize * 0.5f,
                    Is.LessThanOrEqualTo(
                        VesselAppearance.Width * 0.5f + 0.001f));
            }

            Assert.That(
                icon_renderers[1].transform.localPosition.x
                - icon_renderers[0].transform.localPosition.x,
                Is.LessThan(VesselCargoIconView.IconSize));
            Assert.That(
                fill.sortingOrder,
                Is.LessThan(icon_renderers[0].sortingOrder));
            Assert.That(
                icon_renderers[0].sortingOrder,
                Is.LessThan(outline.sortingOrder));

            vessel.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cargo_icons.FaceCamera();

            foreach (var icon in icon_renderers)
            {
                Assert.That(
                    Quaternion.Angle(
                        icon.transform.rotation,
                        Quaternion.identity),
                    Is.LessThan(0.01f));
            }

            Assert.That(
                view.TryGetVesselAtWorld(vessel.position, out var hit_vessel),
                Is.True);
            Assert.That(hit_vessel, Is.SameAs(world.Vessels[0]));

            view.SetVesselAlpha(0.5f);

            Assert.That(view.VesselAlpha, Is.EqualTo(0.5f));
            Assert.That(outline.color.a, Is.EqualTo(0.5f));
            Assert.That(fill.color.a, Is.EqualTo(0.5f));
            Assert.That(
                vessel.Find("Cargo Icons")
                    .GetComponentInChildren<SpriteRenderer>().color.a,
                Is.EqualTo(0.5f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void EmptyWorld_TrafficSystemTicksWithoutVessels()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            clock.Advance(1f);

            Assert.That(world.Vessels, Is.Empty);
            Assert.That(world.Routes, Is.Empty);
        }

        [Test]
        public void WaterSurface_TracksMapChangesAndExtendsSeaPastBounds()
        {
            var map = PrototypeMapFactory.Create();
            var root = new GameObject(
                "Water Surface Test",
                typeof(Grid),
                typeof(WaterSurfaceRenderer));
            var surface = root.GetComponent<WaterSurfaceRenderer>();
            surface.Initialize(map, 1f);
            var initial_count = surface.WaterTileCount;

            Assert.That(
                surface.Tilemap.HasTile(new Vector3Int(0, -1, 0)),
                Is.True);

            var added_position = FindLandTile(map);
            map.SetSurface(added_position, SurfaceType.Water);

            Assert.That(surface.WaterTileCount, Is.EqualTo(initial_count + 1));
            Assert.That(
                surface.Tilemap.HasTile(
                    new Vector3Int(added_position.X, added_position.Y, 0)),
                Is.True);

            map.SetSurface(added_position, SurfaceType.Land);

            Assert.That(surface.WaterTileCount, Is.EqualTo(initial_count));
            Assert.That(
                map.GetSurface(added_position),
                Is.EqualTo(SurfaceType.Land));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WaterSurface_WritesSimulationTimeToRendererProperties()
        {
            var map = PrototypeMapFactory.Create();
            var root = new GameObject(
                "Water Shader Time Test",
                typeof(Grid),
                typeof(WaterSurfaceRenderer));
            var surface = root.GetComponent<WaterSurfaceRenderer>();
            surface.Initialize(map, 1f);

            surface.SetSimulationTime(12.5f);

            var properties = new MaterialPropertyBlock();
            root.GetComponentInChildren<TilemapRenderer>()
                .GetPropertyBlock(properties);
            Assert.That(
                properties.GetFloat("_SimulationTime"),
                Is.EqualTo(12.5f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WaterSurface_RendersConcaveWaterOnThreeSidedLandTile()
        {
            var map = new GridMapState(2, 2);
            map.SetSurface(new GridPosition(1, 1), SurfaceType.Water);
            map.SetSurface(new GridPosition(0, 0), SurfaceType.Water);
            map.SetSurface(new GridPosition(1, 0), SurfaceType.Water);
            var root = new GameObject(
                "Concave Water Test",
                typeof(Grid),
                typeof(WaterSurfaceRenderer));
            var surface = root.GetComponent<WaterSurfaceRenderer>();
            surface.Initialize(map, 1f);
            var land_position = new Vector3Int(0, 1, 0);

            Assert.That(map.IsNavigable(new GridPosition(0, 1)), Is.False);
            Assert.That(
                surface.Tilemap.GetTile(land_position),
                Is.TypeOf<WaterSdfLandTile>());
            Assert.That(surface.WaterTileCount, Is.EqualTo(3));
            Assert.That(surface.LandTransitionTileCount, Is.EqualTo(1));

            map.SetSurface(new GridPosition(1, 0), SurfaceType.Land);

            Assert.That(surface.Tilemap.GetTile(land_position), Is.Null);
            Assert.That(surface.LandTransitionTileCount, Is.Zero);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WorldView_UsesInsetExportPortSprite()
        {
            var world = PrototypeWorldFactory.Create();
            var root = new GameObject("World View Tile Visual Test");
            var view = root.AddComponent<PrototypeWorldView>();
            var catalog = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);

            view.Initialize(world);

            var building = root.transform.Find(
                    "World/Buildings/Building export_port")
                .GetComponentInChildren<SpriteRenderer>();
            var port = root.transform.Find(
                    "World/Buildings/Building export_port/Port 1")
                .GetComponent<SpriteRenderer>();

            Assert.That(catalog, Is.Not.Null);
            Assert.That(
                building.sprite,
                Is.SameAs(catalog.GetBuilding("export_port")));
            Assert.That(building.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(building.color, Is.EqualTo(Color.white));
            Assert.That(
                building.sortingOrder,
                Is.EqualTo(PrototypeWorldView.BuildingSortingOrder));
            Assert.That(
                port.sortingOrder,
                Is.EqualTo(PrototypeWorldView.BuildingPortSortingOrder));
            Assert.That(port.color, Is.EqualTo(Color.black));
            Assert.That(
                port.sprite,
                Is.SameAs(BuildingAppearance.PortMarkerSprite));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void TileVisualCatalog_CoversPrototypeItemResourceAndBuildingIds()
        {
            var catalog = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            var item_ids = new[] { "copper_ore", "refined_copper", "coal" };
            var resource_ids = new[] { "copper_ore", "coal" };
            var building_ids = new[]
            {
                "copper-mine-a",
                "copper-mine-b",
                "coal-mine",
                "smelter",
                "copper-warehouse-a",
                "copper-warehouse-b",
                "coal-warehouse",
                "export_port",
                "mine",
                "warehouse"
            };

            Assert.That(catalog, Is.Not.Null);

            foreach (var id in item_ids)
            {
                var sprite = catalog.GetItem(id);
                Assert.That(sprite, Is.Not.Null, id);
                Assert.That(sprite.texture.width, Is.EqualTo(256), id);
                Assert.That(sprite.texture.height, Is.EqualTo(256), id);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(256f), id);
            }

            foreach (var id in resource_ids)
                Assert.That(catalog.GetResource(id), Is.Not.Null, id);

            foreach (var id in building_ids)
                Assert.That(catalog.GetBuilding(id), Is.Not.Null, id);
        }

        [Test]
        public void WorldView_PlacesWaterAboveOneMapSizedLandSprite()
        {
            var root = new GameObject("Layered Surface Test");
            var view = root.AddComponent<PrototypeWorldView>();
            view.Initialize(PrototypeWorldFactory.Create());

            var land = root.transform.Find("World/Surfaces/Land")
                .GetComponent<SpriteRenderer>();
            var water = root.GetComponentInChildren<TilemapRenderer>();

            Assert.That(
                land.transform.localScale.x,
                Is.EqualTo(PrototypeMapFactory.Width));
            Assert.That(
                land.transform.localScale.y,
                Is.EqualTo(PrototypeMapFactory.Height));
            Assert.That(
                land.color,
                Is.EqualTo((Color)new Color32(
                    0x9C,
                    0xD7,
                    0x7E,
                    0xFF)));
            Assert.That(land.sortingOrder, Is.EqualTo(0));
            Assert.That(water.sortingOrder, Is.EqualTo(1));
            Assert.That(
                water.sharedMaterial,
                Is.SameAs(
                    Resources.Load<Material>("WaterSurfaceMaterial")));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void CameraBounds_LimitZoomToMap()
        {
            var bounds = new Bounds(
                new Vector3(17.5f, 11.5f),
                new Vector3(36f, 24f));

            var maximum_size =
                PrototypeMapCameraController.CalculateMaximumOrthographicSize(
                    bounds,
                    16f / 9f,
                    0.85f);

            Assert.That(maximum_size, Is.EqualTo(8.60625f).Within(0.001f));
        }

        [Test]
        public void CameraBounds_ClampViewportInsideMap()
        {
            var bounds = new Bounds(
                new Vector3(17.5f, 11.5f),
                new Vector3(36f, 24f));
            const float orthographic_size = 5f;
            const float aspect = 16f / 9f;

            var clamped = PrototypeMapCameraController.ClampPosition(
                bounds,
                orthographic_size,
                aspect,
                new Vector3(-100f, 100f, -10f));
            var horizontal_extent = orthographic_size * aspect;

            Assert.That(
                clamped.x - horizontal_extent,
                Is.EqualTo(bounds.min.x).Within(0.001f));
            Assert.That(
                clamped.y + orthographic_size,
                Is.EqualTo(bounds.max.y).Within(0.001f));
            Assert.That(clamped.z, Is.EqualTo(-10f));
        }

        [Test]
        public void CameraInitialization_UsesRequestedMapView()
        {
            var camera_object = new GameObject(
                "Configured Camera",
                typeof(Camera),
                typeof(PrototypeMapCameraController));
            var camera = camera_object.GetComponent<Camera>();
            var controller = camera_object.GetComponent<
                PrototypeMapCameraController>();
            var bounds = new Bounds(
                new Vector3(17.5f, 11.5f),
                new Vector3(36f, 24f));

            controller.Initialize(
                bounds,
                new Vector2(12f, 8f),
                5.25f);

            Assert.That(camera.orthographicSize, Is.EqualTo(5.25f));
            Assert.That(camera.transform.position.x, Is.EqualTo(12f));
            Assert.That(camera.transform.position.y, Is.EqualTo(8f));
            Object.DestroyImmediate(camera_object);
        }

        [Test]
        public void CameraPan_MatchesPointerPixelsAtCurrentZoom()
        {
            var translation =
                PrototypeMapCameraController.CalculatePanTranslation(
                    new Vector2(100f, -50f),
                    5f,
                    1000);

            Assert.That(translation.x, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(translation.y, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(translation.z, Is.Zero);
        }

        [Test]
        public void CameraPanGesture_RequiresActualPointerMovement()
        {
            Assert.That(
                PrototypeMapCameraController.IsPanGesture(Vector2.zero),
                Is.False);
            Assert.That(
                PrototypeMapCameraController.IsPanGesture(
                    new Vector2(2f, 0f)),
                Is.True);
        }

        [TestCase(4f)]
        [TestCase(5.25f)]
        [TestCase(6.5f)]
        [TestCase(7.5f)]
        [TestCase(8.60625f)]
        public void CameraPan_ReturningToAnchorRestoresBoundaryPosition(
            float orthographic_size)
        {
            var bounds = new Bounds(
                new Vector3(17.5f, 11.5f),
                new Vector3(36f, 24f));
            const float aspect = 16f / 9f;
            var camera_anchor = new Vector3(
                bounds.min.x + orthographic_size * aspect,
                bounds.center.y,
                -10f);
            var pointer_anchor = new Vector2(500f, 500f);
            var outward_position =
                PrototypeMapCameraController.CalculateAnchoredPanPosition(
                    camera_anchor,
                    pointer_anchor,
                    pointer_anchor + new Vector2(200f, 0f),
                    orthographic_size,
                    1000);
            var clipped_position =
                PrototypeMapCameraController.ClampPosition(
                    bounds,
                    orthographic_size,
                    aspect,
                    outward_position);
            var returned_position =
                PrototypeMapCameraController.ClampPosition(
                    bounds,
                    orthographic_size,
                    aspect,
                    PrototypeMapCameraController
                        .CalculateAnchoredPanPosition(
                            camera_anchor,
                            pointer_anchor,
                            pointer_anchor,
                            orthographic_size,
                            1000));

            Assert.That(clipped_position.x, Is.EqualTo(camera_anchor.x));
            Assert.That(returned_position, Is.EqualTo(camera_anchor));
        }

        [Test]
        public void WorldView_ConvertsWorldPointToGridTile()
        {
            var root = new GameObject("World View Conversion Test");
            var view = root.AddComponent<PrototypeWorldView>();
            view.Initialize(PrototypeWorldFactory.Create());

            var converted = view.TryWorldToGrid(
                new Vector3(4.49f, 6.51f),
                out var position);

            Assert.That(converted, Is.True);
            Assert.That(position, Is.EqualTo(new GridPosition(4, 7)));
            Assert.That(
                view.TryWorldToGrid(new Vector3(-1f, 0f), out _),
                Is.False);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WorldView_RefreshesPlacedBuildingVisuals()
        {
            var world = PrototypeWorldFactory.Create();
            var root = new GameObject("World View Building Test");
            var view = root.AddComponent<PrototypeWorldView>();
            view.Initialize(world);
            var initial_count = view.BuildingObjectCount;
            UnlockWarehouse(world);
            var origin = new GridPosition(10, 10);
            world.Map.SetSurface(origin, SurfaceType.Land);
            world.Map.SetSurface(new GridPosition(10, 11), SurfaceType.Water);
            world.Map.SetSurface(new GridPosition(11, 10), SurfaceType.Water);
            world.Map.SetSurface(new GridPosition(10, 9), SurfaceType.Water);
            world.Map.SetSurface(new GridPosition(9, 10), SurfaceType.Water);
            var copper = new DefinitionId("copper_ore");
            var inventory_before_build =
                world.PlayerInventory.GetQuantity(copper);
            var warehouse = FindBuildingDefinition(
                new List<BuildingPlacementDefinition>(
                    world.GameState.BuildingDefinitions),
                "warehouse");

            var result = world.Application.Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    origin));
            view.RefreshBuildings();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                world.PlayerInventory.GetQuantity(copper),
                Is.EqualTo(
                    inventory_before_build
                    - warehouse.ConstructionCost[0].Amount));
            Assert.That(view.BuildingObjectCount, Is.EqualTo(initial_count + 1));
            Assert.That(world.GameState.Ports, Has.Count.EqualTo(5));
            Assert.That(world.PortCalls, Is.Empty);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WorldView_HidesLandFacingBuildingPorts()
        {
            var world = PrototypeWorldFactory.Create();
            var origin = new GridPosition(10, 10);
            world.Map.SetSurface(origin, SurfaceType.Land);
            world.Map.SetSurface(new GridPosition(11, 10), SurfaceType.Water);
            world.Map.SetSurface(new GridPosition(10, 11), SurfaceType.Land);
            world.Map.SetSurface(new GridPosition(9, 10), SurfaceType.Land);
            world.Map.SetSurface(new GridPosition(10, 9), SurfaceType.Land);
            UnlockWarehouse(world);
            var result = world.Application.Execute(
                new BuildBuildingCommand(
                    "warehouse-ports",
                    "warehouse",
                    origin));
            var root = new GameObject("World View Port Visibility Test");
            var view = root.AddComponent<PrototypeWorldView>();

            view.Initialize(world);

            var building = root.transform.Find(
                "World/Buildings/Building warehouse-ports");
            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(building.Find("Port 1"), Is.Not.Null);
            Assert.That(building.Find("Port 2"), Is.Null);
            Assert.That(building.Find("Port 3"), Is.Null);
            Assert.That(building.Find("Port 4"), Is.Null);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WorldView_RefreshesPurchasedVesselVisuals()
        {
            var world = PrototypeWorldFactory.Create();
            var root = new GameObject("World View Vessel Refresh Test");
            var view = root.AddComponent<PrototypeWorldView>();
            view.Initialize(world);
            CreateTestRoute(world);
            FundNextVesselPurchase(world);

            var result = world.Application.Execute(
                new AddVesselCommand(
                    "test-route",
                    new GridPosition(5, 5)));
            view.RefreshVessels();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(view.VesselObjectCount, Is.EqualTo(1));
            Assert.That(
                root.transform.Find(
                    "World/Vessels/Vessel player-vessel-1"),
                Is.Not.Null);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void PurchasedVessel_JoinsLiveTrafficSimulation()
        {
            var world = PrototypeWorldFactory.Create();
            CreateTestRoute(world);
            var start = new GridPosition(5, 5);
            FundNextVesselPurchase(world);
            var result = world.Application.Execute(
                new AddVesselCommand("test-route", start));

            for (var tick = 1; tick <= 4; tick++)
                world.Traffic.Tick(tick);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                world.Vessels[world.Vessels.Count - 1].Position,
                Is.Not.EqualTo(start));
        }

        static RouteDefinition CreateTestRoute(PrototypeWorld world)
        {
            var tiles = new[]
            {
                new GridPosition(5, 5),
                new GridPosition(6, 5),
                new GridPosition(6, 6),
                new GridPosition(5, 6)
            };

            foreach (var tile in tiles)
                world.Map.SetSurface(tile, SurfaceType.Water);

            var route = new RouteDefinition(
                "test-route",
                "테스트 호선",
                tiles);
            world.GameState.SetRoute(route);
            return route;
        }

        static void FundNextVesselPurchase(PrototypeWorld world)
        {
            var purchase = world.GameState.VesselPurchases[0];

            foreach (var cost in purchase.GetCost(
                         world.GameState.PurchasedVesselCount))
            {
                world.PlayerInventory.Add(cost.ItemId, cost.Amount);
            }
        }

        static void UnlockWarehouse(PrototypeWorld world)
        {
            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 50);
            var result = world.Research.Research(
                new DefinitionId("unlock_warehouse"));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        static BuildingPlacementDefinition FindBuildingDefinition(
            IReadOnlyList<BuildingPlacementDefinition> definitions,
            string id)
        {
            foreach (var definition in definitions)
            {
                if (definition.Id.Value == id)
                    return definition;
            }

            throw new AssertionException($"건물 정의 '{id}'를 찾을 수 없습니다.");
        }

        static GridPosition FindLandTile(GridMapState map)
        {
            foreach (var position in map.Positions)
            {
                if (map.GetSurface(position) == SurfaceType.Land
                    && map.GetBuilding(position) == null)
                {
                    return position;
                }
            }

            throw new AssertionException("테스트에 사용할 육지 타일이 없습니다.");
        }
    }
}
