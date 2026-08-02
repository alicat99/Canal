using UnityEditor;
using NUnit.Framework;

namespace Canel.Game.Research.Tests
{
    public sealed class ResearchCatalogAssetTests
    {
        const string CatalogPath =
            "Assets/Game/Research/Resources/PrototypeResearchCatalog.asset";

        [Test]
        public void PrototypeCatalog_HasValidPositionedIconNodes()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                CatalogPath);

            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.Nodes, Has.Count.EqualTo(7));
            Assert.That(asset.ToCatalog().Definitions, Has.Count.EqualTo(7));

            foreach (var node in asset.Nodes)
                Assert.That(node.Icon, Is.Not.Null, node.Id);
        }
    }
}
