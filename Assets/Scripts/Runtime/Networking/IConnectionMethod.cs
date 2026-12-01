using Unity.Netcode;

namespace CircusGame.Networking
{
    /// <summary>
    /// How players find each other. Milestone 1 uses <see cref="DirectIpConnection"/> (LAN, Tailscale or a
    /// forwarded UDP port). A Steam lobby implementation can be added later without touching the rest of the game:
    /// it only has to put the right transport on the <see cref="NetworkManager"/> and configure it.
    /// </summary>
    public interface IConnectionMethod
    {
        /// <summary>Player-facing (Danish) description, e.g. "192.168.1.20:7777".</summary>
        string Description { get; }

        /// <summary>Configure the NetworkManager's transport so that <see cref="NetworkManager.StartHost"/> can run.</summary>
        void PrepareHost(NetworkManager networkManager);

        /// <summary>Configure the NetworkManager's transport so that <see cref="NetworkManager.StartClient"/> can run.</summary>
        void PrepareClient(NetworkManager networkManager);
    }
}
