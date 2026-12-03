namespace CircusGame.Settings
{
    /// <summary>Preset table, labels and clamping for the graphics settings (PERF-1 to PERF-3).</summary>
    public static class GraphicsPresets
    {
        public const GraphicsQuality Default = GraphicsQuality.High;
        public const float MinRenderScale = 0.5f;
        public const float MaxRenderScale = 1f;

        /// <summary>FPS caps offered when VSync is off; 0 means no cap.</summary>
        public static readonly int[] FpsCaps = { 30, 60, 120, 144, 0 };
        public const int DefaultFpsCap = 60;

        public static readonly string[] Labels = { "Low", "Medium", "High", "Ultra" };

        /// <summary>High is the default and matches the PC URP asset (MSAA, shadow distance), so the Editor and the build look the same.</summary>
        public static GraphicsProfile For(GraphicsQuality quality)
        {
            switch (quality)
            {
                case GraphicsQuality.Low:
                    return new GraphicsProfile(0.75f, 1, 25f, 1, 1024, false, false, 0.7f);
                case GraphicsQuality.Medium:
                    return new GraphicsProfile(1f, 2, 40f, 2, 1024, false, false, 1f);
                case GraphicsQuality.Ultra:
                    return new GraphicsProfile(1f, 8, 120f, 4, 4096, true, true, 2f);
                default:
                    // 4x MSAA and 80 m shadows (#479): low-poly edges looked jagged and the town beyond 50 m was flat. Frame time was ~4 ms.
                    return new GraphicsProfile(1f, 4, 80f, 4, 2048, true, true, 1.5f);
            }
        }

        public static GraphicsQuality ClampQuality(int value) =>
            value < (int)GraphicsQuality.Low || value > (int)GraphicsQuality.Ultra ? Default : (GraphicsQuality)value;

        /// <summary>Clamps to 50-100 % and rounds to 5 % steps, so the slider lands on even numbers.</summary>
        public static float ClampRenderScale(float value)
        {
            if (float.IsNaN(value))
            {
                return MaxRenderScale;
            }

            var clamped = value < MinRenderScale ? MinRenderScale : value > MaxRenderScale ? MaxRenderScale : value;
            return (float)System.Math.Round(clamped * 20f) / 20f;
        }

        /// <summary>Returns the cap if it is one of <see cref="FpsCaps"/>, otherwise the default.</summary>
        public static int ClampFpsCap(int value) => System.Array.IndexOf(FpsCaps, value) >= 0 ? value : DefaultFpsCap;

        public static string FpsCapLabel(int cap) => cap <= 0 ? "None" : cap.ToString();
    }
}
