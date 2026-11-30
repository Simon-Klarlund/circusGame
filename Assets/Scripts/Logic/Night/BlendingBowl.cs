namespace CircusGame.Night
{
    /// <summary>
    /// The bowl on the blending table (#31): the tobacco in it, the additive scooped in so far and how many scoops.
    /// Only one additive per blend (spec, section 4.3). Plain data owned by <see cref="BackRoomFactory"/>.
    /// </summary>
    public sealed class BlendingBowl
    {
        public NightItem Tobacco { get; private set; }

        public Additive Additive { get; private set; }

        public int Scoops { get; private set; }

        public bool HasTobacco => !Tobacco.IsEmpty;

        /// <summary>True when a scoop of <paramref name="additive"/> can go in now.</summary>
        public bool CanScoop(Additive additive) =>
            HasTobacco && additive != Additive.None && Scoops < BlendCalculator.MaxScoops
            && (Scoops == 0 || Additive == additive);

        public void PutTobacco(NightItem tobacco)
        {
            Tobacco = tobacco;
            Additive = Additive.None;
            Scoops = 0;
        }

        public void Scoop(Additive additive)
        {
            Additive = additive;
            Scoops++;
        }

        /// <summary>Empties the bowl and returns the blend.</summary>
        public NightItem TakeBlend()
        {
            var blend = BlendCalculator.Mix(Tobacco, Additive, Scoops);
            Clear();
            return blend;
        }

        public void Load(NightItem tobacco, Additive additive, int scoops)
        {
            if (tobacco.Kind != NightItemKind.DriedTobacco)
            {
                Clear();
                return;
            }

            Tobacco = tobacco;
            Additive = scoops > 0 ? additive : Additive.None;
            Scoops = System.Math.Max(0, System.Math.Min(BlendCalculator.MaxScoops, scoops));
        }

        public void Clear()
        {
            Tobacco = NightItem.Empty;
            Additive = Additive.None;
            Scoops = 0;
        }
    }
}
