namespace CircusGame.Show
{
    /// <summary>Every number of the show replay and highlight reel (#20, #21, RP-1 to RP-8). Guesses until playtested.</summary>
    public static class ReplayTuning
    {
        /// <summary>Samples per second each machine records of the players, the ladder and Stefan (RP-2).</summary>
        public const float SampleRate = 10f;

        /// <summary>How much of the act the buffer keeps. An act with a stage act is about 3 minutes, plus the finale.</summary>
        public const float BufferSeconds = 300f;

        public const int BufferFrames = (int)(SampleRate * BufferSeconds);

        /// <summary>Players recorded per frame (a session has at most 4 players).</summary>
        public const int MaxActors = 4;

        /// <summary>Seconds shown before the first and after the last moment of a clip.</summary>
        public const float PreSeconds = 2.5f;
        public const float PostSeconds = 2f;

        /// <summary>Moments by the same performer this close together become one clip (a flip, then the landing).</summary>
        public const float MergeSeconds = 2.5f;

        /// <summary>A merged clip never grows past this many seconds of moments (a long trampoline streak).</summary>
        public const float MaxEventSeconds = 4f;

        /// <summary>Clips in the reel at most (RP-4). Fewer when the act had fewer moments.</summary>
        public const int MaxClips = 5;

        /// <summary>Stunts worth less hype than this never make the reel (holding the ladder, a tired bow).</summary>
        public const float MinStuntScore = 2.5f;

        /// <summary>A clip with both a stunt and a fail by the same performer counts this much more ("so close").</summary>
        public const float SoCloseBonus = 1.5f;

        /// <summary>The moment itself plays in slow motion (RP-6): at this speed, for this many seconds either side.</summary>
        public const float SlowMotionSpeed = 0.4f;
        public const float SlowMotionSeconds = 0.6f;

        /// <summary>The server keeps at most this many moments per show.</summary>
        public const int MaxMoments = 128;

        /// <summary>The replay camera circles the clip's focus (RP-3) at this distance and height.</summary>
        public const float OrbitDistance = 6.5f;
        public const float OrbitHeight = 2.6f;
        public const float OrbitDegreesPerSecond = 14f;
    }
}
