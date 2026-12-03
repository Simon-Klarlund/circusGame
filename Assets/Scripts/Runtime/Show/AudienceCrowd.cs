using System.Collections.Generic;
using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The audience: simple people with faces, hats and coloured coats on the benches that show the hype without a bar (docs/milestone-2.md, section 7).
    /// Local graphics only; driven by the replicated hype and the server's reaction events.
    /// </summary>
    public sealed class AudienceCrowd : MonoBehaviour
    {
        /// <summary>Hides the whole audience, for example while the lot is empty and the tent isn't up yet (CH-6).</summary>
        public static bool Hidden { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHidden() => Hidden = false;

        /// <summary>
        /// How many seats (from the first) hold someone: during the pre-show and its show exactly the people let in
        /// (#351), otherwise every seat. Pickpocketing only works on these.
        /// </summary>
        public static int PresentCount()
        {
            // The benches stay empty while the lot is being set up and the posters are not all hung, the same gate as the pre-show's start (#473, HV-7).
            var lot = CircusGame.Lot.LotSetupNetwork.Current;
            if (lot != null && lot.IsOnline && (lot.Setup.IsActive || lot.Posters.Left > 0))
            {
                return 0;
            }

            var preShow = CircusGame.PreShow.PreShowNetwork.Current;
            return preShow != null && (preShow.IsActive || (preShow.IsFinished && preShow.Crowd.Inside > 0))
                ? preShow.Crowd.Inside : int.MaxValue;
        }

        sealed class Member
        {
            public Transform Body;
            public Vector3 Seat;
            public float Phase;
            public float Speed;
            public bool LeavesWhenHostile;
            public bool Whistler;
            public float Angle;
            public Transform Mouth;
            public Transform[] Brows;
            public Transform[] Lids;
            public Vector3[] BrowRest;
            public Vector3[] LidRest;
        }

        // Rest places of the brows and lids on the head, in the figure's head space (set per figure in BuildFigure).
        sealed class FaceRig
        {
            public Transform Mouth;
            public Transform[] Brows = new Transform[2];
            public Transform[] Lids = new Transform[2];
            public Vector3[] BrowRest = new Vector3[2];
            public Vector3[] LidRest = new Vector3[2];
        }

        const int k_LookSeed = 7;

        // Seated: the torso's lower edge (0.6 m on the rig's scale) rests on the bench.
        const float k_SitDrop = 0.6f;
        static readonly Vector3 k_MouthClosed = new Vector3(0.05f, 0.008f, 0.012f);
        static readonly Vector3 k_MouthOpen = new Vector3(0.05f, 0.04f, 0.012f);
        static readonly Color k_Dark = new Color(0.10f, 0.08f, 0.08f);
        static readonly Color k_Trousers = new Color(0.22f, 0.21f, 0.27f);

        const float k_WaveSeconds = 3.5f;
        const float k_FaintSeconds = 3.5f;

        readonly List<Member> m_Members = new List<Member>();
        Material m_BaseMaterial;
        Material m_TomatoMaterial;
        Material m_FlowerMaterial;
        CrowdReaction? m_Reaction;
        float m_ReactionUntil;
        float m_ThrowTimer;
        float m_WaveStartedAt = -100f;
        float m_FaintUntil;
        int m_FaintIndex = -1;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
            m_TomatoMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.85f, 0.18f, 0.12f), "Audience tomato");
            m_FlowerMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.95f, 0.85f, 0.25f), "Audience flower");

            var random = new System.Random(k_LookSeed);
            for (var i = 0; i < ShowArena.AudienceSeats.Count; i++)
            {
                var seat = ShowArena.AudienceSeats[i];
                var root = new GameObject($"Audience {i}").transform;
                root.SetParent(transform, false);
                root.position = seat;
                var toRing = ShowArena.RingCenter - seat;
                toRing.y = 0f;
                root.rotation = Quaternion.LookRotation(toRing);

                var face = BuildFigure(root, AudienceLooks.For(k_LookSeed, i));

                m_Members.Add(new Member
                {
                    Body = root,
                    Seat = seat,
                    Phase = (float)random.NextDouble() * 10f,
                    Speed = 0.8f + (float)random.NextDouble() * 0.6f,
                    LeavesWhenHostile = random.NextDouble() < 0.3,
                    Whistler = random.NextDouble() < 0.35,
                    Angle = Mathf.Atan2(seat.z - ShowArena.RingCenter.z, seat.x - ShowArena.RingCenter.x),
                    Mouth = face.Mouth,
                    Brows = face.Brows,
                    Lids = face.Lids,
                    BrowRest = face.BrowRest,
                    LidRest = face.LidRest,
                });
            }
        }

        /// <summary>
        /// A seated figure from the rig's shared meshes (#443): torso, hips, arms in the lap, head with nose, eyes, mouth, hair and hat.
        /// Meshes and materials are shared by every seat; only the seat's own transforms ever change. Returns the face parts that move on reactions: mouth, brows and lids (shared meshes, #468).
        /// </summary>
        static FaceRig BuildFigure(Transform root, AudienceLook look)
        {
            var build = look.Build;
            var d = BodyBuilds.Dims(build);
            var figure = new GameObject("Figure").transform;
            figure.SetParent(root, false);
            figure.localPosition = new Vector3(0f, -k_SitDrop * look.Height, 0f);
            figure.localScale = new Vector3(look.Width, look.Height, look.Width);

            var skin = NpcParts.Shaded(CharacterPalette.SkinTone(look.Skin));
            var shirt = NpcParts.Shaded(NpcParts.Rgb(look.ShirtRgb));
            var hair = NpcParts.Shaded(CharacterPalette.HairColor(look.HairColor));
            var dark = NpcParts.Shaded(k_Dark);
            NpcParts.Add(figure, "Torso", CharacterMeshCache.Get("Torso", build, BodyMeshes.Torso), shirt, Vector3.zero, Vector3.one);
            NpcParts.Add(figure, "Hips", CharacterMeshCache.Get("Pelvis", build, BodyMeshes.Pelvis), NpcParts.Shaded(k_Trousers), Vector3.zero, Vector3.one);

            // Arms hang from the shoulders with the forearms forward, hands in the lap.
            var upper = CharacterMeshCache.Get("UpperArm", build, BodyMeshes.UpperArm);
            var fore = CharacterMeshCache.Get("Forearm", build, BodyMeshes.Forearm);
            var upperLength = BodyMeshes.UpperArmLength * d.ArmFactor;
            var foreLength = BodyMeshes.ForearmLength * d.ArmFactor;
            for (var side = -1; side <= 1; side += 2)
            {
                var shoulder = new Vector3(side * d.ShoulderX, BodyMeshes.ShoulderHeight, 0f);
                var upperDirection = new Vector3(side * 0.12f, -1f, 0f);
                var arm = NpcParts.Add(figure, "Upper arm", upper, shirt, shoulder, new Vector3(1f, upperLength, 1f));
                arm.localRotation = Quaternion.FromToRotation(Vector3.down, upperDirection);
                var elbow = shoulder + upperDirection.normalized * upperLength;
                var forearm = NpcParts.Add(figure, "Forearm", fore, skin, elbow, new Vector3(1f, foreLength, 1f));
                forearm.localRotation = Quaternion.FromToRotation(Vector3.down, new Vector3(-side * 0.1f, -0.35f, 0.9f));
            }

            var head = new GameObject("Head").transform;
            head.SetParent(figure, false);
            head.localPosition = new Vector3(0f, BodyMeshes.HeadHeight, 0f);
            var width = look.HeadWidth;
            NpcParts.Add(head, "Skull", CharacterMeshCache.Get("Head", BodyMeshes.Head), skin, Vector3.zero, new Vector3(width, 1f, 1f));
            NpcParts.Add(head, "Nose", CharacterMeshCache.Get("Nose", BodyMeshes.Nose), skin, new Vector3(0f, 0.002f, 0.135f), Vector3.one);
            const float eyeY = 0.03f;
            var eyeX = 0.045f * width;
            var eyeZ = BodyMeshes.HeadSurfaceZ(eyeX, eyeY, width) - 0.006f;
            NpcParts.Add(head, "Eye L", CharacterMeshCache.DotSphere, dark, new Vector3(-eyeX, eyeY, eyeZ), Vector3.one * 0.04f);
            NpcParts.Add(head, "Eye R", CharacterMeshCache.DotSphere, dark, new Vector3(eyeX, eyeY, eyeZ), Vector3.one * 0.04f);
            const float mouthY = -0.055f;
            var mouth = NpcParts.Add(head, "Mouth", CharacterMeshCache.Primitive(PrimitiveType.Cube), dark,
                new Vector3(0f, mouthY, BodyMeshes.HeadSurfaceZ(0f, mouthY, width) - 0.002f), k_MouthClosed);

            // Brows and lids (#468): shared meshes, moved by the crowd's mood each frame (AudienceFace).
            var rig = new FaceRig { Mouth = mouth };
            var browMesh = CharacterMeshCache.Get("Brow", BodyMeshes.Brow);
            var browMaterial = NpcParts.Shaded(Color.Lerp(CharacterPalette.HairColor(look.HairColor), k_Dark, 0.45f));
            var lidMaterial = skin;
            const float browY = eyeY + 0.045f;
            for (var side = 0; side < 2; side++)
            {
                var x = (side == 0 ? -1f : 1f) * eyeX;
                rig.BrowRest[side] = new Vector3(x, browY, BodyMeshes.HeadSurfaceZ(x, browY, width) + 0.004f);
                rig.Brows[side] = NpcParts.Add(head, side == 0 ? "Brow L" : "Brow R", browMesh, browMaterial, rig.BrowRest[side], new Vector3(0.75f, 0.9f, 0.9f));
                rig.LidRest[side] = new Vector3(x, eyeY + 0.02f, eyeZ - 0.004f);
                rig.Lids[side] = NpcParts.Add(head, side == 0 ? "Lid L" : "Lid R", CharacterMeshCache.DotSphere, lidMaterial, rig.LidRest[side], new Vector3(0.05f, 0.001f, 0.05f));
            }

            if (look.Beard == FacialHair.Moustache)
            {
                NpcParts.Add(head, "Moustache", CharacterMeshCache.Get("Moustache", BodyMeshes.Moustache), hair, new Vector3(0f, -0.042f, 0.14f), Vector3.one);
            }
            else if (look.Beard == FacialHair.Beard)
            {
                NpcParts.Add(head, "Beard", CharacterMeshCache.Get("Beard:low", () => HairMeshes.FullBeard(true)), hair, Vector3.zero, new Vector3(width, 1f, 1f));
            }

            var soft = CharacterMeshCache.Primitive(PrimitiveType.Sphere);
            var box = CharacterMeshCache.Primitive(PrimitiveType.Cube);
            var hatOn = look.Hat != Hat.None;
            if (look.Hair != HairStyle.Bald)
            {
                // The same real hair shapes as the rig, in a cheaper tessellation shared by every seat.
                var hairMesh = CharacterMeshCache.Get($"Hair:low:{look.Hair}:{hatOn}", () => HairMeshes.Hair(look.Hair, hatOn, true) ?? new MeshData());
                if (hairMesh.vertexCount > 0)
                {
                    NpcParts.Add(head, "Hair", hairMesh, hair, Vector3.zero, new Vector3(width, 1f, 1f));
                }
            }

            if (look.Hat != Hat.None)
            {
                var hat = NpcParts.Shaded(NpcParts.Rgb(look.HatRgb));
                if (look.Hat == Hat.Bowler)
                {
                    NpcParts.Add(head, "Bowler dome", soft, hat, new Vector3(0f, 0.15f, 0f), new Vector3(0.27f * width, 0.22f, 0.27f));
                    NpcParts.Add(head, "Bowler brim", CharacterMeshCache.Primitive(PrimitiveType.Cylinder), hat, new Vector3(0f, 0.135f, 0f),
                        new Vector3(0.34f * width, 0.007f, 0.34f));
                }
                else
                {
                    NpcParts.Add(head, "Cap", soft, hat, new Vector3(0f, 0.12f, -0.005f), new Vector3(0.33f * width, 0.12f, 0.32f));
                    NpcParts.Add(head, "Cap peak", box, hat, new Vector3(0f, 0.115f, 0.15f), new Vector3(0.2f * width, 0.012f, 0.09f))
                        .localRotation = Quaternion.Euler(8f, 0f, 0f);
                }
            }

            return rig;
        }

        public void React(CrowdReaction reaction)
        {
            switch (reaction)
            {
                case CrowdReaction.Gasp:
                case CrowdReaction.Laugh:
                case CrowdReaction.Ooh:
                case CrowdReaction.Cheer:
                case CrowdReaction.Boo:
                case CrowdReaction.Chant:
                case CrowdReaction.Whistle:
                    m_Reaction = reaction;
                    m_ReactionUntil = Time.time + (reaction == CrowdReaction.Laugh ? 1.6f : 0.9f);
                    break;
                case CrowdReaction.Encore:
                    m_Reaction = reaction;
                    m_ReactionUntil = Time.time + 3f;
                    break;
                // The wave and a faint run on their own clocks, so a cheer on top doesn't cut them short (SB-14).
                case CrowdReaction.Wave:
                    m_WaveStartedAt = Time.time;
                    break;
                case CrowdReaction.Faint:
                    if (m_Members.Count > 0)
                    {
                        m_FaintIndex = Random.Range(0, m_Members.Count);
                        m_FaintUntil = Time.time + k_FaintSeconds;
                    }

                    break;
            }
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var inShow = director != null && director.InShow && director.Phase != ShowPhase.PrepRoom;
            var mood = inShow ? director.Mood : CrowdMood.Murmur;
            var time = Time.time;
            var reaction = time < m_ReactionUntil ? m_Reaction : null;

            var waveT = (time - m_WaveStartedAt) / k_WaveSeconds;
            var waveFront = waveT >= 0f && waveT <= 1f ? -Mathf.PI + waveT * 2f * Mathf.PI * 1.15f : float.NaN;

            var present = PresentCount();

            for (var index = 0; index < m_Members.Count; index++)
            {
                var member = m_Members[index];
                var gone = Hidden || index >= present || (inShow && mood == CrowdMood.Hostile && member.LeavesWhenHostile);
                if (member.Body.gameObject.activeSelf == gone)
                {
                    member.Body.gameObject.SetActive(!gone);
                }

                if (gone)
                {
                    continue;
                }

                var t = time * member.Speed + member.Phase;
                var lift = 0f;
                var lean = 0f;
                var shake = 0f;
                var stand = 1f;

                switch (mood)
                {
                    case CrowdMood.Hostile: lean = -5f; break;
                    case CrowdMood.Murmur: lean = Mathf.Sin(t * 0.8f) * 4f; break;
                    case CrowdMood.Applause: lift = Mathf.Abs(Mathf.Sin(t * 6f)) * 0.05f; break;
                    case CrowdMood.Cheer: lift = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.25f; break;
                    case CrowdMood.Ovation: lift = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.3f; stand = 1.25f; break;
                }

                if (!inShow)
                {
                    lift = 0f;
                    lean = Mathf.Sin(t * 0.5f) * 3f;
                }

                switch (reaction)
                {
                    case CrowdReaction.Gasp: lean = -18f; break;
                    case CrowdReaction.Laugh: shake = Mathf.Sin(t * 30f) * 8f; lean = 12f * Mathf.Abs(Mathf.Sin(t * 3f)); break;
                    case CrowdReaction.Ooh:
                    case CrowdReaction.Cheer: lift = Mathf.Max(lift, Mathf.Abs(Mathf.Sin(t * 7f)) * 0.4f); break;
                    case CrowdReaction.Boo: lean = -10f; shake = Mathf.Sin(t * 12f) * 5f; break;
                    // Counting together: everyone pumps on the same beat, not on their own phase.
                    case CrowdReaction.Chant: lift = Mathf.Max(lift, Mathf.Sin(time * 9f) > 0.3f ? 0.22f : 0f); break;
                    case CrowdReaction.Whistle:
                        if (member.Whistler)
                        {
                            stand = Mathf.Max(stand, 1.3f);
                            lean = -6f;
                        }

                        break;
                    case CrowdReaction.Encore:
                        stand = Mathf.Max(stand, 1.2f);
                        lift = Mathf.Max(lift, Mathf.Abs(Mathf.Sin(time * 8f)) * 0.15f);
                        break;
                }

                if (!float.IsNaN(waveFront))
                {
                    var gap = Mathf.Abs(Mathf.DeltaAngle(member.Angle * Mathf.Rad2Deg, waveFront * Mathf.Rad2Deg));
                    var up = Mathf.Clamp01(1f - gap / 35f);
                    lift = Mathf.Max(lift, up * 0.6f);
                    stand = Mathf.Max(stand, 1f + up * 0.35f);
                }

                if (index == m_FaintIndex && time < m_FaintUntil)
                {
                    // Tips over backwards and lies there for a moment.
                    var fall = Mathf.Clamp01((k_FaintSeconds - (m_FaintUntil - time)) / 0.35f);
                    lean = -80f * fall;
                    lift = 0f;
                    shake = 0f;
                    stand = 1f;
                }

                member.Mouth.localScale = Vector3.Lerp(k_MouthClosed, k_MouthOpen, MouthOpen(mood, reaction, t));
                var face = AudienceFace.For(mood, reaction, t);
                for (var side = 0; side < 2; side++)
                {
                    var brow = member.Brows[side];
                    brow.localPosition = member.BrowRest[side] + new Vector3(0f, face.BrowRaise, 0f);
                    brow.localRotation = Quaternion.Euler(0f, 0f, (side == 0 ? -face.BrowTilt : face.BrowTilt));
                    var lid = member.Lids[side];
                    lid.localPosition = member.LidRest[side] - new Vector3(0f, 0.02f * face.LidClose, 0f);
                    lid.localScale = new Vector3(0.05f, 0.001f + 0.05f * face.LidClose, 0.05f);
                }

                var toRing = ShowArena.RingCenter - member.Seat;
                toRing.y = 0f;
                member.Body.SetPositionAndRotation(member.Seat + Vector3.up * lift,
                    Quaternion.LookRotation(toRing) * Quaternion.Euler(lean, 0f, shake));
                member.Body.localScale = new Vector3(1f, stand, 1f);
            }

            if (inShow)
            {
                ThrowThings(mood);
            }
        }

        /// <summary>How wide a mouth is open (0 to 1) for the shared mood and reaction; <paramref name="t"/> is the member's own phase.</summary>
        static float MouthOpen(CrowdMood mood, CrowdReaction? reaction, float t)
        {
            switch (reaction)
            {
                case CrowdReaction.Gasp:
                case CrowdReaction.Ooh:
                    return 1f;
                case CrowdReaction.Laugh:
                case CrowdReaction.Cheer:
                case CrowdReaction.Boo:
                case CrowdReaction.Chant:
                case CrowdReaction.Encore:
                    return Mathf.Abs(Mathf.Sin(t * 7f));
            }

            return mood == CrowdMood.Cheer || mood == CrowdMood.Ovation ? Mathf.Abs(Mathf.Sin(t * 5f)) * 0.8f : 0f;
        }

        /// <summary>Tomatoes fly at a bad show; flowers at a great one.</summary>
        void ThrowThings(CrowdMood mood)
        {
            if (mood != CrowdMood.Hostile && mood != CrowdMood.Ovation)
            {
                return;
            }

            m_ThrowTimer -= Time.deltaTime;
            if (m_ThrowTimer > 0f || m_Members.Count == 0)
            {
                return;
            }

            m_ThrowTimer = Random.Range(0.8f, 2f);
            var thrower = m_Members[Random.Range(0, m_Members.Count)];
            var origin = thrower.Seat + Vector3.up * 1.2f;
            var target = ShowArena.RingCenter + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            var velocity = ThrownProp.BallisticVelocity(origin, target, 1.2f);
            ThrownProp.Spawn(mood == CrowdMood.Hostile ? m_TomatoMaterial : m_FlowerMaterial, origin, velocity,
                ThrowableKind.Tomato, ulong.MaxValue, null, 0.25f);
        }
    }
}
