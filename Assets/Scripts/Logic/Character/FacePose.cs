using System;

namespace CircusGame.Character
{
    /// <summary>
    /// The shape of a face as plain numbers: how far the brows lift and tilt, how far the upper lids close, the mouth's curve,
    /// opening and width, and the eyes' size. A blend between two poses is just <see cref="Lerp"/>, so Runtime never allocates.
    /// </summary>
    public struct FacePose
    {
        /// <summary>Brow lift in metres; negative pulls them down.</summary>
        public float BrowRaise;

        /// <summary>Brow tilt in degrees on top of the character's own: positive is angry, negative is sad or surprised.</summary>
        public float BrowAngle;

        /// <summary>0 = open, 1 = shut. A blink takes the larger of this and its own value.</summary>
        public float LidClose;

        /// <summary>-1 (mouth corners down) to 1 (corners up).</summary>
        public float Smile;

        /// <summary>0 = closed line, 1 = wide open.</summary>
        public float MouthOpen;

        /// <summary>Multiplier on the character's mouth width.</summary>
        public float MouthWidth;

        /// <summary>Multiplier on the pupils' size.</summary>
        public float PupilScale;

        /// <summary>Multiplier on the eyeballs' size (wide with shock).</summary>
        public float EyeScale;

        public static FacePose Lerp(FacePose a, FacePose b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return new FacePose
            {
                BrowRaise = a.BrowRaise + (b.BrowRaise - a.BrowRaise) * t,
                BrowAngle = a.BrowAngle + (b.BrowAngle - a.BrowAngle) * t,
                LidClose = a.LidClose + (b.LidClose - a.LidClose) * t,
                Smile = a.Smile + (b.Smile - a.Smile) * t,
                MouthOpen = a.MouthOpen + (b.MouthOpen - a.MouthOpen) * t,
                MouthWidth = a.MouthWidth + (b.MouthWidth - a.MouthWidth) * t,
                PupilScale = a.PupilScale + (b.PupilScale - a.PupilScale) * t,
                EyeScale = a.EyeScale + (b.EyeScale - a.EyeScale) * t,
            };
        }

        /// <summary>Moves <paramref name="from"/> toward <paramref name="to"/> with an exponential ease; <paramref name="rate"/> is per second.</summary>
        public static FacePose Approach(FacePose from, FacePose to, float deltaTime, float rate) =>
            Lerp(from, to, 1f - (float)Math.Exp(-rate * Math.Max(0f, deltaTime)));
    }

    /// <summary>The target pose of each <see cref="FaceExpression"/>.</summary>
    public static class FacePoses
    {
        public const float BlendRate = 9f;

        static FacePose Make(float browRaise, float browAngle, float lid, float smile, float open, float width, float pupil = 1f, float eye = 1f) =>
            new FacePose
            {
                BrowRaise = browRaise,
                BrowAngle = browAngle,
                LidClose = lid,
                Smile = smile,
                MouthOpen = open,
                MouthWidth = width,
                PupilScale = pupil,
                EyeScale = eye,
            };

        public static FacePose For(FaceExpression expression)
        {
            switch (expression)
            {
                case FaceExpression.Smile: return Make(0.004f, -4f, 0.15f, 0.7f, 0f, 1.1f);
                case FaceExpression.Laugh: return Make(0.008f, -6f, 0.55f, 1f, 0.8f, 1.2f);
                case FaceExpression.Frown: return Make(-0.006f, 22f, 0.25f, -0.8f, 0f, 0.95f);
                case FaceExpression.Shock: return Make(0.02f, -8f, 0f, 0f, 0.85f, 0.7f, 0.6f, 1.2f);
                case FaceExpression.Sick: return Make(0.002f, -16f, 0.4f, -0.35f, 0.12f, 1f);
                case FaceExpression.Cough: return Make(-0.004f, 8f, 0.75f, -0.2f, 0.9f, 0.85f);
                case FaceExpression.Smoking: return Make(0f, 4f, 0.35f, 0f, 0.3f, 0.55f);
                default: return Make(0f, 0f, 0f, 0f, 0f, 1f);
            }
        }
    }
}
