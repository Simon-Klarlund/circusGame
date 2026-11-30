using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Decides how much each structure sways and whether it tips over (issue #27). A structure is a group of parts
    /// that hold each other up. It tips when its centre of mass, players standing on it included, gets past the
    /// edge of its footprint on the floor, or when it is far too tall for its base. Tall and narrow builds sway,
    /// and swaying eats into the margin. All numbers are guesses to be tuned after playtests.
    /// </summary>
    public static class StageStability
    {
        public const float PlayerMassKg = 80f;

        /// <summary>Below this height nothing tips over (a crate on the floor can't fall).</summary>
        public const float MinToppleHeight = 1.01f;

        /// <summary>Taller than 10 × the narrowest base side always falls.</summary>
        public const float MaxSlenderness = 10f;

        public const float SwayStartSlenderness = 2f;
        public const float SwayFullSlenderness = 8f;

        /// <summary>How much full sway counts as lean.</summary>
        public const float SwayLeanWeight = 0.5f;

        /// <summary>How far above or below a part's top a player's feet may be and still count as standing on it.</summary>
        const float k_StandTolerance = 0.25f;

        public static List<StageStructure> Analyze(StageLayout layout, IReadOnlyList<Vector3> playerFeet)
        {
            var parts = new List<StagePart>(layout.Parts);
            var index = new Dictionary<int, int>(parts.Count);
            for (var i = 0; i < parts.Count; i++)
            {
                index[parts[i].Id] = i;
            }

            var parent = new int[parts.Count];
            for (var i = 0; i < parent.Length; i++)
            {
                parent[i] = i;
            }

            var supporters = new List<int>();
            for (var i = 0; i < parts.Count; i++)
            {
                layout.GetSupporters(parts[i], supporters);
                foreach (var id in supporters)
                {
                    Union(parent, i, index[id]);
                }
            }

            var byRoot = new Dictionary<int, StageStructure>();
            var sums = new Dictionary<int, Vector3>(); // x, z weighted by mass; y = mass
            for (var i = 0; i < parts.Count; i++)
            {
                var root = Find(parent, i);
                if (!byRoot.TryGetValue(root, out var structure))
                {
                    structure = new StageStructure { Key = int.MaxValue };
                    byRoot.Add(root, structure);
                    sums.Add(root, Vector3.zero);
                }

                var part = parts[i];
                var box = part.Box;
                structure.PartIds.Add(part.Id);
                structure.Key = Mathf.Min(structure.Key, part.Id);
                structure.HeightMeters = Mathf.Max(structure.HeightMeters, box.TopMeters);
                var mass = part.Definition.MassFor(part.Length);
                var center = box.CenterXZMeters;
                sums[root] += new Vector3(center.x * mass, mass, center.y * mass);
            }

            // Players add their weight to whatever they stand on (the highest matching top).
            if (playerFeet != null)
            {
                foreach (var feet in playerFeet)
                {
                    var best = -1;
                    var bestTop = float.MinValue;
                    for (var i = 0; i < parts.Count; i++)
                    {
                        var box = parts[i].Box;
                        var top = box.TopMeters;
                        if (Mathf.Abs(feet.y - top) <= k_StandTolerance && top > bestTop && box.ContainsXZ(feet, 0.1f))
                        {
                            best = i;
                            bestTop = top;
                        }
                    }

                    if (best >= 0)
                    {
                        var root = Find(parent, best);
                        sums[root] += new Vector3(feet.x * PlayerMassKg, PlayerMassKg, feet.z * PlayerMassKg);
                        byRoot[root].Riders++;
                    }
                }
            }

            var result = new List<StageStructure>(byRoot.Count);
            foreach (var pair in byRoot)
            {
                var structure = pair.Value;
                var sum = sums[pair.Key];
                structure.MassKg = sum.y;
                structure.CenterOfMass = sum.y > 0f ? new Vector2(sum.x / sum.y, sum.z / sum.y) : Vector2.zero;
                if (TryGetBase(structure, layout, out var min, out var max))
                {
                    Evaluate(structure, min, max);
                }

                result.Add(structure);
            }

            result.Sort((a, b) => a.Key.CompareTo(b.Key));
            return result;
        }

        static void Evaluate(StageStructure structure, Vector2 baseMin, Vector2 baseMax)
        {
            structure.BaseCenter = (baseMin + baseMax) * 0.5f;
            structure.BaseSize = baseMax - baseMin;
            var half = Vector2.Max(structure.BaseSize * 0.5f, new Vector2(0.0625f, 0.0625f));
            var offset = structure.CenterOfMass - structure.BaseCenter;
            structure.Lean = Mathf.Max(Mathf.Abs(offset.x) / half.x, Mathf.Abs(offset.y) / half.y);

            var narrowest = Mathf.Max(0.25f, Mathf.Min(structure.BaseSize.x, structure.BaseSize.y));
            structure.Slenderness = structure.HeightMeters / narrowest;
            structure.Sway = Mathf.Clamp01((structure.Slenderness - SwayStartSlenderness) /
                                           (SwayFullSlenderness - SwayStartSlenderness));

            if (offset.sqrMagnitude > 1e-6f)
            {
                structure.LeanDirection = offset.normalized;
            }
            else
            {
                // Centred: it would fall across its narrow side.
                structure.LeanDirection = structure.BaseSize.x <= structure.BaseSize.y ? Vector2.right : Vector2.up;
            }

            var effectiveLean = structure.Lean + SwayLeanWeight * structure.Sway;
            structure.WillTopple = structure.HeightMeters >= MinToppleHeight &&
                                   (effectiveLean >= 1f || structure.Slenderness > MaxSlenderness);
        }

        static bool TryGetBase(StageStructure structure, StageLayout layout, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            var found = false;
            foreach (var id in structure.PartIds)
            {
                if (!layout.TryGet(id, out var part) || part.Definition.Mount == StageMount.Hang)
                {
                    continue;
                }

                var box = part.Box;
                if (box.Min.y != 0)
                {
                    continue;
                }

                var center = box.CenterXZMeters;
                var half = box.SizeXZMeters * 0.5f;
                min = Vector2.Min(min, center - half);
                max = Vector2.Max(max, center + half);
                found = true;
            }

            return found;
        }

        static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        static void Union(int[] parent, int a, int b)
        {
            var ra = Find(parent, a);
            var rb = Find(parent, b);
            if (ra != rb)
            {
                parent[rb] = ra;
            }
        }
    }
}
