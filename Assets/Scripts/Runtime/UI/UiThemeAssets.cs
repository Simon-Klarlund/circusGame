using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The fonts and interface sounds the IMGUI theme uses (all CC0/OFL from Assets/ThirdParty). One instance lives at
    /// Assets/Resources/UI/UiThemeAssets.asset so <see cref="UiTheme"/> can load it without any scene wiring.
    /// Every field may be empty: the theme then falls back to Unity's built-in font and plays no sound.
    /// </summary>
    [CreateAssetMenu(menuName = "Circus/UI Theme Assets", fileName = "UiThemeAssets")]
    public sealed class UiThemeAssets : ScriptableObject
    {
        public const string ResourcePath = "UI/UiThemeAssets";

        [Header("Fonts")]
        [Tooltip("Circus poster lettering for the game logo (Rye).")]
        public Font LogoFont;

        [Tooltip("Heavy slab serif for big headings like the end-of-show board (Alfa Slab One).")]
        public Font TitleFont;

        [Tooltip("Condensed poster font for buttons and small headings (Oswald).")]
        public Font HeadingFont;

        [Tooltip("Readable sans serif for body text and the HUD (IBM Plex Sans).")]
        public Font BodyFont;

        [Header("Interface sounds (Kenney Interface Sounds)")]
        public AudioClip Click;
        public AudioClip Confirm;
        public AudioClip Error;
        public AudioClip Open;
        public AudioClip Close;
        public AudioClip Pickup;
        public AudioClip Drop;
        public AudioClip Tick;

        [Header("Icons (Kenney UI Pack)")]
        [Tooltip("Filled star for audience ratings.")]
        public Texture2D Star;

        [Tooltip("Empty star for audience ratings.")]
        public Texture2D StarOutline;
    }
}
