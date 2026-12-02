using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A city's colours and air (AD2: every city has its own palette and light). Braila is the direction A palette in
    /// <c>docs/art-direction.md</c>. The other tour cities (<c>TourRoute</c>, docs/cities.md) have first-guess palettes
    /// (RU-5) so a new city can be dressed without new models; only Braila is used in the demo.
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
            40f,
            900f); // long enough for the 2 km island: the far shores and hills show as hazy layers, not pure fog (the player camera's far clip is 1000 m)

        /// <summary>The palette for a tour city id (see <c>TourRoute.CreateTour</c>). Unknown ids get Braila's.</summary>
        public static CityPalette For(string cityId)
        {
            switch (cityId)
            {
                // Belle-époque fronts, grey stone, faded pink, brass; smoggy grey-beige air.
                case "bukarest": return Make(new[] { "#E8DCC4", "#9A968E", "#D49A8C", "#B08D57", "#6F7A72" }, 0.97f, "#B8B2A8", "#1C1E2A", 40f, 220f);
                // Ochre, Soviet grey, mountain green and gold domes; cool mountain air.
                case "sofia": return Make(new[] { "#D6A25A", "#8C8C88", "#5C7556", "#C9A23C", "#E4DCCB" }, 0.98f, "#B3BCC6", "#141A28", 50f, 240f);
                // Concrete grey, brick red and river blue; flat grey air over the rivers.
                case "beograd": return Make(new[] { "#A8A6A0", "#9E4A36", "#5D7C8E", "#D8CDB6", "#6B6A63" }, 0.96f, "#ADADB3", "#13161F", 35f, 200f);
                // Copper, white plaster, terracotta and dark wood; warm valley haze.
                case "sarajevo": return Make(new[] { "#B8733E", "#EFE8DA", "#B5583A", "#6B4A32", "#7E8F6A" }, 0.96f, "#D1B899", "#1A1620", 30f, 170f);
                // Terracotta, rose, lagoon teal and ivory; pale humid air.
                case "venedig": return Make(new[] { "#C46A4A", "#D9A0A0", "#3F8A86", "#F2EAD8", "#D9B26A" }, 1f, "#D9D6CC", "#101C26", 20f, 150f);
                // Neo-gothic sand, Zsolnay roof green and yellow, Danube blue.
                case "budapest": return Make(new[] { "#D8C9A6", "#4F8A5B", "#D9B23E", "#4E6E8E", "#9C5A3C" }, 0.98f, "#C7C2B3", "#121A2A", 40f, 220f);
                // Schönbrunn yellow, white, imperial green and gold; crisp clear air.
                case "wien": return Make(new[] { "#E8C25A", "#F4F0E6", "#3E6B4E", "#BFA055", "#B5ADA0" }, 1f, "#D9DBE0", "#121626", 60f, 260f);
                // Red roofs, sandstone, slate and gothic black; river mist.
                case "prag": return Make(new[] { "#B24A32", "#D9C49A", "#5E6670", "#2E2C2E", "#E6DCC8" }, 0.97f, "#BDC2CC", "#10131E", 25f, 160f);
                // Brick, Wawel cream, dark green and amber.
                case "krakow": return Make(new[] { "#A65438", "#EADFC6", "#3F5A44", "#C98A3A", "#7A6E62" }, 0.97f, "#C7B8A3", "#16141E", 35f, 190f);
                // Interwar modernist white, red brick, grey and devil red; cold northern light.
                case "kaunas": return Make(new[] { "#EEEDE6", "#A04A38", "#8E9196", "#B0201E", "#5F7A8A" }, 0.98f, "#B8C7D6", "#0E1624", 40f, 200f);
                // Yellow and red Danish brick, white, sea grey-blue; the finale, bright and festive.
                case "aarhus": return Make(new[] { "#E3C46A", "#B04A36", "#F4F2EC", "#5C7C99", "#3E7A5E", "#D94F70" }, 1f, "#CCD6E0", "#0C1426", 50f, 250f);
                default: return Braila;
            }
        }

        static CityPalette Make(string[] facades, float dust, string dayFog, string nightFog, float fogStart, float fogEnd)
        {
            var colors = new Color[facades.Length];
            for (var i = 0; i < facades.Length; i++)
            {
                colors[i] = Hex(facades[i]);
            }

            return new CityPalette(colors, new Color(dust, dust, dust), Hex(dayFog), Hex(nightFog), fogStart, fogEnd);
        }
    }
}
