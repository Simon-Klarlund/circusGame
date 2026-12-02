using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Character
{
    // Jointed legs, boots, sleeved arms with elbows and big hands (GFX-23, GFX-31). Split out of CharacterRig.cs like the extras;
    // looks only, nothing is networked. The meshes come from BodyMeshes (one set per BodyBuild, cached); here they are placed,
    // walked and posed. The arms use a two-bone solve between shoulder and hand, so every hand pose bends the elbow.
    sealed partial class CharacterRig
    {
        const float k_StrideRadians = 0.6f;
        const float k_ArmSwing = 0.16f;
        const float k_StridePerMetre = 2.4f;

        static readonly Color k_Pants = new Color(0.22f, 0.21f, 0.27f);
        static readonly Color k_Shoe = new Color(0.30f, 0.20f, 0.13f);
        static readonly Color k_Sole = new Color(0.09f, 0.07f, 0.06f);
        static readonly Color k_Belt = new Color(0.26f, 0.16f, 0.09f);

        readonly Transform[] m_LegPivots = new Transform[2];
        readonly Transform[] m_Knees = new Transform[2];
        readonly Transform[] m_Ankles = new Transform[2];
        readonly Transform[] m_Thighs = new Transform[2];
        readonly Transform[] m_Shins = new Transform[2];
        readonly Transform[] m_Uppers = new Transform[2];
        readonly Transform[] m_Fores = new Transform[2];
        readonly Transform[] m_Cuffs = new Transform[2];
        Transform m_Pelvis;
        Transform m_Belt;
        Transform m_Buckle;
        Material m_Pants;
        Material m_Shoe;
        Material m_Sole;
        Material m_BeltMaterial;
        BodyBuild m_Build;
        bool m_HasBuild;
        float m_BodyScale = 1f;
        bool m_Inhaling;
        Vector3 m_LastOwnerPosition;
        float m_Phase;
        float m_Speed;
        float m_Swing;
        bool m_HasLastPosition;
        bool m_ArmsPosed;
        float m_ArmLeftDegrees;
        float m_ArmRightDegrees;

        void BuildLimbs(Transform root)
        {
            m_Pants = CreateMaterial("Pants", k_Pants);
            m_Shoe = CreateMaterial("Shoes", k_Shoe);
            m_Sole = CreateMaterial("Soles", k_Sole);
            m_BeltMaterial = CreateMaterial("Belt", k_Belt);
            m_Pelvis = Part(PrimitiveType.Cube, "Pelvis", root, m_Pants);
            m_Belt = Part(PrimitiveType.Cube, "Belt", root, m_BeltMaterial);
            m_Buckle = Part(PrimitiveType.Cube, "Buckle", root, m_Gold);
            var boot = CharacterMeshCache.Get("Boot", BodyMeshes.Boot);
            var sole = CharacterMeshCache.Get("BootSole", BodyMeshes.BootSole);
            var toe = CharacterMeshCache.Get("ToeCap", BodyMeshes.ToeCap);
            for (var side = 0; side < 2; side++)
            {
                var tag = side == 0 ? "L" : "R";
                var hip = new GameObject($"Leg {tag}").transform;
                hip.SetParent(root, false);
                m_LegPivots[side] = hip;
                m_Thighs[side] = Part(PrimitiveType.Cube, "Thigh", hip, m_Pants);

                var knee = new GameObject("Knee").transform;
                knee.SetParent(hip, false);
                knee.localPosition = new Vector3(0f, -BodyMeshes.ThighLength, 0f);
                m_Knees[side] = knee;
                m_Shins[side] = Part(PrimitiveType.Cube, "Shin", knee, m_Pants);

                var ankle = new GameObject("Ankle").transform;
                ankle.SetParent(knee, false);
                ankle.localPosition = new Vector3(0f, -BodyMeshes.ShinLength, 0f);
                m_Ankles[side] = ankle;
                MeshPart(boot, "Boot", ankle, m_Shoe);
                MeshPart(sole, "Sole", ankle, m_Sole);
                MeshPart(toe, "Toe cap", ankle, m_Sole);

                m_Uppers[side] = Part(PrimitiveType.Cube, $"Upper arm {tag}", root, m_Shirt);
                m_Fores[side] = Part(PrimitiveType.Cube, $"Forearm {tag}", root, m_Skin);
                m_Cuffs[side] = Part(PrimitiveType.Cube, "Cuff", m_Fores[side], m_Shirt);
            }
        }

        /// <summary>Swaps the cached meshes of every build-dependent part (torso, limbs, trousers, belt, costume shell).</summary>
        void ApplyBuildMeshes(BodyBuild build)
        {
            m_Build = build;
            m_HasBuild = true;
            SetMesh(m_Torso, CharacterMeshCache.Get("Torso", build, BodyMeshes.Torso));
            SetMesh(m_CostumeBody, CharacterMeshCache.Get("TorsoShell", build, BodyMeshes.TorsoShell));
            SetMesh(m_Pelvis, CharacterMeshCache.Get("Pelvis", build, BodyMeshes.Pelvis));
            SetMesh(m_Belt, CharacterMeshCache.Get("Belt", build, BodyMeshes.Belt));
            SetMesh(m_Buckle, CharacterMeshCache.Get("Buckle", build, BodyMeshes.Buckle));
            SetMesh(m_Neck, CharacterMeshCache.Get("Neck", build, BodyMeshes.Neck));
            var thigh = CharacterMeshCache.Get("Thigh", build, BodyMeshes.Thigh);
            var shin = CharacterMeshCache.Get("Shin", build, BodyMeshes.Shin);
            var upper = CharacterMeshCache.Get("UpperArm", build, BodyMeshes.UpperArm);
            var fore = CharacterMeshCache.Get("Forearm", build, BodyMeshes.Forearm);
            var cuff = CharacterMeshCache.Get("Cuff", build, BodyMeshes.Cuff);
            for (var side = 0; side < 2; side++)
            {
                SetMesh(m_Thighs[side], thigh);
                SetMesh(m_Shins[side], shin);
                SetMesh(m_Uppers[side], upper);
                SetMesh(m_Fores[side], fore);
                SetMesh(m_Cuffs[side], cuff);
            }
        }

        void ApplyLimbs(CharacterLook look)
        {
            var d = BodyBuilds.Dims(m_Build);
            var thick = m_BodyScale;
            var boot = d.HemR * 10f;
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                m_LegPivots[side].localPosition = new Vector3(sign * d.HipX * thick, BodyMeshes.HipHeight, 0f);
                m_Thighs[side].localScale = new Vector3(thick, BodyMeshes.ThighLength, thick);
                m_Shins[side].localScale = new Vector3(thick, BodyMeshes.ShinLength, thick);
                foreach (Transform child in m_Ankles[side])
                {
                    child.localScale = new Vector3(boot, 1f, boot);
                }
            }
        }

        // A leg swung back bends at the knee; one swung forward stays nearly straight.
        static float KneeBend(float swingDegrees) => Mathf.Max(0f, swingDegrees) * 1.1f + Mathf.Max(0f, -swingDegrees) * 0.2f;

        /// <summary>Walks the legs and swings the hands from how fast the owner moves. Call before the hands are shaken.</summary>
        void TickLimbs(float deltaTime)
        {
            var position = m_Owner.position;
            if (m_HasLastPosition && deltaTime > 0f)
            {
                var flat = position - m_LastOwnerPosition;
                flat.y = 0f;
                var speed = flat.magnitude / deltaTime;

                // A teleport (truck, jail, arrival) is not a sprint.
                m_Speed = speed > 15f ? 0f : Mathf.Lerp(m_Speed, speed, 1f - Mathf.Exp(-12f * deltaTime));
            }

            m_LastOwnerPosition = position;
            m_HasLastPosition = true;

            m_Phase += m_Speed * deltaTime * k_StridePerMetre;
            m_Swing = Mathf.Clamp01(m_Speed / 2.5f);

            // Sprinting (6.5 m/s against a 4 m/s walk) takes longer steps and swings the arms wider.
            m_Run = Mathf.Clamp01((m_Speed - 4.2f) / 2f);
            var angle = Mathf.Sin(m_Phase) * k_StrideRadians * (1f + 0.5f * m_Run) * m_Swing * Mathf.Rad2Deg;
            m_LegPivots[0].localRotation = Quaternion.Euler(angle, 0f, 0f);
            m_LegPivots[1].localRotation = Quaternion.Euler(-angle, 0f, 0f);
            m_Knees[0].localRotation = Quaternion.Euler(KneeBend(angle), 0f, 0f);
            m_Knees[1].localRotation = Quaternion.Euler(KneeBend(-angle), 0f, 0f);

            var hand = Mathf.Sin(m_Phase) * k_ArmSwing * (1f + 0.7f * m_Run) * m_Swing;
            var left = m_HandLeftHome + new Vector3(0f, 0f, hand);
            var right = m_HandRightHome + new Vector3(0f, 0f, -hand);
            PoseHands(deltaTime, ref left, ref right);
            if (m_ArmsPosed)
            {
                PoseArmsAt(ref left, ref right);
            }

            m_HandLeft.localPosition = left;
            m_HandRight.localPosition = right;
        }

        /// <summary>
        /// Holds both arms at an angle from hanging (positive raises them forwards and up, as Stefan's show poses did), for NPCs that are
        /// not driven by a player (#443). The two-bone solve still bends the elbows. <see cref="ReleaseArms"/> goes back to the normal pose.
        /// </summary>
        public void SetArmAngles(float leftDegrees, float rightDegrees)
        {
            m_ArmsPosed = true;
            m_ArmLeftDegrees = leftDegrees;
            m_ArmRightDegrees = rightDegrees;
        }

        public void ReleaseArms() => m_ArmsPosed = false;

        void PoseArmsAt(ref Vector3 left, ref Vector3 right)
        {
            var d = BodyBuilds.Dims(m_Build);
            var reach = (BodyMeshes.UpperArmLength + BodyMeshes.ForearmLength) * d.ArmFactor * 0.92f;
            var x = d.ShoulderX * m_BodyScale;
            left = new Vector3(-x, BodyMeshes.ShoulderHeight, 0f) + Quaternion.Euler(-m_ArmLeftDegrees, 0f, -8f) * Vector3.down * reach;
            right = new Vector3(x, BodyMeshes.ShoulderHeight, 0f) + Quaternion.Euler(-m_ArmRightDegrees, 0f, 8f) * Vector3.down * reach;
        }

        /// <summary>
        /// What other players do with their hands (GFX-28): carry an item in front of the chest, lift a cigarette to the
        /// mouth while inhaling and hold the wheel when seated. Each pose fades in and out so it never snaps.
        /// </summary>
        void PoseHands(float deltaTime, ref Vector3 left, ref Vector3 right)
        {
            if (m_OwnerPlayer == null)
            {
                m_OwnerPlayer = m_Owner.GetComponentInParent<FirstPersonPlayer>();
            }

            var player = m_OwnerPlayer;
            if (player == null)
            {
                return;
            }

            var network = BackRoomNetwork.Current;
            var carrying = network != null && network.Factory != null && !network.Factory.GetHeld(player.OwnerClientId).IsEmpty;
            var participant = ShowParticipant.ForClient(player.OwnerClientId);
            var smoking = participant != null && participant.InhaleProgress > 0f;
            m_Inhaling = smoking;
            var blend = 1f - Mathf.Exp(-10f * deltaTime);
            m_CarryPose = Mathf.Lerp(m_CarryPose, carrying ? 1f : 0f, blend);
            m_SmokePose = Mathf.Lerp(m_SmokePose, smoking ? 1f : 0f, blend);
            m_WheelPose = Mathf.Lerp(m_WheelPose, player.IsSeated ? 1f : 0f, blend);

            left = Vector3.Lerp(left, new Vector3(-0.15f, 1.0f, 0.45f), m_CarryPose);
            right = Vector3.Lerp(right, new Vector3(0.15f, 1.0f, 0.45f), m_CarryPose);
            right = Vector3.Lerp(right, new Vector3(0.05f, 1.62f, 0.22f), m_SmokePose);
            left = Vector3.Lerp(left, new Vector3(-0.2f, 1.1f, 0.4f), m_WheelPose);
            right = Vector3.Lerp(right, new Vector3(0.2f, 1.1f, 0.4f), m_WheelPose);
        }

        /// <summary>
        /// Poses each arm from its shoulder to its hand with a two-bone solve: the elbow lands where the bones' lengths put it,
        /// bending back and out of the line, then the upper arm, forearm and hand follow. Runs after the hands moved this frame.
        /// </summary>
        void UpdateArms()
        {
            var d = BodyBuilds.Dims(m_Build);
            var upperLength = BodyMeshes.UpperArmLength * d.ArmFactor;
            var foreLength = BodyMeshes.ForearmLength * d.ArmFactor;
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                var shoulder = new Vector3(sign * d.ShoulderX * m_BodyScale, BodyMeshes.ShoulderHeight, 0f);
                var hand = side == 0 ? m_HandLeft.localPosition : m_HandRight.localPosition;
                var toHand = hand - shoulder;
                var distance = Mathf.Max(toHand.magnitude, 0.01f);
                var along = toHand / distance;

                // Law of cosines: how far along the line the elbow's foot is and how far it sticks out sideways.
                var reach = Mathf.Clamp(distance, Mathf.Abs(upperLength - foreLength) + 0.01f, upperLength + foreLength - 0.005f);
                var foot = (upperLength * upperLength - foreLength * foreLength + reach * reach) / (2f * reach);
                var bend = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - foot * foot));
                var pole = new Vector3(sign * 0.3f, -0.8f, -0.5f);
                var sideways = pole - along * Vector3.Dot(pole, along);
                sideways = sideways.sqrMagnitude > 1e-6f ? sideways.normalized : Vector3.back;
                var elbow = shoulder + along * foot + sideways * bend;

                var upper = m_Uppers[side];
                var fore = m_Fores[side];
                var thick = m_BodyScale;
                upper.localPosition = shoulder;
                upper.localRotation = Quaternion.FromToRotation(Vector3.down, elbow - shoulder);
                upper.localScale = new Vector3(thick, (elbow - shoulder).magnitude, thick);
                var forearm = hand - elbow;
                fore.localPosition = elbow;
                fore.localRotation = Quaternion.FromToRotation(Vector3.down, forearm);
                fore.localScale = new Vector3(thick, forearm.magnitude, thick);

                var palm = side == 0 ? m_HandLeft : m_HandRight;
                palm.localRotation = fore.localRotation;
                palm.localScale = Vector3.one * d.HandScale;
            }
        }
    }
}
