using System.Collections.Generic;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.Show;
using CircusGame.Vehicles;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Pranks (#73, PK-1 to PK-5): the host aims a prank at the nearest player in front of the user and checks the
    /// lobby setting (<see cref="PrankMode"/>) before the prank is spent. The setting is the host's choice, kept in the
    /// host's PlayerPrefs and sent to clients as a named message; clients can only read it.
    /// </summary>
    public sealed partial class AbilityNetwork
    {
        const string k_PrankModeMessage = "CircusGame.Abilities.PrankMode";
        const string k_PrankModeKey = "settings.pranks";

        PrankMode m_PrankMode = PrankMode.OutsideShows;
        readonly List<PrankCandidate> m_PrankCandidates = new List<PrankCandidate>();

        /// <summary>The lobby setting for pranks, as this machine knows it.</summary>
        public PrankMode PrankMode => m_PrankMode;

        /// <summary>Raised on every machine when the lobby setting for pranks changes.</summary>
        public event System.Action<PrankMode> PrankModeChanged;

        /// <summary>Host only: changes the lobby setting for pranks, remembers it for the next session and tells everyone.</summary>
        public void SetPrankMode(PrankMode mode)
        {
            if (m_Server == null || mode == m_PrankMode || !PrankRules.IsKnownMode((int)mode))
            {
                return;
            }

            PlayerPrefs.SetInt(k_PrankModeKey, (int)mode);
            ApplyPrankMode(mode);
            foreach (var other in m_NetworkManager.ConnectedClientsIds)
            {
                if (other != NetworkManager.ServerClientId)
                {
                    SendPrankMode(other);
                }
            }
        }

        /// <summary>Host only, for the debug key PageUp: puts the three pranks in a player's inventory (EV-2 swap rules apply).</summary>
        public void DevGrantPranks(ulong clientId)
        {
            if (m_Server == null)
            {
                return;
            }

            var inventory = m_Server.Get(clientId);
            foreach (var ability in AbilityCatalog.All)
            {
                if (ability.IsPrank && !inventory.Owns(ability.Id))
                {
                    inventory.Add(ability);
                }
            }
        }

        void ServerStartPranks()
        {
            var saved = PlayerPrefs.GetInt(k_PrankModeKey, (int)PrankMode.OutsideShows);
            ApplyPrankMode(PrankRules.IsKnownMode(saved) ? (PrankMode)saved : PrankMode.OutsideShows);
        }

        void ApplyPrankMode(PrankMode mode)
        {
            if (mode == m_PrankMode)
            {
                return;
            }

            m_PrankMode = mode;
            PrankModeChanged?.Invoke(mode);
        }

        /// <summary>
        /// Server: checks the lobby setting and finds whom the user's prank hits. Tells the user why when it can't be
        /// used, and then the prank is not spent.
        /// </summary>
        bool ServerTryAimPrank(ulong userId, out ulong targetId)
        {
            targetId = userId;
            var director = ShowDirector.Instance;
            var block = PrankRules.CheckSetting(m_PrankMode, director != null && director.InShow);
            var user = FirstPersonPlayer.ForClient(userId);
            if (block == PrankBlock.None)
            {
                if (user == null)
                {
                    block = PrankBlock.NoTarget;
                }
                else
                {
                    m_PrankCandidates.Clear();
                    var truck = TruckController.Current;
                    foreach (var player in FirstPersonPlayer.Players)
                    {
                        if (player == null || !player.IsSpawned)
                        {
                            continue;
                        }

                        var id = player.OwnerClientId;
                        // The driver keeps control of the truck, and a jailed player is out of reach (PK-4).
                        var allowed = !PoliceJail.IsJailed(id) && (truck == null || !truck.IsDriver(id));
                        var position = player.transform.position;
                        m_PrankCandidates.Add(new PrankCandidate(id, position.x, position.z, allowed));
                    }

                    var from = user.transform.position;
                    var forward = user.transform.forward;
                    if (!PrankRules.TryPickTarget(userId, from.x, from.z, forward.x, forward.z, m_PrankCandidates, out targetId))
                    {
                        block = PrankBlock.NoTarget;
                    }
                }
            }

            if (block == PrankBlock.None)
            {
                return true;
            }

            targetId = userId;
            var line = PrankTexts.BlockedLine(block);
            if (userId == NetworkManager.ServerClientId)
            {
                Notice?.Invoke(line);
            }
            else
            {
                SendGranted(userId, line);
            }

            return false;
        }

        void SendPrankMode(ulong clientId)
        {
            var writer = new FastBufferWriter(4, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)m_PrankMode);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PrankModeMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceivePrankMode(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte mode);
            if (PrankRules.IsKnownMode(mode))
            {
                ApplyPrankMode((PrankMode)mode);
            }
        }
    }
}
