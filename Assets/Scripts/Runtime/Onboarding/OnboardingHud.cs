using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Intro;
using CircusGame.Night;
using CircusGame.Police;
using CircusGame.Progress;
using CircusGame.Show;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Onboarding
{
    /// <summary>
    /// Onboarding hint cards for the first show and the first night (OB-1 to OB-4). A few times a second it reads
    /// what this client already sees (day/night, the show phase and the local role, what the local player holds in
    /// the back room, crew, the bear, the debt), asks <see cref="HintRules"/> which hints apply and feeds them to the
    /// local <see cref="HintTracker"/>. It never sends anything, so it is safe for any number of players, and each
    /// player gets their own hints. Drawn bottom left in the shared <see cref="UiTheme"/>. F1 dismisses a card,
    /// F2 turns all hints off; the settings panel can turn them on again.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OnboardingHud : MonoBehaviour
    {
        const float k_PollSeconds = 0.2f;

        readonly List<HintId> m_Wanted = new List<HintId>();
        InputAction m_Dismiss;
        InputAction m_DisableAll;
        float m_PollTimer;
        GUIStyle m_FooterStyle;

        void OnEnable()
        {
            m_Dismiss = new InputAction("DismissHint", InputActionType.Button, "<Keyboard>/f1");
            m_DisableAll = new InputAction("DisableHints", InputActionType.Button, "<Keyboard>/f2");
            m_Dismiss.Enable();
            m_DisableAll.Enable();
        }

        void OnDisable()
        {
            m_Dismiss?.Dispose();
            m_DisableAll?.Dispose();
            m_Dismiss = null;
            m_DisableAll = null;
        }

        void Update()
        {
            var tracker = OnboardingHints.Tracker;
            if (!tracker.Enabled)
            {
                return;
            }

            m_PollTimer -= Time.unscaledDeltaTime;
            if (m_PollTimer <= 0f)
            {
                m_PollTimer = k_PollSeconds;
                var situation = Gather(out var paused);
                tracker.Paused = paused;
                HintRules.Collect(situation, m_Wanted);
                foreach (var id in m_Wanted)
                {
                    tracker.Request(id);
                }
            }

            tracker.Tick(Time.unscaledDeltaTime);

            if (tracker.Visible == HintId.None)
            {
                return;
            }

            if (m_Dismiss != null && m_Dismiss.WasPressedThisFrame())
            {
                tracker.Dismiss();
                UiTheme.PlayClick();
            }
            else if (m_DisableAll != null && m_DisableAll.WasPressedThisFrame())
            {
                tracker.SetEnabled(false);
                UiTheme.PlayClose();
            }
        }

        void OnGUI()
        {
            var tracker = OnboardingHints.Tracker;
            var text = HintCatalog.Get(tracker.Visible);
            // No cards in the cell: the old tip may be stale and would cover the cellmates' lines (#383).
            if (text == null || CircusGame.UI.HudContext.Cinematic || CircusGame.UI.HudContext.ShowsShowHud || (PoliceNetwork.Current != null && PoliceNetwork.Current.LocalIsJailed))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_FooterStyle ??= new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleLeft };

            // The notices zone (#475): bottom of the left column, so the card never meets the hotbar, the prompt or the banner.
            var zone = UiTheme.Hud.Notices;
            var bodyHeight = UiTheme.Body.CalcHeight(new GUIContent(text.Body), zone.Width - 28f);
            var height = Mathf.Min(36f + bodyHeight + 30f, zone.Height);
            var area = new Rect(zone.X, zone.Bottom - height, zone.Width, height);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 14f, area.y + 8f, area.width - 28f, 24f), "Tip · " + text.Title, UiTheme.Heading);
            GUI.Label(new Rect(area.x + 14f, area.y + 34f, area.width - 28f, area.height - 64f), text.Body, UiTheme.Body);
            GUI.Label(new Rect(area.x + 14f, area.yMax - 26f, area.width - 28f, 18f), HintCatalog.Footer, m_FooterStyle);
            UiTheme.Bar(new Rect(area.x + 6f, area.yMax - 5f, area.width - 12f, 2f), 1f - tracker.Progress, UiTheme.PrintYellow);
        }

        static HintSituation Gather(out bool paused)
        {
            var situation = new HintSituation();
            paused = false;

            var cycle = DayNightCycle.Current;
            var networkManager = NetworkManager.Singleton;
            if (cycle == null || !cycle.IsRunning || networkManager == null || !networkManager.IsListening)
            {
                return situation;
            }

            var state = cycle.State;
            situation.InGame = true;
            situation.DayNumber = state.DayNumber;
            situation.IsNight = state.IsNight;
            situation.SecondsLeftInPhase = state.SecondsLeftInPhase;
            situation.IsHost = networkManager.IsServer;

            // The rolling panel is fine next to a card (it has its own hint); other panels and sleep hide the card.
            paused = cycle.IsAsleep || UiMenus.PhoneOpen || UiMenus.WardrobeOpen || UiMenus.DayBoardOpen
                || UiMenus.AbilitiesOpen || UiMenus.DemoEndOpen;

            var intro = IntroNetwork.Current;
            if (intro != null && intro.IsRunning)
            {
                var step = intro.Script.Step;
                situation.IntroBusy = step == IntroStep.Arrive || step == IntroStep.TalkToStefan
                    || step == IntroStep.StefanJoins || step == IntroStep.GoToTent;

                // Stefan's dialogue box and the tour come first; hints wait.
                paused |= intro.Script.CurrentLine != null;
            }

            var show = ShowDirector.Instance;
            if (show != null && show.InShow)
            {
                situation.ShowRunning = true;
                situation.ShowPhase = show.Phase;
                situation.LocalRole = ShowParticipant.Local != null ? ShowParticipant.Local.Role : PerformerRole.None;
            }

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            if (factory != null)
            {
                situation.FactoryOpen = factory.IsNight || factory.ForcedOpen;
                situation.Held = factory.GetHeld(backRoom.LocalClientId).Kind;
                situation.HiredCrew = factory.Roster.Count;
            }

            situation.Rolling = UiMenus.RollingActive;

            var police = PoliceNetwork.Current;
            if (police != null)
            {
                situation.BearActive = police.BearActive;
                situation.LocalJailed = police.LocalIsJailed;
                paused |= police.LocalIsJailed;
            }

            var progress = BrailaProgressNetwork.Current;
            if (progress != null && progress.IsReady && !progress.IsFinale)
            {
                situation.HasDebt = true;
                situation.DebtFirstPaymentMade = progress.Debt.FirstPaymentMade;
            }

            return situation;
        }
    }
}
