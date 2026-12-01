using CircusGame.Economy;
using CircusGame.Hire;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LandlordRentTests
    {
        static StefanHire HiredStefan()
        {
            var hire = new StefanHire();
            hire.Start();
            hire.Begin();
            hire.Tick(HireTuning.WalkSeconds);
            hire.TryHire();
            return hire;
        }

        [Test]
        public void WithoutTheSceneNoRentIsOwed()
        {
            Assert.IsFalse(new LandlordRent().IsOwed);
        }

        [Test]
        public void RentWaitsUntilStefanIsHired()
        {
            var rent = new LandlordRent();
            rent.Start();
            var hire = new StefanHire();
            hire.Start();
            var wallet = new SharedWallet(new WalletBalance(0, HireTuning.RentLei));

            Assert.IsFalse(rent.TryPay(hire, wallet));
            Assert.AreEqual(HireTuning.RentLei, wallet.Clean);
            Assert.IsTrue(rent.IsOwed);
        }

        [Test]
        public void ViorelsEnvelopePaysTheRentExactly()
        {
            var rent = new LandlordRent();
            rent.Start();
            var wallet = new SharedWallet(new WalletBalance(0, HireTuning.RentLei));

            Assert.IsTrue(rent.TryPay(HiredStefan(), wallet));
            Assert.IsFalse(rent.IsOwed);
            Assert.AreEqual(0, wallet.Clean);
            Assert.IsFalse(rent.TryPay(HiredStefan(), wallet), "rent is paid once");
        }

        [Test]
        public void DirtyMoneyDoesNotPayRent()
        {
            var rent = new LandlordRent();
            rent.Start();
            var wallet = new SharedWallet(new WalletBalance(HireTuning.RentLei * 10, HireTuning.RentLei - 1));

            Assert.IsFalse(rent.TryPay(HiredStefan(), wallet));
            Assert.IsTrue(rent.IsOwed);
            Assert.AreEqual(HireTuning.RentLei - 1, wallet.Clean);
        }
    }
}
