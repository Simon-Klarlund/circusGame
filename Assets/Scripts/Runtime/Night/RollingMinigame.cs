using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Night
{
    /// <summary>
    /// Runs the rolling minigame (#30) on the local player's machine: frees the mouse, drives a
    /// <see cref="RollingSession"/> from mouse input and draws a small IMGUI panel. When the roll is done the result
    /// goes to the host through <see cref="BackRoomNetwork.SubmitRoll"/>. Walking away or pressing Escape cancels it
    /// without using anything up. Placeholder look until the real UI is designed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RollingMinigame : MonoBehaviour
    {
        const float k_ResultSeconds = 3f;
        const float k_PanelWidth = 380f;
        const float k_PanelHeight = 150f;
        const string k_TobaccoLabel = " Tobak";
        const string k_RolledLabel = " Rullet";

        RollingSession m_Session;
        InputAction m_Interact;
        bool m_OwnsInteract;
        int m_BlendQuality;
        string m_Result;
        float m_ResultUntil;
        GUIStyle m_Style;
        GUIStyle m_TitleStyle;

        /// <summary>The minigame in the running scene.</summary>
        public static RollingMinigame Current { get; private set; }

        /// <summary>True while the local player is rolling. The interactor stays quiet meanwhile.</summary>
        public bool IsActive => m_Session != null;

        /// <summary>
        /// The frame a roll last ended (finished or cancelled). The interact key that licks the paper must not also
        /// start the next roll or another action in the same frame (QA #3), whichever script runs first.
        /// </summary>
        public int EndedFrame { get; private set; } = -1;

        /// <summary>True on the frame a roll ended; interact input that frame belongs to the minigame.</summary>
        public bool EndedThisFrame => EndedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;

            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("RollingLick", InputActionType.Button);
                m_Interact.AddBinding("<Keyboard>/e");
                m_Interact.AddBinding("<Gamepad>/buttonNorth");
            }

            m_Interact.Enable();
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Starts a roll with the blend that lies on the rolling table.</summary>
        public void Begin(int blendQuality)
        {
            if (IsActive || EndedThisFrame)
            {
                return;
            }

            m_Session = new RollingSession();
            m_BlendQuality = blendQuality;
            m_Result = null;
            SetCursorLocked(false);
        }

        void Update()
        {
            if (m_Session == null)
            {
                return;
            }

            if (ShouldCancel())
            {
                m_Session.Cancel();
            }

            var mouse = Mouse.current;
            var deltaTime = Time.unscaledDeltaTime;
            switch (m_Session.Step)
            {
                case RollingStep.Paper:
                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        m_Session.LayPaper();
                    }

                    break;

                case RollingStep.Sprinkle:
                    m_Session.Sprinkle(mouse != null && mouse.leftButton.isPressed, deltaTime);
                    break;

                case RollingStep.Roll:
                    var pixels = mouse != null ? mouse.delta.ReadValue().y : 0f;
                    var speed = deltaTime > 0f ? pixels / Mathf.Max(1, Screen.height) / deltaTime : 0f;
                    m_Session.Roll(speed, deltaTime);
                    break;

                case RollingStep.Lick:
                    if (m_Interact.WasPressedThisFrame())
                    {
                        m_Session.Lick();
                    }

                    break;
            }

            if (m_Session.IsDone)
            {
                Finish();
            }
        }

        bool ShouldCancel()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            // The host would reject the roll anyway (QA #2): stop as soon as this machine sees the blend, the paper or
            // the night run out, or the hands fill, instead of showing a result that never happened.
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null || !factory.IsOpen || factory.RollingBlend.IsEmpty || factory.PaperStock <= 0
                || !factory.GetHeld(network.LocalClientId).IsEmpty)
            {
                return true;
            }

            var local = FirstPersonPlayer.Local;
            if (local == null || !FactoryTargetMarker.TryGet(FactoryTarget.RollingTable, out var table))
            {
                return true;
            }

            var bounds = table.TryGetComponent<Collider>(out var collider)
                ? collider.bounds
                : new Bounds(table.transform.position, Vector3.zero);
            return bounds.SqrDistance(local.transform.position) > BackRoomLevel.UseDistance * BackRoomLevel.UseDistance;
        }

        void Finish()
        {
            var session = m_Session;
            m_Session = null;
            EndedFrame = Time.frameCount;

            if (session.Failure != RollFailure.Cancelled)
            {
                var network = BackRoomNetwork.Current;
                if (network != null)
                {
                    network.SubmitRoll(session.Amount, session.Tempo, session.Failure);
                }

                m_Result = Describe(session);
                m_ResultUntil = Time.unscaledTime + k_ResultSeconds;
                if (session.Failure == RollFailure.None)
                {
                    CircusGame.UI.UiTheme.PlayConfirm();
                }
                else
                {
                    CircusGame.UI.UiTheme.PlayError();
                }
            }

            if (FirstPersonPlayer.Local != null)
            {
                SetCursorLocked(true);
            }
        }

        /// <summary>The local player's own view of the result, worked out with the same rules as the host.</summary>
        string Describe(RollingSession session)
        {
            switch (session.Failure)
            {
                case RollFailure.Torn:
                    return "Papiret revnede! Rul roligere.";
                case RollFailure.Overfilled:
                    return "For meget tobak: det hele drysser ud.";
            }

            var quality = RollQuality.Compute(m_BlendQuality, session.Amount, session.Tempo);
            if (RollQuality.FallsApart(quality))
            {
                return "Cigaretten faldt fra hinanden i hånden!";
            }

            return RollQuality.IsTopQuality(quality)
                ? $"Topkvalitet! ({quality})"
                : $"En helt almindelig cigaret ({quality})";
        }

        void OnGUI()
        {
            // Idle (the common case): nothing to draw, so skip the theme setup and everything else.
            if (m_Session == null && (m_Result == null || Time.unscaledTime >= m_ResultUntil))
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            CircusGame.UI.UiTheme.BeginScaled();
            m_Style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };

            if (m_Session == null)
            {
                {
                    var resultArea = new Rect((CircusGame.UI.UiTheme.Width - k_PanelWidth) * 0.5f, CircusGame.UI.UiTheme.Height * 0.3f, k_PanelWidth, 34f);
                    GUI.Box(resultArea, GUIContent.none);
                    GUI.Label(resultArea, m_Result, m_Style);
                }

                return;
            }

            var area = new Rect((CircusGame.UI.UiTheme.Width - k_PanelWidth) * 0.5f, (CircusGame.UI.UiTheme.Height - k_PanelHeight) * 0.5f,
                k_PanelWidth, k_PanelHeight);
            GUI.Box(area, GUIContent.none);
            m_TitleStyle ??= new GUIStyle(CircusGame.UI.UiTheme.Heading) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(area.x, area.y + 4f, area.width, 24f), "Rullebordet", m_TitleStyle);

            var inner = new Rect(area.x + 12f, area.y + 26f, area.width - 24f, 40f);
            GUI.Label(inner, Instruction(m_Session.Step), m_Style);

            var barY = area.y + 74f;
            DrawBar(new Rect(area.x + 12f, barY, area.width - 24f, 18f), m_Session.Amount,
                RollQuality.IdealAmountMin, RollQuality.IdealAmountMax, "Tobak");
            DrawBar(new Rect(area.x + 12f, barY + 26f, area.width - 24f, 18f), m_Session.RollProgress, -1f, -1f,
                "Rullet");
            GUI.Label(new Rect(area.x + 12f, barY + 48f, area.width - 24f, 22f), "Esc: giv op", m_Style);
        }

        static string Instruction(RollingStep step)
        {
            switch (step)
            {
                case RollingStep.Paper:
                    return "Klik for at lægge et rullepapir";
                case RollingStep.Sprinkle:
                    return "Hold venstre museknap for at drysse tobak på. Slip, når det er nok.";
                case RollingStep.Roll:
                    return "Træk musen op og ned i et roligt tempo. For hurtigt river papiret!";
                case RollingStep.Lick:
                    return "Tryk E for at slikke og lukke";
                default:
                    return string.Empty;
            }
        }

        static void DrawBar(Rect rect, float value, float zoneMin, float zoneMax, string label)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            if (zoneMin >= 0f)
            {
                // The sweet spot reads as a green band, so it is obvious where to stop.
                var zone = new Rect(rect.x + rect.width * zoneMin, rect.y, rect.width * (zoneMax - zoneMin), rect.height);
                var inZone = value >= zoneMin && value <= zoneMax;
                GUI.color = inZone ? new Color(0.35f, 0.75f, 0.45f, 0.75f) : new Color(0.25f, 0.49f, 0.35f, 0.55f);
                GUI.DrawTexture(zone, Texture2D.whiteTexture);
            }

            var fill = new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(value), rect.height - 4f);
            GUI.color = CircusGame.UI.UiTheme.Tobacco;
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(rect, label == "Tobak" ? k_TobaccoLabel : k_RolledLabel);
        }

        static void SetCursorLocked(bool locked)
        {
            // Through UiMenus, so finishing a roll doesn't lock the mouse under an open phone or wardrobe.
            if (locked)
            {
                CircusGame.UI.UiMenus.RelockCursor();
            }
            else
            {
                CircusGame.UI.UiMenus.FreeCursor();
            }
        }
    }
}
