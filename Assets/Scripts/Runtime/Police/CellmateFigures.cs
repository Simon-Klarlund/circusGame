using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// Builds the two grey-box cellmates (#55, FG-1) in the police cell from the same <see cref="CharacterAvatar"/> rig the
    /// players use, so they need no art of their own. Every machine builds them locally; they never move and have no
    /// colliders, so they can't block the jailed player.
    /// </summary>
    public static class CellmateFigures
    {
        public static void Build()
        {
            var root = new GameObject("Cellmates");
            Place(root.transform, Cellmate.OldTimer, OldTimerLook());
            Place(root.transform, Cellmate.TattooArtist, TattooArtistLook());
        }

        static void Place(Transform root, Cellmate cellmate, CharacterAppearance look)
        {
            var figure = new GameObject(CellmateTexts.Name(cellmate));
            figure.transform.SetParent(root, false);
            var position = PoliceCellLevel.CellmateSpot(cellmate);
            var toCentre = PoliceCellLevel.Center - position;
            toCentre.y = 0f;
            figure.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toCentre.sqrMagnitude > 0.001f ? toCentre : Vector3.forward));
            figure.AddComponent<CharacterAvatar>().Show(look, SicknessState.Healthy);
        }

        /// <summary>Old Grigore: thin, grey and bearded, in a beanie, with a teardrop from long ago.</summary>
        static CharacterAppearance OldTimerLook()
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.3f)
                .With(AppearanceSlider.BrowAngle, 0.25f)
                .With(AppearanceSlider.NoseSize, 0.8f)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.Short)
                .With(AppearanceChoice.HairColor, 4)
                .With(AppearanceChoice.FacialHair, (int)FacialHair.Beard)
                .With(AppearanceExtras.None.WithHat(Hat.Beanie).WithHatColor(7).WithFaceTattoo(FaceTattoo.Teardrop));
        }

        /// <summary>Mira: pink mohawk, gold earring and a lightning bolt of her own work.</summary>
        static CharacterAppearance TattooArtistLook()
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.55f)
                .With(AppearanceSlider.BrowAngle, 0.7f)
                .With(AppearanceChoice.SkinTone, 3)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.Mohawk)
                .With(AppearanceChoice.HairColor, 6)
                .With(AppearanceExtras.None.WithAccessory(Accessory.GoldEarring).WithFaceTattoo(FaceTattoo.Lightning));
        }
    }
}
