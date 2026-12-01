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
                GUILayout.Label("Ingen forbindelse til værten endnu.", UiTheme.Body);
                return;
            }

            var debt = progress.Debt;
            var requirement = progress.GetRequirement();

            if (!string.IsNullOrEmpty(m_Message))
            {
                GUILayout.Label(m_Message, UiTheme.Body);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Gæld til tobaksbaronen", UiTheme.Heading);
            GUILayout.Label($"Betalt: {debt.PaidLei} af {debt.TotalLei} lei · Tilbage: {debt.RemainingLei} lei", UiTheme.Body);
            var bar = GUILayoutUtility.GetRect(10f, 14f, GUILayout.ExpandWidth(true));
            UiTheme.Bar(bar, debt.PaidFraction, UiTheme.Tobacco);
            if (progress.IsFinale)
            {
                DrawFinale(progress, debt);
                return;
            }

            GUILayout.Label("Resten af gælden betales i de næste byer. Sidste betaling er i Aarhus.", UiTheme.Small);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Første afdrag: {debt.InstallmentLei} lei i rene penge", UiTheme.Body);
            var previous = GUI.enabled;
            GUI.enabled = !debt.FirstPaymentMade && !progress.HasLeft;
            if (GUILayout.Button(debt.FirstPaymentMade ? "Betalt" : "Betal", GUILayout.Width(80f), GUILayout.Height(32f)))
            {
                progress.RequestPay();
            }

            GUI.enabled = previous;
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.Label("Forlad Braila", UiTheme.Heading);
            var crew = progress.Crew;
            GUILayout.Label($"Crew-erfaring: {crew.Xp} · " + (crew.IsMaxLevel ? "højeste niveau" : $"{crew.XpToNextLevel} til næste niveau"), UiTheme.Small);
            GUILayout.Label((requirement.TruckMet ? "[x] " : "[ ] ") + requirement.TruckLine, UiTheme.Body);
            GUILayout.Label((requirement.CrewMet ? "[x] " : "[ ] ") + requirement.CrewLine, UiTheme.Body);
            GUILayout.Label((requirement.PaymentMet ? "[x] " : "[ ] ") + requirement.PaymentLine, UiTheme.Body);
            GUILayout.Label(requirement.SummaryLine, UiTheme.Small);

            if (progress.IsHost)
            {
                previous = GUI.enabled;
                GUI.enabled = requirement.AllMet && !progress.HasLeft;
                if (GUILayout.Button("Forlad Braila", GUILayout.Height(36f)))
                {
                    progress.TryLeaveBraila();
                }

                GUI.enabled = previous;
            }
            else if (requirement.AllMet)
            {
                GUILayout.Label("Kun værten kan forlade Braila.", UiTheme.Small);
            }

            DrawTour();
        }

        void DrawTour()
        {
            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Ruten", UiTheme.Heading);
            if (GUILayout.Button(m_ShowTour ? "Skjul" : "Vis", GUILayout.Width(70f), GUILayout.Height(26f)))
            {
                m_ShowTour = !m_ShowTour;
            }

            GUILayout.EndHorizontal();

            var next = s_Tour.Next;
            GUILayout.Label(next != null
                ? $"Næste stop: {next.Label}, cirka {s_Tour.LegKm(s_Tour.CurrentIndex):0} km ad vejen."
                : "I er nået til finalen.", UiTheme.Small);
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
                var note = i == s_Tour.CurrentIndex ? " (her er I)" : city.InDemo ? string.Empty : " (efter demoen)";
                var optional = city.Optional ? ", måske" : string.Empty;
                // Reputation per town (#104): towns the crew has played in show their stars.
                var stars = towns != null && towns.TryGet(city.Id, out var reputation)
                    ? $" · reputation {reputation:0.0} " + new string('*', ReputationModel.WholeStars(reputation))
                    : string.Empty;
                GUILayout.Label($"{marker}{i + 1}. {city.Label}{note}{optional}{stars} · {city.Npc}: {city.Unlock}", UiTheme.Small);
            }

            GUILayout.Label($"Hele turen: cirka {s_Tour.TotalKm:0} km. Finalen og sidste betaling til baronen er i Aarhus.", UiTheme.Small);
        }

        /// <summary>The finale (#9, FN-3): the last instalment, which the baron takes after a successful finale show.</summary>
        void DrawFinale(BrailaProgressNetwork progress, TobaccoDebt debt)
        {
            var finale = progress.Finale;
            GUILayout.Space(10f);
            GUILayout.Label(FinaleTexts.Title, UiTheme.Heading);
            GUILayout.Label(FinaleTexts.Intro, UiTheme.Small);
            GUILayout.Label(FinaleTexts.StandInTown, UiTheme.Small);
            GUILayout.Label((finale.ShowWon ? "[x] " : "[ ] ") + "Et vellykket finaleshow", UiTheme.Body);
            GUILayout.Label(FinaleTexts.Status(finale), UiTheme.Body);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Sidste betaling: {debt.RemainingLei} lei i rene penge", UiTheme.Body);
            var previous = GUI.enabled;
            GUI.enabled = finale.ShowWon && !finale.IsOver;
            if (GUILayout.Button(finale.IsOver ? "Betalt" : "Betal", GUILayout.Width(80f), GUILayout.Height(32f)))
            {
                progress.RequestPay();
            }

            GUI.enabled = previous;
            GUILayout.EndHorizontal();
        }
    }
}
