using System;

namespace CircusGame.World
{
    /// <summary>
    /// One stop on the circus tour (docs/cities.md). The NPC and what it unlocks are the ideas from the handover; only
    /// Braila is playable in the demo (K7), the rest are placeholders until K8 is decided. Immutable.
    /// </summary>
    public sealed class TourCity
    {
        public TourCity(string id, string name, string country, double latitude, double longitude, string npc,
            string unlock, bool inDemo, bool optional)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A city needs an id.", nameof(id));
            }

            Id = id;
            Name = name;
            Country = country;
            Latitude = latitude;
            Longitude = longitude;
            Npc = npc;
            Unlock = unlock;
            InDemo = inDemo;
            Optional = optional;
        }

        /// <summary>Stable lower-case id, used for palettes and save data, e.g. "braila".</summary>
        public string Id { get; }

        /// <summary>Danish name shown to players.</summary>
        public string Name { get; }

        public string Country { get; }

        /// <summary>Real-world position in degrees, used for road distances between stops.</summary>
        public double Latitude { get; }

        public double Longitude { get; }

        /// <summary>The city's NPC (idea).</summary>
        public string Npc { get; }

        /// <summary>What the NPC unlocks (idea).</summary>
        public string Unlock { get; }

        /// <summary>True for the cities the demo can be played in. Only Braila (K7).</summary>
        public bool InDemo { get; }

        /// <summary>True for a stop that may be cut if the tour goes from 12 to 10 cities (K8, still open).</summary>
        public bool Optional { get; }

        /// <summary>"Braila, Rumænien".</summary>
        public string Label => $"{Name}, {Country}";
    }
}
