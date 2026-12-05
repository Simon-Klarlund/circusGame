using CircusGame.Show;
using CircusGame.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The far backdrop beyond Braila's 2 x 2 km island (#407, CH-4, #442; the island itself is <c>CountrysideLevel</c>, the water round it
    /// <c>BrailaWaterLevel</c>): flat land out to the horizon on every side of the water (the mainland south of the causeway, the north bank,
    /// the far bank of the Danube, the land west of the salt lake), tall hills in two loops beyond the water and low hills on the far bank,
    /// poplar lines along the road in on the mainland, and a few distant rooftops. The city's haze fog (<c>SkyAtmosphere</c>) melts it into
    /// the sky, so no edge of the world shows. No colliders, shared materials and one static batch; the solid houses inside the island are
    /// <c>BrailaHouses</c>. Same on every client (fixed seed).
    /// </summary>
    public static class BrailaBackdrop
    {
        const float k_GroundExtent = 2600f; // the backdrop's ground runs this far from the origin in every direction
        const float k_GroundY = -0.15f; // a little below the town's ground so the two never fight
        const float k_HazeShare = 0.25f; // far colours lean towards the fog colour before the fog does the rest

        public static GameObject Build(ArtLibrary art, CityPalette palette)
        {
            if (art == null)
            {
                return null;
            }

            var root = new GameObject("Braila backdrop");

            // Flat land out to the far clip (from the arrival flyover the town floated on the sky photo's ground, #346), in pieces cut
            // round the water so no ground lies under a lake or the river; the island has its own ground.
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var baseMaterial = renderer != null ? renderer.sharedMaterial : null;

            var pieces = BrailaWater.GroundPieces(k_GroundExtent);
            for (var i = 0; i < pieces.Count; i++)
            {
                Ground(root, art, palette, "Outskirts ground " + i, pieces[i], baseMaterial);
            }

            if (baseMaterial == null)
            {
                return root;
            }

            var fog = palette.DayFog;
            var hillNear = Haze(baseMaterial, new Color(0.62f, 0.55f, 0.36f), fog, "Far hill dry");
            var hillGreen = Haze(baseMaterial, new Color(0.45f, 0.52f, 0.34f), fog, "Far hill green");
            var poplar = Haze(baseMaterial, new Color(0.30f, 0.42f, 0.27f), fog, "Far poplar");
            var roof = Haze(baseMaterial, palette.Facades.Length > 2 ? palette.Facades[2] : new Color(0.64f, 0.31f, 0.16f), fog, "Far roof");
            var walls = new Material[Mathf.Min(3, Mathf.Max(1, palette.Facades.Length))];
            for (var i = 0; i < walls.Length; i++)
            {
                walls[i] = Haze(baseMaterial, palette.Facades.Length > 0 ? palette.Facades[i] : Color.white, fog, $"Far wall {i}");
            }

            var hills = BrailaFarBackdrop.Hills();
            hills.AddRange(BrailaFarBackdrop.FarBankHills());
            for (var i = 0; i < hills.Count; i++)
            {
                var site = hills[i];
                var scale = new Vector3(site.Radius, site.Height + 1f, site.Radius);
                Piece(root, "Far hill", FarBackdropMeshes.Dome, i % 2 == 0 ? hillNear : hillGreen, new Vector3(site.X, -1f, site.Z), scale, 0f);
            }

            foreach (var site in BrailaFarBackdrop.Poplars())
            {
                Piece(root, "Far poplar", FarBackdropMeshes.Poplar, poplar, new Vector3(site.X, 0f, site.Z),
                    new Vector3(site.Radius, site.Height, site.Radius), 0f);
            }

            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var houses = BrailaFarBackdrop.Rooftops();
            for (var i = 0; i < houses.Count; i++)
            {
                var site = houses[i];
                var width = site.Radius * 2f;
                Piece(root, "Far house", cube, walls[i % walls.Length], new Vector3(site.X, site.Height * 0.5f, site.Z),
                    new Vector3(width, site.Height, width * 0.8f), site.Yaw);
                Piece(root, "Far roof", FarBackdropMeshes.Roof, roof, new Vector3(site.X, site.Height, site.Z),
                    new Vector3(width * 1.1f, site.Height * 0.45f, width * 0.88f), site.Yaw);
            }

            StaticBatchingUtility.Combine(root);
            return root;
        }

        static void Ground(GameObject root, ArtLibrary art, CityPalette palette, string name, TownRect rect, Material baseMaterial)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            Object.Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(root.transform, false);
            ground.transform.localPosition = new Vector3((rect.MinX + rect.MaxX) * 0.5f, k_GroundY, (rect.MinZ + rect.MaxZ) * 0.5f);
            ground.transform.localScale = new Vector3((rect.MaxX - rect.MinX) / 10f, 1f, (rect.MaxZ - rect.MinZ) / 10f);
            if (baseMaterial != null)
            {
                ground.GetComponent<MeshRenderer>().sharedMaterial = baseMaterial; // the primitive's default material isn't in a player build
            }

            SurfaceSkin.Apply(ground.GetComponent<MeshRenderer>(), art.DryMud, palette.Dust, 0.5f); // tiling reads the scale; a plane is 10 m, so 5 m tiles
        }

        static Material Haze(Material baseMaterial, Color colour, Color fog, string name) =>
            GreyboxShapes.Tinted(baseMaterial, Color.Lerp(colour, fog, k_HazeShare), name);

        static void Piece(GameObject root, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, float yaw)
        {
            var piece = new GameObject(name);
            piece.isStatic = true;
            piece.transform.SetParent(root.transform, false);
            piece.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            piece.transform.localScale = scale;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = piece.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }
}
