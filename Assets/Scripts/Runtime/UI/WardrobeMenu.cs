using CircusGame.Character;
using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Placeholder IMGUI wardrobe ("Omklædning"): press O in a game to change weight, face and hair with simple
    /// sliders (decision Q30). The camera turns around so you see yourself. While the grey-box sickness test is on,
    /// the panel also has sliders for the comic AD3 effects. Face paint and a real dressing room come later (M2-6).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WardrobeMenu : MonoBehaviour
    {
        /// <summary>True while the local wardrobe is open, so other panels on the left can make room.</summary>
        public static bool AnyOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOpenState() => AnyOpen = false;

        const float k_Width = 330f;

        static readonly string[] k_SliderNames =
        {
            "Vægt", "Hovedbredde", "Næse", "Øjne", "Øjenafstand", "Bryn (trist – vred)", "Mund", "Ører",
        };

        static readonly string[] k_SicknessNames =
        {
            "Skævt ansigt", "Grøn i hovedet", "Hosteanfald", "Rystende hænder", "Rød, hævet næse",
            "Hæs stemme (ingen lyd endnu)", "Mistet tand", "Sved", "Blod fra øjnene", "Mega fed", "Skider over det hele",
        };

        InputAction m_Toggle;
        bool m_Open;
        Vector2 m_Scroll;
        CharacterAppearance m_Editing;
        SicknessState m_TestSickness;
        GUIStyle m_HintStyle;
        GUIStyle m_HeaderStyle;
        Camera m_Camera;
        CharacterAvatar m_Avatar;

        void OnEnable()
        {
            // Created in code like the sleep key in DayNightHud, so the shared .inputactions asset stays untouched.
            m_Toggle = new InputAction("Wardrobe", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/o");
            m_Toggle.Enable();
        }

        void OnDisable()
        {
            if (m_Open)
            {
                Close();
            }

            m_Toggle?.Dispose();
            m_Toggle = null;
        }

        void Update()
        {
            var network = CharacterAppearanceNetwork.Current;
            var player = FirstPersonPlayer.Local;
            if (m_Open && (player == null || network == null))
            {
                Close();
                return;
            }

            if (m_Toggle == null || network == null || player == null)
            {
                return;
            }

            if (m_Toggle.WasPressedThisFrame())
            {
                if (m_Open)
                {
                    Close();
                }
                else if (UiMenus.CanOpenPanel)
                {
                    Open(network, player);
                }
            }
            else if (m_Open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        void LateUpdate()
        {
            if (!m_Open || m_Camera == null || FirstPersonPlayer.Local == null)
            {
                return;
            }

            // Stand in front of the player, shifted so they appear on the right of the screen beside the panel.
            var body = FirstPersonPlayer.Local.transform;
            var side = body.right * 0.55f;
            var position = body.position + body.forward * 2f + Vector3.up * 1.35f + side;
            var target = body.position + Vector3.up * 1.05f + side;
            m_Camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));

            // Keep the cursor free even if the player pressed Esc (which also toggles the cursor lock).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Open(CharacterAppearanceNetwork network, FirstPersonPlayer player)
        {
            m_Open = true;
            AnyOpen = true;
            UiMenus.WardrobeOpen = true;
            UiTheme.PlayOpen();
            m_Editing = network.LocalAppearance;
            m_TestSickness = network.GetSickness(player.OwnerClientId);
            m_Camera = Camera.main;
            if (player.TryGetComponent(out m_Avatar))
            {
                m_Avatar.Preview = true;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Close()
        {
            m_Open = false;
            AnyOpen = false;
            UiMenus.WardrobeOpen = false;
            UiTheme.PlayClose();
            var network = CharacterAppearanceNetwork.Current;
            if (network != null)
            {
                network.SetLocalAppearance(m_Editing, true);
            }

            if (m_Avatar != null)
            {
                m_Avatar.Preview = false;
            }

            m_Avatar = null;

            // The first-person camera sits at the origin of the player's camera pivot.
            if (m_Camera != null && FirstPersonPlayer.Local != null)
            {
                m_Camera.transform.localPosition = Vector3.zero;
                m_Camera.transform.localRotation = Quaternion.identity;
            }

            UiMenus.RelockCursor();

            m_Camera = null;
        }

        void OnGUI()
        {
            var network = CharacterAppearanceNetwork.Current;
            if (network == null || FirstPersonPlayer.Local == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_HintStyle ??= UiTheme.Hint;
            m_HeaderStyle ??= UiTheme.Heading;

            if (!m_Open)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 28f, 260f, 22f), "O: Omklædning", m_HintStyle, 1f);
                return;
            }

            var area = new Rect(12f, 12f, k_Width, UiTheme.Height - 24f);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 8f, area.width - 20f, area.height - 16f));
            GUILayout.Label("Omklædning", m_HeaderStyle);
            m_Scroll = GUILayout.BeginScrollView(m_Scroll);

            var edited = m_Editing;
            for (var i = 0; i < CharacterAppearance.SliderCount; i++)
            {
                var slider = (AppearanceSlider)i;
                GUILayout.Label(k_SliderNames[i]);
                edited = edited.With(slider, GUILayout.HorizontalSlider(edited.Get(slider), 0f, 1f));
            }

            edited = Choice(edited, AppearanceChoice.SkinTone, "Hudfarve", CharacterPalette.SkinToneNames, 3);
            edited = Choice(edited, AppearanceChoice.HairStyle, "Hår", CharacterPalette.HairStyleNames, 4);
            edited = Choice(edited, AppearanceChoice.HairColor, "Hårfarve", CharacterPalette.HairColorNames, 5);
            edited = Choice(edited, AppearanceChoice.FacialHair, "Skæg", CharacterPalette.FacialHairNames, 3);

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tilfældig"))
            {
                edited = CharacterAppearance.Random(new System.Random());
            }

            if (GUILayout.Button("Nulstil"))
            {
                edited = CharacterAppearance.Default;
            }

            GUILayout.EndHorizontal();

            if (edited != m_Editing)
            {
                m_Editing = edited;
                network.SetLocalAppearance(edited, false);
            }

            if (CharacterAppearanceNetwork.AllowSicknessTesting)
            {
                DrawSicknessTest(network);
            }

            GUILayout.EndScrollView();
            if (GUILayout.Button("Færdig (O)"))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        void DrawSicknessTest(CharacterAppearanceNetwork network)
        {
            GUILayout.Space(10f);
            GUILayout.Label("Test sygdomsfølger (kun grey-box)", m_HeaderStyle);

            var sickness = m_TestSickness;
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                var effect = (SicknessEffect)i;
                GUILayout.Label(k_SicknessNames[i]);
                sickness = sickness.With(effect, GUILayout.HorizontalSlider(sickness.Get(effect), 0f, 1f));
            }

            if (GUILayout.Button("Rask igen"))
            {
                sickness = SicknessState.Healthy;
            }

            if (sickness != m_TestSickness)
            {
                m_TestSickness = sickness;
                network.RequestTestSickness(sickness);
            }
        }

        static CharacterAppearance Choice(CharacterAppearance appearance, AppearanceChoice choice, string label, string[] names, int columns)
        {
            GUILayout.Label(label);
            var selected = GUILayout.SelectionGrid(appearance.GetChoice(choice), names, columns);
            return appearance.With(choice, selected);
        }
    }
}
