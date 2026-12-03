using CircusGame.Economy;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Coupling
{
    /// <summary>
    /// The day board after the show (docs/milestone-4.md, sections 3 and 4): ticket sales, Braila's reputation in
    /// stars and today's laundering cap with a slider in steps of 10 lei. Everyone sees it on the right side of the
    /// screen, next to the show's result board, until the host has pressed "Vask" or night falls. Only the host can
    /// take it (L, which frees the mouse), move the slider and press "Vask"; the others see the slider move. Drawn
    /// with IMGUI in <see cref="UiTheme"/> as a placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayBoard : MonoBehaviour
    {
        const float k_Width = 330f;
        const float k_ResultSeconds = 6f;

        InputAction m_Toggle;
        bool m_InHand;
        bool m_UnlockedCursor;
        bool m_WasOpen;
        float m_ResultUntil;
        string m_ResultText;

        void Awake()
        {
            m_Toggle = new InputAction("TakeDayBoard", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/l");
        }

        void OnEnable()
        {
            m_Toggle.Enable();
        }

        void OnDisable()
        {
            m_Toggle.Disable();
            SetInHand(false);
        }

        void OnDestroy()
        {
            m_Toggle.Dispose();
        }

        void Update()
        {
            var run = RunDirector.Current;
            var open = run != null && run.IsReady && run.State.LaunderOpen;

            // When the board closes, say for a moment what came of it.
            if (m_WasOpen && !open && run != null && run.IsReady)
            {
                m_ResultText = CouplingTexts.Laundered(run.State.LaunderedToday);
                m_ResultUntil = Time.unscaledTime + k_ResultSeconds;
            }

            m_WasOpen = open;
            if (!open || !run.IsAuthority)
            {
                SetInHand(false);
                return;
            }

            if (m_Toggle.WasPressedThisFrame() && (m_InHand || UiMenus.CanOpenPanel))
            {
                SetInHand(!m_InHand);
            }
            else if (m_InHand && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetInHand(false);
            }
        }

        void SetInHand(bool inHand)
        {
            if (inHand == m_InHand)
            {
                return;
            }

            m_InHand = inHand;
            UiMenus.DayBoardOpen = inHand;
            if (inHand)
            {
                UiTheme.PlayOpen();
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    UiMenus.FreeCursor();
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        void OnGUI()
        {
            var run = RunDirector.Current;
            if (run == null || !run.IsReady || CircusGame.UI.HudContext.Busy)
            {
                return;
            }

            // The show's result board owns the centre of the screen until the results phase is over (#475).
            var show = CircusGame.Show.ShowDirector.Instance;
            if (show != null && show.Phase == CircusGame.Show.ShowPhase.Results && CircusGame.Show.ShowDirector.LastResults != null)
            {
                return;
            }

            var state = run.State;
            var showResult = !state.LaunderOpen && Time.unscaledTime < m_ResultUntil && !string.IsNullOrEmpty(m_ResultText);
            if (!state.LaunderOpen && !showResult)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();

            var height = showResult ? 90f : run.IsAuthority && m_InHand ? 370f : 330f;
            var area = new Rect(UiTheme.Width - k_Width - 16f, Mathf.Max(12f, (UiTheme.Height - height) * 0.5f - 40f), k_Width, height);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, area.height - 16f));

            GUILayout.Label($"Day board · day {state.DayNumber}", UiTheme.Heading);
            if (showResult)
            {
                GUILayout.Label(m_ResultText, UiTheme.Body);
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Ticket sales: {state.TicketSalesLei} lei clean money", UiTheme.Body);
            GUILayout.Label($"{state.Audience} spectators in {state.Seats} seats", UiTheme.Small);

            GUILayout.Space(4f);
            GUILayout.Label($"Reputation in {RunDirector.TownName(state)}: {state.Reputation:0.0} stars", UiTheme.Body);
            var stars = GUILayoutUtility.GetRect(area.width - 24f, 24f);
            UiTheme.Stars(stars.center.x, stars.y + 2f, ReputationModel.WholeStars(state.Reputation), 18f);

            GUILayout.Space(4f);
            var factor = LaunderingModel.CapFactor(state.ShowSuccess);
            var why = state.ShowSuccess ? "successful show" : "failed show";
            GUILayout.Label($"Laundering cap: {state.LaunderCap} lei", UiTheme.Body);
            GUILayout.Label($"Ticket sales × {factor} ({why}). Unused cap disappears when night falls.", UiTheme.Small);

            var wallet = SharedWalletNetwork.Current;
            var dirty = wallet != null && wallet.HasBalance ? wallet.Balance.Dirty : 0;
            var max = LaunderingModel.MaxLaunder(state.LaunderCap, dirty);
            var draft = System.Math.Min(run.LaunderDraft, max);
            GUILayout.Label($"Dirty money: {dirty} lei", UiTheme.Small);

            if (max <= 0)
            {
                GUILayout.Label("No dirty money to launder today.", UiTheme.Body);
            }
            else
            {
                var previous = GUI.enabled;
                GUI.enabled = run.IsAuthority && m_InHand;
                var moved = GUILayout.HorizontalSlider(draft, 0f, max);
                GUI.enabled = previous;
                if (run.IsAuthority && m_InHand)
                {
                    run.SetLaunderDraft((long)Mathf.Round(moved));
                    draft = System.Math.Min(run.LaunderDraft, max);
                }

                GUILayout.Label($"Launder {draft} lei of {max} lei possible", UiTheme.Body);
            }

            GUILayout.FlexibleSpace();
            if (!run.IsAuthority)
            {
                GUILayout.Label("The host picks the amount and hits \"Launder\".", UiTheme.Hint);
            }
            else if (!m_InHand)
            {
                GUILayout.Label("L: pick up the day board and launder money", UiTheme.Hint);
            }
            else
            {
                GUILayout.BeginHorizontal();
                if (UiTheme.Button(draft > 0 ? $"Launder {draft} lei" : "Done", GUILayout.Height(32f)))
                {
                    var laundered = run.RequestLaunder(draft);
                    if (laundered > 0)
                    {
                        UiTheme.PlayConfirm();
                    }

                    SetInHand(false);
                }

                if (draft > 0 && UiTheme.Button("Launder nothing", GUILayout.Height(32f)))
                {
                    run.RequestLaunder(0);
                    SetInHand(false);
                }

                GUILayout.EndHorizontal();
                GUILayout.Label("L or Esc: put the board down", UiTheme.Hint);
            }

            GUILayout.EndArea();
        }
    }
}
