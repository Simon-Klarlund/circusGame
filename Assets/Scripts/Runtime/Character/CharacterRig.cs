using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CircusGame.Character
{
    /// <summary>
    /// Low-poly character built in code (GFX-31): meshes from <see cref="BodyMeshes"/> (torso, jointed arms and legs, big hands,
    /// boots, a head with jaw, brow ridge, nose and pointy ears) cached per <see cref="BodyBuild"/>, eyes with irises and lids,
    /// heavy brows and a morphing mouth (<see cref="FaceExpression"/>, see CharacterRig.Face.cs), plus hair, beard and the
    /// primitive-built extras. <see cref="Apply"/> places and colours the parts from a <see cref="CharacterLook"/>, and
    /// <see cref="Tick"/> animates the sickness effects (shaking hands, sweat, cough puffs, splats) and the face. The comic
    /// particle effects come from <see cref="SicknessVfx"/>; the primitive puffs and splats here are its fallback.
    /// Nothing here collides with players or is networked; every machine builds its own copy from the synced look.
    /// </summary>
    sealed partial class CharacterRig : IDisposable
    {
        const float k_HeadHeight = 1.6f;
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
        static readonly Color k_Ink = new Color(0.13f, 0.17f, 0.30f);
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
        readonly Material m_HandSkin;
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
        readonly Material m_Ink;
        readonly SicknessVfx m_Vfx;

        // Hat, accessory and the newer hair, beard, paint and costume shapes (CU-1 to CU-3) are built on first use and
        // hidden when not worn, so a plain character doesn't carry dozens of unused primitives.
        readonly Dictionary<string, Transform> m_Pieces = new Dictionary<string, Transform>();
        readonly HashSet<Transform> m_UsedPieces = new HashSet<Transform>();

        readonly Transform m_Torso;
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
        readonly Transform m_IrisLeft;
        readonly Transform m_IrisRight;
        readonly Material m_Iris;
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
        readonly Transform[] m_CostumeTrim = new Transform[k_MaxTrimParts];

        readonly List<(Transform transform, float born)> m_Puffs = new List<(Transform, float)>();
        readonly Queue<(GameObject gameObject, float born)> m_Splats = new Queue<(GameObject, float)>();
        readonly List<GameObject> m_LostTeeth = new List<GameObject>();

        CharacterLook m_Look;
        FirstPersonPlayer m_OwnerPlayer;
        float m_CarryPose;
        float m_SmokePose;
        float m_WheelPose;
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

            m_MoodSeed = owner.GetHashCode();
            ShowDirector.ReactionPlayed += OnReaction;

            m_Skin = CreateMaterial("Skin", CharacterPalette.SkinTone(1));
            m_HandSkin = CreateMaterial("Hand skin", CharacterPalette.SkinTone(1));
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
            m_Ink = CreateMaterial("Tattoo ink", k_Ink);

            var root = m_Root.transform;
            m_Torso = Part(PrimitiveType.Cube, "Torso", root, m_Shirt);
            m_CostumeBody = Part(PrimitiveType.Cube, "Costume body", root, m_Costume);
            for (var i = 0; i < k_MaxTrimParts; i++)
            {
                m_CostumeTrim[i] = Part(i < 3 ? PrimitiveType.Sphere : PrimitiveType.Cube, $"Costume trim {i + 1}", root, m_Trim);
            }
            m_HandLeft = MeshPart(CharacterMeshCache.Hand(-1f), "Hand L", root, m_HandSkin);
            m_HandRight = MeshPart(CharacterMeshCache.Hand(1f), "Hand R", root, m_HandSkin);
            BuildLimbs(root);

            m_Head = new GameObject("Head").transform;
            m_Head.SetParent(root, false);
            m_Head.localPosition = new Vector3(0f, k_HeadHeight, 0f);
            m_HeadBall = MeshPart(CharacterMeshCache.Get("Head", BodyMeshes.Head), "Skull", m_Head, m_Skin);
            m_EarLeft = MeshPart(CharacterMeshCache.Get("Ear:L", () => BodyMeshes.Ear().Mirrored()), "Ear L", m_Head, m_Skin);
            m_EarRight = MeshPart(CharacterMeshCache.Get("Ear:R", BodyMeshes.Ear), "Ear R", m_Head, m_Skin);
            m_HairCap = Part(PrimitiveType.Sphere, "Hair", m_Head, m_Hair);
            m_Mohawk = Part(PrimitiveType.Cube, "Mohawk", m_Head, m_Hair);
            m_HairBack = Part(PrimitiveType.Cube, "Long hair", m_Head, m_Hair);

            // The face features sit on their own pivot so a crooked face can twist them without the skull.
            m_Face = new GameObject("Face").transform;
            m_Face.SetParent(m_Head, false);
            m_Iris = CreateMaterial("Iris", Color.grey);
            m_EyeLeft = MeshPart(CharacterMeshCache.EyeSphere, "Eye L", m_Face, eyeWhite);
            m_EyeRight = MeshPart(CharacterMeshCache.EyeSphere, "Eye R", m_Face, eyeWhite);
            m_IrisLeft = MeshPart(CharacterMeshCache.DotSphere, "Iris L", m_Face, m_Iris);
            m_IrisRight = MeshPart(CharacterMeshCache.DotSphere, "Iris R", m_Face, m_Iris);
            m_PupilLeft = MeshPart(CharacterMeshCache.DotSphere, "Pupil L", m_Face, dark);
            m_PupilRight = MeshPart(CharacterMeshCache.DotSphere, "Pupil R", m_Face, dark);
            var browMesh = CharacterMeshCache.Get("Brow", BodyMeshes.Brow);
            m_BrowMaterial = CreateMaterial("Brow", k_Dark);
            m_BrowLeft = MeshPart(browMesh, "Brow L", m_Face, m_BrowMaterial);
            m_BrowRight = MeshPart(browMesh, "Brow R", m_Face, m_BrowMaterial);
            m_NoseBall = MeshPart(CharacterMeshCache.Get("Nose", BodyMeshes.Nose), "Nose", m_Face, m_Nose);
            m_Mouth = BuildMouth(dark);
            m_Teeth = Part(PrimitiveType.Cube, "Teeth", m_Face, tooth);
            m_ToothGap = Part(PrimitiveType.Cube, "Tooth gap", m_Face, dark);
            m_Moustache = MeshPart(CharacterMeshCache.Get("Moustache", BodyMeshes.Moustache), "Moustache", m_Face, m_Hair);
            m_Beard = MeshPart(CharacterMeshCache.Get("Beard", BodyMeshes.Beard), "Beard", m_Face, m_Hair);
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

            BuildLife(root);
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
            SetColor(m_HandSkin, look.HandSkin);
            SetColor(m_Nose, look.Nose);
            SetColor(m_Hair, look.HairColor);

            // Body. The meshes are made for the look's build (cached); the look's width only fine-tunes them.
            var build = BodyBuilds.Pick(look.Fatness);
            if (!m_HasBuild || build != m_Build)
            {
                ApplyBuildMeshes(build);
            }

            var width = look.BodyWidth;
            var bodyScale = width / BodyBuilds.NominalWidth(build);
            m_BodyScale = bodyScale;
            var torsoScale = new Vector3(bodyScale, 1f, bodyScale);
            m_Torso.localScale = torsoScale;
            m_Pelvis.localScale = torsoScale;
            m_Belt.localScale = torsoScale;
            m_Buckle.localScale = torsoScale;
            m_CostumeBody.localScale = torsoScale;
            var handX = BodyBuilds.Dims(build).ShoulderX * bodyScale + 0.03f;
            m_HandLeftHome = new Vector3(-handX, 0.76f, 0.05f);
            m_HandRightHome = new Vector3(handX, 0.76f, 0.05f);
            m_HandLeft.localPosition = m_HandLeftHome;
            m_HandRight.localPosition = m_HandRightHome;
            ApplyLimbs(look);

            // Head: the mesh is centred at eye height and faces +Z; the look widens it.
            var head = look.HeadWidth;
            m_HeadBall.localScale = new Vector3(head, 1f, 1f);
            var ear = look.EarScale;
            m_EarLeft.localPosition = new Vector3(-0.145f * head, 0f, 0f);
            m_EarRight.localPosition = new Vector3(0.145f * head, 0f, 0f);
            m_EarLeft.localScale = Vector3.one * ear;
            m_EarRight.localScale = Vector3.one * ear;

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
            SetColor(m_Iris, look.Iris);
            SetColor(m_BrowMaterial, Color.Lerp(look.HairColor, k_Dark, 0.45f));
            m_FaceHead = head;
            m_FaceEye = eye;
            m_FaceEyeX = eyeX;
            m_FaceBrowAngle = look.BrowAngle;
            m_FaceMouth = look.MouthWidth;

            // The nose sits on the face just below the eyes and grows with the nose slider.
            m_NoseBall.localPosition = new Vector3(0f, 0.002f, 0.135f);
            m_NoseBall.localScale = Vector3.one * look.NoseScale;

            m_ToothGap.gameObject.SetActive(look.ToothGap);

            m_Moustache.gameObject.SetActive(look.Beard == FacialHair.Moustache);
            m_Moustache.localPosition = new Vector3(0f, -0.042f, 0.14f);
            m_Moustache.localScale = new Vector3(look.MouthWidth, 1f, 1f);
            m_Beard.gameObject.SetActive(look.Beard == FacialHair.Beard);
            m_Beard.localPosition = Vector3.zero;
            m_Beard.localScale = new Vector3(head, 1f, 1f);
            ApplyExtraBeard(look, head, look.MouthWidth);

            PlaceFace();
            ApplyLife(look, head, eye, eyeX, eyeY);
            ApplyFacePaint(look, head, eye, eyeX, eyeY);
            ApplyCostume(look, bodyScale);
            ApplyHat(look, head);
            ApplyAccessory(look, head, bodyScale, eye, eyeX, eyeY);
            ApplyFaceTattoo(look, head, eye, eyeX, eyeY);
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

        /// <summary>Colours the torso and arms (the player's slot colour for now, so friends can tell each other apart).</summary>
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
            TickLimbs(Time.deltaTime);
            TickLife(time);
            TickFace(time, Time.deltaTime);
            if (m_Look.HandShake > 0f)
            {
                m_HandLeft.localPosition += Shake(time, 0f) * m_Look.HandShake;
                m_HandRight.localPosition += Shake(time, 10f) * m_Look.HandShake;
            }

            UpdateArms();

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

            if (m_MouthMesh != null)
            {
                Object.Destroy(m_MouthMesh);
            }

            ShowDirector.ReactionPlayed -= OnReaction;

            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            m_Materials.Clear();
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

            // Soft low-poly stand-ins for Unity's primitives (same sizes), so hats, hair and trim are not faceted 768-triangle balls.
            var soft = CharacterMeshCache.Primitive(type);
            if (soft != null)
            {
                part.GetComponent<MeshFilter>().sharedMesh = soft;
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

        /// <summary>A part that draws a generated mesh from <see cref="CharacterMeshCache"/>.</summary>
        Transform MeshPart(Mesh mesh, string name, Transform parent, Material material)
        {
            var part = Part(PrimitiveType.Cube, name, parent, material);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            return part;
        }

        static void SetMesh(Transform part, Mesh mesh) => part.GetComponent<MeshFilter>().sharedMesh = mesh;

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

            var shaded = VertexShadeShader;
            if (shaded != null)
            {
                // Same colour and smoothness, but the shader multiplies the mesh's vertex shade in (creases, highlights).
                material.shader = shaded;
            }

            material.name = $"Character {name} (instance)";
            SetColor(material, color);
            m_Materials.Add(material);
            return material;
        }

        static Shader s_VertexShadeShader;
        static bool s_LookedForShader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShaderLookup()
        {
            s_VertexShadeShader = null;
            s_LookedForShader = false;
        }

        /// <summary>
        /// URP's Particles/Lit multiplies the mesh's vertex colour into the albedo, so the generated shade (ambient occlusion in
        /// creases, highlights on nose and knuckles) shows without a texture or a new shader asset. Null when the shader is not in
        /// the build or when started with <c>-flatcharacters</c>; then the characters are lit flat with the same meshes.
        /// </summary>
        internal static Shader VertexShadeShader
        {
            get
            {
                if (!s_LookedForShader)
                {
                    s_LookedForShader = true;
                    var flat = Array.IndexOf(Environment.GetCommandLineArgs(), "-flatcharacters") >= 0;
                    var shader = flat ? null : Shader.Find("Universal Render Pipeline/Particles/Lit");
                    s_VertexShadeShader = shader != null && shader.isSupported ? shader : null;
                }

                return s_VertexShadeShader;
            }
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
