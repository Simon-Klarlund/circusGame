namespace CircusGame.Show
{
    /// <summary>
    /// Where a performing freak's body is at one moment of a card (SP-7), relative to their spot in the ring: metres along the way they face
    /// (<see cref="Forward"/>), to their right (<see cref="Right"/>) and up, turns in degrees, a height stretch and the arm angles
    /// (0 hanging, 180 straight up, like <c>CharacterAvatar.SetArms</c>). <see cref="Prop"/> is 0..1 along the prop's own animation.
    /// </summary>
    public readonly struct MotionPose
    {
        public static readonly MotionPose Rest = new MotionPose(0f, 0f, 0f, 0f, 0f, 0f, 1f, 10f, 10f, 0f);

        public MotionPose(float forward, float right, float up, float yaw, float pitch, float roll, float stretch, float armLeft, float armRight, float prop)
        {
            Forward = forward;
            Right = right;
            Up = up;
            Yaw = yaw;
            Pitch = pitch;
            Roll = roll;
            Stretch = stretch;
            ArmLeft = armLeft;
            ArmRight = armRight;
            Prop = prop;
        }

        public float Forward { get; }
        public float Right { get; }
        public float Up { get; }
        public float Yaw { get; }
        public float Pitch { get; }
        public float Roll { get; }
        public float Stretch { get; }
        public float ArmLeft { get; }
        public float ArmRight { get; }
        public float Prop { get; }
    }
}
