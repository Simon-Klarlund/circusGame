namespace CircusGame.Decor
{
    /// <summary>One piece in the catalogue (#502): what it is, what it costs, how big it stands and what it adds to the decor score.</summary>
    public sealed class DecorDefinition
    {
        public DecorDefinition(DecorKind kind, DecorCategory category, string name, string description, DecorCost cost, float halfWidth,
            float halfDepth, float score, bool glows, bool solid, bool spansPaths, int maxCount)
        {
            Kind = kind;
            Category = category;
            Name = name;
            Description = description;
            Cost = cost;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Score = score;
            Glows = glows;
            Solid = solid;
            SpansPaths = spansPaths;
            MaxCount = maxCount;
        }

        public DecorKind Kind { get; }

        public DecorCategory Category { get; }

        /// <summary>Player-facing name (English).</summary>
        public string Name { get; }

        /// <summary>Player-facing one-line description (English).</summary>
        public string Description { get; }

        public DecorCost Cost { get; }

        /// <summary>Half the footprint across the piece (local x), metres.</summary>
        public float HalfWidth { get; }

        /// <summary>Half the footprint along the piece (local z), metres.</summary>
        public float HalfDepth { get; }

        /// <summary>Points the first piece of this kind adds to the decor score.</summary>
        public float Score { get; }

        /// <summary>Lit pieces glow at night.</summary>
        public bool Glows { get; }

        /// <summary>Players cannot walk through it (the runtime gives it a collider).</summary>
        public bool Solid { get; }

        /// <summary>The entrance gate may straddle the visitors' paths; everything else keeps off them.</summary>
        public bool SpansPaths { get; }

        /// <summary>How many of this kind can stand at once; 0 means no limit.</summary>
        public int MaxCount { get; }
    }
}
