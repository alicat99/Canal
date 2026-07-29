using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using NUnit.Framework;
using UnityEngine;

namespace Canel.Game.PrototypeUI.Tests
{
    public sealed class RouteUiStateTests
    {
        [Test]
        public void LeavingRouteMode_ClearsSelectedRoute()
        {
            var state = new PrototypeUiState();
            var route = Route("alpha", new GridPosition(1, 1));
            state.SetMode(PrototypeUiMode.Routes);
            state.SelectRoute(route);

            state.SetMode(PrototypeUiMode.Basic);

            Assert.That(state.SelectedRoute, Is.Null);
        }

        [Test]
        public void RepeatedTileSelection_CyclesOverlappingRoutes()
        {
            var tile = new GridPosition(2, 3);
            var first = Route("alpha", tile);
            var second = Route("beta", tile);
            var selection = new RouteTileSelection();
            var routes = new[] { second, first };

            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(first));
            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(second));
            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(first));
        }

        [Test]
        public void RouteColor_IsStableForDefinitionId()
        {
            var route = Route("central_loop", new GridPosition(0, 0));

            Assert.That(
                RouteColorProvider.Get(route.Id),
                Is.EqualTo(RouteColorProvider.Get(route.Id)));
        }

        [Test]
        public void RoutePathTopology_MarksRepeatedEdgesAsOverlapping()
        {
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            });

            for (var index = 0; index < topology.SegmentCount; index++)
                Assert.That(topology.IsOverlapping(index), Is.True);
        }

        [Test]
        public void RoutePathTopology_LeavesUniqueEdgesOneWay()
        {
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(1, 1),
                new GridPosition(0, 1)
            });

            for (var index = 0; index < topology.SegmentCount; index++)
                Assert.That(topology.IsOverlapping(index), Is.False);
        }

        [Test]
        public void RoutePathMesh_UsesApprovedCanalRatios()
        {
            Assert.That(RoutePathMeshBuilder.RouteWidthRatio, Is.EqualTo(0.3f));
            Assert.That(
                RoutePathMeshBuilder.OverlapLineWidthRatio,
                Is.EqualTo(0.1f));
            Assert.That(
                RoutePathMeshBuilder.TriangleWidthRatio,
                Is.EqualTo(0.2f));
            Assert.That(
                RoutePathMeshBuilder.TriangleSpacingRatio,
                Is.EqualTo(0.6f));
            Assert.That(
                RoutePathMeshBuilder.CornerRadiusRatio,
                Is.EqualTo(0.28f));
        }

        [Test]
        public void MixedRoute_ContainsOverlappingAndOneWaySegments()
        {
            var route = PrototypeWorldFactory.Create().Routes[5];
            var topology = new RoutePathTopology(route.Tiles);
            var has_overlap = false;
            var has_one_way = false;

            for (var index = 0; index < topology.SegmentCount; index++)
            {
                has_overlap |= topology.IsOverlapping(index);
                has_one_way |= !topology.IsOverlapping(index);
            }

            Assert.That(has_overlap, Is.True);
            Assert.That(has_one_way, Is.True);
        }

        [Test]
        public void RoutePaths_UseRequestedStyleBelowVessels()
        {
            Assert.That(
                RouteOverlayView.RouteAlpha,
                Is.EqualTo(1f));
            Assert.That(
                RouteOverlayView.IdleRouteBrightness,
                Is.EqualTo(0.75f));
            Assert.That(
                RouteOverlayView.UnselectedRouteBrightness,
                Is.EqualTo(0.45f));
            Assert.That(
                RouteOverlayView.RouteSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselOutlineSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerSortingOrder,
                Is.GreaterThan(RouteOverlayView.RouteSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselOutlineSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerTextSortingOrder,
                Is.GreaterThan(RouteOverlayView.PortMarkerSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerTextSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselOutlineSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerAnimationDuration,
                Is.EqualTo(0.24f));
            Assert.That(
                RouteOverlayView.PortMarkerTextBoxRatio,
                Is.EqualTo(0.28f));
        }

        [Test]
        public void RoutePortMarker_UsesApprovedDiameterAndOutline()
        {
            var mesh = RoutePortMarkerMeshBuilder.Build(
                1f,
                Color.red);

            Assert.That(
                RoutePortMarkerMeshBuilder.DiameterRatio,
                Is.EqualTo(0.5f));
            Assert.That(
                RoutePortMarkerMeshBuilder.OutlineThicknessRatio,
                Is.EqualTo(0.1f));
            Assert.That(mesh.bounds.size.x, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(0.5f).Within(0.001f));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void RoutePathMesh_RoundsReversalEndpoints()
        {
            var points = new[]
            {
                new Vector3(0f, 0f),
                new Vector3(1f, 0f),
                new Vector3(2f, 0f),
                new Vector3(1f, 0f)
            };
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            });
            var mesh = RoutePathMeshBuilder.Build(
                points,
                topology,
                1f,
                Color.red);

            Assert.That(mesh.bounds.min.x, Is.EqualTo(-0.15f).Within(0.001f));
            Assert.That(mesh.bounds.max.x, Is.EqualTo(2.15f).Within(0.001f));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void LeavingBuildMode_ClearsSelectedBuilding()
        {
            var state = new PrototypeUiState();
            var building = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land);
            state.SetMode(PrototypeUiMode.Build);
            state.SelectBuilding(building);

            state.SetMode(PrototypeUiMode.Basic);

            Assert.That(state.SelectedBuilding, Is.Null);
        }

        static RouteDefinition Route(string id, params GridPosition[] tiles)
        {
            return new RouteDefinition(id, id, tiles);
        }
    }
}
