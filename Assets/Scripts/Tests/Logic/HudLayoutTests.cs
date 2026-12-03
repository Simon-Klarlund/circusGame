using System.Collections.Generic;
using CircusGame.UI;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class HudLayoutTests
    {
        static readonly string[] s_Names = { "Clock", "Objective", "DevHints", "Banner", "Notices", "Wallet", "Prompt", "Hotbar" };

        // Virtual screen sizes: UI scale 0.75 to 1.5 at 16:9 and 16:10, plus the small 550 x 500 window of the playtest
        // (scale 1 keeps the virtual height at 720, so only the width shrinks to 792).
        static IEnumerable<(float w, float h)> Sizes()
        {
            foreach (var scale in new[] { 0.75f, 1f, 1.25f, 1.5f })
            {
                var h = 720f / scale;
                yield return (h * 16f / 9f, h);
                yield return (h * 16f / 10f, h);
            }

            yield return (792f, 720f);
            yield return (768f, 480f);
        }

        [Test]
        public void NoTwoZonesOverlapAtAnySupportedSize()
        {
            foreach (var (w, h) in Sizes())
            {
                var zones = HudLayout.Compute(w, h).All;
                for (var i = 0; i < zones.Length; i++)
                {
                    for (var j = i + 1; j < zones.Length; j++)
                    {
                        Assert.IsFalse(zones[i].Overlaps(zones[j]), $"{s_Names[i]} overlaps {s_Names[j]} at {w} x {h}");
                    }
                }
            }
        }

        [Test]
        public void EveryZoneStaysOnScreenAndHasRoom()
        {
            foreach (var (w, h) in Sizes())
            {
                var zones = HudLayout.Compute(w, h).All;
                for (var i = 0; i < zones.Length; i++)
                {
                    Assert.IsTrue(zones[i].FitsIn(w, h), $"{s_Names[i]} leaves the screen at {w} x {h}");
                    Assert.Greater(zones[i].Width, 100f, $"{s_Names[i]} too narrow at {w} x {h}");
                    Assert.Greater(zones[i].Height, 40f, $"{s_Names[i]} too short at {w} x {h}");
                }
            }
        }

        [Test]
        public void WalletNeverSitsOnTheAbilityStrip()
        {
            // The #471 bug: at about 550 x 500 the wallet covered the right-hand ability slots.
            var layout = HudLayout.Compute(792f, 720f);
            Assert.IsFalse(layout.Wallet.Overlaps(layout.Hotbar));
            Assert.Less(layout.Wallet.Bottom, layout.Hotbar.Y);
        }

        [Test]
        public void WideScreensPutTheWalletBottomRight()
        {
            var layout = HudLayout.Compute(1920f, 1080f);
            Assert.AreEqual(1080f - HudLayout.Margin, layout.Wallet.Bottom, 0.01f);
            Assert.AreEqual(1920f - HudLayout.Margin, layout.Wallet.Right, 0.01f);
        }

        [Test]
        public void ObjectiveStopsLeftOfTheClock()
        {
            foreach (var (w, h) in Sizes())
            {
                var layout = HudLayout.Compute(w, h);
                Assert.Less(layout.Objective.Right, layout.Clock.X, $"at {w} x {h}");
            }
        }

        [Test]
        public void WaypointAreaClearsObjectiveAndHotbar()
        {
            foreach (var (w, h) in Sizes())
            {
                var layout = HudLayout.Compute(w, h);
                Assert.IsFalse(layout.WaypointArea.Overlaps(layout.Objective), $"objective at {w} x {h}");
                Assert.IsFalse(layout.WaypointArea.Overlaps(layout.Hotbar), $"hotbar at {w} x {h}");
                Assert.Greater(layout.WaypointArea.Height, 100f, $"at {w} x {h}");
            }
        }
    }
}
