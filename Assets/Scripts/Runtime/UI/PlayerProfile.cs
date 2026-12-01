using System;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The local player's name (ST-6), asked for once on first launch and kept in PlayerPrefs. It can be changed in the
    /// main menu's settings. <see cref="CircusGame.Player.PlayerNameNetwork"/> sends it to the host, so friends see it.
    /// </summary>
    public static class PlayerProfile
    {
        const string k_NameKey = "player.name";

        static string s_Name;

        /// <summary>Raised on this machine when the name changes.</summary>
        public static event Action NameChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Name = null;
            NameChanged = null;
        }

        /// <summary>The cleaned name, or an empty string when none has been picked yet.</summary>
        public static string Name => s_Name ??= PlayerNameRules.Clean(PlayerPrefs.GetString(k_NameKey, string.Empty));

        public static bool HasName => Name.Length > 0;

        /// <summary>Saves a new name. Returns false (and changes nothing) when nothing usable is left after cleaning.</summary>
        public static bool TrySetName(string name)
        {
            var clean = PlayerNameRules.Clean(name);
            if (clean.Length == 0)
            {
                return false;
            }

            if (clean == Name)
            {
                return true;
            }

            s_Name = clean;
            PlayerPrefs.SetString(k_NameKey, clean);
            PlayerPrefs.Save();
            NameChanged?.Invoke();
            return true;
        }
    }
}
