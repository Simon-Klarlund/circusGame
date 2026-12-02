using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Builds the grey-box townsfolk of Braila (#74) on every machine, like the easter-egg houses.
    /// Each figure is a <see cref="CharacterAvatar"/> with a fixed look (like the cellmates, #396), an invisible capsule collider and
    /// one prop built from primitives that says who they are: a rod and bucket, a bread basket, an accordion. <see cref="TownsfolkView"/>
    /// hides them at night and turns them to the local player. No art assets (Peter is working on those).
    /// </summary>
    public static class TownsfolkLevel
    {
        static readonly Color k_Rod = new Color(0.40f, 0.30f, 0.18f);
        static readonly Color k_Bucket = new Color(0.55f, 0.57f, 0.60f);
        static readonly Color k_Apron = new Color(0.90f, 0.88f, 0.82f);
        static readonly Color k_Basket = new Color(0.66f, 0.50f, 0.28f);
        static readonly Color k_Bread = new Color(0.82f, 0.62f, 0.32f);
        static readonly Color k_Accordion = new Color(0.70f, 0.15f, 0.15f);
        static readonly Color k_Bellows = new Color(0.92f, 0.90f, 0.85f);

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
                        Body(figure, FisherLook());
                        var rod = GreyboxShapes.Part(PrimitiveType.Cylinder, "Rod", figure.transform, new Vector3(0.38f, 1.5f, 0.3f), new Vector3(0.04f, 1.2f, 0.04f), Get(k_Rod));
                        rod.transform.localRotation = Quaternion.Euler(25f, 0f, -10f);
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Bucket", figure.transform, new Vector3(-0.55f, 0.2f, 0.2f), new Vector3(0.35f, 0.2f, 0.35f), Get(k_Bucket), true);
                        break;
                    case Townsperson.Baker:
                        Body(figure, BakerLook());
                        GreyboxShapes.Part(PrimitiveType.Cube, "Apron", figure.transform, new Vector3(0f, 0.85f, 0.29f), new Vector3(0.5f, 0.8f, 0.04f), Get(k_Apron));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Basket", figure.transform, new Vector3(0.42f, 1.0f, 0.25f), new Vector3(0.42f, 0.2f, 0.3f), Get(k_Basket));
                        for (var i = 0; i < 3; i++)
                        {
                            GreyboxShapes.Part(PrimitiveType.Sphere, $"Covrig {i + 1}", figure.transform, new Vector3(0.3f + 0.12f * i, 1.14f, 0.25f), new Vector3(0.12f, 0.07f, 0.12f), Get(k_Bread));
                        }

                        break;
                    default:
                        Body(figure, PetruLook());
                        GreyboxShapes.Part(PrimitiveType.Cube, "Accordion left", figure.transform, new Vector3(-0.22f, 1.05f, 0.38f), new Vector3(0.14f, 0.36f, 0.26f), Get(k_Accordion));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Bellows", figure.transform, new Vector3(0f, 1.05f, 0.38f), new Vector3(0.3f, 0.32f, 0.22f), Get(k_Bellows));
                        GreyboxShapes.Part(PrimitiveType.Cube, "Accordion right", figure.transform, new Vector3(0.22f, 1.05f, 0.38f), new Vector3(0.14f, 0.36f, 0.26f), Get(k_Accordion));
                        break;
                }
            }

            return figures;
        }

        /// <summary>An avatar with a fixed look, and the capsule collider the old body had so players and the truck bump into townsfolk.</summary>
        static void Body(GameObject figure, CharacterAppearance look)
        {
            figure.AddComponent<CharacterAvatar>().Show(look, SicknessState.Healthy);
            var collider = figure.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.9f, 0f);
            collider.height = 1.8f;
            collider.radius = 0.35f;
        }

        /// <summary>Vasile: weathered, grey moustache, brown flat cap.</summary>
        static CharacterAppearance FisherLook()
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.6f)
                .With(AppearanceChoice.SkinTone, 2)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.Short)
                .With(AppearanceChoice.HairColor, 4)
                .With(AppearanceChoice.FacialHair, (int)FacialHair.Moustache)
                .With(AppearanceExtras.None.WithHat(Hat.FlatCap).WithHatColor(7));
        }

        /// <summary>Rodica: rosy cheeks, brown top knot and a gold neck scarf.</summary>
        static CharacterAppearance BakerLook()
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.75f)
                .With(AppearanceChoice.SkinTone, 5)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.TopKnot)
                .With(AppearanceChoice.HairColor, 1)
                .With(AppearanceExtras.None.WithAccessory(Accessory.Scarf));
        }

        /// <summary>Old Petru: thin, white beard, round glasses and a black flat cap.</summary>
        static CharacterAppearance PetruLook()
        {
            return CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.3f)
                .With(AppearanceChoice.SkinTone, 6)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.Short)
                .With(AppearanceChoice.HairColor, 5)
                .With(AppearanceChoice.FacialHair, (int)FacialHair.Beard)
                .With(AppearanceExtras.None.WithHat(Hat.FlatCap).WithHatColor(2).WithAccessory(Accessory.RoundGlasses));
        }
    }
}
