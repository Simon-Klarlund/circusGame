namespace CircusGame.Show
{
    /// <summary>
    /// One sample of the replay recording (#20): the time, every player's pose by client id, the ladder and Stefan.
    /// Frames are reused by <see cref="ReplayBuffer"/>, so the recording makes no garbage after it is full.
    /// </summary>
    public sealed class ReplayFrame
    {
        readonly ulong[] m_Ids = new ulong[ReplayTuning.MaxActors];
        readonly ReplayPose[] m_Poses = new ReplayPose[ReplayTuning.MaxActors];

        /// <summary>Netcode server time of the sample.</summary>
        public double Time { get; private set; }

        public int ActorCount { get; private set; }
        public ReplayPose Ladder { get; set; } = ReplayPose.Hidden;
        public ReplayPose Stefan { get; set; } = ReplayPose.Hidden;

        /// <summary>Empties the frame for a new sample at <paramref name="time"/>.</summary>
        public void Reset(double time)
        {
            Time = time;
            ActorCount = 0;
            Ladder = ReplayPose.Hidden;
            Stefan = ReplayPose.Hidden;
        }

        /// <summary>Adds a player's pose. False when the frame is full or the player is in it already.</summary>
        public bool AddActor(ulong clientId, ReplayPose pose)
        {
            if (ActorCount >= m_Ids.Length || TryGetActor(clientId, out _))
            {
                return false;
            }

            m_Ids[ActorCount] = clientId;
            m_Poses[ActorCount] = pose;
            ActorCount++;
            return true;
        }

        public ulong ActorId(int index) => m_Ids[index];
        public ReplayPose ActorPose(int index) => m_Poses[index];

        public bool TryGetActor(ulong clientId, out ReplayPose pose)
        {
            for (var i = 0; i < ActorCount; i++)
            {
                if (m_Ids[i] == clientId)
                {
                    pose = m_Poses[i];
                    return true;
                }
            }

            pose = ReplayPose.Hidden;
            return false;
        }
    }
}
