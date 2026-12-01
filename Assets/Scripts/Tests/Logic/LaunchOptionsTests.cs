using CircusGame.Bootstrap;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LaunchOptionsTests
    {
        [Test]
        public void NoArgumentsMeansShowTheMenu()
        {
            var options = LaunchOptions.Parse(new[] { "Game.exe" });
            Assert.IsFalse(options.Host);
            Assert.IsFalse(options.Join);
            Assert.IsNull(options.Port);
        }

        [Test]
        public void ParsesHostAndPort()
        {
            var options = LaunchOptions.Parse(new[] { "Game.exe", "-host", "-port", "7778" });
            Assert.IsTrue(options.Host);
            Assert.AreEqual((ushort)7778, options.Port);
        }

        [Test]
        public void ParsesJoinAddress()
        {
            var options = LaunchOptions.Parse(new[] { "Game.exe", "-JOIN", "192.168.1.20:7777" });
            Assert.IsTrue(options.Join);
            Assert.AreEqual("192.168.1.20:7777", options.JoinAddress);
        }

        [Test]
        public void IgnoresInvalidPortAndMissingValues()
        {
            var options = LaunchOptions.Parse(new[] { "Game.exe", "-port", "nope", "-join" });
            Assert.IsNull(options.Port);
            Assert.IsFalse(options.Join);
        }

        [Test]
        public void ParsesSkipIntro()
        {
            Assert.IsFalse(LaunchOptions.Parse(new[] { "Game.exe", "-host" }).SkipIntro);
            Assert.IsTrue(LaunchOptions.Parse(new[] { "Game.exe", "-SkipIntro", "-host" }).SkipIntro);
        }

        [Test]
        public void ParsesFinale()
        {
            Assert.IsFalse(LaunchOptions.Parse(new[] { "Game.exe", "-host" }).Finale);
            Assert.IsTrue(LaunchOptions.Parse(new[] { "Game.exe", "-host", "-FINALE" }).Finale);
        }

        [Test]
        public void NullArgumentsAreSafe()
        {
            Assert.IsFalse(LaunchOptions.Parse(null).Host);
        }
    }
}
