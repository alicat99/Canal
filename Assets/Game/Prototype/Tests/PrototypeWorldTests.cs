using System.Collections.Generic;
using Canel.Game.Exports;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Simulation;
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
        public void IntegratedWorld_CompletesExportCampaign()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            for (var tick = 0;
                 tick < 1500 && world.Exports.Status == ExportCampaignStatus.Running;
                 tick++)
            {
                clock.Advance(1f);
            }

            Assert.That(world.Routes.Count, Is.EqualTo(6));
            Assert.That(
                world.Routes[5].Id.Value,
                Is.EqualTo("mixed_overlap_demo"));
            Assert.That(world.Vessels.Count, Is.EqualTo(9));
            Assert.That(world.Items.Count, Is.EqualTo(3));
            Assert.That(world.PortCalls.Count, Is.EqualTo(11));
            Assert.That(world.GameState.Ports, Has.Count.EqualTo(17));
            Assert.That(world.PortCalls[10].Port.DisplayName, Is.EqualTo("수출항"));
            PlacedBuilding export_port = null;

            foreach (var building in world.GameState.Buildings)
            {
                if (building.InstanceId == "export_port")
                    export_port = building;
            }

            Assert.That(
                export_port.Inventory,
                Is.SameAs(world.PlayerInventory));
            var central_ports = new List<GridPosition>();

            foreach (var call in world.PortCalls)
            {
                if (call.Route.Id.Value == "central_loop")
                    central_ports.Add(call.Port.DockingTile);
            }

            Assert.That(
                central_ports,
                Is.EqualTo(new[]
                {
                    new GridPosition(4, 3),
                    new GridPosition(4, 7),
                    new GridPosition(7, 7),
                    new GridPosition(10, 6),
                    new GridPosition(7, 3)
                }));
            Assert.That(world.Items[2].DisplayName, Is.EqualTo("제련 구리"));
            Assert.That(world.GameState.BuildingDefinitions, Has.Count.EqualTo(3));
            Assert.That(world.Exports.CompletedOrderCount, Is.EqualTo(3));
            Assert.That(world.Exports.Status, Is.EqualTo(ExportCampaignStatus.Succeeded));
            Assert.That(
                world.Vessels,
                Has.All.Property("Definition")
                    .Property("TilesPerTick")
                    .EqualTo(0.25f));
        }

        [Test]
        public void PrototypeMap_ContainsLoopBranchesAndResources()
        {
            var map = PrototypeMapFactory.Create();

            Assert.That(map.Width, Is.EqualTo(36));
            Assert.That(map.Height, Is.EqualTo(24));
            Assert.That(map.IsNavigable(new GridPosition(4, 3)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(10, 7)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(1, 4)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(1, 6)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(13, 5)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(12, 9)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(18, 9)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(11, 12)), Is.True);
            Assert.That(map.IsNavigable(new GridPosition(19, 16)), Is.True);
            for (var y = PrototypeMapFactory.RouteCreationTestMinY;
                 y <= PrototypeMapFactory.RouteCreationTestMaxY;
                 y++)
            for (var x = PrototypeMapFactory.RouteCreationTestMinX;
                 x <= PrototypeMapFactory.RouteCreationTestMaxX;
                 x++)
            {
                Assert.That(
                    map.IsNavigable(new GridPosition(x, y)),
                    Is.True,
                    $"Route creation test tile ({x}, {y})");
            }

            Assert.That(
                map.IsNavigable(
                    new GridPosition(
                        PrototypeMapFactory.RouteCreationTestMinX - 1,
                        PrototypeMapFactory.RouteCreationTestMinY)),
                Is.False);
            Assert.That(
                map.GetResource(new GridPosition(0, 4)).Value.Value,
                Is.EqualTo("copper_ore"));
            Assert.That(
                map.GetResource(new GridPosition(14, 5)).Value.Value,
                Is.EqualTo("coal"));
            Assert.That(
                map.GetBuilding(new GridPosition(7, 2)),
                Is.EqualTo("export_port"));
            Assert.That(
                map.GetSurface(new GridPosition(0, 0)),
                Is.EqualTo(SurfaceType.Sea));
            Assert.That(
                map.GetSurface(new GridPosition(35, 1)),
                Is.EqualTo(SurfaceType.Sea));
            Assert.That(
                map.GetSurface(new GridPosition(7, 2)),
                Is.EqualTo(SurfaceType.Land));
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
            Assert.That(campaign.Orders[0].TimeLimitTicks, Is.EqualTo(300));
            Assert.That(campaign.Orders[0].Requirements.Count, Is.EqualTo(1));
            Assert.That(campaign.Orders[1].Id.Value, Is.EqualTo("first_refined"));
            Assert.That(campaign.Orders[2].Id.Value, Is.EqualTo("scaled_refined"));
        }

        [Test]
        public void WorldView_CreatesUnifiedLandWaterAndVesselObjects()
        {
            var world = PrototypeWorldFactory.Create();
            world.Vessels[0].Cargo.Add(world.Items[0].Id, 2);
            world.Vessels[0].Cargo.Add(world.Items[1].Id, 1);
            world.Vessels[0].Cargo.Add(world.Items[2].Id, 3);
            var root = new GameObject("World View Test");
            var view = root.AddComponent<PrototypeWorldView>();

            view.Initialize(world);

            Assert.That(view.SurfaceObjectCount, Is.EqualTo(2));
            Assert.That(view.LandObjectCount, Is.EqualTo(1));
            Assert.That(view.WaterTileCount, Is.EqualTo(231));
            Assert.That(view.VesselObjectCount, Is.EqualTo(9));
            Assert.That(
                root.GetComponentsInChildren<SpriteRenderer>().Length,
                Is.LessThan(PrototypeMapFactory.Width * 2));
            Assert.That(
                root.GetComponentsInChildren<TilemapRenderer>().Length,
                Is.EqualTo(1));
            Assert.That(view.WorldBounds.size.x, Is.EqualTo(PrototypeMapFactory.Width));
            Assert.That(view.WorldBounds.size.y, Is.EqualTo(PrototypeMapFactory.Height));

            var vessel = root.transform.Find(
                "World/Vessels/Vessel copper-a-1");
            var outline = vessel.Find("Outline").GetComponent<SpriteRenderer>();
            var fill = vessel.Find("Fill").GetComponent<SpriteRenderer>();
            var cargo_icons = vessel.Find("Cargo Icons")
                .GetComponent<VesselCargoIconView>();
            var sorting_group = vessel.GetComponent<SortingGroup>();
            var next_vessel = root.transform.Find(
                "World/Vessels/Vessel copper-b-1");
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
        public void PassingDemo_StartsWithOpposingTraffic()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            clock.Advance(1f);

            Assert.That(
                world.Traffic.GetStatus("passing-east"),
                Is.EqualTo(Canel.Game.Traffic.TrafficStatus.OpposingTraffic));
            Assert.That(
                world.Traffic.GetStatus("passing-west"),
                Is.EqualTo(Canel.Game.Traffic.TrafficStatus.OpposingTraffic));
            Assert.That(
                world.Traffic.GetSpeedMultiplier("passing-east"),
                Is.EqualTo(0.1f));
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

            var added_position = new GridPosition(20, 10);
            map.SetSurface(added_position, SurfaceType.Water);

            Assert.That(surface.WaterTileCount, Is.EqualTo(initial_count + 1));
            Assert.That(
                surface.Tilemap.HasTile(new Vector3Int(20, 10, 0)),
                Is.True);

            map.SetSurface(added_position, SurfaceType.Land);

            Assert.That(surface.WaterTileCount, Is.EqualTo(initial_count));
            Assert.That(
                surface.Tilemap.HasTile(new Vector3Int(20, 10, 0)),
                Is.False);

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
        public void WorldView_UsesFullTileResourcesAndInsetBuildingSprites()
        {
            var world = PrototypeWorldFactory.Create();
            var root = new GameObject("World View Tile Visual Test");
            var view = root.AddComponent<PrototypeWorldView>();
            var catalog = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);

            view.Initialize(world);

            var resource = root.transform.Find(
                    "World/Details/Resource copper_ore")
                .GetComponent<SpriteRenderer>();
            var building = root.transform.Find(
                    "World/Buildings/Building copper-mine-a")
                .GetComponentInChildren<SpriteRenderer>();
            var port = root.transform.Find(
                    "World/Buildings/Building copper-mine-a/Port 1")
                .GetComponent<SpriteRenderer>();
            var warehouse_renderers = root.transform.Find(
                    "World/Buildings/Building copper-warehouse-a")
                .GetComponentsInChildren<SpriteRenderer>();

            Assert.That(catalog, Is.Not.Null);
            Assert.That(
                resource.sprite,
                Is.SameAs(catalog.GetResource("copper_ore")));
            Assert.That(
                building.sprite,
                Is.SameAs(catalog.GetBuilding("copper-mine-a")));
            Assert.That(resource.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(building.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(resource.color, Is.EqualTo(Color.white));
            Assert.That(building.color, Is.EqualTo(Color.white));
            Assert.That(resource.sortingOrder, Is.EqualTo(2));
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
            Assert.That(
                port.transform.localPosition,
                Is.EqualTo(new Vector3(
                    BuildingAppearance.PortMarkerEdgeOffset,
                    4f)));
            Assert.That(
                warehouse_renderers,
                Has.Exactly(4)
                    .Matches<SpriteRenderer>(renderer =>
                        renderer.name.StartsWith("Port ")));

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
            world.PlayerInventory.Add(
                new DefinitionId("refined_copper"),
                2);
            world.Map.SetSurface(
                new GridPosition(15, 14),
                SurfaceType.Water);
            world.Map.SetSurface(
                new GridPosition(16, 13),
                SurfaceType.Water);

            var result = world.Application.Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(15, 13)));
            view.RefreshBuildings();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                world.PlayerInventory.GetQuantity(
                    new DefinitionId("refined_copper")),
                Is.Zero);
            Assert.That(view.BuildingObjectCount, Is.EqualTo(initial_count + 1));
            Assert.That(world.PortCalls, Has.Count.EqualTo(13));
            Assert.That(
                world.PortCalls[11].Port.DockingTile,
                Is.EqualTo(new GridPosition(14, 13)));
            Assert.That(
                world.PortCalls[11].Route.Id.Value,
                Is.EqualTo("mixed_overlap_demo"));
            Assert.That(
                world.PortCalls[12].Port.DockingTile,
                Is.EqualTo(new GridPosition(15, 12)));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WorldView_RefreshesPurchasedVesselVisuals()
        {
            var world = PrototypeWorldFactory.Create();
            var root = new GameObject("World View Vessel Refresh Test");
            var view = root.AddComponent<PrototypeWorldView>();
            view.Initialize(world);
            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 2);
            world.PlayerInventory.Add(new DefinitionId("coal"), 1);

            var result = world.Application.Execute(
                new AddVesselCommand(
                    "mixed_overlap_demo",
                    new GridPosition(11, 12)));
            view.RefreshVessels();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(view.VesselObjectCount, Is.EqualTo(10));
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
            var start = new GridPosition(11, 12);
            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 2);
            world.PlayerInventory.Add(new DefinitionId("coal"), 1);
            var result = world.Application.Execute(
                new AddVesselCommand("mixed_overlap_demo", start));

            for (var tick = 1; tick <= 4; tick++)
                world.Traffic.Tick(tick);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                world.Vessels[world.Vessels.Count - 1].Position,
                Is.Not.EqualTo(start));
        }
    }
}
