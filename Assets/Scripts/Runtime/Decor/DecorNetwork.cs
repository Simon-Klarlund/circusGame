using System;
using CircusGame.Economy;
using CircusGame.Hire;
using CircusGame.Player;
using CircusGame.Police;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Decor
{
    /// <summary>
    /// Building and decorating the lot over the network (#502). Anyone in the crew can ask to buy materials, place a piece, move one
    /// or take one down with a named message; only the host decides: it checks where the builder stands and the rules in
    /// <see cref="DecorLedger"/>, pays clean money through <see cref="SharedWalletNetwork"/>'s wallet, answers the builder and sends every
    /// client the whole state (materials, next id, every piece at the end), which is also what a late joiner gets. The show's fill bonus
    /// and start hype read <see cref="FillBonus"/> and <see cref="StartHype"/> (<c>RunDirector</c>). Needs no NetworkObject;
    /// <see cref="DecorInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DecorNetwork : MonoBehaviour
    {
        const string k_RequestMessage = "CircusGame.Decor.Request";
        const string k_ResultMessage = "CircusGame.Decor.Result";
        const string k_StateMessage = "CircusGame.Decor.State";

        /// <summary>What a request asks for.</summary>
        public enum Op : byte
        {
            Buy = 0,
            Place = 1,
            Move = 2,
            Remove = 3,
        }

        readonly DecorLedger m_Ledger = new DecorLedger();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlersRegistered;
        bool m_HasState;

        /// <summary>The decor in the running scene.</summary>
        public static DecorNetwork Current { get; private set; }

        /// <summary>The standing pieces and the stock. Authoritative on the host, a copy on clients. Read it, don't change it.</summary>
        public DecorLedger Ledger => m_Ledger;

        /// <summary>True while in a session and the decor is known on this machine.</summary>
        public bool IsReady => m_HasState && m_NetworkManager != null && m_NetworkManager.IsListening;

        public ulong LocalClientId => m_NetworkManager != null ? m_NetworkManager.LocalClientId : ulong.MaxValue;

        /// <summary>Extra share of seats filled at the next show from the lot's decor.</summary>
        public double FillBonus => IsReady ? DecorScore.FillBonus(m_Ledger.Score) : 0.0;

        /// <summary>Extra start hype at the next show from the lot's decor.</summary>
        public float StartHype => IsReady ? DecorScore.StartHype(m_Ledger.Score) : 0f;

        /// <summary>Raised on the builder's machine when the host has answered a request.</summary>
        public event Action<Op, DecorResult> Answered;

        /// <summary>Raised on every machine when the decor changed.</summary>
        public event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the decor to the session's network manager. Call once, right after adding the component.</summary>
        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        // ---------------------------------------------------------------- Requests (any machine)

        /// <summary>Asks the host to buy a bundle of a material with clean money.</summary>
        public void RequestBuy(DecorMaterial material) => Send(Op.Buy, 0, (byte)material, 0f, 0f, 0);

        /// <summary>Asks the host to build a piece at the spot.</summary>
        public void RequestPlace(DecorKind kind, float x, float z, byte yawStep) => Send(Op.Place, 0, (byte)kind, x, z, yawStep);

        /// <summary>Asks the host to move a standing piece.</summary>
        public void RequestMove(int id, float x, float z, byte yawStep) => Send(Op.Move, id, 0, x, z, yawStep);

        /// <summary>Asks the host to take a piece down and give back part of its materials.</summary>
        public void RequestRemove(int id) => Send(Op.Remove, id, 0, 0f, 0f, 0);

        void Send(Op op, int id, byte arg, float x, float z, byte yaw)
        {
            if (!IsReady)
            {
                Answered?.Invoke(op, DecorResult.NotAvailable);
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                Answered?.Invoke(op, Execute(m_NetworkManager.LocalClientId, op, id, arg, x, z, yaw));
                return;
            }

            var writer = new FastBufferWriter(32, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)op);
                writer.WriteValueSafe(id);
                writer.WriteValueSafe(arg);
                writer.WriteValueSafe(x);
                writer.WriteValueSafe(z);
                writer.WriteValueSafe(yaw);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Host

        void OnServerStarted()
        {
            // A new session starts with nothing built, like the empty wallet.
            m_Ledger.Clear();
            m_HasState = true;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RequestMessage, ReceiveRequest);
                m_ServerHandlerRegistered = true;
            }

            Changed?.Invoke();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_HasState && m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        // The host's whole check: the lot is open and the builder is free and close enough, then the ledger's rules.
        DecorResult Execute(ulong sender, Op op, int id, byte arg, float x, float z, byte yaw)
        {
            if (!m_HasState || !HireNetwork.LotOpen || PoliceJail.IsJailed(sender))
            {
                return DecorResult.NotAvailable;
            }

            var zones = DecorZones.Fixed;
            DecorResult result;
            switch (op)
            {
                case Op.Buy:
                    if (arg > (byte)DecorMaterial.Paint)
                    {
                        return DecorResult.NotAvailable;
                    }

                    var walletNetwork = SharedWalletNetwork.Current;
                    result = m_Ledger.TryBuy((DecorMaterial)arg, walletNetwork != null ? walletNetwork.Wallet : null);
                    break;
                case Op.Place:
                    if (!InReach(sender, x, z))
                    {
                        return DecorResult.TooFar;
                    }

                    result = m_Ledger.TryPlace((DecorKind)arg, x, z, yaw, zones, out _);
                    break;
                case Op.Move:
                    if (!m_Ledger.TryGet(id, out var piece))
                    {
                        return DecorResult.NotAvailable;
                    }

                    if (!InReach(sender, piece.X, piece.Z) || !InReach(sender, x, z))
                    {
                        return DecorResult.TooFar;
                    }

                    result = m_Ledger.TryMove(id, x, z, yaw, zones);
                    break;
                case Op.Remove:
                    if (!m_Ledger.TryGet(id, out var doomed))
                    {
                        return DecorResult.NotAvailable;
                    }

                    if (!InReach(sender, doomed.X, doomed.Z))
                    {
                        return DecorResult.TooFar;
                    }

                    result = m_Ledger.TryRemove(id);
                    break;
                default:
                    return DecorResult.NotAvailable;
            }

            if (result == DecorResult.Ok)
            {
                BroadcastState();
            }

            return result;
        }

        static bool InReach(ulong clientId, float x, float z)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (player == null)
            {
                return false;
            }

            var position = player.transform.position;
            var dx = position.x - x;
            var dz = position.z - z;
            return dx * dx + dz * dz <= DecorTuning.BuildReach * DecorTuning.BuildReach;
        }

        void ReceiveRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte op);
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out byte arg);
            reader.ReadValueSafe(out float x);
            reader.ReadValueSafe(out float z);
            reader.ReadValueSafe(out byte yaw);
            var result = Execute(senderClientId, (Op)op, id, arg, x, z, yaw);

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(op);
                writer.WriteValueSafe((byte)result);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ResultMessage, senderClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void BroadcastState()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }

            Changed?.Invoke();
        }

        // The full state: materials and next id first, every piece at the very end (so late joiners get everything and a new field goes before the list).
        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(64 + DecorTuning.MaxPieces * 16, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Ledger.Stock.Wood);
                writer.WriteValueSafe(m_Ledger.Stock.Fabric);
                writer.WriteValueSafe(m_Ledger.Stock.Paint);
                writer.WriteValueSafe(m_Ledger.NextId);
                var pieces = m_Ledger.Pieces;
                writer.WriteValueSafe((byte)pieces.Count);
                for (var i = 0; i < pieces.Count; i++)
                {
                    writer.WriteValueSafe(pieces[i].Id);
                    writer.WriteValueSafe((byte)pieces[i].Kind);
                    writer.WriteValueSafe(pieces[i].X);
                    writer.WriteValueSafe(pieces[i].Z);
                    writer.WriteValueSafe(pieces[i].YawStep);
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Client

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the decor.
            m_HasState = false;
            m_Ledger.Clear();
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ResultMessage, ReceiveResult);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlersRegistered = true;
            }
        }

        void ReceiveResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte op);
            reader.ReadValueSafe(out byte result);
            Answered?.Invoke((Op)op, (DecorResult)result);
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int wood);
            reader.ReadValueSafe(out int fabric);
            reader.ReadValueSafe(out int paint);
            reader.ReadValueSafe(out int nextId);
            reader.ReadValueSafe(out byte count);
            var pieces = new DecorPiece[count];
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int id);
                reader.ReadValueSafe(out byte kind);
                reader.ReadValueSafe(out float x);
                reader.ReadValueSafe(out float z);
                reader.ReadValueSafe(out byte yaw);
                pieces[i] = new DecorPiece(id, (DecorKind)kind, x, z, yaw);
            }

            m_Ledger.SetState(new DecorCost(wood, fabric, paint), nextId, pieces);
            m_HasState = true;
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Shared

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasState = false;
            m_Ledger.Clear();
            Changed?.Invoke();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_RequestMessage);
            }

            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_ResultMessage);
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }
    }
}
