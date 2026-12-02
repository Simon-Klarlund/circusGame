using System;
using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.Show;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Pickpocket
{
    /// <summary>
    /// Pickpocketing the audience (#51). On every machine the local player holds E behind an audience member; after
    /// <see cref="PickpocketTuning.HoldSeconds"/> the try goes to the server as a named message. Only the server decides:
    /// it checks the time of day, role, jail and reach, rolls the notice chance and the loot, pays dirty lei into
    /// <c>SharedWalletNetwork.Current.Wallet</c>, and on a noticed try calls the crowd and the police bear
    /// (<see cref="PoliceNetwork.ReportThief"/>, <see cref="ShowDirector.NotifyPickpocketNoticed"/>). The result comes
    /// back as a named message and is shown by <see cref="PickpocketHud"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickpocketNetwork : MonoBehaviour
    {
        const string k_TryMessage = "CircusGame.Pickpocket.Try";
        const string k_ResultMessage = "CircusGame.Pickpocket.Result";
        const float k_MessageSeconds = 5f;
        const float k_SeatHeightReach = 2.5f;

        readonly PickpocketLedger m_Ledger = new PickpocketLedger();
        readonly System.Random m_Random = new System.Random();
        readonly Dictionary<ulong, float> m_LastTryAt = new Dictionary<ulong, float>();

        NetworkManager m_NetworkManager;
        bool m_IsServer;
        bool m_TryHandlerRegistered;
        bool m_ResultHandlerRegistered;
        int m_NearSeat = -1;
        float m_Hold;
        string m_Prompt;

        /// <summary>The pickpocketing in the running scene, for the HUD.</summary>
        public static PickpocketNetwork Current { get; private set; }

        /// <summary>How far the local hold has come, 0 to 1. Zero when not holding.</summary>
        public float HoldProgress => Mathf.Clamp01(m_Hold / PickpocketTuning.HoldSeconds);

        /// <summary>The English prompt to show at the audience member in reach, or null.</summary>
        public string Prompt => m_Prompt;

        /// <summary>The latest result line and when it expires.</summary>
        public string LastMessage { get; private set; }

        public float LastMessageUntil { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;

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
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            UpdateLocalHold();
        }

        // ---------------------------------------------------------------- Local player

        void UpdateLocalHold()
        {
            m_Prompt = null;
            var player = FirstPersonPlayer.Local;
            var cycle = DayNightCycle.Current;
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || player == null || cycle == null || !cycle.IsRunning)
            {
                m_NearSeat = -1;
                m_Hold = 0f;
                return;
            }

            var blocked = PoliceJail.IsJailed(player.OwnerClientId) || player.IsSeated || player.MovementLocked || IsPerformer(player.OwnerClientId);
            m_NearSeat = blocked || cycle.State.IsNight ? -1 : FindSeat(player.transform.position);
            if (m_NearSeat < 0)
            {
                m_Hold = 0f;
                return;
            }

            m_Prompt = PickpocketTexts.Prompt;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.eKey.isPressed || UiMenus.OwnsCursor)
            {
                m_Hold = 0f;
                return;
            }

            m_Hold += Time.deltaTime;
            if (m_Hold >= PickpocketTuning.HoldSeconds)
            {
                m_Hold = 0f;
                SendTry(m_NearSeat);
            }
        }

        static bool IsPerformer(ulong clientId)
        {
            var participant = ShowParticipant.ForClient(clientId);
            return participant != null && participant.Role == PerformerRole.Performer;
        }

        /// <summary>The nearest audience seat within reach of the position, or -1.</summary>
        static int FindSeat(Vector3 position)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            var seats = ShowArena.AudienceSeats;
            var thief = new PlanePoint(position.x, position.z);
            var present = AudienceCrowd.PresentCount();
            for (var i = 0; i < seats.Count && i < present; i++)
            {
                var seat = seats[i];
                if (Mathf.Abs(seat.y - position.y) > k_SeatHeightReach)
                {
                    continue;
                }

                var distance = new PlanePoint(seat.x, seat.z).DistanceTo(thief);
                if (distance <= PickpocketTuning.ReachMetres && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        void SendTry(int seat)
        {
            if (m_IsServer)
            {
                HandleTry(m_NetworkManager.LocalClientId, seat);
                return;
            }

            var writer = new FastBufferWriter(sizeof(int), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(seat);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_TryMessage, NetworkManager.ServerClientId, writer,
                    NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Server

        void HandleTry(ulong clientId, int seat)
        {
            var cycle = DayNightCycle.Current;
            var seats = ShowArena.AudienceSeats;
            if (!m_IsServer || cycle == null || !cycle.IsRunning || seat < 0 || seat >= seats.Count || seat >= AudienceCrowd.PresentCount() ||
                !m_NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            {
                return;
            }

            // Too-fast repeats are ignored silently: the client only sends after a full hold.
            var now = Time.unscaledTime;
            if (m_LastTryAt.TryGetValue(clientId, out var last) && now - last < PickpocketTuning.MinSecondsBetweenTries)
            {
                return;
            }

            m_LastTryAt[clientId] = now;

            if (cycle.State.IsNight)
            {
                SendResult(clientId, PickpocketResult.NotNow, 0, PickpocketTexts.NotNow);
                return;
            }

            if (PoliceJail.IsJailed(clientId) || IsPerformer(clientId) ||
                (client.PlayerObject.TryGetComponent<FirstPersonPlayer>(out var player) && player.IsSeated))
            {
                SendResult(clientId, PickpocketResult.NotNow, 0, PickpocketTexts.NotNow);
                return;
            }

            var position = client.PlayerObject.transform.position;
            if (Mathf.Abs(seats[seat].y - position.y) > k_SeatHeightReach)
            {
                return;
            }

            var thief = new PlanePoint(position.x, position.z);
            var seatPoint = new PlanePoint(seats[seat].x, seats[seat].z);
            if (!PickpocketRules.InReach(seatPoint, thief))
            {
                return;
            }

            var ring = new PlanePoint(ShowArena.RingCenter.x, ShowArena.RingCenter.z);
            var looking = PickpocketRules.IsLooking(seatPoint, ring, thief);
            var outcome = m_Ledger.Resolve(clientId, seat, cycle.State.DayNumber, looking, m_Random.NextDouble(), m_Random.NextDouble());
            switch (outcome.Result)
            {
                case PickpocketResult.Stolen:
                    var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
                    if (wallet != null)
                    {
                        wallet.AddDirty(outcome.Loot);
                    }

                    SendResult(clientId, PickpocketResult.Stolen, outcome.Loot, PickpocketTexts.Stolen(outcome.Loot));
                    break;
                case PickpocketResult.Noticed:
                    SendResultToAll(clientId);
                    if (ShowDirector.Instance != null)
                    {
                        ShowDirector.Instance.NotifyPickpocketNoticed(PickpocketTuning.NoticedHypePenalty);
                    }

                    if (PoliceNetwork.Current != null)
                    {
                        PoliceNetwork.Current.ReportThief(clientId);
                    }

                    break;
                case PickpocketResult.DailyCap:
                    SendResult(clientId, PickpocketResult.DailyCap, 0, PickpocketTexts.DailyCap);
                    break;
                default:
                    SendResult(clientId, PickpocketResult.AlreadyRobbed, 0, PickpocketTexts.AlreadyRobbed);
                    break;
            }
        }

        /// <summary>Sends a plain line to one player (the host shows it directly).</summary>
        void SendResult(ulong clientId, PickpocketResult result, int loot, string text)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                ShowLine(text);
                return;
            }

            WriteResult(clientId, result, clientId, loot);
        }

        /// <summary>A noticed theft is told to everyone: the thief gets the warning, the others the shout.</summary>
        void SendResultToAll(ulong thiefId)
        {
            ShowNoticed(thiefId);
            foreach (var id in m_NetworkManager.ConnectedClientsIds)
            {
                if (id != NetworkManager.ServerClientId)
                {
                    WriteResult(id, PickpocketResult.Noticed, thiefId, 0);
                }
            }
        }

        void WriteResult(ulong to, PickpocketResult result, ulong thiefId, int loot)
        {
            var writer = new FastBufferWriter(1 + sizeof(ulong) + sizeof(int), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe(thiefId);
                writer.WriteValueSafe(loot);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ResultMessage, to, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Lifecycle and messages

        void OnServerStarted()
        {
            m_IsServer = true;
            m_Ledger.Clear();
            m_LastTryAt.Clear();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_TryHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_TryMessage, ReceiveTry);
                m_TryHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_IsServer = false;
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ResultHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_ResultMessage, ReceiveResult);
                m_ResultHandlerRegistered = true;
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_IsServer = false;
            m_Hold = 0f;
            m_Ledger.Clear();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_TryHandlerRegistered)
            {
                m_TryHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_TryMessage);
            }

            if (m_ResultHandlerRegistered)
            {
                m_ResultHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_ResultMessage);
            }
        }

        void ReceiveTry(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int seat);
            HandleTry(senderClientId, seat);
        }

        void ReceiveResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte result);
            reader.ReadValueSafe(out ulong thiefId);
            reader.ReadValueSafe(out int loot);
            if (result > (byte)PickpocketResult.NotNow)
            {
                return;
            }

            switch ((PickpocketResult)result)
            {
                case PickpocketResult.Stolen:
                    ShowLine(PickpocketTexts.Stolen(loot));
                    break;
                case PickpocketResult.Noticed:
                    ShowNoticed(thiefId);
                    break;
                case PickpocketResult.DailyCap:
                    ShowLine(PickpocketTexts.DailyCap);
                    break;
                case PickpocketResult.NotNow:
                    ShowLine(PickpocketTexts.NotNow);
                    break;
                default:
                    ShowLine(PickpocketTexts.AlreadyRobbed);
                    break;
            }
        }

        void ShowNoticed(ulong thiefId)
        {
            var local = m_NetworkManager != null ? m_NetworkManager.LocalClientId : 0;
            ShowLine(thiefId == local
                ? PickpocketTexts.Shout + " " + PickpocketTexts.NoticedSelf
                : PickpocketTexts.Shout + " " + PickpocketTexts.NoticedOther(PoliceNetwork.NameOf(thiefId)));
        }

        void ShowLine(string text)
        {
            LastMessage = text;
            LastMessageUntil = Time.unscaledTime + k_MessageSeconds;
        }
    }
}
