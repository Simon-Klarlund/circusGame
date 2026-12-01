namespace CircusGame.Settings
{
    /// <summary>The four graphics presets in the settings menu (PERF-1). Stored as an int in PlayerPrefs, so keep the order.</summary>
    public enum GraphicsQuality
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3,
    }

    /// <summary>What one graphics preset sets in URP. Pure data, so it can be tested without the Editor.</summary>
    public readonly struct GraphicsProfile
    {
        public readonly float RenderScale;
        public readonly int Msaa;
        public readonly float ShadowDistance;
        public readonly int ShadowCascades;
        public readonly int ShadowResolution;
        public readonly bool SoftShadows;
        public readonly bool AdditionalLightShadows;
        public readonly float LodBias;

        public GraphicsProfile(float renderScale, int msaa, float shadowDistance, int shadowCascades, int shadowResolution,
            bool softShadows, bool additionalLightShadows, float lodBias)
        {
            RenderScale = renderScale;
            Msaa = msaa;
            ShadowDistance = shadowDistance;
            ShadowCascades = shadowCascades;
            ShadowResolution = shadowResolution;
            SoftShadows = softShadows;
            AdditionalLightShadows = additionalLightShadows;
            LodBias = lodBias;
        }
    }

    /// <summary>Preset table, labels and clamping for the graphics settings (PERF-1 to PERF-3).</summary>
    public static class GraphicsPresets
    {
        public const GraphicsQuality Default = GraphicsQuality.High;
        public const float MinRenderScale = 0.5f;
        public const float MaxRenderScale = 1f;

        /// <summary>FPS caps offered when VSync is off; 0 means no cap.</summary>
        public static readonly int[] FpsCaps = { 30, 60, 120, 144, 0 };
        public const int DefaultFpsCap = 60;

        public static readonly string[] Labels = { "Lav", "Mellem", "Høj", "Ultra" };

        /// <summary>High matches the PC URP asset as it was before the settings existed, so nothing changes by default.</summary>
        public static GraphicsProfile For(GraphicsQuality quality)
        {
            switch (quality)
            {
                case GraphicsQuality.Low:
                    return new GraphicsProfile(0.75f, 1, 25f, 1, 1024, false, false, 0.7f);
                case GraphicsQuality.Medium:
                    return new GraphicsProfile(1f, 1, 35f, 2, 1024, false, false, 1f);
                case GraphicsQuality.Ultra:
                    return new GraphicsProfile(1f, 4, 80f, 4, 4096, true, true, 2f);
                default:
                    return new GraphicsProfile(1f, 1, 50f, 4, 2048, true, true, 1f);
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

        public static string FpsCapLabel(int cap) => cap <= 0 ? "Ingen" : cap.ToString();
    }
}
