using System;
using System.Globalization;

namespace CircusGame.Networking
{
    /// <summary>
    /// An IPv4 address and UDP port to host on or connect to, e.g. "192.168.1.20:7777".
    /// </summary>
    public readonly struct DirectIpEndpoint : IEquatable<DirectIpEndpoint>
    {
        public readonly string Address;
        public readonly ushort Port;

        public DirectIpEndpoint(string address, ushort port)
        {
            Address = address;
            Port = port;
        }

        public override string ToString() => $"{Address}:{Port}";

        /// <summary>
        /// Parses "1.2.3.4", "1.2.3.4:7777", "localhost" or "localhost:7777".
        /// When no port is given, <paramref name="defaultPort"/> is used.
        /// </summary>
        /// <param name="error">A player-facing (Danish) explanation when parsing fails.</param>
        public static bool TryParse(string input, ushort defaultPort, out DirectIpEndpoint endpoint, out string error)
        {
            endpoint = default;
            error = null;

            if (string.IsNullOrWhiteSpace(input))
            {
                error = "Skriv værtens IP-adresse, fx 192.168.1.20.";
                return false;
            }

            var host = input.Trim();
            var port = defaultPort;

            var colon = host.IndexOf(':');
            if (colon >= 0)
            {
                if (host.IndexOf(':', colon + 1) >= 0)
                {
                    error = "IPv6-adresser understøttes ikke endnu. Brug en IPv4-adresse, fx 192.168.1.20.";
                    return false;
                }

                var portText = host.Substring(colon + 1).Trim();
                host = host.Substring(0, colon).Trim();
                if (!TryParsePort(portText, out port))
                {
                    error = $"\"{portText}\" er ikke en gyldig port. Brug et tal mellem 1 og 65535.";
                    return false;
                }
            }

            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                host = NetworkDefaults.LoopbackAddress;
            }

            if (!TryNormalizeIPv4(host, out var address))
            {
                error = $"\"{host}\" er ikke en gyldig IPv4-adresse. Den skal ligne 192.168.1.20.";
                return false;
            }

            endpoint = new DirectIpEndpoint(address, port);
            return true;
        }

        /// <summary>Parses a UDP port between 1 and 65535.</summary>
        public static bool TryParsePort(string text, out ushort port)
        {
            port = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (!ushort.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value == 0)
            {
                return false;
            }

            port = value;
            return true;
        }

        /// <summary>
        /// Accepts exactly four dot-separated numbers from 0 to 255 and returns them without leading zeros.
        /// </summary>
        static bool TryNormalizeIPv4(string text, out string normalized)
        {
            normalized = null;
            var parts = text.Split('.');
            if (parts.Length != 4)
            {
                return false;
            }

            var octets = new string[4];
            for (var i = 0; i < 4; i++)
            {
                var part = parts[i];
                if (part.Length == 0 || part.Length > 3 ||
                    !byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var octet))
                {
                    return false;
                }

                octets[i] = octet.ToString(CultureInfo.InvariantCulture);
            }

            normalized = string.Join(".", octets);
            return true;
        }

        public bool Equals(DirectIpEndpoint other) => Address == other.Address && Port == other.Port;

        public override bool Equals(object obj) => obj is DirectIpEndpoint other && Equals(other);

        public override int GetHashCode() => ((Address != null ? Address.GetHashCode() : 0) * 397) ^ Port.GetHashCode();
    }
}
