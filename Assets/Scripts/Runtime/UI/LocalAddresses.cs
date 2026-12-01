using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>The IPv4 addresses friends can use to reach this machine (LAN, Tailscale), for the menu and the lobby.</summary>
    static class LocalAddresses
    {
        /// <summary>Every IPv4 address on an interface that is up and not loopback. Empty if none or on error.</summary>
        public static List<string> Find()
        {
            var addresses = new List<string>();
            try
            {
                foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up ||
                        networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }

                    foreach (var unicast in networkInterface.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            addresses.Add(unicast.Address.ToString());
                        }
                    }
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"Could not list local IP addresses: {exception.Message}");
            }

            return addresses;
        }
    }
}
