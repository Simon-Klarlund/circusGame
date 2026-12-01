using System.Collections.Generic;
using CircusGame.UI;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LoadingLinesTests
    {
        [Test]
        public void CardsAlternateBetweenTipsAndWarnings()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                LoadingLines.Card(3, slot, out var isWarning);
                Assert.AreEqual(slot % 2 == 1, isWarning, $"slot {slot}");
            }
        }

        [Test]
        public void TipsDoNotRepeatBeforeTheListRunsOut()
        {
            var seen = new HashSet<string>();
            for (var i = 0; i < LoadingLines.TipCount; i++)
            {
                Assert.IsTrue(seen.Add(LoadingLines.Card(5, i * 2, out _)), $"tip {i} repeated");
            }
        }

        [Test]
        public void NegativeSeedsWrap()
        {
            Assert.AreEqual(LoadingLines.Tip(LoadingLines.TipCount - 1), LoadingLines.Tip(-1));
            Assert.AreEqual(LoadingLines.Warning(0), LoadingLines.Card(-LoadingLines.WarningCount, 1, out _));
        }

        [Test]
        public void EveryLineFitsTheBox()
        {
            for (var i = 0; i < LoadingLines.TipCount; i++)
            {
                Assert.LessOrEqual(LoadingLines.Tip(i).Length, LoadingLines.MaxLength, LoadingLines.Tip(i));
            }

            for (var i = 0; i < LoadingLines.WarningCount; i++)
            {
                Assert.LessOrEqual(LoadingLines.Warning(i).Length, LoadingLines.MaxLength, LoadingLines.Warning(i));
            }
        }
    }
}
