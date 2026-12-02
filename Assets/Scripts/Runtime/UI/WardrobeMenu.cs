using CircusGame.Character;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Placeholder IMGUI wardrobe ("Wardrobe"): press O in a game to change weight, face and hair with simple
    /// sliders (decision Q30). The camera turns around so you see yourself. While the grey-box sickness test is on,
    /// the panel also has sliders for the comic AD3 effects. Tabs: ready-made looks and face sliders, hair and skin,
    /// face paint, costume, and hat with accessory (Q29, CU-1 to CU-5). E at the mirror in the prep room
    /// (<see cref="ShowArena.ChangingMirror"/>) opens the same panel on the face paint tab (FP-4). A face tattoo from the
    /// jail (#55, FG-5) can only be taken off here: ready-made looks, "Tilfældig" and "Nulstil" keep it.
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
            "Weight", "Head width", "Nose", "Eyes", "Eye distance", "Brows (sad – angry)", "Mouth", "Ears",
        };

        static readonly string[] k_SicknessNames =
        {
            "Lopsided face", "Green in the face", "Coughing fits", "Shaky hands", "Red, swollen nose",
            "Hoarse voice (no sound yet)", "Missing tooth", "Sweat", "Blood from the eyes", "Mega fat", "Shits everywhere",
        };

        static readonly string[] k_TabNames = { "Face", "Hair and skin", "Paint", "Costume", "Hat and trim" };

        const int k_FacePaintTab = 2;

        InputAction m_Toggle;
        InputAction m_Mirror;
        int m_Tab;
        bool m_Open;
        Vector2 m_Scroll;
        CharacterAppearance m_Editing;
        FaceTattoo m_KnownTattoo;
        SicknessState m_TestSickness;
        GUIStyle m_HeaderStyle;
        Camera m_Camera;
        CharacterAvatar m_Avatar;

        void OnEnable()
        {
            // Created in code like the sleep key in DayNightHud, so the shared .inputactions asset stays untouched.
            m_Toggle = new InputAction("Wardrobe", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/o");
            m_Toggle.Enable();

            m_Mirror = new InputAction("ChangingRoomMirror", InputActionType.Button);
            m_Mirror.AddBinding("<Keyboard>/e");
            m_Mirror.Enable();
        }

        void OnDisable()
        {
            if (m_Open)
            {
                Close();
            }

            m_Toggle?.Dispose();
            m_Toggle = null;
            m_Mirror?.Dispose();
            m_Mirror = null;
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
                    Open(network, player, 0);
                }
            }
            // Playtest: the mirror's reach covers the ladder rack; the show's own E prompt (take the ladder) wins there.
            else if (!m_Open && m_Mirror != null && m_Mirror.WasPressedThisFrame() && NearMirror(player) && UiMenus.CanOpenPanel &&
                     (ShowParticipant.Local == null || string.IsNullOrEmpty(ShowParticipant.Local.Prompt)))
            {
                Open(network, player, k_FacePaintTab);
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

        static bool NearMirror(FirstPersonPlayer player)
        {
            var offset = player.transform.position - ShowArena.ChangingMirror;
            offset.y = 0f;
            return offset.magnitude <= ChangingRoomTuning.MirrorReach;
        }

        void Open(CharacterAppearanceNetwork network, FirstPersonPlayer player, int tab)
        {
            m_Tab = tab;
            m_Open = true;
            AnyOpen = true;
            UiMenus.WardrobeOpen = true;
            UiTheme.PlayOpen();
            m_Editing = network.LocalAppearance;
            m_KnownTattoo = m_Editing.Extras.FaceTattoo;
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
            m_HeaderStyle ??= UiTheme.Heading;

            if (!m_Open)
            {
                // Playtest: this hint was drawn behind the hotbar; it is a normal interact prompt now (UI-9).
                if (NearMirror(FirstPersonPlayer.Local) && UiMenus.CanOpenPanel &&
                    (ShowParticipant.Local == null || string.IsNullOrEmpty(ShowParticipant.Local.Prompt)))
                {
                    InteractPrompt.Draw("E: Changing room (face paint and costume)");
                }

                return;
            }

            var area = new Rect(12f, 12f, k_Width, UiTheme.Height - 24f);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 8f, area.width - 20f, area.height - 16f));
            GUILayout.Label("Wardrobe", m_HeaderStyle);
            var tab = GUILayout.SelectionGrid(m_Tab, k_TabNames, 3);
            if (tab != m_Tab)
            {
                m_Tab = tab;
                m_Scroll = Vector2.zero;
            }

            m_Scroll = GUILayout.BeginScrollView(m_Scroll);

            // A tattoo the host gave while the wardrobe is open (#55) joins the look being edited instead of being lost on close.
            var granted = network.LocalAppearance.Extras.FaceTattoo;
            if (granted != m_KnownTattoo)
            {
                m_KnownTattoo = granted;
                m_Editing = m_Editing.With(m_Editing.Extras.WithFaceTattoo(granted));
            }

            var edited = m_Editing;
            var extras = edited.Extras;
            var removeTattoo = false;
            switch (m_Tab)
            {
                case 0:
                    edited = DrawFace(edited);
                    break;
                case 1:
                    edited = DrawHairAndSkin(edited);
                    break;
                case 2:
                    GUILayout.Label("Face paint");
                    extras = extras.WithPaint((FacePaint)GUILayout.SelectionGrid((int)extras.Paint, AppearanceExtras.FacePaintNames, 2));
                    GUILayout.Label("Colour");
                    extras = extras.WithPaintColor(GUILayout.SelectionGrid(extras.PaintColor, AppearanceExtras.ColorNames, 4));
                    edited = edited.With(extras);
                    if (extras.FaceTattoo != FaceTattoo.None)
                    {
                        GUILayout.Space(6f);
                        GUILayout.Label(FaceTattooTexts.WardrobeLine(extras.FaceTattoo));
                        removeTattoo = GUILayout.Button(FaceTattooTexts.RemoveButton);
                    }

                    break;
                case 3:
                    GUILayout.Label("Costume");
                    extras = extras.WithCostume((Costume)GUILayout.SelectionGrid((int)extras.Costume, AppearanceExtras.CostumeNames, 2));
                    GUILayout.Label("Colour (also bow tie and scarf)");
                    extras = extras.WithCostumeColor(GUILayout.SelectionGrid(extras.CostumeColor, AppearanceExtras.ColorNames, 4));
                    edited = edited.With(extras);
                    break;
                default:
                    GUILayout.Label("Hat");
                    extras = extras.WithHat((Hat)GUILayout.SelectionGrid((int)extras.Hat, AppearanceExtras.HatNames, 2));
                    GUILayout.Label("Hat colour");
                    extras = extras.WithHatColor(GUILayout.SelectionGrid(extras.HatColor, AppearanceExtras.ColorNames, 4));
                    GUILayout.Label("Accessory");
                    extras = extras.WithAccessory((Accessory)GUILayout.SelectionGrid((int)extras.Accessory, AppearanceExtras.AccessoryNames, 2));
                    edited = edited.With(extras);
                    break;
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Randomise"))
            {
                edited = CharacterAppearance.Random(new System.Random());
            }

            if (GUILayout.Button("Reset"))
            {
                edited = CharacterAppearance.Default;
            }

            GUILayout.EndHorizontal();

            // The wardrobe never puts a tattoo on (FG-5): every edit keeps the current one unless the button took it off.
            var tattoo = removeTattoo ? FaceTattoo.None : m_Editing.Extras.FaceTattoo;
            edited = edited.With(edited.Extras.WithFaceTattoo(tattoo));

            if (edited != m_Editing)
            {
                m_Editing = edited;
                m_KnownTattoo = tattoo;
                network.SetLocalAppearance(edited, false);
            }

            if (m_Tab == 0 && CharacterAppearanceNetwork.AllowSicknessTesting)
            {
                DrawSicknessTest(network);
            }

            GUILayout.EndScrollView();
            if (GUILayout.Button("Done (O)"))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        static CharacterAppearance DrawFace(CharacterAppearance edited)
        {
            // Ready-made circus looks (CU-4): one click replaces the whole look, then the player tweaks it.
            GUILayout.Label("Ready-made characters");
            var preset = GUILayout.SelectionGrid(-1, CharacterPresets.Names, 2);
            if (preset >= 0)
            {
                edited = CharacterPresets.Get(preset);
            }

            GUILayout.Space(4f);
            for (var i = 0; i < CharacterAppearance.SliderCount; i++)
            {
                var slider = (AppearanceSlider)i;
                GUILayout.Label(k_SliderNames[i]);
                edited = edited.With(slider, GUILayout.HorizontalSlider(edited.Get(slider), 0f, 1f));
            }

            return edited;
        }

        static CharacterAppearance DrawHairAndSkin(CharacterAppearance edited)
        {
            edited = Choice(edited, AppearanceChoice.SkinTone, "Skin tone", CharacterPalette.SkinToneNames, 4);
            edited = Choice(edited, AppearanceChoice.HairStyle, "Hair", CharacterPalette.HairStyleNames, 3);
            edited = Choice(edited, AppearanceChoice.HairColor, "Hair colour", CharacterPalette.HairColorNames, 3);
            return Choice(edited, AppearanceChoice.FacialHair, "Facial hair", CharacterPalette.FacialHairNames, 2);
        }

        void DrawSicknessTest(CharacterAppearanceNetwork network)
        {
            GUILayout.Space(10f);
            GUILayout.Label("Test sickness effects (grey-box only)", m_HeaderStyle);

            var sickness = m_TestSickness;
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                var effect = (SicknessEffect)i;
                GUILayout.Label(k_SicknessNames[i]);
                sickness = sickness.With(effect, GUILayout.HorizontalSlider(sickness.Get(effect), 0f, 1f));
            }

            if (GUILayout.Button("Healthy again"))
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
