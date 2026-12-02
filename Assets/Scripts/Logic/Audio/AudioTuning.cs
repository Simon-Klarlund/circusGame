namespace CircusGame.Audio
{
    /// <summary>
    /// Every number for the procedural vehicle, smoking and factory sounds (LY-1 to LY-8), in one place so they can be
    /// retuned by ear. The sounds themselves are made in code (<c>CircusGame.Audio</c> in the runtime assembly).
    /// </summary>
    public static class AudioTuning
    {
        // Truck engine (LY-1).

        /// <summary>Playback pitch of the engine loop when the truck idles.</summary>
        public const float EnginePitchIdle = 1f;

        /// <summary>Playback pitch at top speed.</summary>
        public const float EnginePitchTop = 2.3f;

        /// <summary>Extra pitch while the driver is flooring it (acceleration).</summary>
        public const float EnginePitchLoad = 0.35f;

        /// <summary>Pitch the engine winds down to when it is switched off.</summary>
        public const float EnginePitchOff = 0.45f;

        /// <summary>Engine volume when idling.</summary>
        public const float EngineVolumeIdle = 0.35f;

        /// <summary>Engine volume at full speed and load.</summary>
        public const float EngineVolumeTop = 1f;

        /// <summary>Acceleration (m/s squared) that counts as full throttle. The truck's own is about 4.5.</summary>
        public const float FullLoadAcceleration = 4f;

        /// <summary>Seconds the measured acceleration is smoothed over, so network jitter doesn't flutter the engine.</summary>
        public const float AccelerationSmoothing = 0.25f;

        /// <summary>Seconds the pitch takes to follow its target.</summary>
        public const float PitchSmoothing = 0.18f;

        /// <summary>Seconds the volume takes to follow its target.</summary>
        public const float VolumeSmoothing = 0.12f;

        /// <summary>Speed (m/s) used as "top speed" for pitch, because a remote truck doesn't know its real one.</summary>
        public const float ReferenceTopSpeed = 11f;

        // Skid and handbrake (LY-2).

        /// <summary>Slowing down faster than this (m/s squared) above <see cref="SkidMinSpeed"/> makes the tyres squeal. Handbrake is 8, rolling is 2.5.</summary>
        public const float SkidMinDeceleration = 6f;

        /// <summary>Slowest speed (m/s) at which the tyres can squeal.</summary>
        public const float SkidMinSpeed = 3f;

        /// <summary>Seconds the squeal takes to fade in.</summary>
        public const float SkidVolumeAttack = 0.05f;

        /// <summary>Seconds the squeal takes to fade out.</summary>
        public const float SkidVolumeRelease = 0.2f;

        // Horn (LY-3).

        /// <summary>Least seconds between two honks from the same truck.</summary>
        public const float HornCooldown = 0.4f;

        // Spatial audio (LY-4).

        /// <summary>Full-volume distance (m) of truck sounds.</summary>
        public const float TruckMinDistance = 4f;

        /// <summary>Distance (m) where truck sounds are silent.</summary>
        public const float TruckMaxDistance = 60f;

        /// <summary>Full-volume distance (m) of smoking sounds.</summary>
        public const float SmokeMinDistance = 1.5f;

        /// <summary>Distance (m) where smoking sounds are silent.</summary>
        public const float SmokeMaxDistance = 25f;

        /// <summary>Full-volume distance (m) of factory sounds.</summary>
        public const float FactoryMinDistance = 2f;

        /// <summary>Distance (m) where factory sounds are silent.</summary>
        public const float FactoryMaxDistance = 30f;

        // Smoking (LY-5).

        /// <summary>Volume of the inhale crackle while the player holds the smoke in.</summary>
        public const float InhaleVolume = 0.5f;

        /// <summary>Share of the inhale bar (0 to 1) above which letting go counts as a cough rather than a calm exhale.</summary>
        public const float CoughProgress = 0.85f;

        // Night factory (LY-7).

        /// <summary>Volume of one-shot factory sounds.</summary>
        public const float FactoryVolume = 0.8f;

        // Show music (#99).

        /// <summary>Tempo of the show waltz in beats per minute, at playback speed 1.</summary>
        public const float MusicBaseBpm = 150f;

        /// <summary>Volume of the show music at full fade, before the master volume from the settings.</summary>
        public const float MusicVolume = 0.28f;

        /// <summary>Playback speed of the music at hype 0.</summary>
        public const float MusicTempoMin = 0.95f;

        /// <summary>Playback speed of the music at hype 100.</summary>
        public const float MusicTempoMax = 1.08f;

        /// <summary>Hype share (0 to 1) where the bright upper layer starts to come in.</summary>
        public const float MusicBrightStart = 0.4f;

        /// <summary>Seconds the music takes to fade in when a show starts.</summary>
        public const float MusicFadeInSeconds = 2f;

        /// <summary>Seconds the music takes to fade out when a show ends.</summary>
        public const float MusicFadeOutSeconds = 1.5f;

        // Town ambience (LY-10).

        /// <summary>Volume of the day and night ambience beds at full level, before the master volume. Kept under the music (0.28) and the engine.</summary>
        public const float AmbienceVolume = 0.16f;

        /// <summary>Volume of the occasional crow or owl.</summary>
        public const float AmbienceOneShotVolume = 0.3f;

        /// <summary>Shortest and longest gap in seconds between crows by day or owls by night.</summary>
        public const float AmbienceOneShotMin = 12f;

        public const float AmbienceOneShotMax = 35f;

        /// <summary>Seconds the beds take to follow their target, so entering a session or the tent fades instead of cutting.</summary>
        public const float AmbienceFadeSeconds = 2f;

        /// <summary>Share of the ambience that is left while a show is on, because the music and crowd take over.</summary>
        public const float AmbienceShowShare = 0.35f;
    }
}
