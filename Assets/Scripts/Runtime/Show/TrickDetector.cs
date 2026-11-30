using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Turns the local player's movement into tricks and fails (docs/milestone-2.md, section 5). Plain C#, fed by
    /// <see cref="ShowParticipant"/> on the owner, which sends the results to the server.
    /// </summary>
    public sealed class TrickDetector
    {
        /// <summary>Feet above this height count as being up on the ladder.</summary>
        public const float LadderHeight = 2.4f;

        /// <summary>Degrees of turning in one jump that count as a flip.</summary>
        public const float FlipDegrees = 300f;

        /// <summary>Falls shorter than this are just steps.</summary>
        public const float MinFallHeight = 1.8f;

        /// <summary>Looking further down than this when you land means landing on your head.</summary>
        public const float HeadFirstPitch = 60f;

        bool m_FlipReported;

        /// <summary>A jump from up on the ladder is a trick.</summary>
        public bool IsJumpFromLadder(float feetY) => feetY >= LadderHeight;

        public void OnTakeOff() => m_FlipReported = false;

        /// <summary>True once per jump, when the player has turned far enough in the air.</summary>
        public bool CheckFlip(float airYawDegrees)
        {
            if (m_FlipReported || airYawDegrees < FlipDegrees)
            {
                return false;
            }

            m_FlipReported = true;
            return true;
        }

        /// <summary>
        /// Evaluates a landing. Returns false when it was too small to matter. A jump that lands looking down is a
        /// fail (on the head); a clean landing is a trick; falling off without jumping is a fail unless the ladder fell
        /// (that fail is already counted).
        /// </summary>
        public bool TryEvaluateLanding(float fallHeight, float pitch, bool jumped, bool ladderFell, out bool isFail,
            out TrickType trick, out FailType fail)
        {
            isFail = false;
            trick = TrickType.Landing;
            fail = FailType.FellDown;

            if (fallHeight < MinFallHeight)
            {
                return false;
            }

            if (pitch > HeadFirstPitch)
            {
                isFail = true;
                fail = FailType.LandedBadly;
                return true;
            }

            if (jumped)
            {
                return true;
            }

            if (ladderFell)
            {
                return false;
            }

            isFail = true;
            fail = FailType.FellDown;
            return true;
        }

        /// <summary>A bow counts when the performer roughly faces the audience; otherwise it's the bum-first fail.</summary>
        public static bool IsFacingAudience(Vector3 forward, Vector3 position, Vector3 audienceCenter)
        {
            var toAudience = audienceCenter - position;
            toAudience.y = 0f;
            forward.y = 0f;
            if (toAudience.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            return Vector3.Dot(forward.normalized, toAudience.normalized) > 0.3f;
        }
    }
}
