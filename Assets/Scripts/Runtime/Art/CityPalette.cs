using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A city's colours and air (AD2: every city has its own palette and light). Only Braila exists so far; its colours
    /// are the direction A palette in <c>docs/art-direction.md</c>.
    /// </summary>
    public readonly struct CityPalette
    {
        public CityPalette(Color[] facades, Color dust, Color dayFog, Color nightFog, float fogStart, float fogEnd)
        {
            Facades = facades;
            Dust = dust;
            DayFog = dayFog;
            NightFog = nightFog;
            FogStart = fogStart;
            FogEnd = fogEnd;
        }

        /// <summary>Tints for house fronts in the backdrop, picked in turn.</summary>
        public Color[] Facades { get; }

        /// <summary>Multiplied into ground and wood so the whole lot looks dusty.</summary>
        public Color Dust { get; }

        public Color DayFog { get; }
        public Color NightFog { get; }

        /// <summary>Linear fog range in metres.</summary>
        public float FogStart { get; }
        public float FogEnd { get; }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.white;

        /// <summary>"Braila i støv": tobacco yellow, rust, faded ring red, patina green, canvas cream, warm dust haze.</summary>
        public static CityPalette Braila => new CityPalette(
            new[]
            {
                Hex("#EFE3C8"), // canvas cream
                Hex("#D9A441"), // tobacco yellow
                Hex("#A4502A"), // rust
                Hex("#5E7F6B"), // patina green
                Hex("#B23A2E"), // faded ring red
                Hex("#7C8C99"), // smoke blue
            },
            new Color(1f, 0.93f, 0.82f),
            new Color(0.80f, 0.68f, 0.52f),
            new Color(0.10f, 0.13f, 0.20f),
            30f,
            190f);
    }
}
