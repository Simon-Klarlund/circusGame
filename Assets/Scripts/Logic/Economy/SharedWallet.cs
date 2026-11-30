using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// The rules of the crew's one shared wallet (issue #82): one pot of dirty money and one of clean money, shared by
    /// every player. Plain C# with no Netcode, so it can be unit tested. In a session only the server owns an instance
    /// (see <see cref="SharedWalletNetwork"/>); clients only ever see the replicated <see cref="WalletBalance"/>.
    /// Which pot pays for what, and what laundering costs, is decided by the systems that call this class.
    /// </summary>
    public sealed class SharedWallet
    {
        long m_Dirty;
        long m_Clean;

        /// <summary>The crew arrives in Braila broke, so a new wallet starts empty unless told otherwise.</summary>
        public SharedWallet()
            : this(WalletBalance.Empty)
        {
        }

        public SharedWallet(WalletBalance start)
        {
            m_Dirty = start.Dirty;
            m_Clean = start.Clean;
        }

        public WalletBalance Balance => new WalletBalance(m_Dirty, m_Clean);

        public long Dirty => m_Dirty;

        public long Clean => m_Clean;

        /// <summary>Raised after every change that actually moved money, with the new balance.</summary>
        public event Action<WalletBalance> Changed;

        /// <summary>Adds dirty money, for example from selling cigarettes at night.</summary>
        public void AddDirty(long amount)
        {
            CheckAmount(amount);
            if (amount == 0)
            {
                return;
            }

            m_Dirty = checked(m_Dirty + amount);
            RaiseChanged();
        }

        /// <summary>Adds clean money, for example legal income from the show.</summary>
        public void AddClean(long amount)
        {
            CheckAmount(amount);
            if (amount == 0)
            {
                return;
            }

            m_Clean = checked(m_Clean + amount);
            RaiseChanged();
        }

        public bool CanSpendDirty(long amount) => amount >= 0 && amount <= m_Dirty;

        public bool CanSpendClean(long amount) => amount >= 0 && amount <= m_Clean;

        /// <summary>Takes dirty money out. Returns false and changes nothing if there isn't enough.</summary>
        public bool TrySpendDirty(long amount)
        {
            CheckAmount(amount);
            if (amount > m_Dirty)
            {
                return false;
            }

            if (amount > 0)
            {
                m_Dirty -= amount;
                RaiseChanged();
            }

            return true;
        }

        /// <summary>Takes clean money out. Returns false and changes nothing if there isn't enough.</summary>
        public bool TrySpendClean(long amount)
        {
            CheckAmount(amount);
            if (amount > m_Clean)
            {
                return false;
            }

            if (amount > 0)
            {
                m_Clean -= amount;
                RaiseChanged();
            }

            return true;
        }

        /// <summary>
        /// Launders dirty money into clean money, lei for lei, as one change. Returns false and changes nothing if
        /// there isn't that much dirty money. A fee or a cap on laundering isn't decided yet; callers can apply one
        /// with <see cref="TrySpendClean"/> afterwards.
        /// </summary>
        public bool TryLaunder(long amount)
        {
            CheckAmount(amount);
            if (amount > m_Dirty)
            {
                return false;
            }

            if (amount > 0)
            {
                var clean = checked(m_Clean + amount);
                m_Dirty -= amount;
                m_Clean = clean;
                RaiseChanged();
            }

            return true;
        }

        static void CheckAmount(long amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Beløbet kan ikke være negativt.");
            }
        }

        void RaiseChanged() => Changed?.Invoke(Balance);
    }
}
