using System.Collections.Generic;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Builds the grey-box townsfolk of Braila (#74) from primitives, on every machine, like the easter-egg houses.
    /// Each figure is a capsule body with a solid collider, a head with a face (CH-10: eyes and a nose, not a blob) and
    /// one prop that says who they are: a rod and bucket, a bread basket, an accordion. <see cref="TownsfolkView"/>
    /// hides them at night and turns them to the local player. No art assets (Peter is working on those).
    /// </summary>
    public static class TownsfolkLevel
    {
        static readonly Color k_Skin = new Color(0.80f, 0.63f, 0.52f);
        static readonly Color k_Eye = new Color(0.08f, 0.07f, 0.07f);
        static readonly Color k_FisherCoat = new Color(0.28f, 0.36f, 0.30f);
        static readonly Color k_FisherHat = new Color(0.55f, 0.50f, 0.32f);
        static readonly Color k_Rod = new Color(0.40f, 0.30f, 0.18f);
        static readonly Color k_Bucket = new Color(0.55f, 0.57f, 0.60f);
        static readonly Color k_BakerDress = new Color(0.62f, 0.28f, 0.22f);
        static readonly Color k_Apron = new Color(0.90f, 0.88f, 0.82f);
        static readonly Color k_Scarf = new Color(0.85f, 0.70f, 0.25f);
        static readonly Color k_Basket = new Color(0.66f, 0.50f, 0.28f);
        static readonly Color k_Bread = new Color(0.82f, 0.62f, 0.32f);
        static readonly Color k_PetruCoat = new Color(0.22f, 0.22f, 0.30f);
        static readonly Color k_Cap = new Color(0.15f, 0.15f, 0.17f);
        static readonly Color k_Accordion = new Color(0.70f, 0.15f, 0.15f);
        static readonly Color k_Bellows = new Color(0.92f, 0.90f, 0.85f);
        static readonly Color k_Beard = new Color(0.85f, 0.85f, 0.82f);

        /// <summary>The name of a townsperson's root object, which <see cref="TownsfolkView"/> looks up.</summary>
        public static string FigureName(Townsperson npc) => $"Townsperson {npc}";

        /// <summary>Builds every townsperson under one root and returns the figures by townsperson.</summary>
        public static Dictionary<Townsperson, GameObject> Build(Material baseMaterial)
        {
            var root = new GameObject("Townsfolk");
            var figures = new Dictionary<Townsperson, GameObject>();
            Material Get(Color color) => GreyboxShapes.Tinted(baseMaterial, color, $"Townsfolk {ColorUtility.ToHtmlStringRGB(color)}");

            foreach (var npc in TownsfolkCatalog.All)
            {
                var figure = new GameObject(FigureName(npc));
                figure.transform.SetParent(root.transform, false);
                figure.transform.SetPositionAndRotation(TownsfolkLocations.PositionOf(npc), Quaternion.Euler(0f, TownsfolkCatalog.Yaw(npc), 0f));
                figures[npc] = figure;

                switch (npc)
                {
                    case Townsperson.Fisherman:
                        Body(figure, Get(k_FisherCoat), Get);
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Hat", figure.transform, new Vector3(0f, 1.98f, 0f), new Vector3(0.55f, 0.06f, 0.55f), Get(k_FisherHat));
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Hat top", figure.transform, new Vector3(0f, 2.06f, 0f), new Vector3(0.32f, 0.08f, 0.32f), Get(k_FisherHat));
                        var rod = GreyboxShapes.Part(PrimitiveType.Cylinder, "Rod", figure.transform, new Vector3(0.38f, 1.5f, 0.3f), new Vector3(0.04f, 1.2f, 0.04f), Get(k_Rod));
                        rod.transform.localRotation = Quaternion.Euler(25f, 0f, -10f);
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Bucket", figure.transform, new Vector3(-0.55f, 0.2f, 0.2f), new Vector3(0.35f, 0.2f, 0.35f), Get(k_Bucket), true);
                        break;
                    case Townsperson.Baker:
                        Body(figure, Get(k_BakerDress), Get);
                        GreyboxShapes.Part(PrimitiveType.Cube, "Apron", figure.transform, new Vector3(0f, 0.85f, 0.29f), new Vector3(0.5f, 0.8f, 0.04f), Get(k_Apron));
                        GreyboxShapes.Part(PrimitiveType.Sphere, "Head scarf", figure.transform, new Vector3(0f, 1.86f, -0.03f), new Vector3(0.48f, 0.4f, 0.48f), Get(k_Scarf));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Basket", figure.transform, new Vector3(0.42f, 1.0f, 0.25f), new Vector3(0.42f, 0.2f, 0.3f), Get(k_Basket));
                        for (var i = 0; i < 3; i++)
                        {
                            GreyboxShapes.Part(PrimitiveType.Sphere, $"Covrig {i + 1}", figure.transform, new Vector3(0.3f + 0.12f * i, 1.14f, 0.25f), new Vector3(0.12f, 0.07f, 0.12f), Get(k_Bread));
                        }

                        break;
                    default:
                        Body(figure, Get(k_PetruCoat), Get);
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Cap", figure.transform, new Vector3(0f, 1.97f, 0.02f), new Vector3(0.44f, 0.06f, 0.46f), Get(k_Cap));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Beard", figure.transform, new Vector3(0f, 1.55f, 0.18f), new Vector3(0.3f, 0.16f, 0.1f), Get(k_Beard));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Accordion left", figure.transform, new Vector3(-0.22f, 1.05f, 0.38f), new Vector3(0.14f, 0.36f, 0.26f), Get(k_Accordion));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Bellows", figure.transform, new Vector3(0f, 1.05f, 0.38f), new Vector3(0.3f, 0.32f, 0.22f), Get(k_Bellows));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Accordion right", figure.transform, new Vector3(0.22f, 1.05f, 0.38f), new Vector3(0.14f, 0.36f, 0.26f), Get(k_Accordion));
                        break;
                }
            }

            return figures;
        }

        /// <summary>A standing body with a face looking along the figure's forward (+z).</summary>
        static void Body(GameObject figure, Material clothes, System.Func<Color, Material> get)
        {
            // The body keeps its capsule collider, so players and the truck bump into townsfolk instead of walking through.
            GreyboxShapes.Part(PrimitiveType.Capsule, "Body", figure.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 0.8f, 0.5f), clothes, true);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Head", figure.transform, new Vector3(0f, 1.75f, 0f), new Vector3(0.4f, 0.42f, 0.4f), get(k_Skin));
            GreyboxShapes.Part(PrimitiveType.Sphere, "Eye L", figure.transform, new Vector3(-0.08f, 1.8f, 0.18f), Vector3.one * 0.06f, get(k_Eye));
            GreyboxShapes.Part(PrimitiveType.Sphere, "Eye R", figure.transform, new Vector3(0.08f, 1.8f, 0.18f), Vector3.one * 0.06f, get(k_Eye));
            GreyboxShapes.Part(PrimitiveType.Sphere, "Nose", figure.transform, new Vector3(0f, 1.72f, 0.21f), new Vector3(0.07f, 0.08f, 0.09f), get(k_Skin));
        }
    }
}
