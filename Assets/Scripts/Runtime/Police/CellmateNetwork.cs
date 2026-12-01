using System;
using CircusGame.Abilities;
using CircusGame.Character;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// Runs the jail's cellmates (#55, Q32) like the easter-egg houses: a jailed player who faces a cellmate asks to talk
    /// with a named message, the host checks that the sender really sits in the cell and stands close, runs
    /// <see cref="CellmateRules"/> and answers. The old-timer hands out a legendary ability through
    /// <see cref="AbilityNetwork.GrantAbility"/> with <see cref="AbilitySource.Jail"/> (Q40); the tattoo artist gives a
    /// face tattoo through <see cref="CharacterAppearanceNetwork.ServerGrantFaceTattoo"/>, which shows it to everyone with
    /// the usual look message. The reply tells the player what happened and, for a tattoo, which one, so their own
    /// machine wears it too. Each cellmate gives once per jail stay (FG-3); the stay ends when the roster lets the player out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CellmateNetwork : MonoBehaviour
    {
        const string k_TalkMessage = "CircusGame.Police.CellmateTalk";
        const string k_ReplyMessage = "CircusGame.Police.CellmateReply";

        readonly System.Random m_Random = new System.Random();

        NetworkManager m_NetworkManager;
        JailRoster m_Roster;
        CellmateRules m_Rules;
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlersRegistered;

        /// <summary>The cellmates in the running scene.</summary>
        public static CellmateNetwork Current { get; private set; }

        /// <summary>True while in a session.</summary>
        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>Raised on the talking player's machine with the cellmate's English line.</summary>
        public event Action<string> Message;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>
        /// Hooks the cellmates to the session's network manager and to the police roster (to end stays). Call once,
        /// right after adding the component.
        /// </summary>
        public void Initialize(NetworkManager networkManager, JailRoster roster)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_Roster = roster ?? throw new ArgumentNullException(nameof(roster));
            m_Roster.Changed += OnRosterChanged;
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_Roster != null)
            {
                m_Roster.Changed -= OnRosterChanged;
            }

            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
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

        /// <summary>Asks to talk to a cellmate. The host decides and answers through <see cref="Message"/>.</summary>
        public void RequestTalk(Cellmate cellmate)
        {
            if (!IsReady)
            {
                return;
            }

            if (m_Rules != null)
            {
                ServerTalk(m_NetworkManager.LocalClientId, cellmate);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)cellmate);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_TalkMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerStarted()
        {
            // A new session: nobody has been given anything yet.
            m_Rules = new CellmateRules();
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

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Rules = null;
        }

        /// <summary>Released (noon, bail, or left the game): that stay is over, so the next one starts fresh.</summary>
        void OnRosterChanged()
        {
            m_Rules?.EndStays(m_Roster.IsJailed);
        }

        void ServerTalk(ulong clientId, Cellmate cellmate)
        {
            if (m_Rules == null || !Enum.IsDefined(typeof(Cellmate), cellmate) || !m_Roster.IsJailed(clientId))
            {
                return;
            }

            // The host decides from where the sender really stands, never from what the client says.
            var player = FirstPersonPlayer.ForClient(clientId);
            if (player == null || !CellmateRules.InReach(PoliceCellLevel.ToCell(player.transform.position), cellmate, CellmateTuning.ServerTalkSlack))
            {
                return;
            }

            var result = m_Rules.TryTalk(clientId, cellmate);
            var tattoo = FaceTattoo.None;
            if (result == CellmateResult.AbilityGranted)
            {
                // Hook for pranks (#73): once AbilityCatalog has prank abilities, the old-timer could teach one of those
                // by id instead of a random legendary. AbilityNetwork has no grant-by-id yet, so he uses the jail's source.
                var abilities = AbilityNetwork.Current;
                if (abilities == null || !abilities.GrantAbility(clientId, AbilitySource.Jail))
                {
                    m_Rules.Ungive(clientId, cellmate);
                    result = CellmateResult.NothingToGive;
                }
            }
            else if (result == CellmateResult.TattooGiven)
            {
                var looks = CharacterAppearanceNetwork.Current;
                var current = looks != null ? looks.GetAppearance(clientId).Extras.FaceTattoo : FaceTattoo.None;
                tattoo = CellmateRules.PickTattoo(current, m_Random);
                if (looks == null || !looks.ServerGrantFaceTattoo(clientId, tattoo))
                {
                    m_Rules.Ungive(clientId, cellmate);
                    result = CellmateResult.NothingToGive;
                    tattoo = FaceTattoo.None;
                }
            }

            Reply(clientId, result, tattoo);
        }

        void Reply(ulong clientId, CellmateResult result, FaceTattoo tattoo)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                // The host's own tattoo was already put on by ServerGrantFaceTattoo.
                Message?.Invoke(CellmateTexts.For(result, tattoo));
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe((byte)tattoo);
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

            reader.ReadValueSafe(out byte cellmate);
            ServerTalk(senderClientId, (Cellmate)cellmate);
        }

        void ReceiveReply(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte resultByte);
            reader.ReadValueSafe(out byte tattooByte);
            var result = (CellmateResult)resultByte;
            var tattoo = (FaceTattoo)tattooByte;
            if (!Enum.IsDefined(typeof(CellmateResult), result) || !Enum.IsDefined(typeof(FaceTattoo), tattoo))
            {
                return;
            }

            if (result == CellmateResult.TattooGiven && tattoo != FaceTattoo.None)
            {
                var looks = CharacterAppearanceNetwork.Current;
                if (looks != null)
                {
                    looks.ApplyGrantedFaceTattoo(tattoo);
                }
            }

            Message?.Invoke(CellmateTexts.For(result, tattoo));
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
