using System;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// How a player chose to look: 8 sliders, 4 choices and the changing-room extras (face paint and costume, Q29). This is only what the player picked in the wardrobe;
    /// sickness effects (AD3) are layered on top by <see cref="CharacterLook"/> and never change this value.
    /// Packed into a <see cref="ulong"/> (one byte per slider) and a <see cref="uint"/> (one byte per choice), so it
    /// is cheap to compare and to send over the network. The extras (paint, costume, hat, accessory) are one more
    /// <see cref="ulong"/> (<see cref="AppearanceExtras"/>, engine-free and tested in Logic); zero means none, so older saves still load.
    /// </summary>
    [Serializable]
    public readonly struct CharacterAppearance : IEquatable<CharacterAppearance>
    {
        public const int SliderCount = 8;
        public const int ChoiceCount = 4;

        const byte k_Middle = 128;

        static readonly int[] k_OptionCounts = { CharacterPalette.SkinToneCount, CharacterPalette.HairStyleCount, CharacterPalette.HairColorCount, CharacterPalette.FacialHairCount };

        readonly ulong m_Sliders;
        readonly uint m_Choices;
        readonly AppearanceExtras m_Extras;

        CharacterAppearance(ulong sliders, uint choices, AppearanceExtras extras)
        {
            m_Sliders = sliders;
            m_Choices = choices;
            m_Extras = extras;
        }

        /// <summary>The look every player starts with: all sliders in the middle, short hair, no beard.</summary>
        public static CharacterAppearance Default
        {
            get
            {
                ulong sliders = 0;
                for (var i = 0; i < SliderCount; i++)
                {
                    sliders |= (ulong)k_Middle << (i * 8);
                }

                var choices = PackChoice(0u, AppearanceChoice.SkinTone, 1);
                choices = PackChoice(choices, AppearanceChoice.HairStyle, (int)HairStyle.Short);
                choices = PackChoice(choices, AppearanceChoice.HairColor, 1);
                choices = PackChoice(choices, AppearanceChoice.FacialHair, (int)FacialHair.None);
                return new CharacterAppearance(sliders, choices, AppearanceExtras.None);
            }
        }

        /// <summary>Raw slider bits, for sending over the network.</summary>
        public ulong PackedSliders => m_Sliders;

        /// <summary>Raw choice bits, for sending over the network.</summary>
        public uint PackedChoices => m_Choices;

        /// <summary>Face paint and costume from the changing room.</summary>
        public AppearanceExtras Extras => m_Extras;

        /// <summary>Raw extras bits, for sending over the network.</summary>
        public ulong PackedExtras => m_Extras.Packed;

        public HairStyle Hair => (HairStyle)GetChoice(AppearanceChoice.HairStyle);

        public FacialHair Beard => (FacialHair)GetChoice(AppearanceChoice.FacialHair);

        /// <summary>
        /// Rebuilds an appearance from network or save data. Choices out of range are clamped, so a bad or
        /// modded client can't make other machines index outside a palette.
        /// </summary>
        public static CharacterAppearance FromPacked(ulong sliders, uint choices)
        {
            return FromPacked(sliders, choices, 0UL);
        }

        /// <summary>Same as the two-value overload, with the changing-room extras (also clamped).</summary>
        public static CharacterAppearance FromPacked(ulong sliders, uint choices, ulong extras)
        {
            uint clean = 0;
            for (var i = 0; i < ChoiceCount; i++)
            {
                var raw = (int)((choices >> (i * 8)) & 0xFF);
                clean = PackChoice(clean, (AppearanceChoice)i, raw);
            }

            return new CharacterAppearance(sliders, clean, AppearanceExtras.FromPacked(extras));
        }

        /// <summary>How many options a choice has (for example 4 hair styles).</summary>
        public static int OptionCount(AppearanceChoice choice) => k_OptionCounts[(int)choice];

        /// <summary>The slider's value from 0 to 1. 0.5 is the default.</summary>
        public float Get(AppearanceSlider slider)
        {
            var raw = (m_Sliders >> ((int)slider * 8)) & 0xFF;
            return raw / 255f;
        }

        /// <summary>A copy with one slider changed. The value is clamped to 0..1.</summary>
        public CharacterAppearance With(AppearanceSlider slider, float value)
        {
            var shift = (int)slider * 8;
            var raw = (ulong)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
            var sliders = (m_Sliders & ~(0xFFUL << shift)) | (raw << shift);
            return new CharacterAppearance(sliders, m_Choices, m_Extras);
        }

        /// <summary>The chosen option, from 0 to <see cref="OptionCount"/> - 1.</summary>
        public int GetChoice(AppearanceChoice choice) => (int)((m_Choices >> ((int)choice * 8)) & 0xFF);

        /// <summary>A copy with one choice changed. Out-of-range options are clamped.</summary>
        public CharacterAppearance With(AppearanceChoice choice, int option)
        {
            return new CharacterAppearance(m_Sliders, PackChoice(m_Choices, choice, option), m_Extras);
        }

        /// <summary>A copy with other face paint and costume.</summary>
        public CharacterAppearance With(AppearanceExtras extras)
        {
            return new CharacterAppearance(m_Sliders, m_Choices, extras);
        }

        /// <summary>A random look, for the "Tilfældig" button.</summary>
        public static CharacterAppearance Random(System.Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var bytes = new byte[8];
            random.NextBytes(bytes);
            var sliders = BitConverter.ToUInt64(bytes, 0);

            uint choices = 0;
            for (var i = 0; i < ChoiceCount; i++)
            {
                choices = PackChoice(choices, (AppearanceChoice)i, random.Next(k_OptionCounts[i]));
            }

            return new CharacterAppearance(sliders, choices, AppearanceExtras.Random(random));
        }

        /// <summary>
        /// Text form for saving the look between sessions (PlayerPrefs). Starts with a version number: 3 widened the extras to
        /// 64 bits for hats and accessories, 2 added the extras, 1 had none. All three are still read. The face tattoo (#55)
        /// sits in the top byte of the extras, which format 3 already stored (always zero before), so it needed no new format.
        /// </summary>
        public string Serialize() => $"3:{m_Sliders:X16}:{m_Choices:X8}:{m_Extras.Packed:X16}";

        /// <summary>Reads text from <see cref="Serialize"/>. Returns false (and the default look) for anything else.</summary>
        public static bool TryDeserialize(string text, out CharacterAppearance appearance)
        {
            appearance = Default;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            var parts = text.Split(':');
            var isV1 = parts.Length == 3 && parts[0] == "1";
            var isV2 = parts.Length == 4 && parts[0] == "2" && parts[3].Length == 8;
            var isV3 = parts.Length == 4 && parts[0] == "3" && parts[3].Length == 16;
            if (!(isV1 || isV2 || isV3) || parts[1].Length != 16 || parts[2].Length != 8)
            {
                return false;
            }

            try
            {
                var sliders = Convert.ToUInt64(parts[1], 16);
                var choices = Convert.ToUInt32(parts[2], 16);
                var extras = isV1 ? 0UL : Convert.ToUInt64(parts[3], 16);
                appearance = FromPacked(sliders, choices, extras);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        static uint PackChoice(uint choices, AppearanceChoice choice, int option)
        {
            var index = (int)choice;
            var clamped = (uint)Mathf.Clamp(option, 0, k_OptionCounts[index] - 1);
            var shift = index * 8;
            return (choices & ~(0xFFu << shift)) | (clamped << shift);
        }

        public bool Equals(CharacterAppearance other) => m_Sliders == other.m_Sliders && m_Choices == other.m_Choices && m_Extras == other.m_Extras;

        public override bool Equals(object obj) => obj is CharacterAppearance other && Equals(other);

        public override int GetHashCode() => m_Sliders.GetHashCode() ^ (int)m_Choices ^ m_Extras.Packed.GetHashCode() * 31;

        public static bool operator ==(CharacterAppearance left, CharacterAppearance right) => left.Equals(right);

        public static bool operator !=(CharacterAppearance left, CharacterAppearance right) => !left.Equals(right);

        public override string ToString() => Serialize();
    }
}
