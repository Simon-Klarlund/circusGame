using UnityEngine;

namespace CircusGame.Onboarding
{
    /// <summary>
    /// The local player's <see cref="HintTracker"/>, loaded from and saved to PlayerPrefs, so a hint seen once stays
    /// seen on this machine across sessions (OB-2). Shared by <see cref="OnboardingHud"/> and the settings panel.
    /// </summary>
    public static class OnboardingHints
    {
        const string k_SeenKey = "onboarding.seen";
        const string k_EnabledKey = "onboarding.enabled";

        static HintTracker s_Tracker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Tracker = null;

        public static HintTracker Tracker
        {
            get
            {
                if (s_Tracker == null)
                {
                    s_Tracker = new HintTracker(PlayerPrefs.GetInt(k_EnabledKey, 1) != 0, PlayerPrefs.GetString(k_SeenKey, string.Empty));
                    s_Tracker.Changed += Save;
                }

                return s_Tracker;
            }
        }

        /// <summary>Hints on or off (the "Vis tips" toggle in the settings, or F2 in game).</summary>
        public static bool Enabled
        {
            get => Tracker.Enabled;
            set => Tracker.SetEnabled(value);
        }

        /// <summary>Shows every hint again from the start ("Vis alle tips igen").</summary>
        public static void ResetSeen() => Tracker.ResetSeen();

        static void Save()
        {
            PlayerPrefs.SetString(k_SeenKey, s_Tracker.SaveSeen());
            PlayerPrefs.SetInt(k_EnabledKey, s_Tracker.Enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
