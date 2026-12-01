using System;
using System.Collections.Generic;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The engine-free rules of the pranks (#73): which abilities are pranks, when the lobby setting allows them and
    /// whom a prank hits. The server alone runs them; clients only ask to use a slot.
    /// </summary>
    public static class PrankRules
    {
        public static bool IsPrank(AbilityEffectKind kind) =>
            kind == AbilityEffectKind.PrankUpsideDown || kind == AbilityEffectKind.PrankSmokeEyes ||
            kind == AbilityEffectKind.PrankJellyLegs;

        /// <summary>Whether the lobby setting allows a prank right now (PK-3). Unknown modes count as off.</summary>
        public static PrankBlock CheckSetting(PrankMode mode, bool showRunning)
        {
            switch (mode)
            {
                case PrankMode.Always:
                    return PrankBlock.None;
                case PrankMode.OutsideShows:
                    return showRunning ? PrankBlock.ShowRunning : PrankBlock.None;
                default:
                    return PrankBlock.TurnedOff;
            }
        }

        /// <summary>True for a mode the network may send.</summary>
        public static bool IsKnownMode(int mode) => mode >= (int)PrankMode.Off && mode <= (int)PrankMode.Always;

        /// <summary>
        /// Picks whom a prank hits (PK-2): the nearest candidate that may be pranked, within <see cref="PrankTuning.Range"/>
        /// on the ground and inside the aiming cone in front of the user. Ties go to the one closest to the middle of
        /// the cone. Returns false when nobody fits. The user is never their own target.
        /// </summary>
        public static bool TryPickTarget(ulong userId, float userX, float userZ, float forwardX, float forwardZ,
            IReadOnlyList<PrankCandidate> candidates, out ulong targetId)
        {
            targetId = 0;
            if (candidates == null)
            {
                return false;
            }

            var forwardLength = (float)Math.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
            if (forwardLength < 1e-4f || float.IsNaN(forwardLength))
            {
                return false;
            }

            forwardX /= forwardLength;
            forwardZ /= forwardLength;
            var minCos = Math.Cos(PrankTuning.AimHalfAngleDegrees * Math.PI / 180.0);
            var found = false;
            var bestDistance = float.MaxValue;
            var bestCos = -1.0;

            foreach (var candidate in candidates)
            {
                if (candidate.ClientId == userId || !candidate.CanBePranked)
                {
                    continue;
                }

                var dx = candidate.X - userX;
                var dz = candidate.Z - userZ;
                var distance = (float)Math.Sqrt(dx * dx + dz * dz);
                if (float.IsNaN(distance) || distance > PrankTuning.Range)
                {
                    continue;
                }

                // Someone standing right on top of the user counts as in front.
                var cos = distance < 0.05f ? 1.0 : (dx * forwardX + dz * forwardZ) / distance;
                if (cos < minCos)
                {
                    continue;
                }

                const float tie = 0.25f;
                if (!found || distance < bestDistance - tie || (Math.Abs(distance - bestDistance) <= tie && cos > bestCos))
                {
                    found = true;
                    targetId = candidate.ClientId;
                    bestDistance = distance;
                    bestCos = cos;
                }
            }

            return found;
        }
    }
}
