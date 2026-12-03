using System.Collections.Generic;

namespace CircusGame.Art
{
    /// <summary>
    /// A tiny 3 x 5 block font for logos, plates and stencils (#450): the letters are built from quads in code, so there are no image
    /// files. Capital letters, digits and a few marks. Romanian letters fold to their base letter plus one mark pixel above (a, a-circumflex,
    /// i-circumflex) or below (s and t with comma), so "Dunărea" still reads right.
    /// </summary>
    public static class BlockFont
    {
        public const int GlyphWidth = 3;
        public const int GlyphHeight = 5;

        static readonly Dictionary<char, string[]> s_Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" },
            ['B'] = new[] { "##.", "#.#", "##.", "#.#", "##." },
            ['C'] = new[] { ".##", "#..", "#..", "#..", ".##" },
            ['D'] = new[] { "##.", "#.#", "#.#", "#.#", "##." },
            ['E'] = new[] { "###", "#..", "##.", "#..", "###" },
            ['F'] = new[] { "###", "#..", "##.", "#..", "#.." },
            ['G'] = new[] { ".##", "#..", "#.#", "#.#", ".##" },
            ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
            ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" },
            ['J'] = new[] { "..#", "..#", "..#", "#.#", ".#." },
            ['K'] = new[] { "#.#", "#.#", "##.", "#.#", "#.#" },
            ['L'] = new[] { "#..", "#..", "#..", "#..", "###" },
            ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
            ['N'] = new[] { "##.", "#.#", "#.#", "#.#", "#.#" },
            ['O'] = new[] { ".#.", "#.#", "#.#", "#.#", ".#." },
            ['P'] = new[] { "##.", "#.#", "##.", "#..", "#.." },
            ['Q'] = new[] { ".#.", "#.#", "#.#", "###", ".##" },
            ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" },
            ['S'] = new[] { ".##", "#..", ".#.", "..#", "##." },
            ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." },
            ['U'] = new[] { "#.#", "#.#", "#.#", "#.#", "###" },
            ['V'] = new[] { "#.#", "#.#", "#.#", "#.#", ".#." },
            ['W'] = new[] { "#.#", "#.#", "###", "###", "#.#" },
            ['X'] = new[] { "#.#", "#.#", ".#.", "#.#", "#.#" },
            ['Y'] = new[] { "#.#", "#.#", ".#.", ".#.", ".#." },
            ['Z'] = new[] { "###", "..#", ".#.", "#..", "###" },
            ['0'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
            ['1'] = new[] { ".#.", "##.", ".#.", ".#.", "###" },
            ['2'] = new[] { "##.", "..#", ".#.", "#..", "###" },
            ['3'] = new[] { "##.", "..#", ".#.", "..#", "##." },
            ['4'] = new[] { "#.#", "#.#", "###", "..#", "..#" },
            ['5'] = new[] { "###", "#..", "##.", "..#", "##." },
            ['6'] = new[] { ".##", "#..", "###", "#.#", "###" },
            ['7'] = new[] { "###", "..#", ".#.", ".#.", ".#." },
            ['8'] = new[] { "###", "#.#", "###", "#.#", "###" },
            ['9'] = new[] { "###", "#.#", "###", "..#", "##." },
            ['&'] = new[] { ".#.", "#.#", ".##", "#.#", ".##" },
            ['\''] = new[] { ".#.", ".#.", "...", "...", "..." },
            ['-'] = new[] { "...", "...", "###", "...", "..." },
            ['.'] = new[] { "...", "...", "...", "...", ".#." },
            [' '] = new[] { "...", "...", "...", "...", "..." },
        };

        /// <summary>True if the font has a glyph for <paramref name="c"/> (after folding case and Romanian letters).</summary>
        public static bool Has(char c) => s_Glyphs.ContainsKey(Fold(c, out _));

        /// <summary>Capital base letter of <paramref name="c"/>; <paramref name="mark"/> is 1 for a mark above, -1 for one below, 0 for none.</summary>
        public static char Fold(char c, out int mark)
        {
            mark = 0;
            switch (c)
            {
                case 'ă': case 'Ă': case 'â': case 'Â':
                    mark = 1;
                    return 'A';
                case 'î': case 'Î':
                    mark = 1;
                    return 'I';
                case 'ș': case 'Ș': case 'ş': case 'Ş':
                    mark = -1;
                    return 'S';
                case 'ț': case 'Ț': case 'ţ': case 'Ţ':
                    mark = -1;
                    return 'T';
                default:
                    return char.ToUpperInvariant(c);
            }
        }

        /// <summary>The 5 rows of a glyph, 3 characters each ('#' lit); an unknown character gives a space.</summary>
        public static string[] Glyph(char folded) => s_Glyphs.TryGetValue(folded, out var rows) ? rows : s_Glyphs[' '];

        /// <summary>Width of <paramref name="text"/> in pixels: 3 per letter and 1 between letters.</summary>
        public static int WidthInPixels(string text) => string.IsNullOrEmpty(text) ? 0 : text.Length * (GlyphWidth + 1) - 1;
    }
}
