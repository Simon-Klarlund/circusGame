using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The one place that points at the third-party art the game uses (textures, skies, models), so runtime code can
    /// find it without scene references. The asset lives at <c>Assets/Resources/ArtLibrary.asset</c>. Every field may be
    /// empty: the dressing code then leaves the grey-box look in place instead of failing.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtLibrary", menuName = "Circus Game/Art Library")]
    public sealed class ArtLibrary : ScriptableObject
    {
        const string k_ResourcePath = "ArtLibrary";

        [Header("Surfaces (diffuse textures, tiled in world metres)")]
        [SerializeField] Texture2D m_DryMud;
        [SerializeField] Texture2D m_CorrugatedIron;
        [SerializeField] Texture2D m_WeatheredPlanks;
        [SerializeField] Texture2D m_Planks;
        [SerializeField] Texture2D m_RustyMetal;
        [SerializeField] Texture2D m_RustyPaint;
        [SerializeField] Texture2D m_Plaster;
        [SerializeField] Texture2D m_Brick;
        [SerializeField] Texture2D m_Hessian;
        [SerializeField] Texture2D m_Cobblestone;
        [SerializeField] Texture2D m_Sawdust;
        [SerializeField] Texture2D m_Fabric;

        [Header("Skies (Skybox/Cubemap materials; Unity imports the HDRIs as cubemaps)")]
        [SerializeField] Material m_DaySky;
        [SerializeField] Material m_NightSky;

        [Header("Models")]
        [SerializeField] GameObject m_Truck;
        [SerializeField] GameObject m_TruckWheel;
        [SerializeField] GameObject[] m_Buildings = new GameObject[0];
        [SerializeField] GameObject[] m_Trees = new GameObject[0];
        [SerializeField] GameObject[] m_StreetCars = new GameObject[0];

        [Tooltip("Props looked up by name; the names are in PropNames.")]
        [SerializeField] NamedModel[] m_Props = new NamedModel[0];

        [Header("Sounds")]
        [SerializeField] AudioClip[] m_Footsteps = new AudioClip[0];
        [SerializeField] AudioClip[] m_WoodFootsteps = new AudioClip[0];
        [SerializeField] AudioClip[] m_SplatSounds = new AudioClip[0];
        [SerializeField] AudioClip[] m_GlassSounds = new AudioClip[0];
        [SerializeField] AudioClip[] m_CymbalSounds = new AudioClip[0];

        [Header("Particle textures (white on transparent, tinted per effect)")]
        [SerializeField] Texture2D m_SmokeParticle;
        [SerializeField] Texture2D m_ConfettiParticle;
        [SerializeField] Texture2D m_SparkParticle;
        [SerializeField] Texture2D m_FlameParticle;
        [SerializeField] Texture2D m_DustParticle;

        static ArtLibrary s_Loaded;
        static bool s_Tried;

        public Texture2D DryMud => m_DryMud;
        public Texture2D CorrugatedIron => m_CorrugatedIron;
        public Texture2D WeatheredPlanks => m_WeatheredPlanks;
        public Texture2D Planks => m_Planks;
        public Texture2D RustyMetal => m_RustyMetal;
        public Texture2D RustyPaint => m_RustyPaint;
        public Texture2D Plaster => m_Plaster;
        public Texture2D Brick => m_Brick;
        public Texture2D Hessian => m_Hessian;
        public Texture2D Cobblestone => m_Cobblestone;
        public Texture2D Sawdust => m_Sawdust;
        public Texture2D Fabric => m_Fabric;

        public Material DaySky => m_DaySky;
        public Material NightSky => m_NightSky;

        public GameObject Truck => m_Truck;
        public GameObject TruckWheel => m_TruckWheel;
        public GameObject[] Buildings => m_Buildings;
        public GameObject[] Trees => m_Trees;
        public GameObject[] StreetCars => m_StreetCars;
        public NamedModel[] Props => m_Props;

        public AudioClip[] Footsteps => m_Footsteps;
        public AudioClip[] WoodFootsteps => m_WoodFootsteps;
        public AudioClip[] SplatSounds => m_SplatSounds;
        public AudioClip[] GlassSounds => m_GlassSounds;
        public AudioClip[] CymbalSounds => m_CymbalSounds;

        public Texture2D SmokeParticle => m_SmokeParticle;
        public Texture2D ConfettiParticle => m_ConfettiParticle;
        public Texture2D SparkParticle => m_SparkParticle;
        public Texture2D FlameParticle => m_FlameParticle;
        public Texture2D DustParticle => m_DustParticle;

        /// <summary>A random clip from <paramref name="clips"/>, or null if there are none.</summary>
        public static AudioClip Pick(AudioClip[] clips)
        {
            return clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null;
        }

        /// <summary>The prop called <paramref name="name"/> (see <see cref="PropNames"/>), or null if it isn't in the library.</summary>
        public GameObject Prop(string name)
        {
            foreach (var prop in m_Props)
            {
                if (prop.Name == name)
                {
                    return prop.Model;
                }
            }

            return null;
        }

        /// <summary>The library from Resources, or null if it is missing (then everything stays grey-box).</summary>
        public static ArtLibrary Load()
        {
            if (!s_Tried)
            {
                s_Tried = true;
                s_Loaded = Resources.Load<ArtLibrary>(k_ResourcePath);
                if (s_Loaded == null)
                {
                    Debug.LogWarning($"No {nameof(ArtLibrary)} at Resources/{k_ResourcePath}; the world keeps the grey-box look.");
                }
            }

            return s_Loaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Loaded = null;
            s_Tried = false;
        }
    }
}
