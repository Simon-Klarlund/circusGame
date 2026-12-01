using CircusGame.Economy;
using CircusGame.Progress;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Gæld og afrejse" page of the phone (#5, #6, #60): the debt to the baron with a pay button, the crew level and
    /// the three requirements for leaving Braila (Q36). The host gets the "Forlad Braila" button when all three are met.
    /// Drawn by <see cref="PhoneMenu"/>; all changes are requests to the host.
    /// </summary>
    public sealed class PhoneProgressPage
    {
        string m_Message;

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
