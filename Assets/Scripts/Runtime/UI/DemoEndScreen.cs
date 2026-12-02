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
            if (!m_Shown || progress == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, (UiTheme.Height - k_Height) * 0.5f, k_Width, k_Height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 20f, area.y + 16f, area.width - 40f, area.height - 32f));

            GUILayout.Label("Thanks for playing the demo!", UiTheme.Title);
            GUILayout.Space(6f);
            var next = s_Tour.Next;
            GUILayout.Label($"The crew left Braila and drove for {next?.Name ?? "Aarhus"}. Ten more cities and the finale in Aarhus await, and the baron is still waiting for the rest of the debt.", UiTheme.Body);
            GUILayout.Space(10f);
            GUILayout.Label("Your Braila in numbers", UiTheme.Heading);

            var truck = TruckController.Current;
            var wallet = SharedWalletNetwork.Current;
            GUILayout.Label($"Days in Braila: {progress.DaysSpent}", UiTheme.Body);
            GUILayout.Label($"Shows: {progress.ShowsPlayed} ({progress.ShowsWon} successful)", UiTheme.Body);
            GUILayout.Label($"Night shifts with sales: {progress.NightsWorked}", UiTheme.Body);
            GUILayout.Label($"Crew level: {progress.Crew.Level} of {CrewLevels.MaxLevel}", UiTheme.Body);
            GUILayout.Label($"Truck level: {(truck != null ? truck.Level : 1)}", UiTheme.Body);
            GUILayout.Label($"Paid to the baron: {progress.Debt.PaidLei} of {progress.Debt.TotalLei} lei", UiTheme.Body);
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Clean money left: {wallet.Balance.Clean} lei · Dirty money: {wallet.Balance.Dirty} lei", UiTheme.Body);
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Stay in Braila a little longer", GUILayout.Height(32f)))
            {
                m_Dismissed = true;
            }

            if (GUILayout.Button("Quit game", GUILayout.Height(32f)))
            {
                Application.Quit();
            }

            GUILayout.EndArea();
        }
    }
}
