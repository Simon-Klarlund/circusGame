using CircusGame.Settings;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class GraphicsPresetsTests
    {
        [Test]
        public void HighMatchesTheProjectAsset()
        {
            var high = GraphicsPresets.For(GraphicsQuality.High);
            Assert.AreEqual(1f, high.RenderScale);
            Assert.AreEqual(80f, high.ShadowDistance);
            Assert.AreEqual(4, high.Msaa);
            Assert.AreEqual(4, high.ShadowCascades);
            Assert.AreEqual(2048, high.ShadowResolution);
            Assert.IsTrue(high.SoftShadows);
        }

        [Test]
        public void PresetsGetCheaperFromUltraToLow()
        {
            for (var q = GraphicsQuality.Low; q < GraphicsQuality.Ultra; q++)
            {
                var cheaper = GraphicsPresets.For(q);
                var dearer = GraphicsPresets.For(q + 1);
                Assert.LessOrEqual(cheaper.RenderScale, dearer.RenderScale);
                Assert.LessOrEqual(cheaper.ShadowDistance, dearer.ShadowDistance);
                Assert.LessOrEqual(cheaper.ShadowResolution, dearer.ShadowResolution);
                Assert.LessOrEqual(cheaper.Msaa, dearer.Msaa);
            }
        }

        [Test]
        public void ClampsStoredValues()
        {
            Assert.AreEqual(GraphicsPresets.Default, GraphicsPresets.ClampQuality(-1));
            Assert.AreEqual(GraphicsPresets.Default, GraphicsPresets.ClampQuality(9));
            Assert.AreEqual(GraphicsQuality.Low, GraphicsPresets.ClampQuality(0));
            Assert.AreEqual(0.5f, GraphicsPresets.ClampRenderScale(0.1f));
            Assert.AreEqual(1f, GraphicsPresets.ClampRenderScale(2f));
            Assert.AreEqual(1f, GraphicsPresets.ClampRenderScale(float.NaN));
            Assert.AreEqual(0.85f, GraphicsPresets.ClampRenderScale(0.86f), 0.0001f);
            Assert.AreEqual(144, GraphicsPresets.ClampFpsCap(144));
            Assert.AreEqual(0, GraphicsPresets.ClampFpsCap(0));
            Assert.AreEqual(GraphicsPresets.DefaultFpsCap, GraphicsPresets.ClampFpsCap(75));
            Assert.AreEqual(GraphicsPresets.Labels.Length, (int)GraphicsQuality.Ultra + 1);
        }
    }
}
