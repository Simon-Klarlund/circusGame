using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CircusGame.Character
{
    /// <summary>
    /// Grey-box character body built from primitives: torso, belly, hands and a head with eyes, brows, nose, mouth,
    /// ears, hair and beard. <see cref="Apply"/> moves and scales the parts from a <see cref="CharacterLook"/>, and
    /// <see cref="Tick"/> animates the sickness effects (shaking hands, sweat, cough puffs, splats). The comic particle
    /// effects come from <see cref="SicknessVfx"/>; the primitive puffs and splats here are its fallback.
    /// Nothing here collides with players or is networked; every machine builds its own copy from the synced look.
    /// Placeholder until real low-poly models with blend shapes replace it (AD1, M5).
    /// </summary>
    sealed class CharacterRig : IDisposable
    {
        const float k_HeadHeight = 1.6f;
        const float k_TorsoHeight = 1.45f;
        const int k_MaxSweatDrops = 4;
        const int k_MaxSplats = 25;
        const float k_SplatLifetime = 20f;
        const float k_PuffLifetime = 1.5f;
        const float k_ToothLifetime = 15f;
        const int k_MaxPaintParts = 6;
        const int k_MaxTrimParts = 6;

        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Color k_EyeWhite = new Color(0.96f, 0.95f, 0.92f);
        static readonly Color k_Dark = new Color(0.10f, 0.08f, 0.08f);
        static readonly Color k_Tooth = new Color(0.97f, 0.95f, 0.85f);
        static readonly Color k_Blood = new Color(0.70f, 0.04f, 0.04f);
        static readonly Color k_SweatColor = new Color(0.55f, 0.80f, 0.95f);
        static readonly Color k_Smoke = new Color(0.78f, 0.78f, 0.76f);
        static readonly Color k_Splat = new Color(0.40f, 0.26f, 0.10f);

        readonly Transform m_Owner;
        readonly GameObject m_Root;
        readonly List<Material> m_Materials = new List<Material>();
        readonly List<Renderer> m_Renderers = new List<Renderer>();
        readonly Material m_Base;
        readonly Material m_Skin;
        readonly Material m_Nose;
        readonly Material m_Shirt;
        readonly Material m_Hair;
        readonly Material m_Smoke;
        readonly Material m_Splat;
        readonly Material m_Tooth;
        readonly Material m_PaintWhite;
        readonly Material m_PaintAccent;
        readonly Material m_Costume;
        readonly Material m_Trim;
        readonly Material m_Dark;
        readonly Material m_HatMaterial;
        readonly Material m_Gold;
        readonly Material m_AccessoryMaterial;
        readonly SicknessVfx m_Vfx;

        // Hat, accessory and the newer hair, beard, paint and costume shapes (CU-1 to CU-3) are built on first use and
        // hidden when not worn, so a plain character doesn't carry dozens of unused primitives.
        readonly Dictionary<string, Transform> m_Pieces = new Dictionary<string, Transform>();
        readonly HashSet<Transform> m_UsedPieces = new HashSet<Transform>();

        readonly Transform m_Torso;
        readonly Transform m_Belly;
        readonly Transform m_HandLeft;
        readonly Transform m_HandRight;
        readonly Transform m_Head;
        readonly Transform m_HeadBall;
        readonly Transform m_Face;
        readonly Transform m_EarLeft;
        readonly Transform m_EarRight;
        readonly Transform m_EyeLeft;
        readonly Transform m_EyeRight;
        readonly Transform m_PupilLeft;
        readonly Transform m_PupilRight;
        readonly Transform m_BrowLeft;
        readonly Transform m_BrowRight;
        readonly Transform m_NoseBall;
        readonly Transform m_Mouth;
        readonly Transform m_Teeth;
        readonly Transform m_ToothGap;
        readonly Transform m_Moustache;
        readonly Transform m_Beard;
        readonly Transform m_HairCap;
        readonly Transform m_Mohawk;
        readonly Transform m_HairBack;
        readonly Transform m_BloodLeft;
        readonly Transform m_BloodRight;
        readonly Transform[] m_SweatDrops = new Transform[k_MaxSweatDrops];

        // Changing room (Q29): face paint on the face pivot, costume layers over the torso.
        readonly Transform m_PaintMask;
        readonly Transform m_PaintTear;
        readonly Transform[] m_PaintParts = new Transform[k_MaxPaintParts];
        readonly Transform m_CostumeBody;
        readonly Transform m_CostumeBelly;
        readonly Transform[] m_CostumeTrim = new Transform[k_MaxTrimParts];

        readonly List<(Transform transform, float born)> m_Puffs = new List<(Transform, float)>();
        readonly Queue<(GameObject gameObject, float born)> m_Splats = new Queue<(GameObject, float)>();
        readonly List<GameObject> m_LostTeeth = new List<GameObject>();

        CharacterLook m_Look;
        Vector3 m_HandLeftHome;
        Vector3 m_HandRightHome;
        float m_NextCough = -1f;
        float m_NextSplat = -1f;
        float m_Melt;
        Transform[] m_MeltDrips;
        bool m_ShadowsOnly;
        bool m_HasAppliedLook;

        public CharacterRig(Transform owner, Material baseMaterial)
        {
            m_Owner = owner;
            m_Base = baseMaterial;
            m_Root = new GameObject("Character");
            m_Root.transform.SetParent(owner, false);

            m_Skin = CreateMaterial("Skin", CharacterPalette.SkinTone(1));
            m_Nose = CreateMaterial("Nose", CharacterPalette.SkinTone(1));
            m_Shirt = CreateMaterial("Shirt", Color.grey);
            m_Hair = CreateMaterial("Hair", CharacterPalette.HairColor(1));
            var eyeWhite = CreateMaterial("Eye", k_EyeWhite);
            m_Dark = CreateMaterial("Dark", k_Dark);
            var dark = m_Dark;
            m_Tooth = CreateMaterial("Tooth", k_Tooth);
            var tooth = m_Tooth;
            var blood = CreateMaterial("Blood", k_Blood);
            var sweat = CreateMaterial("Sweat", k_SweatColor);
            m_Smoke = CreateMaterial("Smoke", k_Smoke);
            m_Splat = CreateMaterial("Splat", k_Splat);
            m_PaintWhite = CreateMaterial("Paint white", CharacterPalette.PaintWhite);
            m_PaintAccent = CreateMaterial("Paint accent", Color.red);
            m_Costume = CreateMaterial("Costume", Color.grey);
            m_Trim = CreateMaterial("Costume trim", CharacterPalette.CostumeGold);
            m_HatMaterial = CreateMaterial("Hat", Color.black);
            m_Gold = CreateMaterial("Gold", CharacterPalette.CostumeGold);
            m_AccessoryMaterial = CreateMaterial("Accessory", Color.red);

            var root = m_Root.transform;
            m_Torso = Part(PrimitiveType.Capsule, "Torso", root, m_Shirt);
            m_Belly = Part(PrimitiveType.Sphere, "Belly", root, m_Shirt);
            m_CostumeBody = Part(PrimitiveType.Capsule, "Costume body", root, m_Costume);
            m_CostumeBelly = Part(PrimitiveType.Sphere, "Costume belly", root, m_Costume);
            for (var i = 0; i < k_MaxTrimParts; i++)
            {
                m_CostumeTrim[i] = Part(i < 3 ? PrimitiveType.Sphere : PrimitiveType.Cube, $"Costume trim {i + 1}", root, m_Trim);
            }
            m_HandLeft = Part(PrimitiveType.Sphere, "Hand L", root, m_Skin);
            m_HandRight = Part(PrimitiveType.Sphere, "Hand R", root, m_Skin);

            m_Head = new GameObject("Head").transform;
            m_Head.SetParent(root, false);
            m_Head.localPosition = new Vector3(0f, k_HeadHeight, 0f);
            m_HeadBall = Part(PrimitiveType.Sphere, "Skull", m_Head, m_Skin);
            m_EarLeft = Part(PrimitiveType.Sphere, "Ear L", m_Head, m_Skin);
            m_EarRight = Part(PrimitiveType.Sphere, "Ear R", m_Head, m_Skin);
            m_HairCap = Part(PrimitiveType.Sphere, "Hair", m_Head, m_Hair);
            m_Mohawk = Part(PrimitiveType.Cube, "Mohawk", m_Head, m_Hair);
            m_HairBack = Part(PrimitiveType.Cube, "Long hair", m_Head, m_Hair);

            // The face features sit on their own pivot so a crooked face can twist them without the skull.
            m_Face = new GameObject("Face").transform;
            m_Face.SetParent(m_Head, false);
            m_EyeLeft = Part(PrimitiveType.Sphere, "Eye L", m_Face, eyeWhite);
            m_EyeRight = Part(PrimitiveType.Sphere, "Eye R", m_Face, eyeWhite);
            m_PupilLeft = Part(PrimitiveType.Sphere, "Pupil L", m_Face, dark);
            m_PupilRight = Part(PrimitiveType.Sphere, "Pupil R", m_Face, dark);
            m_BrowLeft = Part(PrimitiveType.Cube, "Brow L", m_Face, dark);
            m_BrowRight = Part(PrimitiveType.Cube, "Brow R", m_Face, dark);
            m_NoseBall = Part(PrimitiveType.Sphere, "Nose", m_Face, m_Nose);
            m_Mouth = Part(PrimitiveType.Cube, "Mouth", m_Face, dark);
            m_Teeth = Part(PrimitiveType.Cube, "Teeth", m_Face, tooth);
            m_ToothGap = Part(PrimitiveType.Cube, "Tooth gap", m_Face, dark);
            m_Moustache = Part(PrimitiveType.Cube, "Moustache", m_Face, m_Hair);
            m_Beard = Part(PrimitiveType.Sphere, "Beard", m_Face, m_Hair);
            m_BloodLeft = Part(PrimitiveType.Cube, "Blood L", m_Face, blood);
            m_BloodRight = Part(PrimitiveType.Cube, "Blood R", m_Face, blood);
            for (var i = 0; i < k_MaxSweatDrops; i++)
            {
                m_SweatDrops[i] = Part(PrimitiveType.Sphere, $"Sweat {i + 1}", m_Face, sweat);
                m_SweatDrops[i].localScale = Vector3.one * 0.022f;
            }

            m_PaintMask = Part(PrimitiveType.Sphere, "Paint mask", m_Face, m_PaintWhite);
            m_PaintTear = Part(PrimitiveType.Sphere, "Paint tear", m_Face, m_PaintAccent);
            for (var i = 0; i < k_MaxPaintParts; i++)
            {
                m_PaintParts[i] = Part(PrimitiveType.Cube, $"Paint {i + 1}", m_Face, m_PaintAccent);
            }

            m_Vfx = new SicknessVfx(owner, m_Head, m_Face);

            // The placeholder look doesn't count as the first real one, so no tooth pops when the real look arrives.
            ApplyLook(CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy));
        }

        /// <summary>
        /// Moves, scales and colours every part to match <paramref name="look"/>. A tooth only pops out when it is lost
        /// after the first look, not when a character joins already missing one.
        /// </summary>
        public void Apply(CharacterLook look)
        {
            var toothLost = m_HasAppliedLook && !m_Look.ToothGap && look.ToothGap;
            m_HasAppliedLook = true;
            ApplyLook(look);
            if (toothLost)
            {
                SpawnLostTooth();
            }
        }

        void ApplyLook(CharacterLook look)
        {
            m_Look = look;

            SetColor(m_Skin, look.Skin);
            SetColor(m_Nose, look.Nose);
            SetColor(m_Hair, look.HairColor);

            // Body. Unity's capsule is 2 m tall with a 0.5 m radius; the sphere has a 0.5 m radius.
            var width = look.BodyWidth;
            m_Torso.localPosition = new Vector3(0f, k_TorsoHeight * 0.5f, 0f);
            m_Torso.localScale = new Vector3(0.6f * width, k_TorsoHeight * 0.5f, 0.5f * width);
            var belly = look.BellySize;
            m_Belly.localPosition = new Vector3(0f, 0.85f, 0.08f + 0.06f * look.Fatness);
            m_Belly.localScale = new Vector3(belly, belly * 0.9f, belly);
            var handX = 0.3f * width + 0.06f;
            m_HandLeftHome = new Vector3(-handX, 0.8f, 0.05f);
            m_HandRightHome = new Vector3(handX, 0.8f, 0.05f);
            m_HandLeft.localPosition = m_HandLeftHome;
            m_HandRight.localPosition = m_HandRightHome;
            m_HandLeft.localScale = Vector3.one * 0.1f;
            m_HandRight.localScale = Vector3.one * 0.1f;

            // Head: about 30 cm wide, centred at eye height. The face points along +Z like the player.
            var head = look.HeadWidth;
            m_HeadBall.localScale = new Vector3(0.3f * head, 0.32f, 0.3f);
            var ear = look.EarScale;
            m_EarLeft.localPosition = new Vector3(-0.15f * head, 0f, 0f);
            m_EarRight.localPosition = new Vector3(0.15f * head, 0f, 0f);
            m_EarLeft.localScale = new Vector3(0.035f, 0.065f, 0.045f) * ear;
            m_EarRight.localScale = new Vector3(0.035f, 0.065f, 0.045f) * ear;

            BeginPieces();
            var hatOn = look.Hat != Hat.None;
            var hasCap = look.Hair == HairStyle.Short || look.Hair == HairStyle.Long || look.Hair == HairStyle.TopKnot
                || look.Hair == HairStyle.Slicked || look.Hair == HairStyle.Ponytail;
            m_HairCap.gameObject.SetActive(hasCap);
            m_HairCap.localPosition = new Vector3(0f, look.Hair == HairStyle.Slicked ? 0.075f : 0.09f, -0.025f);
            m_HairCap.localScale = new Vector3(0.31f * head, look.Hair == HairStyle.Slicked ? 0.2f : 0.18f, 0.3f);
            m_Mohawk.gameObject.SetActive(look.Hair == HairStyle.Mohawk && !hatOn);
            m_Mohawk.localPosition = new Vector3(0f, 0.17f, -0.02f);
            m_Mohawk.localScale = new Vector3(0.04f, 0.1f, 0.26f);
            m_HairBack.gameObject.SetActive(look.Hair == HairStyle.Long);
            m_HairBack.localPosition = new Vector3(0f, -0.06f, -0.12f);
            m_HairBack.localScale = new Vector3(0.3f * head, 0.32f, 0.07f);
            ApplyExtraHair(look, head, hatOn);

            m_Face.localRotation = Quaternion.Euler(0f, 0f, look.FaceTilt);

            var eye = look.EyeScale;
            var eyeX = look.EyeOffset;
            const float eyeY = 0.03f;
            m_EyeLeft.localPosition = new Vector3(-eyeX, eyeY, 0.125f);
            m_EyeRight.localPosition = new Vector3(eyeX, eyeY, 0.125f);
            m_EyeLeft.localScale = Vector3.one * (0.055f * eye);
            m_EyeRight.localScale = Vector3.one * (0.055f * eye);
            var pupilZ = 0.125f + 0.025f * eye;
            m_PupilLeft.localPosition = new Vector3(-eyeX, eyeY, pupilZ);
            m_PupilRight.localPosition = new Vector3(eyeX, eyeY, pupilZ);
            m_PupilLeft.localScale = Vector3.one * (0.025f * eye);
            m_PupilRight.localScale = Vector3.one * (0.025f * eye);

            // Rotating about +Z lifts a brow's +X end. Angry = inner ends down, so the left brow turns the other way.
            var browY = eyeY + 0.045f * eye;
            m_BrowLeft.localPosition = new Vector3(-eyeX, browY, 0.14f);
            m_BrowRight.localPosition = new Vector3(eyeX, browY, 0.14f);
            m_BrowLeft.localRotation = Quaternion.Euler(0f, 0f, -look.BrowAngle);
            m_BrowRight.localRotation = Quaternion.Euler(0f, 0f, look.BrowAngle);
            m_BrowLeft.localScale = new Vector3(0.055f, 0.012f, 0.015f);
            m_BrowRight.localScale = new Vector3(0.055f, 0.012f, 0.015f);

            m_NoseBall.localPosition = new Vector3(0f, -0.005f, 0.15f);
            m_NoseBall.localScale = new Vector3(0.045f, 0.045f, 0.07f) * look.NoseScale;

            var mouth = look.MouthWidth;
            m_Mouth.localPosition = new Vector3(0f, -0.06f, 0.13f);
            m_Mouth.localScale = new Vector3(0.08f * mouth, 0.016f, 0.02f);
            m_Teeth.localPosition = new Vector3(0f, -0.056f, 0.138f);
            m_Teeth.localScale = new Vector3(0.066f * mouth, 0.008f, 0.01f);
            m_ToothGap.gameObject.SetActive(look.ToothGap);
            m_ToothGap.localPosition = new Vector3(0.012f * mouth, -0.056f, 0.141f);
            m_ToothGap.localScale = new Vector3(0.012f, 0.009f, 0.01f);

            m_Moustache.gameObject.SetActive(look.Beard == FacialHair.Moustache);
            m_Moustache.localPosition = new Vector3(0f, -0.042f, 0.148f);
            m_Moustache.localScale = new Vector3(0.1f * mouth, 0.022f, 0.022f);
            m_Beard.gameObject.SetActive(look.Beard == FacialHair.Beard);
            m_Beard.localPosition = new Vector3(0f, -0.14f, 0.06f);
            m_Beard.localScale = new Vector3(0.24f * head, 0.13f, 0.2f);
            ApplyExtraBeard(look, head, mouth);

            ApplyFacePaint(look, head, eye, eyeX, eyeY);
            ApplyCostume(look, width, belly);
            ApplyHat(look, head);
            ApplyAccessory(look, head, width, eye, eyeX, eyeY);
            EndPieces();

            var bleeding = look.BleedLength > 0f;
            m_BloodLeft.gameObject.SetActive(bleeding);
            m_BloodRight.gameObject.SetActive(bleeding);
            var streakTop = eyeY - 0.025f * eye;
            var dripY = streakTop - look.BleedLength;
            m_Vfx.SetBleeding(look.BleedStrength, new Vector3(-eyeX, dripY, 0.135f), new Vector3(eyeX, dripY, 0.135f));
            m_Vfx.SetSweat(look.SweatStrength, head);
            m_Vfx.SetStink(look.GreenFaceStrength);
            if (bleeding)
            {
                var top = streakTop;
                var y = top - look.BleedLength * 0.5f;
                m_BloodLeft.localPosition = new Vector3(-eyeX, y, 0.132f);
                m_BloodRight.localPosition = new Vector3(eyeX, y, 0.132f);
                m_BloodLeft.localScale = new Vector3(0.012f, look.BleedLength, 0.01f);
                m_BloodRight.localScale = new Vector3(0.012f, look.BleedLength, 0.01f);
            }

            for (var i = 0; i < k_MaxSweatDrops; i++)
            {
                m_SweatDrops[i].gameObject.SetActive(i < look.SweatDrops);
            }
        }

        /// <summary>Places the face paint for the look's design. Grey-box: flat cubes and spheres a little in front of the face.</summary>
        void ApplyFacePaint(CharacterLook look, float head, float eye, float eyeX, float eyeY)
        {
            SetColor(m_PaintAccent, look.PaintColor);
            var paint = look.Paint;

            m_PaintMask.gameObject.SetActive(paint == FacePaint.ClownWhite || paint == FacePaint.PierrotTear || paint == FacePaint.Skull);
            m_PaintMask.localPosition = new Vector3(0f, -0.005f, 0.118f);
            m_PaintMask.localScale = new Vector3(0.18f * head, 0.24f, 0.03f);

            m_PaintTear.gameObject.SetActive(paint == FacePaint.PierrotTear);
            m_PaintTear.localPosition = new Vector3(-eyeX, eyeY - 0.03f * eye - 0.03f, 0.137f);
            m_PaintTear.localScale = new Vector3(0.014f, 0.034f, 0.012f);

            for (var i = 0; i < k_MaxPaintParts; i++)
            {
                m_PaintParts[i].gameObject.SetActive(false);
                m_PaintParts[i].localRotation = Quaternion.identity;
            }

            switch (paint)
            {
                case FacePaint.TigerStripes:
                    // Three slanted stripes on each cheek.
                    for (var i = 0; i < 6; i++)
                    {
                        var side = i < 3 ? -1f : 1f;
                        var row = i % 3;
                        PaintPart(i, new Vector3(side * 0.088f * head, 0.012f - 0.026f * row, 0.118f),
                            new Vector3(0.04f, 0.008f, 0.012f), side * (row - 1) * 14f);
                    }

                    break;
                case FacePaint.DrawnMoustache:
                    // A handlebar: two bars either side of the lip and a curled tip on each.
                    PaintPart(0, new Vector3(-0.03f, -0.044f, 0.146f), new Vector3(0.045f, 0.01f, 0.01f), 12f);
                    PaintPart(1, new Vector3(0.03f, -0.044f, 0.146f), new Vector3(0.045f, 0.01f, 0.01f), -12f);
                    PaintPart(2, new Vector3(-0.06f, -0.036f, 0.142f), new Vector3(0.026f, 0.008f, 0.01f), -55f);
                    PaintPart(3, new Vector3(0.06f, -0.036f, 0.142f), new Vector3(0.026f, 0.008f, 0.01f), 55f);
                    break;
                case FacePaint.StarAroundEye:
                    // Five spikes round the right eye.
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = (90f + 72f * i) * Mathf.Deg2Rad;
                        var radius = 0.048f * eye;
                        PaintPart(i, new Vector3(eyeX + Mathf.Cos(angle) * radius, eyeY + Mathf.Sin(angle) * radius, 0.135f),
                            new Vector3(0.04f, 0.011f, 0.01f), angle * Mathf.Rad2Deg);
                    }

                    break;
                case FacePaint.Harlequin:
                    // A diamond above and below each eye; the eyeball pokes through between them.
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i < 2 ? -1f : 1f) * eyeX;
                        var y = eyeY + (i % 2 == 0 ? 0.048f : -0.048f) * eye;
                        PaintPart(i, new Vector3(x, y, 0.13f), new Vector3(0.042f * eye, 0.042f * eye, 0.008f), 45f);
                    }

                    break;
                case FacePaint.Skull:
                    // White mask (above), dark diamond sockets round the eyes and stitched teeth over the mouth.
                    PaintPart(0, new Vector3(-eyeX, eyeY, 0.128f), new Vector3(0.068f * eye, 0.068f * eye, 0.008f), 45f);
                    PaintPart(1, new Vector3(eyeX, eyeY, 0.128f), new Vector3(0.068f * eye, 0.068f * eye, 0.008f), 45f);
                    for (var i = 0; i < 4; i++)
                    {
                        PaintPart(2 + i, new Vector3((i - 1.5f) * 0.02f, -0.06f, 0.142f), new Vector3(0.004f, 0.034f, 0.006f), 0f);
                    }

                    break;
                case FacePaint.RosyCheeks:
                    // Two round blushes, like a painted doll.
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Paint cheek {i}", PrimitiveType.Sphere, m_Face, m_PaintAccent),
                            new Vector3(side * 0.085f * head, -0.028f, 0.112f), new Vector3(0.05f, 0.04f, 0.02f));
                    }

                    break;
            }
        }

        void PaintPart(int index, Vector3 position, Vector3 scale, float roll)
        {
            var part = m_PaintParts[index];
            part.gameObject.SetActive(true);
            part.localPosition = position;
            part.localScale = scale;
            part.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        /// <summary>
        /// Lays the costume over the torso and belly. It stops below the shoulders, so the player's slot-coloured shirt still
        /// shows at the neckline and friends can tell each other apart (CC-3).
        /// </summary>
        void ApplyCostume(CharacterLook look, float width, float belly)
        {
            var costume = look.Costume;
            var on = costume != Costume.Everyday;
            m_CostumeBody.gameObject.SetActive(on);
            m_CostumeBelly.gameObject.SetActive(on);
            for (var i = 0; i < k_MaxTrimParts; i++)
            {
                m_CostumeTrim[i].gameObject.SetActive(false);
                m_CostumeTrim[i].localRotation = Quaternion.identity;
            }

            if (!on)
            {
                return;
            }

            SetColor(m_Costume, look.CostumeColor);
            m_CostumeBody.localPosition = new Vector3(0f, 0.65f, 0f);
            m_CostumeBody.localScale = new Vector3(0.62f * width, 0.55f, 0.52f * width);
            m_CostumeBelly.localPosition = m_Belly.localPosition + new Vector3(0f, 0f, 0.005f);
            m_CostumeBelly.localScale = new Vector3(belly, belly * 0.9f, belly) * 1.04f;

            var frontZ = 0.26f * width;
            switch (costume)
            {
                case Costume.RingmasterCoat:
                    // Gold buttons down the front.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    for (var i = 0; i < 3; i++)
                    {
                        TrimPart(i, new Vector3(0f, 0.95f + 0.1f * i, frontZ), Vector3.one * 0.04f, 0f);
                    }

                    break;
                case Costume.StrongmanSuit:
                    // White hoop stripes round the chest.
                    SetColor(m_Trim, CharacterPalette.PaintWhite);
                    for (var i = 0; i < 3; i++)
                    {
                        TrimPart(3 + i, new Vector3(0f, 0.4f + 0.25f * i, 0f), new Vector3(0.58f * width, 0.07f, 0.5f * width), 0f);
                    }

                    break;
                case Costume.SequinVest:
                    // A scatter of gold sequins on the chest.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    for (var i = 0; i < 6; i++)
                    {
                        var x = (i % 3 - 1) * 0.11f * width;
                        var y = 0.95f + 0.1f * (i / 3) + (i % 2) * 0.04f;
                        if (i < 3)
                        {
                            TrimPart(i, new Vector3(x, y, frontZ), Vector3.one * 0.035f, 0f);
                        }
                        else
                        {
                            TrimPart(i, new Vector3(x, y, frontZ), new Vector3(0.035f, 0.035f, 0.015f), 45f);
                        }
                    }

                    break;
                case Costume.ClownSuit:
                    // Big white pompom buttons and a frilly ruff at the neck.
                    SetColor(m_Trim, CharacterPalette.PaintWhite);
                    for (var i = 0; i < 3; i++)
                    {
                        TrimPart(i, new Vector3(0f, 0.75f + 0.17f * i, frontZ + 0.02f), Vector3.one * 0.07f, 0f);
                    }

                    for (var i = 0; i < 8; i++)
                    {
                        // The ruff: eight puffs in a ring under the chin.
                        var angle = i * Mathf.PI / 4f;
                        Place(Piece($"Ruff {i}", PrimitiveType.Sphere, m_Root.transform, m_Trim),
                            new Vector3(Mathf.Sin(angle) * 0.15f * width, 1.42f, Mathf.Cos(angle) * 0.13f * width), new Vector3(0.11f, 0.06f, 0.11f));
                    }

                    break;
                case Costume.AcrobatLeotard:
                    // A gold sash across the chest and a gold belt.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    TrimPart(3, new Vector3(0f, 0.58f, 0f), new Vector3(0.6f * width, 0.06f, 0.51f * width), 0f);
                    Place(Piece("Sash", PrimitiveType.Cube, m_Root.transform, m_Trim),
                        new Vector3(0f, 1.0f, frontZ - 0.01f), new Vector3(0.07f, 0.62f * width, 0.03f), new Vector3(0f, 0f, 38f));
                    break;
                case Costume.MagicianCape:
                    // A long cape behind the body with a tall collar, held by a gold clasp.
                    Place(Piece("Cape", PrimitiveType.Cube, m_Root.transform, m_Costume),
                        new Vector3(0f, 0.8f, -0.28f * width), new Vector3(0.72f * width, 1.15f, 0.025f), new Vector3(-6f, 0f, 0f));
                    Place(Piece("Cape collar", PrimitiveType.Cube, m_Root.transform, m_Costume),
                        new Vector3(0f, 1.5f, -0.13f * width), new Vector3(0.34f * width, 0.16f, 0.02f), new Vector3(-20f, 0f, 0f));
                    Place(Piece("Cape clasp", PrimitiveType.Sphere, m_Root.transform, m_Gold),
                        new Vector3(0f, 1.36f, 0.17f * width + 0.02f), Vector3.one * 0.045f);
                    break;
            }
        }

        /// <summary>The newer hair styles (CU-1), built from spheres and capsules around the skull.</summary>
        void ApplyExtraHair(CharacterLook look, float head, bool hatOn)
        {
            switch (look.Hair)
            {
                case HairStyle.Curly:
                    // A cloud of curls round the top and back, leaving the face free. Under a hat only the low ring shows.
                    if (!hatOn)
                    {
                        Place(Piece("Curl top", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.14f, -0.02f), new Vector3(0.24f * head, 0.16f, 0.24f));
                    }

                    for (var i = 0; i < 6; i++)
                    {
                        var angle = (55f + 50f * i) * Mathf.Deg2Rad;
                        Place(Piece($"Curl {i}", PrimitiveType.Sphere, m_Head, m_Hair),
                            new Vector3(Mathf.Sin(angle) * 0.13f * head, 0.07f, Mathf.Cos(angle) * 0.12f), Vector3.one * 0.12f);
                    }

                    break;
                case HairStyle.TopKnot:
                    if (!hatOn)
                    {
                        Place(Piece("Top knot", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.2f, -0.04f), Vector3.one * 0.09f);
                    }

                    break;
                case HairStyle.Slicked:
                    // A shiny quiff swept to one side.
                    Place(Piece("Quiff", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(-0.045f * head, 0.145f, 0.07f),
                        new Vector3(0.14f, 0.05f, 0.09f), new Vector3(0f, 0f, 12f));
                    break;
                case HairStyle.Ponytail:
                    Place(Piece("Ponytail tie", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.06f, -0.15f), Vector3.one * 0.055f);
                    Place(Piece("Ponytail", PrimitiveType.Capsule, m_Head, m_Hair), new Vector3(0f, -0.05f, -0.175f),
                        new Vector3(0.05f, 0.09f, 0.05f), new Vector3(18f, 0f, 0f));
                    break;
            }
        }

        /// <summary>The newer beards (CU-1).</summary>
        void ApplyExtraBeard(CharacterLook look, float head, float mouth)
        {
            switch (look.Beard)
            {
                case FacialHair.Handlebar:
                    // A thick moustache with waxed tips curling up.
                    Place(Piece("Handlebar", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(0f, -0.04f, 0.15f), new Vector3(0.09f * mouth, 0.024f, 0.024f));
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Handlebar tip {i}", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(side * (0.045f * mouth + 0.02f), -0.03f, 0.145f),
                            new Vector3(0.045f, 0.012f, 0.014f), new Vector3(0f, 0f, side * 40f));
                        Place(Piece($"Handlebar curl {i}", PrimitiveType.Sphere, m_Face, m_Hair), new Vector3(side * (0.045f * mouth + 0.038f), -0.012f, 0.142f),
                            Vector3.one * 0.016f);
                    }

                    break;
                case FacialHair.Goatee:
                    Place(Piece("Goatee", PrimitiveType.Sphere, m_Face, m_Hair), new Vector3(0f, -0.115f, 0.115f), new Vector3(0.055f, 0.075f, 0.05f));
                    Place(Piece("Goatee moustache", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(0f, -0.042f, 0.148f), new Vector3(0.07f * mouth, 0.012f, 0.016f));
                    break;
                case FacialHair.Sideburns:
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Sideburn {i}", PrimitiveType.Cube, m_Head, m_Hair), new Vector3(side * 0.138f * head, -0.035f, 0.035f),
                            new Vector3(0.03f, 0.1f, 0.06f));
                    }

                    break;
            }
        }

        /// <summary>Hats (CU-2). They sit on the head pivot, so they follow the melt and the camera like the hair does.</summary>
        void ApplyHat(CharacterLook look, float head)
        {
            if (look.Hat == Hat.None)
            {
                return;
            }

            SetColor(m_HatMaterial, look.HatColor);
            var h = m_Head;
            switch (look.Hat)
            {
                case Hat.TopHat:
                    Place(Piece("Top hat brim", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.15f, 0f), new Vector3(0.38f * head, 0.008f, 0.38f));
                    Place(Piece("Top hat crown", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.27f, 0f), new Vector3(0.23f * head, 0.12f, 0.23f));
                    Place(Piece("Top hat band", PrimitiveType.Cylinder, h, m_Dark), new Vector3(0f, 0.175f, 0f), new Vector3(0.235f * head, 0.02f, 0.235f));
                    break;
                case Hat.Bowler:
                    Place(Piece("Bowler brim", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.135f, 0f), new Vector3(0.34f * head, 0.007f, 0.34f));
                    Place(Piece("Bowler dome", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.15f, 0f), new Vector3(0.27f * head, 0.22f, 0.27f));
                    Place(Piece("Bowler band", PrimitiveType.Cylinder, h, m_Dark), new Vector3(0f, 0.15f, 0f), new Vector3(0.272f * head, 0.016f, 0.272f));
                    break;
                case Hat.Fez:
                    Place(Piece("Fez", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.18f, -0.01f), new Vector3(0.19f * head, 0.065f, 0.19f));
                    Place(Piece("Fez tassel cord", PrimitiveType.Cube, h, m_Dark), new Vector3(0.05f, 0.235f, -0.01f), new Vector3(0.1f, 0.006f, 0.006f));
                    Place(Piece("Fez tassel", PrimitiveType.Capsule, h, m_Dark), new Vector3(0.1f, 0.2f, -0.01f), new Vector3(0.015f, 0.03f, 0.015f));
                    break;
                case Hat.ClownCone:
                    // A stack of shrinking discs reads as a cone; tipped to one side with a white pompom.
                    for (var i = 0; i < 4; i++)
                    {
                        var r = Mathf.Lerp(0.2f, 0.05f, i / 3f);
                        Place(Piece($"Clown cone {i}", PrimitiveType.Cylinder, h, m_HatMaterial),
                            Tilted(new Vector3(0f, 0.17f + 0.06f * i, 0f), -14f), new Vector3(r * head, 0.03f, r), new Vector3(0f, 0f, -14f));
                    }

                    Place(Piece("Clown pompom", PrimitiveType.Sphere, h, m_PaintWhite), Tilted(new Vector3(0f, 0.4f, 0f), -14f), Vector3.one * 0.06f);
                    break;
                case Hat.FlatCap:
                    Place(Piece("Cap", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.12f, -0.005f), new Vector3(0.33f * head, 0.12f, 0.32f));
                    Place(Piece("Cap peak", PrimitiveType.Cube, h, m_HatMaterial), new Vector3(0f, 0.115f, 0.15f), new Vector3(0.2f * head, 0.012f, 0.09f), new Vector3(8f, 0f, 0f));
                    break;
                case Hat.Beanie:
                    Place(Piece("Beanie", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.095f, -0.01f), new Vector3(0.325f * head, 0.25f, 0.315f));
                    Place(Piece("Beanie cuff", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.065f, -0.01f), new Vector3(0.33f * head, 0.03f, 0.32f));
                    Place(Piece("Beanie pompom", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.23f, -0.01f), Vector3.one * 0.07f);
                    break;
                case Hat.PaperCrown:
                    // Folded newspaper crown: a band with five points. Always gold-ish paper with the hat colour as the band.
                    Place(Piece("Crown band", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.13f, 0f), new Vector3(0.3f * head, 0.03f, 0.3f));
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = i * Mathf.PI * 2f / 5f;
                        var x = Mathf.Sin(angle) * 0.145f * head;
                        var z = Mathf.Cos(angle) * 0.145f;
                        Place(Piece($"Crown point {i}", PrimitiveType.Cube, h, m_Gold), new Vector3(x, 0.175f, z), new Vector3(0.05f, 0.05f, 0.008f),
                            new Vector3(0f, angle * Mathf.Rad2Deg, 45f));
                    }

                    break;
            }
        }

        /// <summary>Accessories (CU-2): face pieces sit on the face pivot so a crooked face twists them too.</summary>
        void ApplyAccessory(CharacterLook look, float head, float width, float eye, float eyeX, float eyeY)
        {
            // Bow tie and scarf follow the costume colour, so a look stays matched without another colour row.
            SetColor(m_AccessoryMaterial, look.Costume != Costume.Everyday ? look.CostumeColor : look.HatColor);
            switch (look.Accessory)
            {
                case Accessory.Monocle:
                    Ring("Monocle", eyeX, eyeY, 0.042f * eye, 0.152f, m_Gold);
                    Place(Piece("Monocle chain", PrimitiveType.Cube, m_Face, m_Gold), new Vector3(eyeX + 0.03f, eyeY - 0.09f, 0.135f),
                        new Vector3(0.004f, 0.1f, 0.004f), new Vector3(0f, 0f, 12f));
                    break;
                case Accessory.RoundGlasses:
                    Ring("Glasses L", -eyeX, eyeY, 0.038f * eye, 0.155f, m_Dark);
                    Ring("Glasses R", eyeX, eyeY, 0.038f * eye, 0.155f, m_Dark);
                    Place(Piece("Glasses bridge", PrimitiveType.Cube, m_Face, m_Dark), new Vector3(0f, eyeY + 0.01f, 0.158f),
                        new Vector3(Mathf.Max(0.01f, 2f * eyeX - 0.076f * eye), 0.006f, 0.006f));
                    break;
                case Accessory.EyePatch:
                    Place(Piece("Eye patch", PrimitiveType.Sphere, m_Face, m_Dark), new Vector3(-eyeX, eyeY, 0.145f),
                        new Vector3(0.07f * eye, 0.064f * eye, 0.03f));
                    // A thin tilted disc through the head shows only where it pokes out: the strap.
                    Place(Piece("Eye patch strap", PrimitiveType.Cylinder, m_Head, m_Dark), new Vector3(0f, 0.06f, 0f),
                        new Vector3(0.315f * head, 0.004f, 0.315f), new Vector3(0f, 0f, 20f));
                    break;
                case Accessory.BowTie:
                    var bowZ = 0.17f * width + 0.025f;
                    Place(Piece("Bow tie L", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(-0.04f, 1.36f, bowZ),
                        new Vector3(0.06f, 0.05f, 0.02f), new Vector3(0f, 0f, 12f));
                    Place(Piece("Bow tie R", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0.04f, 1.36f, bowZ),
                        new Vector3(0.06f, 0.05f, 0.02f), new Vector3(0f, 0f, -12f));
                    Place(Piece("Bow tie knot", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0f, 1.36f, bowZ + 0.008f),
                        new Vector3(0.025f, 0.03f, 0.02f));
                    break;
                case Accessory.Scarf:
                    Place(Piece("Scarf", PrimitiveType.Cylinder, m_Root.transform, m_AccessoryMaterial), new Vector3(0f, 1.42f, 0f),
                        new Vector3(0.27f * width, 0.045f, 0.24f * width));
                    Place(Piece("Scarf end", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0.06f, 1.27f, 0.17f * width + 0.02f),
                        new Vector3(0.07f, 0.22f, 0.025f), new Vector3(0f, 0f, 8f));
                    break;
                case Accessory.GoldEarring:
                    Place(Piece("Earring", PrimitiveType.Sphere, m_Head, m_Gold), new Vector3(-0.15f * head - 0.008f, -0.05f * look.EarScale, 0.005f),
                        Vector3.one * 0.022f);
                    break;
            }
        }

        /// <summary>A round frame of eight small cubes around a point on the face (glasses, monocle).</summary>
        void Ring(string name, float x, float y, float radius, float z, Material material)
        {
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI / 4f;
                Place(Piece($"{name} {i}", PrimitiveType.Cube, m_Face, material),
                    new Vector3(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius, z),
                    new Vector3(0.006f, radius * 0.85f, 0.006f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg));
            }
        }

        /// <summary>Rotates a point on the head about the head's forward axis (for hats worn at a slant).</summary>
        static Vector3 Tilted(Vector3 position, float roll) => Quaternion.Euler(0f, 0f, roll) * position;

        void BeginPieces() => m_UsedPieces.Clear();

        /// <summary>Hides every built piece the current look didn't ask for.</summary>
        void EndPieces()
        {
            foreach (var piece in m_Pieces.Values)
            {
                if (!m_UsedPieces.Contains(piece) && piece.gameObject.activeSelf)
                {
                    piece.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>A named piece, built the first time a look needs it and shown for this look.</summary>
        Transform Piece(string name, PrimitiveType type, Transform parent, Material material)
        {
            if (!m_Pieces.TryGetValue(name, out var piece) || piece == null)
            {
                piece = Part(type, name, parent, material);
                m_Pieces[name] = piece;
            }

            piece.gameObject.SetActive(true);
            m_UsedPieces.Add(piece);
            return piece;
        }

        static void Place(Transform part, Vector3 position, Vector3 scale, Vector3 euler = default)
        {
            part.localPosition = position;
            part.localScale = scale;
            part.localRotation = Quaternion.Euler(euler);
        }

        void TrimPart(int index, Vector3 position, Vector3 scale, float roll)
        {
            var part = m_CostumeTrim[index];
            part.gameObject.SetActive(true);
            part.localPosition = position;
            part.localScale = scale;
            part.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        /// <summary>Colours the torso and belly (the player's slot colour for now, so friends can tell each other apart).</summary>
        public void SetShirtColor(Color color) => SetColor(m_Shirt, color);

        /// <summary>
        /// The local player's own body would block the first-person camera, so it only casts a shadow,
        /// except while they look at themselves in the wardrobe.
        /// </summary>
        public void SetShadowsOnly(bool shadowsOnly)
        {
            m_ShadowsOnly = shadowsOnly;
            var mode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var renderer in m_Renderers)
            {
                if (renderer != null)
                {
                    renderer.shadowCastingMode = mode;
                }
            }

            m_Vfx.SetHeadEffectsHidden(shadowsOnly);
        }

        /// <summary>
        /// Wizard dust, melting face (TS-3): 0 is normal, 1 is fully sagged. The head squashes, the face slides down it and
        /// skin-coloured drips run off the chin. Uses only the head and face pivots, which the look never moves.
        /// </summary>
        public void SetMelt(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, m_Melt))
            {
                return;
            }

            m_Melt = amount;
            m_Head.localScale = new Vector3(1f + 0.18f * amount, 1f - 0.22f * amount, 1f + 0.08f * amount);
            m_Face.localPosition = new Vector3(0f, -0.07f * amount, 0f);
            if (amount > 0f && m_MeltDrips == null)
            {
                m_MeltDrips = new Transform[3];
                for (var i = 0; i < m_MeltDrips.Length; i++)
                {
                    m_MeltDrips[i] = Part(PrimitiveType.Sphere, $"Melt drip {i + 1}", m_Face, m_Skin);
                }
            }

            if (m_MeltDrips != null)
            {
                foreach (var drip in m_MeltDrips)
                {
                    drip.gameObject.SetActive(amount > 0f);
                }
            }
        }

        /// <summary>Wizard dust, bear (TS-4): hides the whole human body while the bear body is drawn instead.</summary>
        public void SetBodyHidden(bool hidden)
        {
            if (m_Root.activeSelf == hidden)
            {
                m_Root.SetActive(!hidden);
            }
        }

        /// <summary>Animates the sickness effects. Call once per frame.</summary>
        public void Tick(float time)
        {
            if (m_Look.HandShake > 0f)
            {
                m_HandLeft.localPosition = m_HandLeftHome + Shake(time, 0f) * m_Look.HandShake;
                m_HandRight.localPosition = m_HandRightHome + Shake(time, 10f) * m_Look.HandShake;
            }

            for (var i = 0; i < m_Look.SweatDrops && i < k_MaxSweatDrops; i++)
            {
                // Each drop runs from the temple down to the jaw in 1.4 s, staggered so they don't move together.
                var t = Mathf.Repeat(time / 1.4f + i * 0.37f, 1f);
                var side = i % 2 == 0 ? -1f : 1f;
                var x = side * (0.1f + 0.012f * i) * m_Look.HeadWidth;
                m_SweatDrops[i].localPosition = new Vector3(x, Mathf.Lerp(0.1f, -0.06f, t), 0.095f);
            }

            if (m_Melt > 0f && m_MeltDrips != null)
            {
                for (var i = 0; i < m_MeltDrips.Length; i++)
                {
                    // Each drip grows at the chin and runs down, staggered so they don't fall together.
                    var t = Mathf.Repeat(time / 2.2f + i * 0.33f, 1f);
                    var x = (i - 1) * 0.07f * m_Look.HeadWidth;
                    m_MeltDrips[i].localPosition = new Vector3(x, Mathf.Lerp(-0.07f, -0.34f, t), 0.09f);
                    m_MeltDrips[i].localScale = Vector3.one * Mathf.Lerp(0.05f, 0.02f, t) * m_Melt;
                }
            }

            TickCough(time);
            TickSplats(time);
            m_Vfx.Tick(time);
            m_LostTeeth.RemoveAll(tooth => tooth == null);
        }

        public void Dispose()
        {
            m_Vfx.Dispose();

            foreach (var tooth in m_LostTeeth)
            {
                if (tooth != null)
                {
                    Object.Destroy(tooth);
                }
            }

            m_LostTeeth.Clear();

            foreach (var puff in m_Puffs)
            {
                if (puff.transform != null)
                {
                    Object.Destroy(puff.transform.gameObject);
                }
            }

            m_Puffs.Clear();

            while (m_Splats.Count > 0)
            {
                var splat = m_Splats.Dequeue();
                if (splat.gameObject != null)
                {
                    Object.Destroy(splat.gameObject);
                }
            }

            if (m_Root != null)
            {
                Object.Destroy(m_Root);
            }

            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            m_Materials.Clear();
        }

        void TickCough(float time)
        {
            if (m_Look.CoughsPerMinute > 0f)
            {
                if (m_NextCough < 0f)
                {
                    m_NextCough = time + Random.Range(0.5f, 2f);
                }
                else if (time >= m_NextCough)
                {
                    if (m_Vfx.CanCough)
                    {
                        m_Vfx.Cough(m_Look.CoughStrength);
                    }
                    else
                    {
                        SpawnPuff(time, 0.12f);
                        SpawnPuff(time + 0.15f, 0.09f);
                    }

                    m_NextCough = time + 60f / m_Look.CoughsPerMinute * Random.Range(0.6f, 1.4f);
                }
            }
            else
            {
                m_NextCough = -1f;
            }

            for (var i = m_Puffs.Count - 1; i >= 0; i--)
            {
                var (puff, born) = m_Puffs[i];
                var age = time - born;
                if (puff == null || age >= k_PuffLifetime)
                {
                    if (puff != null)
                    {
                        Object.Destroy(puff.gameObject);
                    }

                    m_Puffs.RemoveAt(i);
                    continue;
                }

                if (age < 0f)
                {
                    continue;
                }

                // Grows, rises and shrinks away at the end (the grey-box material is opaque, so no fading).
                var t = age / k_PuffLifetime;
                var size = Mathf.Sin(t * Mathf.PI) * 0.4f + 0.05f;
                puff.localScale = Vector3.one * size;
                puff.position += (Vector3.up * 0.4f + puff.forward * 0.6f) * Time.deltaTime;
            }
        }

        void SpawnPuff(float born, float size)
        {
            var mouth = m_Face.TransformPoint(new Vector3(0f, -0.06f, 0.35f));
            var puff = Part(PrimitiveType.Sphere, "Cough puff", null, m_Smoke);
            puff.SetPositionAndRotation(mouth, Quaternion.LookRotation(m_Head.forward));
            puff.localScale = Vector3.one * size;
            m_Puffs.Add((puff, born));
        }

        void TickSplats(float time)
        {
            while (m_Splats.Count > 0 && (m_Splats.Peek().gameObject == null || time - m_Splats.Peek().born > k_SplatLifetime))
            {
                var old = m_Splats.Dequeue();
                if (old.gameObject != null)
                {
                    Object.Destroy(old.gameObject);
                }
            }

            if (m_Look.SplatsPerMinute <= 0f)
            {
                m_NextSplat = -1f;
                return;
            }

            if (m_NextSplat < 0f)
            {
                m_NextSplat = time + Random.Range(0.5f, 2f);
                return;
            }

            if (time < m_NextSplat)
            {
                return;
            }

            m_NextSplat = time + 60f / m_Look.SplatsPerMinute * Random.Range(0.6f, 1.4f);

            var behind = m_Owner.position - m_Owner.forward * 0.3f;
            var ground = behind.y + 0.01f;
            if (Physics.Raycast(behind + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point.y + 0.01f;
            }

            m_Vfx.Splat(m_Look.DiarrheaStrength, new Vector3(behind.x, ground - 0.01f, behind.z), time);
            if (m_Vfx.CanSplat)
            {
                return;
            }

            var splat = Part(PrimitiveType.Cylinder, "Splat", null, m_Splat);
            splat.position = new Vector3(behind.x, ground, behind.z);
            var size = Random.Range(0.25f, 0.45f);
            splat.localScale = new Vector3(size, 0.005f, size * Random.Range(0.7f, 1.2f));
            splat.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            m_Splats.Enqueue((splat.gameObject, time));

            while (m_Splats.Count > k_MaxSplats)
            {
                var oldest = m_Splats.Dequeue();
                if (oldest.gameObject != null)
                {
                    Object.Destroy(oldest.gameObject);
                }
            }
        }

        /// <summary>
        /// A small white tooth pops out of the mouth and rolls away on the floor. It is on the Ignore Raycast layer and
        /// ignores every CharacterController, so it never trips up a player or blocks an interaction ray.
        /// </summary>
        void SpawnLostTooth()
        {
            var mouth = m_Face.TransformPoint(new Vector3(0.012f * m_Look.MouthWidth, -0.056f, 0.17f));
            var tooth = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            tooth.name = "Lost tooth";
            tooth.transform.SetPositionAndRotation(mouth, Random.rotation);
            tooth.transform.localScale = new Vector3(0.02f, 0.015f, 0.02f);
            var layer = LayerMask.NameToLayer("Ignore Raycast");
            if (layer >= 0)
            {
                tooth.layer = layer;
            }

            var renderer = tooth.GetComponent<Renderer>();
            if (m_Tooth != null)
            {
                renderer.sharedMaterial = m_Tooth;
            }

            var collider = tooth.GetComponent<Collider>();
            foreach (var controller in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            {
                Physics.IgnoreCollision(collider, controller, true);
            }

            foreach (var ownerCollider in m_Owner.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(collider, ownerCollider, true);
            }

            var body = tooth.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = m_Head.forward * Random.Range(1.2f, 1.8f)
                + Vector3.up * Random.Range(1.4f, 2f)
                + m_Head.right * Random.Range(-0.4f, 0.4f);
            body.angularVelocity = Random.insideUnitSphere * 20f;

            Object.Destroy(tooth, k_ToothLifetime);
            m_LostTeeth.Add(tooth);
            m_Vfx.PlayToothPop(mouth);
        }

        static Vector3 Shake(float time, float seed)
        {
            const float speed = 18f;
            return new Vector3(
                Mathf.PerlinNoise(seed, time * speed) - 0.5f,
                Mathf.PerlinNoise(seed + 3f, time * speed) - 0.5f,
                Mathf.PerlinNoise(seed + 7f, time * speed) - 0.5f) * 2f;
        }

        Transform Part(PrimitiveType type, string name, Transform parent, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;

            // The CharacterController is the player's collider; the visual parts must not collide.
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            if (parent != null)
            {
                part.transform.SetParent(parent, false);
            }

            var renderer = part.GetComponent<Renderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            // Puffs and splats live in the world and stay visible to everyone, including the local player.
            if (parent != null)
            {
                renderer.shadowCastingMode = m_ShadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                m_Renderers.Add(renderer);
            }

            return part.transform;
        }

        Material CreateMaterial(string name, Color color)
        {
            Material material;
            if (m_Base != null)
            {
                material = new Material(m_Base);
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    return null;
                }

                material = new Material(shader);
            }

            material.name = $"Character {name} (instance)";
            SetColor(material, color);
            m_Materials.Add(material);
            return material;
        }

        static void SetColor(Material material, Color color)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }
        }
    }
}
