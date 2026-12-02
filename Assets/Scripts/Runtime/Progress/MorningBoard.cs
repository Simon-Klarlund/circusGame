using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Police;
using CircusGame.UI;
using CircusGame.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Progress
{
    /// <summary>
    /// The morning board (docs/milestone-4.md, section 3; MB-1 to MB-4): at dawn every machine shows what the night gave
    /// (dirty money and crew XP), what needs care today (tired crew, wages, the cell) and the three requirements for
    /// leaving Braila with one next step (<see cref="MorningReport"/>). Each machine measures the night itself from what is
    /// already synced (wallet, crew XP), so there is no new message. It closes with N, after a while, or when a menu
    /// opens; N opens it again at any time as a reminder of what to do next. Drawn with IMGUI as a placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MorningBoard : MonoBehaviour
    {
        const float k_Width = 440f;
        const float k_ShowSeconds = 45f;

        InputAction m_Toggle;
        bool m_Open;
        float m_CloseAt;

        bool m_HasPhase;
        bool m_WasNight;
        bool m_HasDusk;
        long m_DirtyAtDusk;
        int m_XpAtDusk;

        bool m_HasNight;
        long m_NightDirtyChange;
        int m_NightXpGained;

        bool m_ShowPlayedAtDusk;
        bool m_ShowMissed;
        PoliceNetwork m_Police;

        readonly List<string> m_Tired = new List<string>();
        // Caught since the last dawn (filled by PoliceNetwork.PlayerCaught on every machine), and the set the board shows.
        readonly List<CaughtPlayer> m_CaughtSinceDawn = new List<CaughtPlayer>();
        readonly List<CaughtPlayer> m_Caught = new List<CaughtPlayer>();

        void Awake()
        {
            m_Toggle = new InputAction("MorningBoard", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/n");
        }

        void OnEnable() => m_Toggle.Enable();

        void OnDisable() => m_Toggle.Disable();

        void OnDestroy()
        {
            if (m_Police != null)
            {
                m_Police.PlayerCaught -= OnPlayerCaught;
            }

            m_Toggle.Dispose();
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var progress = BrailaProgressNetwork.Current;
            if (cycle == null || !cycle.IsRunning || progress == null || !progress.IsReady || progress.HasLeft || progress.IsFinale)
            {
                m_HasPhase = false;
                m_HasDusk = false;
                m_HasNight = false;
                m_Open = false;
                return;
            }

            HookPolice();
            var state = cycle.State;
            if (m_HasPhase && state.IsNight != m_WasNight)
            {
                if (state.IsNight)
                {
                    // Dusk: remember where the night starts from.
                    m_DirtyAtDusk = Dirty();
                    m_XpAtDusk = progress.Crew.Xp;
                    m_HasDusk = true;
                    var run = CircusGame.Coupling.RunDirector.Current;
                    m_ShowPlayedAtDusk = run == null || !run.IsReady || run.State.ShowPlayedToday;
                }
                else
                {
                    // Dawn: measure the night and put the board up.
                    m_HasNight = m_HasDusk;
                    m_NightDirtyChange = m_HasDusk ? Dirty() - m_DirtyAtDusk : 0;
                    m_NightXpGained = m_HasDusk ? progress.Crew.Xp - m_XpAtDusk : 0;
                    m_HasDusk = false;
                    m_ShowMissed = m_HasNight && !m_ShowPlayedAtDusk;
                    m_Caught.Clear();
                    m_Caught.AddRange(m_CaughtSinceDawn);
                    m_CaughtSinceDawn.Clear();
                    m_Open = true;
                    m_CloseAt = Time.unscaledTime + k_ShowSeconds;
                    UiTheme.PlayOpen();
                }
            }

            m_HasPhase = true;
            m_WasNight = state.IsNight;

            if (m_Toggle.WasPressedThisFrame() && !UiMenus.AnyOpen)
            {
                m_Open = !m_Open;
                m_CloseAt = Time.unscaledTime + k_ShowSeconds;
                if (m_Open)
                {
                    UiTheme.PlayOpen();
                }
                else
                {
                    UiTheme.PlayClose();
                }
            }

            if (m_Open && (Time.unscaledTime >= m_CloseAt || UiMenus.AnyOpen))
            {
                m_Open = false;
            }
        }

        void HookPolice()
        {
            var police = PoliceNetwork.Current;
            if (police == m_Police)
            {
                return;
            }

            if (m_Police != null)
            {
                m_Police.PlayerCaught -= OnPlayerCaught;
            }

            m_Police = police;
            if (m_Police != null)
            {
                m_Police.PlayerCaught += OnPlayerCaught;
            }
        }

        void OnPlayerCaught(ulong clientId, long fine) => m_CaughtSinceDawn.Add(new CaughtPlayer(PoliceNetwork.NameOf(clientId), fine));

        static long Dirty()
        {
            var wallet = SharedWalletNetwork.Current;
            return wallet != null && wallet.HasBalance ? wallet.Balance.Dirty : 0;
        }

        MorningFacts GatherFacts(BrailaProgressNetwork progress)
        {
            var cycle = DayNightCycle.Current;
            var wallet = SharedWalletNetwork.Current;
            var balance = wallet != null && wallet.HasBalance ? wallet.Balance : new WalletBalance(0, 0);
            var truck = TruckController.Current;

            long truckPrice = 0;
            var shop = PhoneShopNetwork.Current;
            var catalog = shop != null ? shop.Catalog : null;
            if (catalog != null && catalog.TryGet(ShopCatalog.TruckLevelTwoId, out var item) && item != null)
            {
                truckPrice = item.Price;
            }

            m_Tired.Clear();
            var wagesDue = 0;
            var factory = BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;
            if (factory != null)
            {
                foreach (var crew in factory.Crew)
                {
                    if (factory.Roster.IsHired(crew.Definition.Id) && crew.Fatigue >= CrewFatigue.TiredFrom)
                    {
                        m_Tired.Add(crew.Definition.Name);
                    }
                }

                wagesDue = factory.Wages.TotalDue(factory.Roster);
            }

            return new MorningFacts
            {
                DayNumber = cycle != null ? cycle.State.DayNumber : 1,
                HasNight = m_HasNight,
                NightDirtyChange = m_NightDirtyChange,
                NightXpGained = m_NightXpGained,
                ShowMissed = m_ShowMissed,
                Caught = m_Caught,
                CleanLei = balance.Clean,
                DirtyLei = balance.Dirty,
                CrewXp = progress.Crew.Xp,
                TruckLevel = truck != null ? truck.Level : 1,
                FirstPaymentMade = progress.Debt.FirstPaymentMade,
                NextPaymentLei = progress.Debt.NextPaymentLei,
                TruckPriceLei = truckPrice,
                TiredCrew = m_Tired,
                WagesDue = wagesDue,
                JailedPlayers = PoliceJail.Count,
            };
        }

        /// <summary>Points a new crew to the caravan after the first show and on the first night (#373).</summary>
        static void DrawFirstNightObjective(BrailaProgressNetwork progress)
        {
            var run = CircusGame.Coupling.RunDirector.Current;
            var cycle = DayNightCycle.Current;
            string text = null;
            if (progress != null && progress.IsReady && run != null && cycle != null && cycle.IsRunning)
            {
                var intro = CircusGame.Intro.IntroNetwork.Current;
                var preShow = CircusGame.PreShow.PreShowNetwork.Current;
                var guided = (intro != null && intro.IsRunning) || (preShow != null && preShow.IsActive);
                text = FirstNightObjective.For(run.State.DayNumber, guided, run.State.ShowPlayedToday, cycle.State.IsNight);
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            MissionHud.Objective("first-night", text);
        }

        void OnGUI()
        {
            var progress = BrailaProgressNetwork.Current;
            DrawFirstNightObjective(progress);
            if (!m_Open || progress == null || !progress.IsReady)
            {
                return;
            }

            var report = MorningReport.Build(GatherFacts(progress));

            UiTheme.Apply();
            UiTheme.BeginScaled();

            var lines = report.NightLines.Count + report.Warnings.Count;
            var height = 196f + lines * 22f + (report.Warnings.Count > 0 ? 26f : 0f);
            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, 70f, k_Width, height);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 8f, area.width - 28f, area.height - 16f));

            GUILayout.Label(report.Title, UiTheme.Heading);
            foreach (var line in report.NightLines)
            {
                GUILayout.Label(line, UiTheme.Body);
            }

            if (report.Warnings.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("Today", UiTheme.Heading);
                foreach (var warning in report.Warnings)
                {
                    GUILayout.Label(warning, UiTheme.Small);
                }
            }

            GUILayout.Space(4f);
            GUILayout.Label("The road out of Braila", UiTheme.Heading);
            GUILayout.Label(Check(report.Requirement.TruckMet) + report.Requirement.TruckLine, UiTheme.Small);
            GUILayout.Label(Check(report.Requirement.CrewMet) + report.Requirement.CrewLine, UiTheme.Small);
            GUILayout.Label(Check(report.Requirement.PaymentMet) + report.Requirement.PaymentLine, UiTheme.Small);

            GUILayout.Space(4f);
            GUILayout.Label("Next step: " + report.NextStep, UiTheme.Body);

            GUILayout.FlexibleSpace();
            GUILayout.Label("N: open or close the morning board", UiTheme.Hint);
            GUILayout.EndArea();
        }

        static string Check(bool met) => met ? "[x] " : "[  ] ";
    }
}
