using CircusGame.Economy;
using CircusGame.Progress;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The finale's screens (issue #9, FN-4, FN-5): while the finale runs, a one-line status at the top of the screen;
    /// once the last instalment is paid, every player sees the ending with an epilogue, the crew's stats and the
    /// credits. Drawn with IMGUI as a placeholder, like <see cref="DemoEndScreen"/>. It frees the mouse while the
    /// ending is up, so the buttons work. The ending also shows the trophy shelf and gives the host
    /// "Start a new season" (issue #10, NS-1); starting one ends the finale, so the screen closes on every machine.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FinaleEndScreen : MonoBehaviour
    {
        const float k_Width = 560f;
        const float k_Height = 640f;

        bool m_Shown;
        bool m_Dismissed;
        int m_SeasonShown;
        Vector2 m_Scroll;

        void Update()
        {
            var progress = BrailaProgressNetwork.Current;

            // Each season's ending shows again, even if an earlier one was closed with "Stay in the ring".
            var season = progress != null ? progress.CurrentSeason.Number : 0;
            if (season != m_SeasonShown)
            {
                m_SeasonShown = season;
                m_Dismissed = false;
            }

            var show = progress != null && progress.IsReady && progress.IsFinale && progress.Finale.IsOver && !m_Dismissed;
            if (show == m_Shown)
            {
                return;
            }

            m_Shown = show;
            UiMenus.DemoEndOpen = show;
            LoadingScreen.Flash(); // POL-38: the panel fades in and out of black instead of popping
            if (show)
            {
                UiMenus.FreeCursor();
            }
            else
            {
                UiMenus.RelockCursor();
            }
        }

        void OnDisable()
        {
            if (m_Shown)
            {
                m_Shown = false;
                UiMenus.DemoEndOpen = false;
            }
        }

        void OnGUI()
        {
            var progress = BrailaProgressNetwork.Current;
            if (progress == null || !progress.IsReady || !progress.IsFinale)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            if (!m_Shown)
            {
                if (!progress.Finale.IsOver && !UiMenus.AnyOpen)
                {
                    var line = new Rect((UiTheme.Width - 760f) * 0.5f, 8f, 760f, 26f);
                    UiTheme.Shadowed(line, FinaleTexts.Title + ": " + FinaleTexts.Status(progress.Finale), UiTheme.Center);
                }

                return;
            }

            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, (UiTheme.Height - k_Height) * 0.5f, k_Width, k_Height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 20f, area.y + 16f, area.width - 40f, area.height - 32f));
            m_Scroll = GUILayout.BeginScrollView(m_Scroll);

            GUILayout.Label(FinaleTexts.EndTitle, UiTheme.Title);
            GUILayout.Space(6f);
            foreach (var paragraph in FinaleTexts.Epilogue)
            {
                GUILayout.Label(paragraph, UiTheme.Body);
                GUILayout.Space(4f);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Your tour in numbers", UiTheme.Heading);
            var truck = TruckController.Current;
            var wallet = SharedWalletNetwork.Current;
            var finale = progress.Finale;
            GUILayout.Label($"Finale shows: {finale.ShowsPlayed} ({finale.ShowsFailed} failed before the big one)", UiTheme.Body);
            GUILayout.Label($"Total shows: {progress.ShowsPlayed} ({progress.ShowsWon} successful)", UiTheme.Body);
            GUILayout.Label($"Night shifts with sales: {progress.NightsWorked}", UiTheme.Body);
            GUILayout.Label($"Crew level: {progress.Crew.Level} of {CrewLevels.MaxLevel} · Truck level: {(truck != null ? truck.Level : 1)}", UiTheme.Body);
            GUILayout.Label($"Paid to the baron: {progress.Debt.PaidLei} of {progress.Debt.TotalLei} lei", UiTheme.Body);
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Clean money left: {wallet.Balance.Clean} lei · Dirty money: {wallet.Balance.Dirty} lei", UiTheme.Body);
            }

            DrawShelf(progress.CurrentSeason);

            GUILayout.Space(8f);
            GUILayout.Label(FinaleTexts.Credits, UiTheme.Small);
            GUILayout.EndScrollView();

            GUILayout.Space(6f);
            if (progress.IsHost)
            {
                var previous = GUI.enabled;
                GUI.enabled = progress.CanStartNewSeason;
                if (GUILayout.Button(SeasonTexts.StartButton, GUILayout.Height(32f)))
                {
                    progress.TryStartNewSeason();
                }

                GUI.enabled = previous;
            }
            else
            {
                GUILayout.Label(SeasonTexts.WaitingForHost, UiTheme.Small);
            }

            if (GUILayout.Button("Stay in the ring a little longer", GUILayout.Height(32f)))
            {
                m_Dismissed = true;
            }

            if (GUILayout.Button("Quit game", GUILayout.Height(32f)))
            {
                Application.Quit();
            }

            GUILayout.EndArea();
        }

        /// <summary>The season cups and milestone trophies (NS-5), and what a new season keeps (NS-2).</summary>
        static void DrawShelf(Season season)
        {
            GUILayout.Space(6f);
            GUILayout.Label(SeasonTexts.ShelfTitle, UiTheme.Heading);
            GUILayout.Label(SeasonTexts.SeasonName(season.Number) + " finished · " + SeasonTexts.Cups(season.FinishedSeasons), UiTheme.Body);
            for (var i = 0; i < TrophyCase.Count; i++)
            {
                var trophy = (Trophy)i;
                var won = season.Trophies.Has(trophy);
                GUILayout.Label((won ? "[x] " : "[ ] ") + SeasonTexts.Name(trophy) + ": " + SeasonTexts.Description(trophy, season.Tuning),
                    won ? UiTheme.Body : UiTheme.Small);
            }

            GUILayout.Space(4f);
            GUILayout.Label(SeasonTexts.NewSeasonPitch, UiTheme.Small);
            GUILayout.Label(SeasonTexts.KeptLine, UiTheme.Small);
        }
    }
}
