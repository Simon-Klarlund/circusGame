using System;

namespace CircusGame.Night
{
    /// <summary>
    /// One go at the rolling minigame (#30), as plain C# so it can be tested: lay a paper, hold to sprinkle blend on,
    /// roll by moving the mouse up and down at a calm pace, then lick and close. Rolling too fast tears the paper;
    /// too much blend can't be closed. The client runs it and sends <see cref="Amount"/>, <see cref="Tempo"/> and
    /// <see cref="Failure"/> to the host, which decides the cigarette. Numbers are guesses to tune.
    /// </summary>
    public sealed class RollingSession
    {
        /// <summary>Sprinkled amount per second while holding (amount goes from 0 to 1).</summary>
        public const float SprinkleRate = 0.5f;

        /// <summary>Rolling speeds are in screen heights per second of vertical mouse movement.</summary>
        public const float CalmSpeedMin = 0.6f;
        public const float TearSpeed = 3f;

        /// <summary>Seconds at tearing speed before the paper tears.</summary>
        public const float TearAfter = 0.25f;

        /// <summary>Distance of rolling (screen heights) needed to finish.</summary>
        public const float RollDistance = 6f;

        float m_RollTime;
        float m_CalmTime;
        float m_TearTime;

        public RollingStep Step { get; private set; } = RollingStep.Paper;

        /// <summary>0 to 1: how much blend is on the paper.</summary>
        public float Amount { get; private set; }

        /// <summary>0 to 1: how far the rolling has come.</summary>
        public float RollProgress { get; private set; }

        /// <summary>0 to 1: share of the rolling time spent at a calm pace.</summary>
        public float Tempo => m_RollTime > 0f ? m_CalmTime / m_RollTime : 0f;

        public RollFailure Failure { get; private set; }

        public bool IsDone => Step == RollingStep.Done;

        /// <summary>Step 1: lay the paper on the table.</summary>
        public void LayPaper()
        {
            if (Step == RollingStep.Paper)
            {
                Step = RollingStep.Sprinkle;
            }
        }

        /// <summary>Step 2: call every frame with whether the sprinkle button is held. Letting go moves on.</summary>
        public void Sprinkle(bool held, float deltaTime)
        {
            if (Step != RollingStep.Sprinkle)
            {
                return;
            }

            if (held)
            {
                Amount = Math.Min(1f, Amount + SprinkleRate * deltaTime);
            }
            else if (Amount > 0f)
            {
                Step = RollingStep.Roll;
            }
        }

        /// <summary>Step 3: call every frame with the vertical mouse speed in screen heights per second.</summary>
        public void Roll(float verticalSpeed, float deltaTime)
        {
            if (Step != RollingStep.Roll || deltaTime <= 0f)
            {
                return;
            }

            var speed = Math.Abs(verticalSpeed);
            if (speed >= TearSpeed)
            {
                m_TearTime += deltaTime;
                if (m_TearTime >= TearAfter)
                {
                    Finish(RollFailure.Torn);
                    return;
                }
            }
            else
            {
                m_TearTime = 0f;
            }

            if (speed > 0f)
            {
                m_RollTime += deltaTime;
                if (speed >= CalmSpeedMin && speed < TearSpeed)
                {
                    m_CalmTime += deltaTime;
                }
            }

            RollProgress = Math.Min(1f, RollProgress + Math.Min(speed, TearSpeed) * deltaTime / RollDistance);
            if (RollProgress >= 1f)
            {
                Step = RollingStep.Lick;
            }
        }

        /// <summary>Step 4: lick and close. Too much blend spills instead.</summary>
        public void Lick()
        {
            if (Step == RollingStep.Lick)
            {
                Finish(Amount >= RollQuality.OverfilledFrom ? RollFailure.Overfilled : RollFailure.None);
            }
        }

        public void Cancel()
        {
            if (Step != RollingStep.Done)
            {
                Finish(RollFailure.Cancelled);
            }
        }

        void Finish(RollFailure failure)
        {
            Failure = failure;
            Step = RollingStep.Done;
        }
    }
}
