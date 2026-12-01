using System.Collections.Generic;

namespace CircusGame.Stage
{
    /// <summary>
    /// The parts on the stage and the building rules: inside the stage, no overlaps, and every part must stand on
    /// the floor or on a load-carrying part, or hang under one. The server owns the real layout and validates
    /// every request; clients keep a mirror with <see cref="Put"/>.
    /// </summary>
    public sealed class StageLayout
    {
        readonly Dictionary<int, StagePart> m_Parts = new Dictionary<int, StagePart>();
        int m_NextId = 1;

        public StageLayout(StageLimits limits)
        {
            Limits = limits ?? StageLimits.Default;
        }

        public StageLimits Limits { get; }

        public int Count => m_Parts.Count;

        public IEnumerable<StagePart> Parts => m_Parts.Values;

        public bool TryGet(int id, out StagePart part) => m_Parts.TryGetValue(id, out part);

        /// <summary>Checks whether <paramref name="candidate"/> could be placed as things stand.</summary>
        public PlacementError Validate(StagePart candidate)
        {
            if (!StagePartCatalog.IsKnown(candidate.Kind))
            {
                return PlacementError.UnknownPart;
            }

            var definition = candidate.Definition;
            if (!definition.IsValidLength(candidate.Length))
            {
                return PlacementError.InvalidLength;
            }

            if (m_Parts.Count >= Limits.MaxParts && !m_Parts.ContainsKey(candidate.Id))
            {
                return PlacementError.TooManyParts;
            }

            // Reject wild cells before computing the box: 2 * cell would overflow int for a crafted message.
            var cell = candidate.Cell;
            long cellLimit = Limits.HalfWidthUnits;
            if (cell.x < -cellLimit || cell.x > cellLimit || cell.z < -cellLimit || cell.z > cellLimit ||
                cell.y < 0 || cell.y > Limits.MaxHeightUnits)
            {
                return PlacementError.OutOfBounds;
            }

            var box = candidate.Box;
            var half = 2 * Limits.HalfWidthUnits;
            if (box.Min.x < -half || box.Max.x > half || box.Min.z < -half || box.Max.z > half ||
                box.Min.y < 0 || box.Max.y > 2 * Limits.MaxHeightUnits)
            {
                return PlacementError.OutOfBounds;
            }

            foreach (var other in m_Parts.Values)
            {
                if (other.Id != candidate.Id && box.Overlaps(other.Box))
                {
                    return PlacementError.Overlaps;
                }
            }

            if (!HasSupport(candidate, box, null))
            {
                return definition.Mount == StageMount.Hang ? PlacementError.NothingToHangFrom : PlacementError.NotSupported;
            }

            return PlacementError.None;
        }

        /// <summary>Server: validates and adds the part with a new id.</summary>
        public PlacementError TryPlace(StagePart candidate, out StagePart placed)
        {
            candidate = candidate.WithId(0);
            var error = Validate(candidate);
            if (error != PlacementError.None)
            {
                placed = default;
                return error;
            }

            placed = candidate.WithId(m_NextId++);
            m_Parts.Add(placed.Id, placed);
            return PlacementError.None;
        }

        /// <summary>Client mirror: stores a part exactly as the server sent it, without checks.</summary>
        public void Put(StagePart part)
        {
            m_Parts[part.Id] = part;
            if (part.Id >= m_NextId)
            {
                m_NextId = part.Id + 1;
            }
        }

        public bool Remove(int id) => m_Parts.Remove(id);

        /// <summary>
        /// Removes a part and everything that only it was holding up, directly or through other parts.
        /// Returns the removed ids, the requested one first. Empty if the id is unknown.
        /// </summary>
        public List<int> RemoveWithCascade(int id)
        {
            var removed = new List<int>();
            if (!m_Parts.Remove(id))
            {
                return removed;
            }

            removed.Add(id);
            removed.AddRange(RemoveUnsupported());
            return removed;
        }

        /// <summary>
        /// What <see cref="RemoveWithCascade"/> would remove, without changing anything: the id first, then every
        /// part that would lose its support.
        /// </summary>
        public List<int> PreviewRemoval(int id)
        {
            var result = new List<int>();
            if (!m_Parts.TryGetValue(id, out var part))
            {
                return result;
            }

            m_Parts.Remove(id);
            result.Add(id);
            result.AddRange(FindUnsupported());
            m_Parts.Add(id, part);
            return result;
        }

        /// <summary>Removes every part that is no longer held up and returns their ids.</summary>
        public List<int> RemoveUnsupported()
        {
            var unsupported = FindUnsupported();
            foreach (var id in unsupported)
            {
                m_Parts.Remove(id);
            }

            return unsupported;
        }

        /// <summary>Parts that are not connected to the floor through a chain of supports.</summary>
        public List<int> FindUnsupported()
        {
            var supported = new HashSet<int>();
            bool changed;
            do
            {
                changed = false;
                foreach (var part in m_Parts.Values)
                {
                    if (!supported.Contains(part.Id) && HasSupport(part, part.Box, supported))
                    {
                        supported.Add(part.Id);
                        changed = true;
                    }
                }
            }
            while (changed);

            var result = new List<int>();
            foreach (var id in m_Parts.Keys)
            {
                if (!supported.Contains(id))
                {
                    result.Add(id);
                }
            }

            result.Sort();
            return result;
        }

        /// <summary>The parts that hold <paramref name="part"/> up (empty when it stands on the floor).</summary>
        public void GetSupporters(StagePart part, List<int> result)
        {
            result.Clear();
            var box = part.Box;
            var hangs = part.Definition.Mount == StageMount.Hang;
            foreach (var other in m_Parts.Values)
            {
                if (IsSupportedBy(box, hangs, other))
                {
                    result.Add(other.Id);
                }
            }
        }

        public void Clear()
        {
            // Ids keep counting up, so a late message about an old part can never hit a new one.
            m_Parts.Clear();
        }

        bool HasSupport(StagePart part, GridBox box, HashSet<int> onlyThese)
        {
            var hangs = part.Definition.Mount == StageMount.Hang;
            if (!hangs && box.Min.y == 0)
            {
                return true;
            }

            foreach (var other in m_Parts.Values)
            {
                if (other.Id == part.Id || (onlyThese != null && !onlyThese.Contains(other.Id)))
                {
                    continue;
                }

                if (IsSupportedBy(box, hangs, other))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsSupportedBy(GridBox box, bool hangs, StagePart other)
        {
            if (!other.Definition.CarriesLoad)
            {
                return false;
            }

            var otherBox = other.Box;
            var touches = hangs ? otherBox.Min.y == box.Max.y : otherBox.Max.y == box.Min.y;
            return touches && otherBox.OverlapsXZ(box);
        }
    }
}
