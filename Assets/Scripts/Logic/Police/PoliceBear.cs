using System;
using System.Collections.Generic;

namespace CircusGame.Police
{
    /// <summary>
    /// The police bear's brain (#52): patrols a closed route, notices a player on foot with illegal goods, chases for
    /// a limited time and catches. Plain C# so it can be unit tested; the server ticks it and moves the grey-box
    /// bicycle to <see cref="Position"/>.
    /// </summary>
    public sealed class PoliceBear
    {
        readonly IReadOnlyList<PlanePoint> m_Route;
        int m_RouteIndex;
        float m_ChaseSecondsLeft;
        float m_CooldownLeft;

        public PoliceBear(IReadOnlyList<PlanePoint> route = null)
        {
            m_Route = route != null && route.Count > 0 ? route : PoliceTuning.PatrolRoute;
            Position = m_Route[0];
            m_RouteIndex = m_Route.Count > 1 ? 1 : 0;
        }

        public PlanePoint Position { get; private set; }

        /// <summary>Direction the bear faces, in degrees around the vertical axis (0 = +z, 90 = +x).</summary>
        public float YawDegrees { get; private set; }

        public BearMode Mode { get; private set; }

        /// <summary>How far the bear notices players right now. The server lowers it while the tiger guards (AR-3).</summary>
        public float SightRange { get; set; } = PoliceTuning.SightRange;

        /// <summary>Who the bear chases. Only meaningful while <see cref="Mode"/> is <see cref="BearMode.Chasing"/>.</summary>
        public ulong ChaseTargetId { get; private set; }

        /// <summary>Raised when the bear starts chasing someone.</summary>
        public event Action<ulong> Noticed;

        /// <summary>Raised when the bear gives up a chase (time, distance, dropped goods, truck or yard).</summary>
        public event Action<ulong> GaveUp;

        /// <summary>Back to the start of the route, patrolling. Used when night ends.</summary>
        public void Reset()
        {
            Position = m_Route[0];
            m_RouteIndex = m_Route.Count > 1 ? 1 : 0;
            Mode = BearMode.Patrolling;
            m_CooldownLeft = 0f;
            m_ChaseSecondsLeft = 0f;
        }

        /// <summary>
        /// Advances the bear by <paramref name="deltaSeconds"/>. Returns true and sets <paramref name="caughtId"/> in
        /// the tick where the bear reaches its target; the bear then goes back to patrolling.
        /// </summary>
        public bool Tick(float deltaSeconds, IReadOnlyList<PoliceTarget> targets, out ulong caughtId)
        {
            caughtId = 0;
            if (deltaSeconds <= 0f)
            {
                return false;
            }

            m_CooldownLeft = Math.Max(0f, m_CooldownLeft - deltaSeconds);

            if (Mode == BearMode.Chasing)
            {
                return TickChase(deltaSeconds, targets, out caughtId);
            }

            if (m_CooldownLeft <= 0f && TryNotice(targets, out var noticed))
            {
                Mode = BearMode.Chasing;
                ChaseTargetId = noticed;
                m_ChaseSecondsLeft = PoliceTuning.ChaseSeconds;
                Noticed?.Invoke(noticed);
                return false;
            }

            Patrol(deltaSeconds);
            return false;
        }

        /// <summary>
        /// Sends the bear straight after <paramref name="clientId"/> from <paramref name="start"/> (#51: a pickpocket was
        /// noticed). Does nothing while the bear already chases someone. Does not raise <see cref="Noticed"/>.
        /// </summary>
        public bool SendAfter(ulong clientId, PlanePoint start)
        {
            if (Mode == BearMode.Chasing)
            {
                return false;
            }

            Position = start;
            Mode = BearMode.Chasing;
            ChaseTargetId = clientId;
            m_ChaseSecondsLeft = PoliceTuning.ChaseSeconds;
            m_CooldownLeft = 0f;
            return true;
        }

        bool TryNotice(IReadOnlyList<PoliceTarget> targets, out ulong clientId)
        {
            clientId = 0;
            var best = float.MaxValue;
            var found = false;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!PoliceRules.CanNotice(Position, target, SightRange))
                {
                    continue;
                }

                var distance = Position.DistanceTo(target.Position);
                if (distance < best)
                {
                    best = distance;
                    clientId = target.ClientId;
                    found = true;
                }
            }

            return found;
        }

        bool TickChase(float deltaSeconds, IReadOnlyList<PoliceTarget> targets, out ulong caughtId)
        {
            caughtId = 0;
            m_ChaseSecondsLeft -= deltaSeconds;

            var found = false;
            var target = default(PoliceTarget);
            for (var i = 0; i < targets.Count; i++)
            {
                if (targets[i].ClientId == ChaseTargetId)
                {
                    target = targets[i];
                    found = true;
                    break;
                }
            }

            if (!found || PoliceRules.ChaseOver(Position, target, m_ChaseSecondsLeft))
            {
                GiveUp();
                return false;
            }

            if (PoliceRules.IsCaught(Position, target))
            {
                caughtId = target.ClientId;
                Mode = BearMode.Patrolling;
                m_CooldownLeft = PoliceTuning.CooldownSeconds;
                return true;
            }

            MoveToward(target.Position, PoliceTuning.ChaseSpeed * deltaSeconds);
            return false;
        }

        void GiveUp()
        {
            var id = ChaseTargetId;
            Mode = BearMode.Patrolling;
            m_CooldownLeft = PoliceTuning.CooldownSeconds;

            // Resume at the nearest patrol point so the bear walks back to its street.
            var best = float.MaxValue;
            for (var i = 0; i < m_Route.Count; i++)
            {
                var distance = Position.DistanceTo(m_Route[i]);
                if (distance < best)
                {
                    best = distance;
                    m_RouteIndex = i;
                }
            }

            GaveUp?.Invoke(id);
        }

        void Patrol(float deltaSeconds)
        {
            var goal = m_Route[m_RouteIndex];
            if (Position.DistanceTo(goal) <= PoliceTuning.WaypointReachedDistance)
            {
                m_RouteIndex = (m_RouteIndex + 1) % m_Route.Count;
                goal = m_Route[m_RouteIndex];
            }

            MoveToward(goal, PoliceTuning.PatrolSpeed * deltaSeconds);
        }

        void MoveToward(PlanePoint goal, float maxStep)
        {
            var dx = goal.X - Position.X;
            var dz = goal.Z - Position.Z;
            var distance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (distance < 0.0001f)
            {
                return;
            }

            YawDegrees = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            var step = Math.Min(maxStep, distance);
            Position = new PlanePoint(Position.X + dx / distance * step, Position.Z + dz / distance * step);
        }
    }
}
