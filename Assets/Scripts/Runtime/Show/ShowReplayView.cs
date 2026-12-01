using System.Collections.Generic;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CircusGame.Show
{
    /// <summary>
    /// Plays the highlight reel of <see cref="ShowReplayNetwork"/> on this machine (#20, #21, RP-3, RP-6, RP-7): a
    /// separate camera circles each clip's performer from the side, grey-box ghosts (capsules for the players, a
    /// stand-in ladder and Stefan) act out the recording, and a caption names the clip. The real players are never moved:
    /// while the replay camera renders, their renderers (and the live ladder and Stefan) are switched off for that camera
    /// only. Enter skips to the next clip, P ends the reel for this player (Backspace is the host's stop-show key).
    /// </summary>
    public sealed class ShowReplayView : MonoBehaviour
    {
        const float k_FieldOfView = 55f;

        static readonly Color[] k_PlayerColors =
        {
            new Color(0.85f, 0.35f, 0.30f),
            new Color(0.30f, 0.55f, 0.85f),
            new Color(0.40f, 0.75f, 0.40f),
            new Color(0.90f, 0.75f, 0.30f),
        };

        static readonly Color k_Skin = new Color(0.90f, 0.75f, 0.62f);
        static readonly Color k_Wood = new Color(0.72f, 0.56f, 0.34f);
        static readonly Color k_Dress = new Color(0.55f, 0.25f, 0.55f);
        static readonly Color k_Beard = new Color(0.30f, 0.18f, 0.10f);

        sealed class Ghost
        {
            public Transform Root;
            public Transform Head;
            public ulong ClientId;
            public bool Shown;
        }

        readonly Ghost[] m_Ghosts = new Ghost[ReplayTuning.MaxActors];
        readonly List<Renderer> m_Hidden = new List<Renderer>();
        readonly List<Renderer> m_Scratch = new List<Renderer>();

        Material m_BaseMaterial;
        Camera m_Camera;
        Transform m_GhostRoot;
        Transform m_Ladder;
        Transform m_Stefan;
        InputAction m_Next;
        InputAction m_Skip;
        Vector3 m_Focus;
        bool m_FocusPlaced;
        int m_OrbitClip = -1;
        float m_OrbitStartYaw;
        LadderView m_LadderView;
        StefanView m_StefanView;
        GUIStyle m_Caption;
        GUIStyle m_Badge;
        GUIStyle m_NameTag;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
        }

        void Awake()
        {
            // Made in code like the road trip's keys, so the shared .inputactions asset stays untouched.
            m_Next = new InputAction("ReplayNext", InputActionType.Button);
            m_Next.AddBinding("<Keyboard>/enter");
            m_Next.AddBinding("<Keyboard>/numpadEnter");
            m_Next.Enable();
            m_Skip = new InputAction("ReplaySkip", InputActionType.Button);
            m_Skip.AddBinding("<Keyboard>/p");
            m_Skip.Enable();
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            RestoreHidden();
        }

        void OnDestroy()
        {
            m_Next?.Dispose();
            m_Skip?.Dispose();
            if (m_GhostRoot != null)
            {
                Destroy(m_GhostRoot.gameObject);
            }

            if (m_Camera != null)
            {
                Destroy(m_Camera.gameObject);
            }
        }

        void LateUpdate()
        {
            var replay = ShowReplayNetwork.Current;
            var playback = replay != null ? replay.Playback : null;
            if (playback == null || !playback.IsPlaying)
            {
                SetActive(false);
                return;
            }

            if (m_Skip.WasPressedThisFrame())
            {
                replay.Skip();
                SetActive(false);
                return;
            }

            if (m_Next.WasPressedThisFrame())
            {
                playback.NextClip();
            }
            else
            {
                playback.Advance(Time.unscaledDeltaTime);
            }

            if (!playback.IsPlaying)
            {
                SetActive(false);
                return;
            }

            EnsureBuilt();
            SetActive(true);
            var buffer = replay.Buffer;
            if (!buffer.TryBracket(playback.SourceTime, out var before, out var after, out var t))
            {
                return;
            }

            PlaceGhosts(before, after, t);
            PlaceProp(m_Ladder, ReplayPose.Blend(before.Ladder, after.Ladder, t));
            PlaceProp(m_Stefan, ReplayPose.Blend(before.Stefan, after.Stefan, t));
            PlaceCamera(playback, buffer, before, after, t);
        }

        // ---------------------------------------------------------------- Ghosts

        void PlaceGhosts(ReplayFrame before, ReplayFrame after, float t)
        {
            for (var i = 0; i < m_Ghosts.Length; i++)
            {
                m_Ghosts[i].Shown = false;
            }

            for (var i = 0; i < before.ActorCount && i < m_Ghosts.Length; i++)
            {
                var id = before.ActorId(i);
                var from = before.ActorPose(i);
                var pose = after.TryGetActor(id, out var to) ? ReplayPose.Blend(from, to, t) : from;
                var ghost = m_Ghosts[i];
                ghost.ClientId = id;
                ghost.Shown = pose.Visible;
                ghost.Root.gameObject.SetActive(pose.Visible);
                ghost.Root.SetPositionAndRotation(new Vector3(pose.X, pose.Y, pose.Z), new Quaternion(pose.Qx, pose.Qy, pose.Qz, pose.Qw));
                ghost.Head.localRotation = Quaternion.Euler(pose.Pitch, 0f, 0f);
            }

            for (var i = 0; i < m_Ghosts.Length; i++)
            {
                if (!m_Ghosts[i].Shown)
                {
                    m_Ghosts[i].Root.gameObject.SetActive(false);
                }
            }
        }

        static void PlaceProp(Transform prop, ReplayPose pose)
        {
            prop.gameObject.SetActive(pose.Visible);
            if (pose.Visible)
            {
                prop.SetPositionAndRotation(new Vector3(pose.X, pose.Y, pose.Z), new Quaternion(pose.Qx, pose.Qy, pose.Qz, pose.Qw));
            }
        }

        bool TryGhostPosition(ulong clientId, out Vector3 position)
        {
            foreach (var ghost in m_Ghosts)
            {
                if (ghost.Shown && ghost.ClientId == clientId)
                {
                    position = ghost.Root.position;
                    return true;
                }
            }

            position = default;
            return false;
        }

        // ---------------------------------------------------------------- Camera (RP-3)

        void PlaceCamera(ReplayPlayback playback, ReplayBuffer buffer, ReplayFrame before, ReplayFrame after, float t)
        {
            var clip = playback.Current;
            var target = new Vector3(clip.FocusX, clip.FocusY, clip.FocusZ);
            if (clip.HasActor && TryGhostPosition(clip.Actor, out var actorPosition))
            {
                target = actorPosition;
            }

            target += Vector3.up * 1.1f;

            if (m_OrbitClip != playback.ClipIndex)
            {
                // Start each clip side-on to the performer at the moment, so a flip or fall reads from outside.
                m_OrbitClip = playback.ClipIndex;
                m_OrbitStartYaw = 90f;
                if (clip.HasActor && buffer.TryBracket(clip.MomentTime, out var momentFrame, out _, out _) &&
                    momentFrame.TryGetActor(clip.Actor, out var momentPose))
                {
                    m_OrbitStartYaw = new Quaternion(momentPose.Qx, momentPose.Qy, momentPose.Qz, momentPose.Qw).eulerAngles.y + 90f;
                }

                m_FocusPlaced = false;
            }

            m_Focus = m_FocusPlaced ? Vector3.Lerp(m_Focus, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime)) : target;
            m_FocusPlaced = true;

            var yaw = (m_OrbitStartYaw + playback.ClipSeconds * ReplayTuning.OrbitDegreesPerSecond) * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) * ReplayTuning.OrbitDistance + Vector3.up * ReplayTuning.OrbitHeight;
            var cameraTransform = m_Camera.transform;
            cameraTransform.position = m_Focus + offset;
            cameraTransform.rotation = Quaternion.LookRotation(m_Focus - cameraTransform.position);
        }

        // ---------------------------------------------------------------- Hiding the live world for the replay camera

        void OnBeginCamera(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != m_Camera || m_Camera == null)
            {
                return;
            }

            RestoreHidden();
            foreach (var participant in ShowParticipant.All)
            {
                if (participant != null)
                {
                    HideUnder(participant.transform);
                }
            }

            if (m_LadderView == null)
            {
                m_LadderView = FindAnyObjectByType<LadderView>();
            }

            if (m_StefanView == null)
            {
                m_StefanView = FindAnyObjectByType<StefanView>();
            }

            if (m_LadderView != null && m_LadderView.Visual != null)
            {
                HideUnder(m_LadderView.Visual);
            }

            if (m_StefanView != null && m_StefanView.Root != null)
            {
                HideUnder(m_StefanView.Root);
            }
        }

        void OnEndCamera(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == m_Camera)
            {
                RestoreHidden();
            }
        }

        void HideUnder(Transform root)
        {
            m_Scratch.Clear();
            root.GetComponentsInChildren(false, m_Scratch);
            foreach (var renderer in m_Scratch)
            {
                // Only renderers someone else hasn't already switched off, so giving them back restores the exact state.
                if (renderer != null && !renderer.forceRenderingOff)
                {
                    renderer.forceRenderingOff = true;
                    m_Hidden.Add(renderer);
                }
            }
        }

        void RestoreHidden()
        {
            foreach (var renderer in m_Hidden)
            {
                if (renderer != null)
                {
                    renderer.forceRenderingOff = false;
                }
            }

            m_Hidden.Clear();
        }

        // ---------------------------------------------------------------- Building

        void SetActive(bool active)
        {
            if (m_Camera != null && m_Camera.enabled != active)
            {
                m_Camera.enabled = active;
            }

            if (m_GhostRoot != null && m_GhostRoot.gameObject.activeSelf != active)
            {
                m_GhostRoot.gameObject.SetActive(active);
            }

            if (!active)
            {
                m_OrbitClip = -1;
            }
        }

        void EnsureBuilt()
        {
            if (m_Camera != null)
            {
                return;
            }

            var cameraObject = new GameObject("Replay Camera");
            cameraObject.transform.SetParent(transform, false);
            m_Camera = cameraObject.AddComponent<Camera>();
            m_Camera.fieldOfView = k_FieldOfView;
            m_Camera.nearClipPlane = 0.1f;
            m_Camera.farClipPlane = 500f;

            // Renders after (on top of) the player's camera while the reel plays; no AudioListener, so sound stays put.
            var main = Camera.main;
            m_Camera.depth = (main != null ? main.depth : 0f) + 10f;
            var data = m_Camera.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
            }

            m_Camera.enabled = false;

            m_GhostRoot = new GameObject("Replay Ghosts").transform;
            var skin = GreyboxShapes.Tinted(m_BaseMaterial, k_Skin, "Replay skin");
            for (var i = 0; i < m_Ghosts.Length; i++)
            {
                m_Ghosts[i] = BuildGhost(i, skin);
            }

            m_Ladder = BuildLadder();
            m_Stefan = BuildStefan(skin);
            m_GhostRoot.gameObject.SetActive(false);
        }

        Ghost BuildGhost(int index, Material skin)
        {
            var body = GreyboxShapes.Tinted(m_BaseMaterial, k_PlayerColors[index % k_PlayerColors.Length], "Replay player");
            var root = new GameObject($"Ghost {index + 1}").transform;
            root.SetParent(m_GhostRoot, false);
            NoShadows(GreyboxShapes.Part(PrimitiveType.Capsule, "Body", root, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 0.8f, 0.6f), body));

            var head = new GameObject("Head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0f, 1.65f, 0f);
            NoShadows(GreyboxShapes.Part(PrimitiveType.Sphere, "Skull", head, Vector3.zero, new Vector3(0.36f, 0.38f, 0.36f), skin));
            NoShadows(GreyboxShapes.Part(PrimitiveType.Cube, "Nose", head, new Vector3(0f, 0f, 0.2f), new Vector3(0.08f, 0.08f, 0.14f), body));
            root.gameObject.SetActive(false);
            return new Ghost { Root = root, Head = head };
        }

        Transform BuildLadder()
        {
            var wood = GreyboxShapes.Tinted(m_BaseMaterial, k_Wood, "Replay ladder");
            var root = new GameObject("Ghost ladder").transform;
            root.SetParent(m_GhostRoot, false);
            var height = LadderGeometry.Height;
            var halfWidth = LadderGeometry.Width * 0.5f;
            GreyboxShapes.Part(PrimitiveType.Cube, "Rail L", root, new Vector3(-halfWidth, height * 0.5f, 0f), new Vector3(0.07f, height, 0.07f), wood);
            GreyboxShapes.Part(PrimitiveType.Cube, "Rail R", root, new Vector3(halfWidth, height * 0.5f, 0f), new Vector3(0.07f, height, 0.07f), wood);
            for (var y = 0.35f; y < height - 0.1f; y += 0.8f)
            {
                GreyboxShapes.Part(PrimitiveType.Cube, "Rung", root, new Vector3(0f, y, 0f), new Vector3(LadderGeometry.Width, 0.05f, 0.05f), wood);
            }

            GreyboxShapes.Part(PrimitiveType.Cube, "Top", root, LadderGeometry.PlatformCenterLocal, LadderGeometry.PlatformSize, wood);
            root.gameObject.SetActive(false);
            return root;
        }

        Transform BuildStefan(Material skin)
        {
            var dress = GreyboxShapes.Tinted(m_BaseMaterial, k_Dress, "Replay Stefan");
            var beard = GreyboxShapes.Tinted(m_BaseMaterial, k_Beard, "Replay beard");
            var root = new GameObject("Ghost Stefan").transform;
            root.SetParent(m_GhostRoot, false);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Dress", root, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.85f, 0.75f), dress);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.85f, 0f), new Vector3(0.42f, 0.45f, 0.42f), skin);
            GreyboxShapes.Part(PrimitiveType.Cube, "Beard", root, new Vector3(0f, 1.3f, 0.2f), new Vector3(0.28f, 0.8f, 0.1f), beard);
            root.gameObject.SetActive(false);
            return root;
        }

        static void NoShadows(GameObject part)
        {
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------------------------------------------------------------- Captions

        void OnGUI()
        {
            var replay = ShowReplayNetwork.Current;
            var playback = replay != null ? replay.Playback : null;
            if (playback == null || !playback.IsPlaying || m_Camera == null || !m_Camera.enabled)
            {
                return;
            }

            GUI.depth = -10;
            UiTheme.Apply();
            EnsureStyles();
            var scale = UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;

            DrawNameTags(scale);

            // A red "REPLAY" badge top left, like a TV broadcast, and the clip counter under it.
            var badge = new Rect(16f, 16f, 150f, 30f);
            UiTheme.Panel(badge);
            var previous = GUI.color;
            GUI.color = UiTheme.PosterRed;
            GUI.DrawTexture(new Rect(badge.x + 10f, badge.y + 9f, 12f, 12f), UiTheme.SoftDot);
            GUI.color = previous;
            GUI.Label(new Rect(badge.x + 28f, badge.y, badge.width - 32f, badge.height), playback.InSlowMotion ? "REPLAY · SLOW-MO" : "REPLAY", m_Badge);
            GUI.Label(new Rect(18f, badge.yMax + 4f, 260f, 20f), $"{HighlightTexts.Title} · {HighlightTexts.Counter(playback.ClipIndex, playback.ClipCount)}",
                UiTheme.Small);

            var clip = playback.Current;
            var actor = clip.HasActor ? ShowParticipant.ForClient(clip.Actor) : null;
            var caption = HighlightTexts.Caption(clip, actor != null ? actor.DisplayName : null);
            const float captionWidth = 620f;
            var captionHeight = m_Caption.CalcHeight(new GUIContent(caption), captionWidth - 32f) + 20f;
            var area = new Rect((width - captionWidth) * 0.5f, height - HotbarHud.ReservedHeight - captionHeight - 64f, captionWidth, captionHeight);
            UiTheme.Panel(area);
            UiTheme.Shadowed(new Rect(area.x + 16f, area.y + 10f, area.width - 32f, area.height - 20f), caption, m_Caption);

            UiTheme.KeyHints(width * 0.5f, height - HotbarHud.ReservedHeight - 16f, width - 40f, HighlightTexts.Controls);
        }

        void DrawNameTags(float scale)
        {
            foreach (var ghost in m_Ghosts)
            {
                if (ghost == null || !ghost.Shown)
                {
                    continue;
                }

                var participant = ShowParticipant.ForClient(ghost.ClientId);
                if (participant == null)
                {
                    continue;
                }

                var screen = m_Camera.WorldToScreenPoint(ghost.Root.position + Vector3.up * 2.15f);
                if (screen.z <= 0f)
                {
                    continue;
                }

                var x = screen.x / scale;
                var y = (Screen.height - screen.y) / scale;
                UiTheme.Shadowed(new Rect(x - 80f, y - 12f, 160f, 24f), participant.DisplayName, m_NameTag);
            }
        }

        void EnsureStyles()
        {
            if (m_Caption != null)
            {
                return;
            }

            m_Caption = new GUIStyle(UiTheme.Title) { fontSize = 22, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            m_Caption.normal.textColor = UiTheme.Paper;
            m_Badge = new GUIStyle(UiTheme.Heading) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            m_Badge.normal.textColor = UiTheme.Paper;
            m_NameTag = new GUIStyle(UiTheme.Center) { fontSize = 13 };
        }
    }
}
