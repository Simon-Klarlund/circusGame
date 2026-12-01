using CircusGame.Coupling;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Show;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Progress
{
    /// <summary>
    /// New seasons after the finale (issue #10, NS-1 to NS-7). Paying the baron off finishes the season
    /// (<see cref="Season.Finish"/>: a cup and any new trophies, saved in the host's PlayerPrefs). The host can then
    /// start the next season: the debt, the money, the crew level and the run start over in Braila with a harder
    /// audience, and everything <see cref="Season.Keeps"/> stays. The season and the shelf travel at the end of the
    /// progress state message.
    /// </summary>
    public sealed partial class BrailaProgressNetwork
    {
        const string k_ShelfFinishedKey = "season.finished";
        const string k_ShelfShowsKey = "season.showsWon";
        const string k_ShelfTrophiesKey = "season.trophies";

        readonly Season m_Season = new Season();

        /// <summary>The season and the trophy shelf. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public Season CurrentSeason => m_Season;

        /// <summary>True on the host once the finale is paid off: the "Start a new season" button works.</summary>
        public bool CanStartNewSeason => IsReady && IsHost && IsFinale && m_Finale.IsOver && m_Season.IsFinished &&
            m_Season.Number < Season.MaxSeason;

        /// <summary>
        /// Host only: starts the next season (NS-2). Returns false unless the finale is paid off. The day/night clock
        /// goes back to day 1 and the run starts over through <see cref="RunDirector.ServerStartNewSeason"/>.
        /// </summary>
        public bool TryStartNewSeason()
        {
            if (!CanStartNewSeason || !m_Season.TryStartNext())
            {
                return false;
            }

            // The crew arrives broke again (NS-2): both kinds of money go.
            var walletNetwork = SharedWalletNetwork.Current;
            var wallet = walletNetwork != null ? walletNetwork.Wallet : null;
            if (wallet != null)
            {
                if (wallet.Dirty > 0)
                {
                    wallet.TrySpendDirty(wallet.Dirty);
                }

                if (wallet.Clean > 0)
                {
                    wallet.TrySpendClean(wallet.Clean);
                }
            }

            // Until the tour has more towns, a new season plays Braila again with the whole debt (NS-7).
            m_Debt.SetPaid(0);
            m_Crew.SetXp(0);
            m_Finale.Reset();
            IsFinale = false;
            HasLeft = false;
            ShowsPlayed = 0;
            ShowsWon = 0;
            NightsWorked = 0;
            DaysSpent = 0;
            m_LastSeenResults = ShowDirector.LastResults;
            m_WasNight = false;
            m_SoldThisNight = false;
            m_HasLastDirty = false;

            var cycle = DayNightCycle.Current;
            if (cycle != null)
            {
                cycle.RestartDayOne();
            }

            var run = RunDirector.Current;
            if (run != null)
            {
                run.ServerStartNewSeason(m_Season.Difficulty);
            }

            Debug.Log($"[Season] Season {m_Season.Number} started. Harder audience: fill -{m_Season.Difficulty.FillDrop:P0}, " +
                $"start hype -{m_Season.Difficulty.StartHypeDrop}, idle x{1f + m_Season.Difficulty.ExtraIdle}.");
            BroadcastState();
            return true;
        }

        /// <summary>Server: a new session starts in season 1 with the host's saved shelf (NS-6).</summary>
        void ServerStartSeasonSession()
        {
            m_Season.LoadShelf(PlayerPrefs.GetInt(k_ShelfFinishedKey, 0), PlayerPrefs.GetInt(k_ShelfShowsKey, 0),
                unchecked((uint)PlayerPrefs.GetInt(k_ShelfTrophiesKey, 0)));
            m_Season.StartSession();
        }

        /// <summary>Server: the finale is paid off. Hands out the cup and trophies and saves the shelf (NS-5, NS-6).</summary>
        void ServerFinishSeason()
        {
            var earned = m_Season.Finish(ShowsWon, m_Finale.ShowsFailed);
            PlayerPrefs.SetInt(k_ShelfFinishedKey, m_Season.FinishedSeasons);
            PlayerPrefs.SetInt(k_ShelfShowsKey, m_Season.CareerShowsWon);
            PlayerPrefs.SetInt(k_ShelfTrophiesKey, unchecked((int)m_Season.Trophies.Mask));
            PlayerPrefs.Save();
            foreach (var trophy in earned)
            {
                Debug.Log("[Season] " + SeasonTexts.NewTrophy(trophy));
            }
        }

        /// <summary>Appended to the state message (append-only): season, finished flag, cups, career shows, trophy mask.</summary>
        void WriteSeason(FastBufferWriter writer)
        {
            writer.WriteValueSafe(m_Season.Number);
            writer.WriteValueSafe(m_Season.IsFinished);
            writer.WriteValueSafe(m_Season.FinishedSeasons);
            writer.WriteValueSafe(m_Season.CareerShowsWon);
            writer.WriteValueSafe(m_Season.Trophies.Mask);
        }

        void ReadSeason(FastBufferReader reader)
        {
            reader.ReadValueSafe(out int number);
            reader.ReadValueSafe(out bool isFinished);
            reader.ReadValueSafe(out int finishedSeasons);
            reader.ReadValueSafe(out int careerShowsWon);
            reader.ReadValueSafe(out uint trophyMask);
            m_Season.SetState(number, isFinished, finishedSeasons, careerShowsWon, trophyMask);
        }
    }
}
