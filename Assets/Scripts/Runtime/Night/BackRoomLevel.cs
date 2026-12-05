using System.Collections.Generic;
using CircusGame.Art;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Builds the back room behind the starter tent in grey boxes (#29): walls with a door on the east side, a warm
    /// lamp and the stations as tagged boxes. Like <see cref="CircusGame.World.GreyboxLevel"/>, every machine builds
    /// the same static geometry locally; the state of the stations is synced by <see cref="BackRoomNetwork"/>.
    /// Kept out of <c>GreyboxLevel</c> and the scene so milestone 2 can change those at the same time.
    /// </summary>
    public static class BackRoomLevel
    {
        /// <summary>Centre of the room's floor. The tent drum ends at z = 19 and the yard's north wall is at z = 30.</summary>
        public static readonly Vector3 Center = new Vector3(0f, 0f, 24.75f);

        /// <summary>How far from a station's centre a player may be and still use it. Checked on the server.</summary>
        public const float UseDistance = 3.5f;

        const float k_HalfWidth = 8f;
        const float k_SouthZ = 20f;
        const float k_NorthZ = 29.5f;
        const float k_WallHeight = 3f;
        const float k_WallThickness = 0.3f;
        const float k_DoorSouthZ = 22.5f;
        const float k_DoorNorthZ = 25f;

        static readonly Color k_Wall = new Color(0.46f, 0.40f, 0.36f);
        static readonly Color k_Floor = new Color(0.36f, 0.31f, 0.27f);
        static readonly Color k_Shelf = new Color(0.55f, 0.42f, 0.28f);
        static readonly Color k_Bench = new Color(0.62f, 0.56f, 0.46f);
        static readonly Color k_Bowl = new Color(0.80f, 0.78f, 0.72f);
        static readonly Color k_Cherry = new Color(0.95f, 0.55f, 0.65f);
        static readonly Color k_Chili = new Color(0.85f, 0.18f, 0.12f);
        static readonly Color k_WizardDust = new Color(0.62f, 0.38f, 0.90f);
        static readonly Color k_Soil = new Color(0.30f, 0.22f, 0.15f);
        static readonly Color k_Seeds = new Color(0.78f, 0.70f, 0.40f);
        static readonly Color k_Rack = new Color(0.50f, 0.38f, 0.24f);
        static readonly Color k_Machine = new Color(0.45f, 0.50f, 0.55f);
        static readonly Color k_Hatch = new Color(0.30f, 0.24f, 0.20f);
        static readonly Color k_CigarBench = new Color(0.40f, 0.26f, 0.18f);
        static readonly Color k_Lamp = new Color(1f, 0.78f, 0.52f);

        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Back room (night factory)");
            var materials = new Dictionary<Color, Material>();
            Material Get(Color color) => GetMaterial(baseMaterial, materials, color);

            // A thin floor on top of the yard ground so the room reads as a place of its own.
            var length = k_NorthZ - k_SouthZ;
            var midZ = (k_SouthZ + k_NorthZ) * 0.5f;
            Box(root, "Floor", new Vector3(0f, 0.01f, midZ), new Vector3(k_HalfWidth * 2f, 0.02f, length), Get(k_Floor));

            var wall = Get(k_Wall);
            Box(root, "Wall South", new Vector3(0f, k_WallHeight * 0.5f, k_SouthZ),
                new Vector3(k_HalfWidth * 2f, k_WallHeight, k_WallThickness), wall);
            Box(root, "Wall West", new Vector3(-k_HalfWidth, k_WallHeight * 0.5f, midZ),
                new Vector3(k_WallThickness, k_WallHeight, length), wall);

            // East wall with a door gap facing the path around the tent.
            var southPart = k_DoorSouthZ - k_SouthZ;
            var northPart = k_NorthZ - k_DoorNorthZ;
            Box(root, "Wall East (south)", new Vector3(k_HalfWidth, k_WallHeight * 0.5f, k_SouthZ + southPart * 0.5f),
                new Vector3(k_WallThickness, k_WallHeight, southPart), wall);
            Box(root, "Wall East (north)", new Vector3(k_HalfWidth, k_WallHeight * 0.5f, k_DoorNorthZ + northPart * 0.5f),
                new Vector3(k_WallThickness, k_WallHeight, northPart), wall);
            Box(root, "Door lintel", new Vector3(k_HalfWidth, k_WallHeight - 0.4f, (k_DoorSouthZ + k_DoorNorthZ) * 0.5f),
                new Vector3(k_WallThickness, 0.8f, k_DoorNorthZ - k_DoorSouthZ), wall);

            // Until the big top room is bought the blending and rolling stations stand inside the parked caravan instead (CaravanLayout).

            // Stations. Later stations (blending, rolling, packing) go along the south wall.
            Station(root, FactoryTarget.TobaccoShelf, "Tobacco shelf", new Vector3(-6.4f, 0.75f, 28.6f),
                new Vector3(2.4f, 1.5f, 1f), Get(k_Shelf));
            Station(root, FactoryTarget.Workbench, "Workbench", new Vector3(3.5f, 0.45f, 28.5f),
                new Vector3(4f, 0.9f, 1.4f), Get(k_Bench));

            // Blending table along the south wall (#31): the bowl in the middle, a jar of each additive beside it.
            Box(root, "Blending table", new Vector3(-4.5f, 0.45f, 20.9f), new Vector3(3.2f, 0.9f, 1.2f), Get(k_Bench));
            Station(root, FactoryTarget.BlendBowl, "Blending bowl", new Vector3(-4.5f, 1.0f, 20.9f),
                new Vector3(0.6f, 0.2f, 0.6f), Get(k_Bowl));
            Station(root, FactoryTarget.CherryJar, "Jar: cherry", new Vector3(-5.7f, 1.07f, 21.0f),
                new Vector3(0.3f, 0.35f, 0.3f), Get(k_Cherry));
            Station(root, FactoryTarget.ChiliJar, "Jar: chili", new Vector3(-3.6f, 1.07f, 21.0f),
                new Vector3(0.3f, 0.35f, 0.3f), Get(k_Chili));
            Station(root, FactoryTarget.WizardDustJar, "Jar: wizard dust", new Vector3(-3.1f, 1.07f, 21.0f),
                new Vector3(0.3f, 0.35f, 0.3f), Get(k_WizardDust));

            // The jars and the bowl get generated models with labels (#450); the cubes stay as the stations' colliders.
            StationModels.Dress(root.transform.Find("Blending bowl"), "bowl", ItemMeshes.Bowl, baseMaterial);
            StationModels.Dress(root.transform.Find("Jar: cherry"), "jar cherry",
                () => ItemMeshes.Jar(StationModels.ToRgb(k_Cherry), "CHERRY", LogoShape.Ring), baseMaterial);
            StationModels.Dress(root.transform.Find("Jar: chili"), "jar chili",
                () => ItemMeshes.Jar(StationModels.ToRgb(k_Chili), "CHILI", LogoShape.Diamond), baseMaterial);
            StationModels.Dress(root.transform.Find("Jar: wizard dust"), "jar dust",
                () => ItemMeshes.Jar(StationModels.ToRgb(k_WizardDust), "DUST", LogoShape.Star), baseMaterial);

            // Rolling table and pack holder along the south wall (#30).
            Station(root, FactoryTarget.RollingTable, "Rolling table", new Vector3(1f, 0.45f, 20.9f),
                new Vector3(2.4f, 0.9f, 1.2f), Get(k_Bench));
            Station(root, FactoryTarget.PackHolder, "Pack holder", new Vector3(3.1f, 0.55f, 20.9f),
                new Vector3(0.8f, 1.1f, 0.8f), Get(k_Shelf));

            // Growing and drying (#37, choice GD-1: in the back room, not on the truck bed). A free seed tray and four plant
            // boxes along the west wall, the drying rack on the north wall.
            Station(root, FactoryTarget.SeedTray, "Seed tray", new Vector3(-7.2f, 0.45f, 21.7f),
                new Vector3(0.8f, 0.9f, 0.9f), Get(k_Seeds));
            for (var i = 0; i < GrowTuning.PlantBoxCount; i++)
            {
                Station(root, (FactoryTarget)((int)FactoryTarget.PlantBox1 + i), $"Plant box {i + 1}", new Vector3(-7.1f, 0.25f, 23.2f + i * 1.4f),
                    new Vector3(1.0f, 0.5f, 1.2f), Get(k_Soil));
            }

            Station(root, FactoryTarget.DryingRack, "Drying rack", new Vector3(-1f, 1.0f, 28.8f),
                new Vector3(3f, 1.6f, 0.4f), Get(k_Rack));

            // Expansions from the phone shop (#38, UD-1 to UD-3). They are built here like everything else, but
            // ExpansionView hides the machine and the secret hatch until the crew has bought them.
            Station(root, FactoryTarget.RollingMachine, "Rolling machine", new Vector3(-1.2f, 0.55f, 20.9f),
                new Vector3(1.0f, 1.1f, 0.9f), Get(k_Machine));
            Station(root, FactoryTarget.SecretRoom, "Secret room hatch", new Vector3(7.0f, 0.8f, 28.7f),
                new Vector3(1.2f, 1.6f, 0.8f), Get(k_Hatch));

            // The cigar bench (#46, CG-2) in the free south-east corner, just south of the door. Hidden until bought.
            Station(root, FactoryTarget.CigarBench, "Cigar bench", new Vector3(5.8f, 0.45f, 20.9f),
                new Vector3(1.6f, 0.9f, 1.0f), Get(k_CigarBench));

            // Roof (#385): a flat slab on top of the walls so the night sky is not overhead.
            Box(root, "Roof", new Vector3(0f, k_WallHeight + 0.05f, midZ),
                new Vector3(k_HalfWidth * 2f + k_WallThickness, 0.1f, length + k_WallThickness), Get(k_Floor));

            // Two warm hanging bulbs (#385, K12): one over the big room, one over the east half.
            // The real light sits above the bulb mesh, not at it, and stays modest, so the bulb does not bloom (#386).
            var bulbMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            var bulb = bulbMaterial != null ? new Material(bulbMaterial) { name = "Back room bulb", color = k_Lamp * 1.1f } : null;
            var cord = Get(new Color(0.08f, 0.07f, 0.06f)); // the bare primitive's default material has no shader in a build (MaterialGuard's "Lamp cord")
            Lamp(root, new Vector3(-3f, 0f, midZ), bulb, cord);
            Lamp(root, new Vector3(5.2f, 0f, midZ), bulb, cord);

            return root;
        }

        static void Lamp(GameObject root, Vector3 xz, Material bulb, Material cordMaterial)
        {
            var lamp = new GameObject("Lamp");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(xz.x, 2.85f, xz.z);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = k_Lamp;
            light.range = 9f;
            light.intensity = 1.8f;
            light.shadows = LightShadows.None;

            var cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cord.name = "Lamp cord";
            cord.transform.SetParent(root.transform, false);
            cord.transform.localPosition = new Vector3(xz.x, 2.7f, xz.z);
            cord.transform.localScale = new Vector3(0.03f, 0.25f, 0.03f);
            Object.Destroy(cord.GetComponent<Collider>());
            if (cordMaterial != null)
            {
                cord.GetComponent<Renderer>().sharedMaterial = cordMaterial;
            }

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Lamp bulb";
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localPosition = new Vector3(xz.x, 2.4f, xz.z);
            sphere.transform.localScale = Vector3.one * 0.22f;
            Object.Destroy(sphere.GetComponent<Collider>());
            var renderer = sphere.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (bulb != null)
            {
                renderer.sharedMaterial = bulb;
            }
        }

        internal static void Station(GameObject parent, FactoryTarget target, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = Box(parent, name, position, size, material);
            box.isStatic = false;
            box.AddComponent<FactoryTargetMarker>().Initialize(target);
        }

        internal static GameObject Box(GameObject parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.isStatic = true;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = material;
            }

            return box;
        }

        internal static Material GetMaterial(Material baseMaterial, Dictionary<Color, Material> cache, Color color)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            if (!cache.TryGetValue(color, out var material))
            {
                material = new Material(baseMaterial) { name = $"Back room {ColorUtility.ToHtmlStringRGB(color)}" };
                if (material.HasProperty(k_BaseColorId))
                {
                    material.SetColor(k_BaseColorId, color);
                }
                else
                {
                    material.color = color;
                }

                cache.Add(color, material);
            }

            return material;
        }
    }
}
