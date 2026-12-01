using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SalePricingTests
    {
        static CustomerDefinition Baker => CustomerDefinition.All[CustomerDefinition.IndexOf(FactoryTarget.DropOffBaker)];

        static CustomerDefinition Church => CustomerDefinition.All[CustomerDefinition.IndexOf(FactoryTarget.DropOffChurch)];

        static NightItem Pack(Additive additive, int quality) =>
            new NightItem(NightItemKind.Pack, additive, quality, PackHolder.CigarettesPerPack);

        [Test]
        public void QualityFiftyPaysTheBasePrice()
        {
            Assert.AreEqual(Baker.BasePrice, SalePricing.Price(Baker, Pack(Additive.Chili, 50)));
        }

        [Test]
        public void APartialPackPaysItsShareOfAFullPack()
        {
            var half = new NightItem(NightItemKind.Pack, Additive.Chili, 50, PackHolder.CigarettesPerPack / 2);

            Assert.AreEqual((int)System.Math.Round(Baker.BasePrice / 2f), SalePricing.Price(Baker, half));
        }

        [Test]
        public void BetterQualityPaysMore()
        {
            Assert.Greater(SalePricing.Price(Baker, Pack(Additive.None, 90)), SalePricing.Price(Baker, Pack(Additive.None, 40)));
        }

        [Test]
        public void TheRightBlendGetsABonusAndTheWrongOneHalf()
        {
            var cherry = SalePricing.Price(Church, Pack(Additive.Cherry, 50));
            var chili = SalePricing.Price(Church, Pack(Additive.Chili, 50));

            Assert.AreEqual(60, cherry);
            Assert.AreEqual(20, chili);
            Assert.IsTrue(SalePricing.IsRightBlend(Church, Pack(Additive.Cherry, 50)));
            Assert.IsFalse(SalePricing.IsRightBlend(Church, Pack(Additive.None, 50)));
            Assert.IsTrue(SalePricing.IsRightBlend(Baker, Pack(Additive.WizardDust, 50)), "the baker takes anything");
        }

        [Test]
        public void OnlyPacksSell()
        {
            Assert.AreEqual(0, SalePricing.Price(Baker, new NightItem(NightItemKind.Cigarette, Additive.None, 90)));
            Assert.AreEqual(0, SalePricing.Price(null, Pack(Additive.None, 90)));
        }

        [Test]
        public void EveryDropOffHasACustomer()
        {
            Assert.AreEqual(3, CustomerDefinition.All.Count);
            Assert.AreEqual(-1, CustomerDefinition.IndexOf(FactoryTarget.Workbench));
            foreach (var customer in CustomerDefinition.All)
            {
                Assert.Greater(customer.DemandPerNight, 0, customer.Name);
            }
        }
    }
}
