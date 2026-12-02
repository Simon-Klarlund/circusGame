using System;

namespace CircusGame.Character
{
    /// <summary>Silhouette families. Each has its own torso and limb meshes, so players differ in shape and not only in scale.</summary>
    public enum BodyBuild
    {
        /// <summary>Thin and long-armed.</summary>
        Lanky = 0,
        Average = 1,
        /// <summary>Wide shoulders and chest, narrow waist.</summary>
        Broad = 2,
        /// <summary>Round belly, heavy hips, short arms.</summary>
        Heavy = 3,
    }

    /// <summary>Proportions of one <see cref="BodyBuild"/> at its nominal width, in metres (half-widths are radii).</summary>
    public readonly struct BodyDims
    {
        public readonly float ShoulderRx, ChestRx, WaistRx, HipRx, ChestRz, WaistRz, Belly;
        public readonly float ShoulderX, HipX, ArmFactor;
        public readonly float UpperArmR, ForearmR, ThighR, KneeR, HemR, NeckR, HandScale;

        public BodyDims(float shoulderRx, float chestRx, float waistRx, float hipRx, float chestRz, float waistRz, float belly,
            float shoulderX, float hipX, float armFactor, float upperArmR, float forearmR, float thighR, float kneeR, float hemR, float neckR, float handScale)
        {
            ShoulderRx = shoulderRx;
            ChestRx = chestRx;
            WaistRx = waistRx;
            HipRx = hipRx;
            ChestRz = chestRz;
            WaistRz = waistRz;
            Belly = belly;
            ShoulderX = shoulderX;
            HipX = hipX;
            ArmFactor = armFactor;
            UpperArmR = upperArmR;
            ForearmR = forearmR;
            ThighR = thighR;
            KneeR = kneeR;
            HemR = hemR;
            NeckR = neckR;
            HandScale = handScale;
        }
    }

    /// <summary>Picks the build from the weight and holds each build's numbers (decision: silhouettes from the weight slider and obesity).</summary>
    public static class BodyBuilds
    {
        public const int Count = 4;

        static readonly BodyDims[] k_Dims =
        {
            //             shldr  chest  waist  hip    chestZ waistZ belly shldX  hipX   arm   upper  fore   thigh  knee   hem    neck   hand
            new BodyDims(0.24f, 0.19f, 0.15f, 0.16f, 0.12f, 0.10f, 0.00f, 0.27f, 0.10f, 1.08f, 0.042f, 0.046f, 0.075f, 0.058f, 0.085f, 0.050f, 1.08f),
            new BodyDims(0.29f, 0.24f, 0.20f, 0.21f, 0.15f, 0.13f, 0.00f, 0.31f, 0.12f, 1.00f, 0.052f, 0.056f, 0.095f, 0.070f, 0.100f, 0.062f, 1.00f),
            new BodyDims(0.36f, 0.30f, 0.21f, 0.21f, 0.17f, 0.14f, 0.00f, 0.39f, 0.125f, 1.00f, 0.066f, 0.066f, 0.105f, 0.076f, 0.108f, 0.075f, 1.12f),
            new BodyDims(0.33f, 0.31f, 0.33f, 0.30f, 0.20f, 0.22f, 0.09f, 0.35f, 0.15f, 0.94f, 0.064f, 0.064f, 0.125f, 0.088f, 0.125f, 0.082f, 1.10f),
        };

        static readonly float[] k_NominalWidth = { 0.84f, 1.0f, 1.2f, 1.5f };

        /// <summary>Build for a weight 0 (thin) to 2 (mega fed), as <see cref="CharacterLook.Fatness"/>.</summary>
        public static BodyBuild Pick(float fatness)
        {
            if (fatness < 0.3f)
            {
                return BodyBuild.Lanky;
            }

            if (fatness < 0.62f)
            {
                return BodyBuild.Average;
            }

            return fatness < 0.95f ? BodyBuild.Broad : BodyBuild.Heavy;
        }

        public static BodyDims Dims(BodyBuild build) => k_Dims[(int)build];

        /// <summary>The body width multiplier the build's meshes are made for, so the look's width only fine-tunes it.</summary>
        public static float NominalWidth(BodyBuild build) => k_NominalWidth[(int)build];
    }
}
