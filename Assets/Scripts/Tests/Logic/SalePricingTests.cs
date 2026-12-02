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
            Assert.AreEqual((int)System.Math.Round(Baker.BasePrice * Baker.RiskFactor), SalePricing.Price(Baker, Pack(Additive.Chili, 50)));
        }

        [Test]
        public void APartialPackPaysItsShareOfAFullPack()
        {
            var half = new NightItem(NightItemKind.Pack, Additive.Chili, 50, PackHolder.CigarettesPerPack / 2);

            Assert.AreEqual((int)System.Math.Round(Baker.BasePrice * Baker.RiskFactor / 2f), SalePricing.Price(Baker, half));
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

            Assert.AreEqual(56, cherry, "30 x 1.25 risk x 1.5 wanted");
            Assert.AreEqual(19, chili, "30 x 1.25 risk x 0.5 wrong blend");
            Assert.IsTrue(SalePricing.IsRightBlend(Church, Pack(Additive.Cherry, 50)));
            Assert.IsFalse(SalePricing.IsRightBlend(Church, Pack(Additive.None, 50)));
            Assert.IsTrue(SalePricing.IsRightBlend(Baker, Pack(Additive.WizardDust, 50)), "the baker takes anything");
        }

        [Test]
        public void PayFollowsRiskBakeryMostBridgeLeast()
        {
            var bridge = CustomerDefinition.All[CustomerDefinition.IndexOf(FactoryTarget.DropOffDocks)];
            Assert.AreEqual(1.5f, Baker.RiskFactor);
            Assert.AreEqual(1.25f, Church.RiskFactor);
            Assert.AreEqual(1f, bridge.RiskFactor);

            // Additive.None is the wrong blend for church and bridge (half price each), and the baker takes anything,
            // so the risk factor is the only difference between the three.
            var same = Pack(Additive.None, 50);
            Assert.Greater(SalePricing.Price(Baker, same), SalePricing.Price(Church, same) * 2, "bakery pays full, church only half for the wrong blend");
            Assert.Greater(SalePricing.Price(Church, same), SalePricing.Price(bridge, same));
            Assert.AreEqual(Baker.BasePrice, bridge.BasePrice, "same base price, so only the factor differs");
            Assert.AreEqual(Church.BasePrice, bridge.BasePrice);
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
