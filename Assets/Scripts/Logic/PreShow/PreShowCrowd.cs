using System;

namespace CircusGame.PreShow
{
    /// <summary>
    /// The audience gathering before the show (SH-1, SH-2, SH-4): people walk up to the booth, wait in a line and are
    /// let in. Posters bring more people, a barker pulls them into the line, a ticket seller lets them in faster,
    /// and the kiosk and helper earn a little extra. When enough are inside, "Start the show" opens. Plain C#; the
    /// host runs it and sends the numbers.
    /// </summary>
    public sealed class PreShowCrowd
    {
        readonly PreShowTuning m_Tuning;
        float m_ArrivalProgress;
        float m_AdmitTimer;
        float m_SellerLeft;
        float m_ShoutLeft;
        float m_SnackLeft;
        float m_PrepLeft;
        float m_CareHype;

        public PreShowCrowd() : this(PreShowTuning.Default)
        {
        }

        public PreShowCrowd(PreShowTuning tuning)
        {
            m_Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public PreShowTuning Tuning => m_Tuning;

        /// <summary>People waiting at the booth.</summary>
        public int Queue { get; private set; }

        /// <summary>
        /// Everyone who has left the front of the line so far (let in, or scared off). Only the host counts it; it makes
        /// each person in the line a lasting number, see <see cref="SerialAt"/>.
        /// </summary>
        public int LeftTheLine { get; private set; }

        /// <summary>People in their seats.</summary>
        public int Inside { get; private set; }

        /// <summary>Snacks sold so far.</summary>
        public int SnacksSold { get; private set; }

        /// <summary>How many beard-care steps (comb, powder, dye) the helper has done; also the index of the next tool.</summary>
        public int Prep { get; private set; }

        /// <summary>Customers who noticed short change so far.</summary>
        public int NoticedCheats { get; private set; }

        /// <summary>Start hype the helper has earned so far.</summary>
        public float CareHype => m_CareHype;

        /// <summary>The note the person at the front of the line pays with, or 0 when nobody waits. Same on every machine.</summary>
        public int FrontNote => Queue > 0 && m_Tuning.BankNotes.Length > 0 ? m_Tuning.BankNotes[LeftTheLine % m_Tuning.BankNotes.Length] : 0;

        /// <summary>True when the tent is full.</summary>
        public bool IsFull => Inside >= m_Tuning.Capacity;

        /// <summary>True when enough people are inside for the show to start.</summary>
        public bool ReadyToStart => Inside >= m_Tuning.MinInsideToStart;

        /// <summary>Start hype from the helper, less what noticed cheating at the booth cost (SH-2d, SH-2e). Can be negative.</summary>
        public float StartHypeBonus => m_CareHype - Math.Min(m_Tuning.MaxCheatHypePenalty, NoticedCheats * m_Tuning.NoticedHypePenalty);

        /// <summary>Starts over (a new game, or after the first show).</summary>
        public void Reset()
        {
            Queue = 0;
            LeftTheLine = 0;
            Inside = 0;
            SnacksSold = 0;
            Prep = 0;
            NoticedCheats = 0;
            m_CareHype = 0f;
            m_ArrivalProgress = 0f;
            m_AdmitTimer = 0f;
            m_SellerLeft = 0f;
            m_ShoutLeft = 0f;
            m_SnackLeft = 0f;
            m_PrepLeft = 0f;
        }

        /// <summary>Restores what the host sent.</summary>
        public void SetState(int queue, int inside, int snacksSold, int prep, int careTenths = 0, int noticedCheats = 0, int leftTheLine = 0)
        {
            m_CareHype = Math.Max(0, careTenths) / 10f;
            NoticedCheats = Math.Max(0, noticedCheats);
            LeftTheLine = Math.Max(0, leftTheLine);
            Queue = Math.Max(0, queue);
            Inside = Math.Max(0, inside);
            SnacksSold = Math.Max(0, snacksSold);
            Prep = Math.Max(0, prep);
        }

        /// <summary>People walking up per minute, from the posters in town.</summary>
        public float ArrivalsPerMinute(int postersHung) =>
            m_Tuning.BaseArrivalsPerMinute + m_Tuning.ArrivalsPerPoster * Math.Max(0, postersHung);

        /// <summary>
        /// Moves time on. New people join the line, and when nobody works the booth the line is let in slowly. Returns
        /// true when the numbers changed.
        /// </summary>
        public bool Tick(float deltaSeconds, int postersHung, bool boothAttended)
        {
            if (deltaSeconds <= 0f)
            {
                return false;
            }

            m_SellerLeft = Math.Max(0f, m_SellerLeft - deltaSeconds);
            m_ShoutLeft = Math.Max(0f, m_ShoutLeft - deltaSeconds);
            m_SnackLeft = Math.Max(0f, m_SnackLeft - deltaSeconds);
            m_PrepLeft = Math.Max(0f, m_PrepLeft - deltaSeconds);

            var changed = false;
            m_ArrivalProgress += ArrivalsPerMinute(postersHung) / 60f * deltaSeconds;
            while (m_ArrivalProgress >= 1f)
            {
                m_ArrivalProgress -= 1f;
                if (Queue < m_Tuning.MaxQueue && Inside + Queue < m_Tuning.Capacity)
                {
                    Queue++;
                    changed = true;
                }
            }

            if (!boothAttended && Queue > 0 && !IsFull)
            {
                m_AdmitTimer += deltaSeconds;
                if (m_AdmitTimer >= m_Tuning.UnattendedAdmitSeconds)
                {
                    m_AdmitTimer = 0f;
                    Queue--;
                    LeftTheLine++;
                    Inside++;
                    changed = true;
                }
            }
            else if (Queue == 0 || boothAttended)
            {
                m_AdmitTimer = 0f;
            }

            return changed;
        }

        /// <summary>The ticket seller lets the next person in. False when nobody waits, the tent is full or the seller is too quick.</summary>
        public bool TryAdmit()
        {
            if (Queue <= 0 || IsFull || m_SellerLeft > 0f)
            {
                return false;
            }

            Queue--;
            LeftTheLine++;
            Inside++;
            m_SellerLeft = m_Tuning.SellerAdmitSeconds;
            return true;
        }

        /// <summary>
        /// A number for the person standing at <paramref name="slot"/> (0 = front) that stays theirs while the line moves,
        /// so a robbed person stays robbed. Only meaningful on the host.
        /// </summary>
        public int SerialAt(int slot) => LeftTheLine + slot;

        /// <summary>A noticed thief scares the people at the front of the line off. Returns how many left.</summary>
        public int Scare() => Scare(m_Tuning.ScareLeaves);

        int Scare(int count)
        {
            var leaving = Math.Min(Queue, count);
            Queue -= leaving;
            LeftTheLine += leaving;
            return leaving;
        }

        /// <summary>The barker shouts and pulls people into the line, more for a better hit. False while the voice is tired or the line is full.</summary>
        public bool TryShout(ShoutHit hit)
        {
            if (m_ShoutLeft > 0f || Queue >= m_Tuning.MaxQueue || Inside + Queue >= m_Tuning.Capacity)
            {
                return false;
            }

            Queue = Math.Min(Math.Min(m_Tuning.MaxQueue, m_Tuning.Capacity - Inside), Queue + (hit == ShoutHit.Perfect ? m_Tuning.ShoutPerfectPullsIn : hit == ShoutHit.Ok ? m_Tuning.ShoutPullsIn : m_Tuning.ShoutMissPullsIn));
            m_ShoutLeft = hit == ShoutHit.Miss ? m_Tuning.ShoutMissCooldownSeconds : m_Tuning.ShoutCooldownSeconds;
            return true;
        }

        /// <summary>The kiosk sells a snack to somebody in the line or inside. Returns the lei earned, or 0.</summary>
        public int TrySellSnack()
        {
            if (m_SnackLeft > 0f || SnacksSold >= m_Tuning.MaxSnackSales || Queue + Inside <= SnacksSold)
            {
                return 0;
            }

            SnacksSold++;
            m_SnackLeft = m_Tuning.SnackCooldownSeconds;
            return m_Tuning.SnackLei;
        }

        /// <summary>
        /// The seller counts out <paramref name="given"/> lei of change for the front customer (SH-2d). The host works out what was
        /// due itself, so the claim only picks how much to hand over. Short change that is small enough goes unnoticed and
        /// is the seller's clean profit; too much is noticed: the customer leaves without a ticket, costs start hype and
        /// every few of them make others leave too.
        /// </summary>
        public bool TryMakeChange(int given, out ChangeResult result)
        {
            result = default;
            if (Queue <= 0 || IsFull || m_SellerLeft > 0f)
            {
                return false;
            }

            result = ChangeMaking.Judge(FrontNote, given, m_Tuning);
            Queue--;
            LeftTheLine++;
            m_SellerLeft = m_Tuning.SellerAdmitSeconds;
            if (!result.Noticed)
            {
                Inside++;
                return true;
            }

            NoticedCheats++;
            if (m_Tuning.NoticedForWalkout > 0 && NoticedCheats % m_Tuning.NoticedForWalkout == 0)
            {
                result.WalkedOut = Scare(m_Tuning.WalkoutLeaves);
            }

            return true;
        }

        /// <summary>
        /// The helper uses <paramref name="tool"/> (0 comb, 1 powder, 2 dye) with the judged timing (SH-2e). Only the next tool in
        /// order works; a wrong one does nothing. False when wrong, done or too quick.
        /// </summary>
        public bool TryCare(int tool, ShoutHit hit)
        {
            if (m_PrepLeft > 0f || Prep >= BeardCare.StepCount || tool != Prep)
            {
                return false;
            }

            Prep++;
            m_CareHype += hit == ShoutHit.Perfect ? m_Tuning.CarePerfectHype : hit == ShoutHit.Ok ? m_Tuning.CareOkHype : m_Tuning.CareMissHype;
            m_PrepLeft = m_Tuning.PrepCooldownSeconds;
            return true;
        }
    }
}
