using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>Puts a fixed <see cref="NpcLook"/> on the full character rig (#443): crew, customers and Stefan on stage. Local only.</summary>
    public static class NpcFigure
    {
        /// <summary>The wardrobe look that a fixed NPC look stands for.</summary>
        public static CharacterAppearance ToAppearance(NpcLook look)
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, look.Weight)
                .With(AppearanceSlider.HeadWidth, look.HeadWidth)
                .With(AppearanceSlider.NoseSize, look.NoseSize)
                .With(AppearanceSlider.EyeSize, look.EyeSize)
                .With(AppearanceSlider.BrowAngle, look.BrowAngle)
                .With(AppearanceChoice.SkinTone, look.Skin)
                .With(AppearanceChoice.HairStyle, (int)look.Hair)
                .With(AppearanceChoice.HairColor, look.HairColor)
                .With(AppearanceChoice.FacialHair, (int)look.Beard)
                .With(look.Extras);
        }

        /// <summary>A figure with feet at <paramref name="parent"/>'s origin, scaled by the look's height.</summary>
        public static CharacterAvatar Spawn(Transform parent, string name, NpcLook look)
        {
            var figure = new GameObject(name);
            figure.transform.SetParent(parent, false);
            figure.transform.localScale = Vector3.one * look.Height;
            var avatar = figure.AddComponent<CharacterAvatar>();
            avatar.SetShirt(NpcParts.Rgb(look.ShirtRgb));
            avatar.Show(ToAppearance(look), SicknessState.Healthy);
            return avatar;
        }
    }
}
