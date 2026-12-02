using CircusGame.Coupling;
using CircusGame.Economy;
using CircusGame.Lot;
using CircusGame.PreShow;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Marketing" page of the phone (#85): book a one-day promotion with clean money that fills more of the tent at the
    /// next show. Shows what the next show would draw with and without it. Drawn by <see cref="PhoneMenu"/>; booking is a
    /// request to the host (<see cref="MarketingNetwork"/>). "Plakater i byen" stays in the shop.
    /// </summary>
    public sealed class PhoneMarketingPage
    {
        string m_Message;

        /// <summary>Starts listening for booking answers while the phone is open.</summary>
        public void Open()
        {
            m_Message = null;
            var marketing = MarketingNetwork.Current;
            if (marketing != null)
            {
                marketing.BookingAnswered += OnBookingAnswered;
            }
        }

        public void Close()
        {
            var marketing = MarketingNetwork.Current;
            if (marketing != null)
            {
                marketing.BookingAnswered -= OnBookingAnswered;
            }
        }

        void OnBookingAnswered(MarketingResult result, string promotionId, int targetDay)
        {
            var marketing = MarketingNetwork.Current;
            Promotion promotion = null;
            marketing?.Catalog.TryGet(promotionId, out promotion);
            var run = RunDirector.Current;
            m_Message = MarketingCampaign.Describe(result, promotion, targetDay, run != null ? run.State.DayNumber : 0);
            if (result == MarketingResult.Booked)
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
            var marketing = MarketingNetwork.Current;
            var run = RunDirector.Current;
            if (marketing == null || !marketing.IsReady || run == null || !run.IsReady)
            {
                GUILayout.Label("Not connected to the host yet.", UiTheme.Body);
                return;
            }

            GUILayout.Label("Advertising only takes clean money and covers one show. It fills more seats in the tent, but doesn't change your reputation.", UiTheme.Small);
            if (!string.IsNullOrEmpty(m_Message))
            {
                GUILayout.Label(m_Message, UiTheme.Body);
            }

            DrawForecast(marketing, run);

            var campaign = marketing.Campaign;
            if (campaign.HasBooking)
            {
                var booked = campaign.Booked;
                var when = campaign.TargetDay <= run.State.DayNumber ? "today's show" : "tomorrow's show";
                GUILayout.Label($"Booked: {booked.Name} for {when}.", UiTheme.Heading);
            }

            GUILayout.Space(6f);
            foreach (var promotion in marketing.Catalog.Items)
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                GUILayout.Label($"{promotion.Name} · {promotion.PriceLei} lei", UiTheme.Body);
                GUILayout.Label(promotion.Description, UiTheme.Small);
                GUILayout.EndVertical();

                var check = marketing.Check(promotion.Id);
                var previous = GUI.enabled;
                GUI.enabled = check == MarketingResult.Booked;
                var label = check == MarketingResult.AlreadyBooked ? "Booked" : "Book";
                if (UiTheme.Button(label, GUILayout.Width(72f), GUILayout.Height(32f)))
                {
                    marketing.RequestBook(promotion.Id);
                }

                GUI.enabled = previous;
                GUILayout.EndHorizontal();
            }
        }

        static void DrawForecast(MarketingNetwork marketing, RunDirector run)
        {
            var shop = PhoneShopNetwork.Current;
            var benches = shop != null ? shop.Items.Count(ShopCatalog.ExtraBenchId) : 0;
            var posters = shop != null && shop.Items.Owns(ShopCatalog.PostersId);
            var tuning = RunDirector.Tuning;
            var reputation = run.State.ReputationModel.ForNextShow(posters);
            var seats = TicketSales.Seats(benches, tuning);
            // Same rule as the real show (RunDirector): the pre-show crowd is the audience while it gathers (#351, #394).
            var preShow = PreShowNetwork.Current;
            var admitted = preShow != null && preShow.IsActive && !preShow.IsFinished ? preShow.Crowd.Inside : -1;
            var difficulty = run.State.Difficulty;
            var lot = LotSetupNetwork.Current;
            var postersBonus = lot != null ? lot.Posters.FillBonus : 0.0; // the crew's posters in town count in the real show too
            var plain = TicketSales.ShowAudience(seats, admitted, reputation, postersBonus, difficulty, tuning);
            var target = marketing.Campaign.HasBooking ? marketing.Campaign.TargetDay : marketing.TargetDayNow();
            var bonus = marketing.Campaign.FillBonusFor(target) + postersBonus;
            var promoted = TicketSales.ShowAudience(seats, admitted, reputation, bonus, difficulty, tuning);

            GUILayout.Space(4f);
            GUILayout.Label("Next show", UiTheme.Heading);
            var played = run.State.ReputationModel.RecentStars.Count > 0;
            GUILayout.Label($"{(played ? $"Reputation: {reputation:0.0} stars" : "No shows yet")} · {seats} seats", UiTheme.Body);
            if (admitted >= 0)
            {
                GUILayout.Label($"{admitted} people are already inside the tent.", UiTheme.Small);
            }

            GUILayout.Label(promoted > plain
                ? $"Expected audience: {plain}, or {promoted} with advertising."
                : $"Expected audience: {plain}.", UiTheme.Body);
        }
    }
}
