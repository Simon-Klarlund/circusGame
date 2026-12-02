using CircusGame.Coupling;
using CircusGame.Economy;
using CircusGame.Progress;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Gæld og afrejse" page of the phone (#5, #6, #60): the debt to the baron with a pay button, the crew level and
    /// the three requirements for leaving Braila (Q36). The host gets the "Forlad Braila" button when all three are met.
    /// At the bottom the tour (RU-1..RU-4) lists the stops from Braila to Aarhus; only Braila is playable in the demo.
    /// Drawn by <see cref="PhoneMenu"/>; all changes are requests to the host.
    /// </summary>
    public sealed class PhoneProgressPage
    {
        static readonly TourRoute s_Tour = TourRoute.CreateTour();

        string m_Message;
        bool m_ShowTour;

        /// <summary>Starts listening for payment answers while the phone is open.</summary>
        public void Open()
        {
            m_Message = null;
            var progress = BrailaProgressNetwork.Current;
            if (progress != null)
            {
                progress.PaymentAnswered += OnPaymentAnswered;
            }
        }

        public void Close()
        {
            var progress = BrailaProgressNetwork.Current;
            if (progress != null)
            {
                progress.PaymentAnswered -= OnPaymentAnswered;
            }
        }

        void OnPaymentAnswered(DebtPaymentResult result, long amount)
        {
            m_Message = TobaccoDebt.Describe(result, amount);
            if (result == DebtPaymentResult.Paid)
            {
                UiTheme.PlayConfirm();
            }
            else
            {
                UiTheme.PlayError();
            }
        }

        public void Draw()
        {
            var progress = BrailaProgressNetwork.Current;
            if (progress == null || !progress.IsReady)
            {
                GUILayout.Label("Not connected to the host yet.", UiTheme.Body);
                return;
            }

            var debt = progress.Debt;
            var requirement = progress.GetRequirement();

            if (!string.IsNullOrEmpty(m_Message))
            {
                GUILayout.Label(m_Message, UiTheme.Body);
            }

            // A later season (#10, NS-3) says how much harder its audience is.
            var season = progress.CurrentSeason;
            var seasonLine = SeasonTexts.Difficulty(season.Number, season.Difficulty);
            if (!string.IsNullOrEmpty(seasonLine))
            {
                GUILayout.Label(seasonLine, UiTheme.Small);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Debt to the tobacco baron", UiTheme.Heading);
            GUILayout.Label($"Paid: {debt.PaidLei} of {debt.TotalLei} lei · Remaining: {debt.RemainingLei} lei", UiTheme.Body);
            var bar = GUILayoutUtility.GetRect(10f, 14f, GUILayout.ExpandWidth(true));
            bar.width = Mathf.Max(10f, bar.width - 20f); // keep clear of the scrollbar
            // A sliver of fill (1.5 %) so an unpaid debt still reads as a bar, not a black strip.
            UiTheme.Bar(bar, Mathf.Max(debt.PaidFraction, 0.015f), UiTheme.Tobacco);
            if (progress.IsFinale)
            {
                DrawFinale(progress, debt);
                return;
            }

            GUILayout.Label("The rest of the debt is paid in the next cities. The final payment is in Aarhus.", UiTheme.Small);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"First instalment: {debt.InstallmentLei} lei in clean money", UiTheme.Body);
            var previous = GUI.enabled;
            var wallet = SharedWalletNetwork.Current;
            var shortfall = wallet != null && wallet.HasBalance ? debt.ShortfallLei(wallet.Balance.Clean) : 0L;
            GUI.enabled = !debt.FirstPaymentMade && !progress.HasLeft && shortfall == 0;
            if (GUILayout.Button(debt.FirstPaymentMade ? "Paid" : "Pay", GUILayout.Width(80f), GUILayout.Height(32f)))
            {
                progress.RequestPay();
            }

            GUI.enabled = previous;
            GUILayout.EndHorizontal();
            if (!debt.FirstPaymentMade && shortfall > 0)
            {
                GUILayout.Label($"Need {shortfall} more clean lei.", UiTheme.Small);
            }

            GUILayout.Space(10f);
            GUILayout.Label("Leave Braila", UiTheme.Heading);
            var crew = progress.Crew;
            GUILayout.Label($"Crew experience: {crew.Xp} · " + (crew.IsMaxLevel ? "max level" : $"{crew.XpToNextLevel} to next level"), UiTheme.Small);
            GUILayout.Label((requirement.TruckMet ? "[x] " : "[ ] ") + requirement.TruckLine, UiTheme.Body);
            GUILayout.Label((requirement.CrewMet ? "[x] " : "[ ] ") + requirement.CrewLine, UiTheme.Body);
            GUILayout.Label((requirement.PaymentMet ? "[x] " : "[ ] ") + requirement.PaymentLine, UiTheme.Body);
            GUILayout.Label(requirement.SummaryLine, UiTheme.Small);

            if (progress.IsHost)
            {
                previous = GUI.enabled;
                GUI.enabled = requirement.AllMet && !progress.HasLeft;
                if (GUILayout.Button("Leave Braila", GUILayout.Height(36f)))
                {
                    progress.TryLeaveBraila();
                }

                GUI.enabled = previous;
            }
            else if (requirement.AllMet)
            {
                GUILayout.Label("Only the host can leave Braila.", UiTheme.Small);
            }

            DrawTour();
        }

        void DrawTour()
        {
            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("The route", UiTheme.Heading);
            if (GUILayout.Button(m_ShowTour ? "Hide" : "Show", GUILayout.Width(70f), GUILayout.Height(26f)))
            {
                m_ShowTour = !m_ShowTour;
            }

            GUILayout.EndHorizontal();

            var next = s_Tour.Next;
            GUILayout.Label(next != null
                ? $"Next stop: {next.Label}, about {s_Tour.LegKm(s_Tour.CurrentIndex):0} km by road."
                : "You've reached the finale.", UiTheme.Small);
            if (!m_ShowTour)
            {
                return;
            }

            var run = RunDirector.Current;
            var towns = run != null ? run.State?.Towns : null;
            for (var i = 0; i < s_Tour.Count; i++)
            {
                var city = s_Tour.Cities[i];
                var marker = i == s_Tour.CurrentIndex ? "> " : i < s_Tour.CurrentIndex ? "[x] " : "    ";
                var note = i == s_Tour.CurrentIndex ? " (you are here)" : city.InDemo ? string.Empty : " (after the demo)";
                var optional = city.Optional ? ", maybe" : string.Empty;
                // Reputation per town (#104): towns the crew has played in show their stars.
                var stars = towns != null && towns.TryGet(city.Id, out var reputation)
                    ? $" · reputation {reputation:0.0} " + new string('*', ReputationModel.WholeStars(reputation))
                    : string.Empty;
                GUILayout.Label($"{marker}{i + 1}. {city.Label}{note}{optional}{stars} · {city.Npc}: {city.Unlock}", UiTheme.Small);
            }

            GUILayout.Label($"Whole tour: about {s_Tour.TotalKm:0} km. The finale and the last payment to the baron are in Aarhus.", UiTheme.Small);
        }

        /// <summary>The finale (#9, FN-3): the last instalment, which the baron takes after a successful finale show.</summary>
        void DrawFinale(BrailaProgressNetwork progress, TobaccoDebt debt)
        {
            var finale = progress.Finale;
            GUILayout.Space(10f);
            GUILayout.Label(FinaleTexts.Title, UiTheme.Heading);
            GUILayout.Label(FinaleTexts.Intro, UiTheme.Small);
            GUILayout.Label(FinaleTexts.StandInTown, UiTheme.Small);
            GUILayout.Label((finale.ShowWon ? "[x] " : "[ ] ") + "A successful finale show", UiTheme.Body);
            GUILayout.Label(FinaleTexts.Status(finale), UiTheme.Body);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Final payment: {debt.RemainingLei} lei in clean money", UiTheme.Body);
            var previous = GUI.enabled;
            GUI.enabled = finale.ShowWon && !finale.IsOver;
            if (GUILayout.Button(finale.IsOver ? "Paid" : "Pay", GUILayout.Width(80f), GUILayout.Height(32f)))
            {
                progress.RequestPay();
            }

            GUI.enabled = previous;
            GUILayout.EndHorizontal();

            // After the finale the host can start a new season (#10, NS-1), also after closing the ending.
            if (!finale.IsOver)
            {
                return;
            }

            GUILayout.Space(8f);
            GUILayout.Label(SeasonTexts.NewSeasonPitch, UiTheme.Small);
            if (progress.IsHost)
            {
                previous = GUI.enabled;
                GUI.enabled = progress.CanStartNewSeason;
                if (GUILayout.Button(SeasonTexts.StartButton, GUILayout.Height(36f)))
                {
                    progress.TryStartNewSeason();
                }

                GUI.enabled = previous;
            }
            else
            {
                GUILayout.Label(SeasonTexts.WaitingForHost, UiTheme.Small);
            }
        }
    }
}
