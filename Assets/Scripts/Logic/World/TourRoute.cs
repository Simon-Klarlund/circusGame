using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>
    /// The tour from Braila to the finale in Aarhus (docs/cities.md, RU-1..RU-4). An ordered list of
    /// <see cref="TourCity"/> plus where the crew is now. Moving on is only allowed once the town's leave requirement is
    /// met (Q35) and only into a city that is playable; in the demo nothing after Braila is (K7), so leaving Braila ends
    /// the demo. Distances are straight-line kilometres times a road factor, for later driving and fuel. Plain C#; the
    /// server owns the real one.
    /// </summary>
    public sealed class TourRoute
    {
        /// <summary>Roads are longer than the straight line between two cities. A rough factor for the Balkans.</summary>
        public const double RoadFactor = 1.3;

        const double k_EarthRadiusKm = 6371.0;

        readonly TourCity[] m_Cities;

        public TourRoute(IReadOnlyList<TourCity> cities, int currentIndex = 0)
        {
            if (cities == null || cities.Count == 0)
            {
                throw new ArgumentException("A route needs at least one city.", nameof(cities));
            }

            m_Cities = new TourCity[cities.Count];
            var ids = new HashSet<string>();
            for (var i = 0; i < cities.Count; i++)
            {
                if (cities[i] == null || !ids.Add(cities[i].Id))
                {
                    throw new ArgumentException("Cities must be set and have unique ids.", nameof(cities));
                }

                m_Cities[i] = cities[i];
            }

            if (currentIndex < 0 || currentIndex >= m_Cities.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(currentIndex));
            }

            CurrentIndex = currentIndex;
        }

        public IReadOnlyList<TourCity> Cities => m_Cities;

        public int Count => m_Cities.Length;

        public int CurrentIndex { get; private set; }

        public TourCity Current => m_Cities[CurrentIndex];

        /// <summary>The next stop, or null in the last city.</summary>
        public TourCity Next => IsFinale ? null : m_Cities[CurrentIndex + 1];

        /// <summary>True in the last city (Aarhus).</summary>
        public bool IsFinale => CurrentIndex == m_Cities.Length - 1;

        /// <summary>True when the next stop exists and can be played. False in the demo after Braila (K7).</summary>
        public bool NextIsPlayable => Next != null && Next.InDemo;

        /// <summary>The cities already left behind.</summary>
        public int CitiesDone => CurrentIndex;

        public int IndexOf(string id)
        {
            for (var i = 0; i < m_Cities.Length; i++)
            {
                if (m_Cities[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Moves to the next city when the town's requirement is met and the next city is playable. Returns false and
        /// stays put otherwise. In the demo, leaving Braila is handled by the demo end screen instead (BR-6).
        /// </summary>
        public bool TryTravel(bool requirementMet)
        {
            if (!requirementMet || !NextIsPlayable)
            {
                return false;
            }

            CurrentIndex++;
            return true;
        }

        /// <summary>Road kilometres from stop <paramref name="index"/> to the stop after it.</summary>
        public double LegKm(int index)
        {
            if (index < 0 || index >= m_Cities.Length - 1)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return RoadKm(m_Cities[index], m_Cities[index + 1]);
        }

        /// <summary>Road kilometres for the whole tour, Braila to Aarhus.</summary>
        public double TotalKm
        {
            get
            {
                var total = 0.0;
                for (var i = 0; i < m_Cities.Length - 1; i++)
                {
                    total += LegKm(i);
                }

                return total;
            }
        }

        /// <summary>Straight-line (great circle) distance times <see cref="RoadFactor"/>.</summary>
        public static double RoadKm(TourCity from, TourCity to)
        {
            if (from == null || to == null)
            {
                throw new ArgumentNullException(from == null ? nameof(from) : nameof(to));
            }

            var lat1 = ToRadians(from.Latitude);
            var lat2 = ToRadians(to.Latitude);
            var dLat = lat2 - lat1;
            var dLon = ToRadians(to.Longitude - from.Longitude);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var straight = 2 * k_EarthRadiusKm * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
            return straight * RoadFactor;
        }

        static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

        public const string BrailaId = "braila";
        public const string AarhusId = "aarhus";

        /// <summary>
        /// The tour from the handover, in driving order (RU-1): north-west through the Balkans, a detour to Venice
        /// (optional, K8), up through Central Europe to Kaunas, and the ferry to Aarhus for the finale.
        /// </summary>
        public static TourRoute CreateTour(int currentIndex = 0) => new TourRoute(new[]
        {
            new TourCity(BrailaId, "Braila", "Romania", 45.27, 27.96, "The Bearded Lady (Stefan Lazar)", "The intro and the circus", true, false),
            new TourCity("bukarest", "Bucharest", "Romania", 44.43, 26.10, "Strongman", "Heavy lifts", false, false),
            new TourCity("sofia", "Sofia", "Bulgaria", 42.70, 23.32, "Bear trainer", "Bear and bear snuff", false, false),
            new TourCity("beograd", "Belgrade", "Serbia", 44.79, 20.45, "Mechanic", "Faster engine", false, false),
            new TourCity("sarajevo", "Sarajevo", "Bosnia", 43.86, 18.41, "Fire eater", "Fire beats", false, false),
            new TourCity("venedig", "Venice", "Italy", 45.44, 12.32, "Costume maker", "Animal outfits", false, true),
            new TourCity("budapest", "Budapest", "Hungary", 47.50, 19.04, "Trapeze family", "Double swing", false, false),
            new TourCity("wien", "Vienna", "Austria", 48.21, 16.37, "Magician", "Rare spellbooks and wizard dust", false, false),
            new TourCity("prag", "Prague", "Czechia", 50.08, 14.44, "Puppeteer", "Stage curtain", false, false),
            new TourCity("krakow", "Krakow", "Poland", 50.06, 19.94, "Tiger tamer", "Tiger", false, false),
            new TourCity("kaunas", "Kaunas", "Lithuania", 54.90, 23.90, "Devil collector", "Rare prank spells", false, false),
            new TourCity(AarhusId, "Aarhus", "Denmark", 56.16, 10.20, "Hot dog vendor or fairground artist", "The finale and the last payment", false, false),
        }, currentIndex);
    }
}
