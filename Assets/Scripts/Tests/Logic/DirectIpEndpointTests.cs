using CircusGame.Networking;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class DirectIpEndpointTests
    {
        [TestCase("192.168.1.20", "192.168.1.20", 7777)]
        [TestCase(" 10.0.0.5 ", "10.0.0.5", 7777)]
        [TestCase("100.64.12.3:7778", "100.64.12.3", 7778)]
        [TestCase("localhost", "127.0.0.1", 7777)]
        [TestCase("LOCALHOST:9000", "127.0.0.1", 9000)]
        [TestCase("192.168.001.020", "192.168.1.20", 7777)]
        public void TryParse_AcceptsIPv4WithOptionalPort(string input, string address, int port)
        {
            Assert.IsTrue(DirectIpEndpoint.TryParse(input, 7777, out var endpoint, out var error), error);
            Assert.AreEqual(address, endpoint.Address);
            Assert.AreEqual((ushort)port, endpoint.Port);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("192.168.1")]
        [TestCase("192.168.1.256")]
        [TestCase("1.2.3.4.5")]
        [TestCase("abc.def.ghi.jkl")]
        [TestCase("192.168.1.20:")]
        [TestCase("192.168.1.20:0")]
        [TestCase("192.168.1.20:70000")]
        [TestCase("192.168.1.20:port")]
        [TestCase("::1")]
        [TestCase("-1.2.3.4")]
        public void TryParse_RejectsInvalidInputWithMessage(string input)
        {
            Assert.IsFalse(DirectIpEndpoint.TryParse(input, 7777, out _, out var error));
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [TestCase("1", 1)]
        [TestCase("7777", 7777)]
        [TestCase(" 65535 ", 65535)]
        public void TryParsePort_AcceptsValidPorts(string text, int expected)
        {
            Assert.IsTrue(DirectIpEndpoint.TryParsePort(text, out var port));
            Assert.AreEqual((ushort)expected, port);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("0")]
        [TestCase("65536")]
        [TestCase("-5")]
        [TestCase("+5")]
        [TestCase("77a")]
        public void TryParsePort_RejectsInvalidPorts(string text)
        {
            Assert.IsFalse(DirectIpEndpoint.TryParsePort(text, out _));
        }

        [Test]
        public void ToString_ShowsAddressAndPort()
        {
            Assert.AreEqual("10.0.0.2:7777", new DirectIpEndpoint("10.0.0.2", 7777).ToString());
        }
    }
}
