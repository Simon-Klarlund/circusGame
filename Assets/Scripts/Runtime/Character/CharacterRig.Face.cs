using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Character
{
    // The face (GFX-31): eyes with whites, irises, pupils and lids (blinking), heavy brows and a mouth that morphs between
    // expressions. Which expression to wear is decided by the engine-free ExpressionRules/ExpressionMood from state that is
    // already synced (the look's sickness, inhaling, coughing and the crowd's reactions), so nothing new goes over the network.
    // Here the pose is only blended and placed: no allocations per frame, and the mouth is one fixed mesh whose vertices move.
    sealed partial class CharacterRig
    {
        const float k_EyeY = 0.03f;
        const float k_EyeZ = 0.125f;
        const float k_MouthY = -0.062f;
        const float k_BlinkDuration = 0.14f;
        const float k_CoughFaceSeconds = 0.7f;

        readonly Transform[] m_Lids = new Transform[2];
        readonly Vector3[] m_MouthVerts = new Vector3[MouthShape.VertexCount];
        readonly ExpressionMood m_Mood = new ExpressionMood();
        Material m_BrowMaterial;
        Mesh m_MouthMesh;
        FacePose m_Pose = FacePoses.For(FaceExpression.Neutral);
        FacePose m_PlacedPose;
        float m_PlacedLid = -1f;
        float m_LidCover;
        float m_FaceHead = 1f;
        float m_FaceEye = 1f;
        float m_FaceEyeX = 0.05f;
        float m_FaceBrowAngle;
        float m_FaceMouth = 1f;
        float m_CoughUntil = -1f;
        float m_NextBlink = 2f;
        float m_BlinkStart = -10f;
        int m_MoodSeed;

        /// <summary>The expression the face is blending toward right now.</summary>
        public FaceExpression Expression { get; private set; }

        Transform BuildMouth(Material material)
        {
            var normals = new Vector3[MouthShape.VertexCount];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.forward;
            }

            m_MouthMesh = new Mesh { name = "Character mouth" };
            m_MouthMesh.MarkDynamic();
            m_MouthMesh.vertices = m_MouthVerts;
            m_MouthMesh.normals = normals;
            m_MouthMesh.triangles = MouthShape.Triangles;
            return MeshPart(m_MouthMesh, "Mouth", m_Face, material);
        }

        void BuildEyelids()
        {
            for (var side = 0; side < 2; side++)
            {
                m_Lids[side] = MeshPart(CharacterMeshCache.EyeSphere, side == 0 ? "Lid L" : "Lid R", m_Face, m_Skin);
                m_Lids[side].gameObject.SetActive(false);
            }
        }

        /// <summary>A crowd reaction (cheer, boo, gasp, laugh) brings out a matching face on everyone for a moment.</summary>
        void OnReaction(CrowdReaction reaction)
        {
            if (ExpressionRules.TryFromReaction(reaction, out var expression))
            {
                m_Mood.Trigger(expression, Time.time, ExpressionRules.ReactionSeconds);
            }
        }

        /// <summary>Picks the expression, blinks, blends the pose and moves the face when anything changed. Call once per frame.</summary>
        void TickFace(float time, float deltaTime)
        {
            if (time >= m_NextBlink)
            {
                m_BlinkStart = time;
                // Now and then a double blink, otherwise every 2 to 6 seconds.
                m_NextBlink = time + (Random.value < 0.15f ? 0.35f : Random.Range(2f, 6f));
            }

            var blink = Mathf.Clamp01((time - m_BlinkStart) / k_BlinkDuration);
            var closed = blink >= 1f ? 0f : 1f - Mathf.Abs(blink * 2f - 1f);

            Expression = m_Mood.Current(time, time < m_CoughUntil, m_Inhaling, m_Look.FaceSickness, m_MoodSeed);
            m_Pose = FacePose.Approach(m_Pose, FacePoses.For(Expression), deltaTime, FacePoses.BlendRate);
            m_LidCover = Mathf.Max(closed, m_Pose.LidClose);

            if (!SamePose(m_Pose, m_PlacedPose) || !Mathf.Approximately(m_LidCover, m_PlacedLid))
            {
                PlaceFace();
            }
        }

        static bool SamePose(FacePose a, FacePose b) =>
            Mathf.Approximately(a.BrowRaise, b.BrowRaise) && Mathf.Approximately(a.BrowAngle, b.BrowAngle)
            && Mathf.Approximately(a.LidClose, b.LidClose) && Mathf.Approximately(a.Smile, b.Smile)
            && Mathf.Approximately(a.MouthOpen, b.MouthOpen) && Mathf.Approximately(a.MouthWidth, b.MouthWidth)
            && Mathf.Approximately(a.PupilScale, b.PupilScale) && Mathf.Approximately(a.EyeScale, b.EyeScale);

        /// <summary>Puts the eyes, lids, brows, mouth and teeth where the look and the current pose say.</summary>
        void PlaceFace()
        {
            m_PlacedPose = m_Pose;
            m_PlacedLid = m_LidCover;
            var pose = m_Pose;
            var head = m_FaceHead;
            var eyeX = m_FaceEyeX;
            var eye = m_FaceEye * pose.EyeScale;

            m_EyeLeft.localPosition = new Vector3(-eyeX, k_EyeY, k_EyeZ);
            m_EyeRight.localPosition = new Vector3(eyeX, k_EyeY, k_EyeZ);
            m_EyeLeft.localScale = m_EyeRight.localScale = Vector3.one * (0.055f * eye);

            // The iris is a flattened disc on the front of the eyeball and the pupil sits on it.
            var irisZ = k_EyeZ + 0.0215f * eye;
            var pupilZ = k_EyeZ + 0.0262f * eye;
            m_IrisLeft.localPosition = new Vector3(-eyeX, k_EyeY, irisZ);
            m_IrisRight.localPosition = new Vector3(eyeX, k_EyeY, irisZ);
            m_IrisLeft.localScale = m_IrisRight.localScale = new Vector3(0.034f, 0.034f, 0.014f) * eye;
            m_PupilLeft.localPosition = new Vector3(-eyeX, k_EyeY, pupilZ);
            m_PupilRight.localPosition = new Vector3(eyeX, k_EyeY, pupilZ);
            m_PupilLeft.localScale = m_PupilRight.localScale = new Vector3(0.016f, 0.016f, 0.012f) * (eye * pose.PupilScale);

            // The upper lid is a flattened skin sphere over the top of the eye; fully closed it covers the whole eyeball.
            var lidRadius = 0.0275f * eye * 1.12f;
            var cover = m_LidCover;
            var lidOn = cover > 0.03f;
            for (var side = 0; side < 2; side++)
            {
                var lid = m_Lids[side];
                if (lid.gameObject.activeSelf != lidOn)
                {
                    lid.gameObject.SetActive(lidOn);
                }

                if (lidOn)
                {
                    lid.localPosition = new Vector3(side == 0 ? -eyeX : eyeX, k_EyeY + lidRadius - cover * lidRadius, k_EyeZ);
                    lid.localScale = new Vector3(lidRadius * 2f, lidRadius * 2f * cover, lidRadius * 2f);
                }
            }

            // Rotating about +Z lifts a brow's +X end, so the left brow turns the other way: angry = inner ends down.
            var angle = m_FaceBrowAngle + pose.BrowAngle;
            var browY = k_EyeY + 0.054f + 0.012f * (m_FaceEye - 1f) + pose.BrowRaise;
            var browZ = BrowZ(eyeX, browY, head);
            m_BrowLeft.localPosition = new Vector3(-eyeX, browY, browZ);
            m_BrowRight.localPosition = new Vector3(eyeX, browY, browZ);
            m_BrowLeft.localRotation = Quaternion.Euler(0f, 0f, -angle);
            m_BrowRight.localRotation = Quaternion.Euler(0f, 0f, angle);
            m_BrowLeft.localScale = m_BrowRight.localScale = Vector3.one * 1.25f;

            // The mouth: every point sits on the face's surface, so a wide smile follows the curve of the cheeks.
            var half = 0.04f * m_FaceMouth * pose.MouthWidth;
            for (var column = 0; column < MouthShape.Columns; column++)
            {
                MouthShape.Column(column, half, k_MouthY, pose.Smile, pose.MouthOpen, out var x, out var upper, out var lower);
                m_MouthVerts[column] = new Vector3(x, upper, BodyMeshes.HeadSurfaceZ(x, upper, head) + 0.004f);
                m_MouthVerts[MouthShape.Columns + column] = new Vector3(x, lower, BodyMeshes.HeadSurfaceZ(x, lower, head) + 0.004f);
            }

            m_MouthMesh.vertices = m_MouthVerts;
            m_MouthMesh.RecalculateBounds();

            // Teeth show behind the upper lip once the mouth is open.
            var middle = MouthShape.Columns / 2;
            var gap = m_MouthVerts[middle].y - m_MouthVerts[MouthShape.Columns + middle].y;
            var teethOn = pose.MouthOpen > 0.12f;
            if (m_Teeth.gameObject.activeSelf != teethOn)
            {
                m_Teeth.gameObject.SetActive(teethOn);
            }

            var gapOn = teethOn && m_Look.ToothGap;
            if (m_ToothGap.gameObject.activeSelf != gapOn)
            {
                m_ToothGap.gameObject.SetActive(gapOn);
            }

            if (teethOn)
            {
                var height = Mathf.Min(0.012f, gap * 0.45f);
                var y = m_MouthVerts[middle].y - height * 0.5f - 0.001f;
                var z = m_MouthVerts[middle].z + 0.002f;
                m_Teeth.localPosition = new Vector3(0f, y, z);
                m_Teeth.localScale = new Vector3(half * 1.4f, height, 0.006f);
                m_ToothGap.localPosition = new Vector3(0.012f * m_FaceMouth, y, z + 0.002f);
                m_ToothGap.localScale = new Vector3(0.008f, height * 1.02f, 0.006f);
            }
        }

        // Brows sit on the face's surface, with the brow ridge's bump between y = 0.046 and 0.086.
        static float BrowZ(float x, float y, float head) =>
            BodyMeshes.HeadSurfaceZ(x, y, head) + 0.01f + 0.014f * Mathf.Clamp01(1f - Mathf.Abs(y - 0.066f) / 0.02f);
    }
}
