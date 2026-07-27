using NUnit.Framework;

namespace Canel.Game.Simulation.Tests
{
    public sealed class DefinitionCatalogTests
    {
        [Test]
        public void Indexer_ReturnsDefinitionByTypedId()
        {
            var copper = new TestDefinition("copper");
            var catalog = new DefinitionCatalog<TestDefinition>(new[] { copper });

            Assert.That(catalog[new DefinitionId("copper")], Is.SameAs(copper));
        }

        sealed class TestDefinition : IDefinition
        {
            public TestDefinition(string id)
            {
                Id = new DefinitionId(id);
            }

            public DefinitionId Id { get; }
        }
    }
}
