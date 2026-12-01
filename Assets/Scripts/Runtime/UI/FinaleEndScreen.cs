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
    /// ending is up, so the buttons work.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FinaleEndScreen : MonoBehaviour
    {
        const float k_Width = 560f;
        const float k_Height = 560f;

        bool m_Shown;
        bool m_Dismissed;

        void Update()
        {
            var progress = BrailaProgressNetwork.Current;
            var show = progress != null && progress.IsReady && progress.IsFinale && progress.Finale.IsOver && !m_Dismissed;
            if (show == m_Shown)
            {
                return;
            }

            m_Shown = show;
            UiMenus.DemoEndOpen = show;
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

            GUILayout.Label(FinaleTexts.EndTitle, UiTheme.Title);
            GUILayout.Space(6f);
            foreach (var paragraph in FinaleTexts.Epilogue)
            {
                GUILayout.Label(paragraph, UiTheme.Body);
                GUILayout.Space(4f);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Jeres tour i tal", UiTheme.Heading);
            var truck = TruckController.Current;
            var wallet = SharedWalletNetwork.Current;
            var finale = progress.Finale;
            GUILayout.Label($"Finaleshows: {finale.ShowsPlayed} (heraf {finale.ShowsFailed} mislykkede før det store)", UiTheme.Body);
            GUILayout.Label($"Shows i alt: {progress.ShowsPlayed} (heraf {progress.ShowsWon} vellykkede)", UiTheme.Body);
            GUILayout.Label($"Natskift med salg: {progress.NightsWorked}", UiTheme.Body);
            GUILayout.Label($"Crew-niveau: {progress.Crew.Level} af {CrewLevels.MaxLevel} · Lastbil-niveau: {(truck != null ? truck.Level : 1)}", UiTheme.Body);
            GUILayout.Label($"Betalt til baronen: {progress.Debt.PaidLei} af {progress.Debt.TotalLei} lei", UiTheme.Body);
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Rene penge tilbage: {wallet.Balance.Clean} lei · Sorte penge: {wallet.Balance.Dirty} lei", UiTheme.Body);
            }

            GUILayout.Space(8f);
            GUILayout.Label(FinaleTexts.Credits, UiTheme.Small);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Bliv i manegen lidt endnu", GUILayout.Height(32f)))
            {
                m_Dismissed = true;
            }

            if (GUILayout.Button("Afslut spillet", GUILayout.Height(32f)))
            {
                Application.Quit();
            }

            GUILayout.EndArea();
        }
    }
}
