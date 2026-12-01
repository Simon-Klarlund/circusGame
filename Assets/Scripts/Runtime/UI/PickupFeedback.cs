using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Feedback when the local player picks something up or lets go of it (UI-4): a short sound and a small label
    /// under the crosshair that rises and fades ("Du har: Tørret tobak"). It only reads state that other systems
    /// already sync (the back room's hands, the show's cigarettes and ladder), so it changes no game rules and works
    /// the same on host and clients. Installs itself after the first scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickupFeedback : MonoBehaviour
    {
        const float k_ReferenceHeight = 720f;
        const float k_ToastSeconds = 1.6f;

        static PickupFeedback s_Instance;

        FirstPersonPlayer m_TrackedPlayer;
        NightItem m_LastHeld;
        bool m_LastCigarettes;
        int m_LastPack = -1;
        bool m_LastCarryingLadder;
        string m_Toast;
        float m_ToastStarted = -10f;
        GUIStyle m_Style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null)
            {
                return;
            }

            var go = new GameObject("Pickup feedback");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<PickupFeedback>();
        }

        /// <summary>Shows a short label under the crosshair. Other systems can use it for small confirmations.</summary>
        public static void Toast(string text)
        {
            if (s_Instance == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            s_Instance.m_Toast = text;
            s_Instance.m_ToastStarted = Time.unscaledTime;
        }

        void Update()
        {
            var player = FirstPersonPlayer.Local;
            if (player == null)
            {
                m_TrackedPlayer = null;
                return;
            }

            var held = ReadHeld(player);
            var participant = ShowParticipant.Local;
            var cigarettes = participant != null && participant.HasCigarettes;

            // Which pack (blend and quality), so swapping packs at the show shelf also says what you got (#40).
            var pack = cigarettes ? (int)participant.PackAdditive * 1000 + participant.PackQuality : -1;
            var director = ShowDirector.Instance;
            var ladder = director != null && director.LadderMode == LadderMode.Carried && director.LadderCarrier == player.OwnerClientId;

            // A new local player (joined, respawned into a new session): take the current state silently.
            if (m_TrackedPlayer != player)
            {
                m_TrackedPlayer = player;
                m_LastHeld = held;
                m_LastCigarettes = cigarettes;
                m_LastPack = pack;
                m_LastCarryingLadder = ladder;
                return;
            }

            if (!held.Equals(m_LastHeld))
            {
                if (held.IsEmpty)
                {
                    UiTheme.PlayDrop();
                }
                else if (m_LastHeld.IsEmpty || held.Kind != m_LastHeld.Kind)
                {
                    UiTheme.PlayPickup();
                    Toast($"Du har: {held.DisplayName}");
                }

                m_LastHeld = held;
            }

            if (cigarettes != m_LastCigarettes || pack != m_LastPack)
            {
                if (cigarettes)
                {
                    UiTheme.PlayPickup();
                    Toast($"Du har: {StageBlendTexts.PackLabel(participant.Pack)}");
                }

                m_LastCigarettes = cigarettes;
                m_LastPack = pack;
            }

            if (ladder != m_LastCarryingLadder)
            {
                if (ladder)
                {
                    UiTheme.PlayPickup();
                    Toast("Du bærer stigen");
                }
                else
                {
                    UiTheme.PlayDrop();
                }

                m_LastCarryingLadder = ladder;
            }
        }

        static NightItem ReadHeld(FirstPersonPlayer player)
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            return factory != null ? factory.GetHeld(player.OwnerClientId) : NightItem.Empty;
        }

        void OnGUI()
        {
            var age = Time.unscaledTime - m_ToastStarted;
            if (string.IsNullOrEmpty(m_Toast) || age > k_ToastSeconds || FirstPersonPlayer.Local == null)
            {
                return;
            }

            UiTheme.Apply();
            m_Style ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };

            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;

            // Pops in, holds, then rises a little and fades.
            var t = age / k_ToastSeconds;
            var alpha = t < 0.1f ? t / 0.1f : 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
            var rise = Mathf.SmoothStep(0f, 14f, t);
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            UiTheme.Shadowed(new Rect(0f, height * 0.5f + 34f - rise, width, 26f), m_Toast, m_Style, 1.5f);
            GUI.color = previous;
        }
    }
}
