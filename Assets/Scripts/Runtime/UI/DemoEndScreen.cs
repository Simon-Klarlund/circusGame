using CircusGame.Economy;
using CircusGame.Progress;
using CircusGame.Vehicles;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The end of the demo (#6): once the host has left Braila, every player sees a thank-you screen with the crew's
    /// stats. Drawn with IMGUI as a placeholder. It frees the mouse while it is up, so the buttons work.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DemoEndScreen : MonoBehaviour
    {
        const float k_Width = 520f;
        const float k_Height = 460f;

        static readonly TourRoute s_Tour = TourRoute.CreateTour();

        bool m_Shown;
        bool m_Dismissed;

        void Update()
        {
            var progress = BrailaProgressNetwork.Current;
            var show = progress != null && progress.IsReady && progress.HasLeft && !m_Dismissed;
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
            if (!m_Shown || progress == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, (UiTheme.Height - k_Height) * 0.5f, k_Width, k_Height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 20f, area.y + 16f, area.width - 40f, area.height - 32f));

            GUILayout.Label("Tak for at spille demoen!", UiTheme.Title);
            GUILayout.Space(6f);
            var next = s_Tour.Next;
            GUILayout.Label($"Crewet forlod Braila og kørte mod {next?.Name ?? "Aarhus"}. Ti byer mere og finalen i Aarhus venter, og baronen venter stadig på resten af gælden.", UiTheme.Body);
            GUILayout.Space(10f);
            GUILayout.Label("Jeres Braila i tal", UiTheme.Heading);

            var truck = TruckController.Current;
            var wallet = SharedWalletNetwork.Current;
            GUILayout.Label($"Dage i Braila: {progress.DaysSpent}", UiTheme.Body);
            GUILayout.Label($"Shows: {progress.ShowsPlayed} (heraf {progress.ShowsWon} vellykkede)", UiTheme.Body);
            GUILayout.Label($"Natskift med salg: {progress.NightsWorked}", UiTheme.Body);
            GUILayout.Label($"Crew-niveau: {progress.Crew.Level} af {CrewLevels.MaxLevel}", UiTheme.Body);
            GUILayout.Label($"Lastbil-niveau: {(truck != null ? truck.Level : 1)}", UiTheme.Body);
            GUILayout.Label($"Betalt til baronen: {progress.Debt.PaidLei} af {progress.Debt.TotalLei} lei", UiTheme.Body);
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Rene penge tilbage: {wallet.Balance.Clean} lei · Sorte penge: {wallet.Balance.Dirty} lei", UiTheme.Body);
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Bliv i Braila lidt endnu", GUILayout.Height(32f)))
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
