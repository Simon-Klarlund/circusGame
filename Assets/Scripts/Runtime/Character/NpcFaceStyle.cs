using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>What an NPC's head looks like: skin, hair, hat and a few face details.</summary>
    public struct NpcFaceStyle
    {
        public Color Skin;
        public Color Hair;
        public bool HasHair;
        public NpcHat Hat;
        public Color HatColor;
        public bool Moustache;

        /// <summary>A full beard from the cheeks down over the chin (Stefan, the bearded lady).</summary>
        public bool Beard;
        public Color Mouth;

        /// <summary>Brow angle in degrees; positive looks cross, negative looks worried or surprised.</summary>
        public float BrowTilt;
    }
}
