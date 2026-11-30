using System;
using CircusGame.Vehicles;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Puts a <see cref="TruckAudio"/> on the truck as soon as it exists, and carries the horn between players. The horn
    /// is the only truck sound that isn't visible in state every machine already has, so it goes as a named message
    /// (like <c>SharedWalletNetwork</c>): the driver tells the host, and the host checks that the sender really is the
    /// driver and passes it on to everyone else. The truck is a single object, so the message has no payload to speak of.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckAudioDirector : MonoBehaviour
    {
        const string k_HornMessage = "CircusGame.Audio.TruckHorn";
        const float k_CheckSeconds = 0.5f;

        NetworkManager m_NetworkManager;
        bool m_HandlerRegistered;
        float m_NextCheck;

        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += RegisterHandler;
            m_NetworkManager.OnClientStarted += RegisterHandler;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
            TruckAudio.LocalHonked += OnLocalHonked;
        }

        void OnDestroy()
        {
            TruckAudio.LocalHonked -= OnLocalHonked;
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= RegisterHandler;
                m_NetworkManager.OnClientStarted -= RegisterHandler;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandler();
            }
        }

        void Update()
        {
            if (Time.unscaledTime < m_NextCheck)
            {
                return;
            }

            m_NextCheck = Time.unscaledTime + k_CheckSeconds;
            var truck = TruckController.Current;
            if (truck != null && truck.IsSpawned && !truck.TryGetComponent<TruckAudio>(out _))
            {
                truck.gameObject.AddComponent<TruckAudio>().Initialize(truck);
            }
        }

        void RegisterHandler()
        {
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_HandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_HornMessage, ReceiveHorn);
                m_HandlerRegistered = true;
            }
        }

        void OnStopped(bool wasHost) => UnregisterHandler();

        void UnregisterHandler()
        {
            if (m_HandlerRegistered)
            {
                m_HandlerRegistered = false;
                m_NetworkManager.CustomMessagingManager?.UnregisterNamedMessageHandler(k_HornMessage);
            }
        }

        /// <summary>The local driver honked: a client tells the host, the host tells every client.</summary>
        void OnLocalHonked()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                Relay(m_NetworkManager.LocalClientId);
            }
            else
            {
                Send(NetworkManager.ServerClientId);
            }
        }

        void ReceiveHorn(ulong senderClientId, FastBufferReader reader)
        {
            if (m_NetworkManager.IsServer)
            {
                // Only whoever sits at the wheel can honk the truck.
                var truck = TruckController.Current;
                if (truck == null || !truck.IsDriver(senderClientId))
                {
                    return;
                }

                Relay(senderClientId);
            }

            PlayHorn();
        }

        /// <summary>Host only: sends the honk to every client except the one who honked (they heard it at once) and the host itself.</summary>
        void Relay(ulong honkedBy)
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId && clientId != honkedBy)
                {
                    Send(clientId);
                }
            }
        }

        void Send(ulong clientId)
        {
            var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)1);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_HornMessage, clientId, writer, NetworkDelivery.Reliable);
            }
        }

        static void PlayHorn()
        {
            var truck = TruckController.Current;
            if (truck != null && truck.TryGetComponent<TruckAudio>(out var audio))
            {
                audio.Honk();
            }
        }
    }
}
