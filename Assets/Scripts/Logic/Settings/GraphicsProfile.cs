namespace CircusGame.Settings
{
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
}
