using CircusGame.Bootstrap;
using CircusGame.Player;
using CircusGame.Vehicles;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Lays the free CC0 art (<see cref="ArtLibrary"/>) over the grey-box world in the Braila style (AD1/AD2): textures on
    /// the yard and arena, the town backdrop, the sky and fog, a screen grade that follows the time of day, floating dust, night lights, show effects, footsteps, and the truck model once the networked truck spawns.
    /// It installs itself after the scene loads instead of being added in <see cref="GameBootstrap"/>, so it doesn't
    /// conflict with gameplay work in that file. All of it is local decoration; nothing here is networked.
    /// </summary>
    public sealed class ArtDressing : MonoBehaviour
    {
        const float k_TruckPollSeconds = 0.5f;

        ArtLibrary m_Art;
        float m_NextTruckPoll;

        /// <summary>The city whose look is applied. Only Braila is playable (K7).</summary>
        public CityPalette Palette { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<ArtDressing>() != null)
            {
                return;
            }

            var bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled)
            {
                return;
            }

            var art = ArtLibrary.Load();
            if (art == null)
            {
                return;
            }

            new GameObject("Art Dressing").AddComponent<ArtDressing>().Initialize(art, CityPalette.For(TourRoute.BrailaId));
        }

        public void Initialize(ArtLibrary art, CityPalette palette)
        {
            m_Art = art;
            Palette = palette;

            YardDressing.Apply(art, palette);
            BigTopCanvas.Build(art);
            BigTopEntrance.Build(art);
            BigTopInterior.Build(art);
            var backdrop = BrailaBackdrop.Build(art, palette);
            BrailaHouses.Build(art, palette);
            BrailaLandmarks.Build(palette);
            LotDressing.Build();
            PropDressing.Apply(art, palette);
            gameObject.AddComponent<SkyAtmosphere>().Initialize(art, palette);
            gameObject.AddComponent<ScreenGrade>().Initialize(palette);
            gameObject.AddComponent<DustMotes>().Initialize(art, palette);
            new GameObject("Ground mist").AddComponent<GroundMist>().Initialize(art);
            gameObject.AddComponent<ShowEffects>().Initialize(art, palette);
            gameObject.AddComponent<NightLights>().Initialize(art);
            gameObject.AddComponent<BrailaStreetLife>().Initialize();
            gameObject.AddComponent<TownWindows>().Initialize(backdrop, BrailaHouses.Placed);
            gameObject.AddComponent<TownSmoke>().Initialize(art, backdrop, BrailaHouses.Placed);
            gameObject.AddComponent<ShowSpotlight>().Initialize();
            gameObject.AddComponent<FlagWind>().Initialize();
            gameObject.AddComponent<CrowFlock>();

            // Magenta guard (#456): once now and once after the other installers have built their parts.
            RepairMaterials();
            Invoke(nameof(RepairMaterials), 3f);
        }

        void RepairMaterials() => MaterialGuard.Repair(BrailaLandmarks.FindGreyboxMaterial());

        void Update()
        {
            // Players and the truck are spawned by the network when a session starts (and again after leaving and hosting anew).
            if (Time.unscaledTime < m_NextTruckPoll)
            {
                return;
            }

            m_NextTruckPoll = Time.unscaledTime + k_TruckPollSeconds;
            foreach (var player in FindObjectsByType<FirstPersonPlayer>(FindObjectsSortMode.None))
            {
                if (!player.TryGetComponent<FootstepAudio>(out _))
                {
                    player.gameObject.AddComponent<FootstepAudio>().Initialize(m_Art);
                }
            }

            var truck = TruckController.Current;
            if (truck != null && !truck.TryGetComponent<TruckSkin>(out _))
            {
                truck.gameObject.AddComponent<TruckSkin>();
            }

            if (truck != null && !truck.TryGetComponent<TruckLivery>(out _))
            {
                truck.gameObject.AddComponent<TruckLivery>();
            }

            if (truck != null && !truck.TryGetComponent<TruckLights>(out _))
            {
                truck.gameObject.AddComponent<TruckLights>();
            }

            if (truck != null && !truck.TryGetComponent<TruckExhaust>(out _))
            {
                truck.gameObject.AddComponent<TruckExhaust>().Initialize(m_Art);
            }
        }
    }
}
