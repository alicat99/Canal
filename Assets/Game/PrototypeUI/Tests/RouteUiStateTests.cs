using Canel.Game.GridMap;
using Canel.Game.Routes;
using NUnit.Framework;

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

        static RouteDefinition Route(string id, params GridPosition[] tiles)
        {
            return new RouteDefinition(id, id, tiles);
        }
    }
}
