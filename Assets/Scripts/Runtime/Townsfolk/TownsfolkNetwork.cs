using System;
using CircusGame.Abilities;
using CircusGame.DayNight;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Runs talking to the townsfolk (#74, Q40, K14). Only the host owns the <see cref="TownsfolkRules"/>: a player who
    /// stands by a townsperson presses E and asks with a named message, the host checks where that player really stands
    /// and the time of day, hands out the ability (a common one through <see cref="AbilityNetwork.GrantAbility"/> with
    /// <see cref="AbilitySource.NpcTalk"/>, or the town NPC's town-unique one through
    /// <see cref="AbilityNetwork.GrantSpecific"/>) and answers only that player. Nobody else sees the answer or gets
    /// anything, so abilities from talk are personal. Same pattern as the easter-egg houses; no networked objects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownsfolkNetwork : MonoBehaviour
    {
        const string k_TalkMessage = "CircusGame.Townsfolk.Talk";
        const string k_ReplyMessage = "CircusGame.Townsfolk.Reply";

        NetworkManager m_NetworkManager;
        TownsfolkRules m_Rules;
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlersRegistered;

        /// <summary>The townsfolk in the running scene.</summary>
        public static TownsfolkNetwork Current { get; private set; }

        /// <summary>True while in a session.</summary>
        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>Raised on the talking player's machine with the English line to show.</summary>
        public event Action<string> Message;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the system to the session's network manager. Call once, right after adding the component.</summary>
        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            m_Rules = null;
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Asks to talk to a townsperson. The host decides and answers through <see cref="Message"/>.</summary>
        public void RequestTalk(Townsperson npc)
        {
            if (!IsReady)
            {
                return;
            }

            if (m_Rules != null)
            {
                ServerTalk(m_NetworkManager.LocalClientId, npc);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)npc);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_TalkMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerStarted()
        {
            // A new session starts with nothing claimed.
            m_Rules = new TownsfolkRules();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ServerHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_TalkMessage, ReceiveTalk);
                m_ServerHandlersRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ClientHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_ReplyMessage, ReceiveReply);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            m_Rules?.Forget(clientId);
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Rules = null;
        }

        void ServerTalk(ulong clientId, Townsperson npc)
        {
            if (m_Rules == null || !Enum.IsDefined(typeof(Townsperson), npc))
            {
                return;
            }

            // The host decides from where the sender really stands, never from what the client says.
            var close = false;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.OwnerClientId == clientId
                    && TownsfolkLocations.FlatDistance(player.transform.position, TownsfolkLocations.PositionOf(npc))
                        <= TownsfolkTuning.TalkRadius + TownsfolkTuning.ServerTalkSlack)
                {
                    close = true;
                    break;
                }
            }

            var abilities = AbilityNetwork.Current;
            if (!close || abilities == null)
            {
                return;
            }

            var cycle = DayNightCycle.Current;
            var running = cycle != null && cycle.IsRunning;
            var isNight = running && cycle.State.IsNight;
            var day = running ? cycle.State.DayNumber : 0;

            var result = m_Rules.Check(clientId, npc, day, isNight);
            var granted = true;
            if (result == TownsfolkResult.CommonGranted)
            {
                granted = abilities.GrantAbility(clientId, AbilitySource.NpcTalk);
            }
            else if (result == TownsfolkResult.TownGift)
            {
                var gift = TownsfolkCatalog.TownGiftOf(npc);
                granted = gift != null && abilities.GrantSpecific(clientId, gift.Id);
            }

            if (granted)
            {
                m_Rules.Record(clientId, npc, day, result);
            }
            else
            {
                result = TownsfolkResult.NoRoom;
            }

            Reply(clientId, npc, result, day, granted && result != TownsfolkResult.NoRoom ? abilities.LastGrantedName : null);
        }

        void Reply(ulong clientId, Townsperson npc, TownsfolkResult result, int day, string abilityName)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                Message?.Invoke(TownsfolkTexts.For(npc, result, day, abilityName));
                return;
            }

            var writer = new FastBufferWriter(96, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)npc);
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe(day);
                writer.WriteValueSafe(abilityName ?? string.Empty);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ReplyMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveTalk(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId
                || !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte npc);
            ServerTalk(senderClientId, (Townsperson)npc);
        }

        void ReceiveReply(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte npc);
            reader.ReadValueSafe(out byte result);
            reader.ReadValueSafe(out int day);
            reader.ReadValueSafe(out string abilityName);
            if (Enum.IsDefined(typeof(Townsperson), (Townsperson)npc) && Enum.IsDefined(typeof(TownsfolkResult), (TownsfolkResult)result))
            {
                Message?.Invoke(TownsfolkTexts.For((Townsperson)npc, (TownsfolkResult)result, day, abilityName));
            }
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (messaging != null)
            {
                if (m_ServerHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_TalkMessage);
                }

                if (m_ClientHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_ReplyMessage);
                }
            }

            m_ServerHandlersRegistered = false;
            m_ClientHandlersRegistered = false;
        }
    }
}
