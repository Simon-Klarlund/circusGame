using CircusGame.Networking;
using UnityEngine;

namespace CircusGame.Lobby
{
    /// <summary>
    /// The cigarette mouse cursor (ST-5, POL-7): while the main menu or the lobby is up, the pointer is a little lit
    /// cigarette whose glowing tip is the hot spot; in the game it goes back to the normal system cursor. The picture is
    /// drawn in code into a small texture, so there is no art file.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuCursor : MonoBehaviour
    {
        const int k_Size = 32;

        static Texture2D s_Texture;
        bool m_Applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Texture = null;
        }

        void Update()
        {
            var session = SessionService.Current;
            var lobby = LobbyNetwork.Current;
            var wanted = (session == null || session.State == SessionState.Offline) || (lobby != null && lobby.InLobby);
            if (wanted == m_Applied)
            {
                return;
            }

            m_Applied = wanted;
            if (wanted)
            {
                Cursor.SetCursor(Texture, new Vector2(3f, 3f), CursorMode.Auto);
            }
            else
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }
        }

        void OnDisable()
        {
            if (m_Applied)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                m_Applied = false;
            }
        }

        static Texture2D Texture => s_Texture != null ? s_Texture : s_Texture = Make();

        static Texture2D Make()
        {
            var pixels = new Color32[k_Size * k_Size];
            var ember = new Color32(255, 120, 40, 255);
            var glow = new Color32(255, 200, 90, 255);
            var ash = new Color32(150, 146, 140, 255);
            var paper = new Color32(243, 233, 210, 255);
            var filter = new Color32(214, 160, 84, 255);

            // The cigarette runs from the tip at the top left down to the filter at the bottom right; pixel rows are
            // written top-down (the texture's y axis points up, so flip when storing).
            const float length = 27f;
            for (var step = 0; step <= (int)(length * 2f); step++)
            {
                var t = step / (length * 2f);
                var along = t * length;
                for (var w = -1; w <= 1; w++)
                {
                    var x = Mathf.RoundToInt(3f + along * 0.707f - w * 0.707f);
                    var y = Mathf.RoundToInt(3f + along * 0.707f + w * 0.707f);
                    if (x < 0 || y < 0 || x >= k_Size || y >= k_Size)
                    {
                        continue;
                    }

                    Color32 color;
                    if (along < 2f)
                    {
                        color = w == 0 ? glow : ember;
                    }
                    else if (along < 5f)
                    {
                        color = ash;
                    }
                    else if (along < length * 0.72f)
                    {
                        color = paper;
                    }
                    else
                    {
                        color = filter;
                    }

                    pixels[(k_Size - 1 - y) * k_Size + x] = color;
                }
            }

            // A one-pixel dark outline so it reads on any backdrop.
            var outlined = (Color32[])pixels.Clone();
            for (var y = 0; y < k_Size; y++)
            {
                for (var x = 0; x < k_Size; x++)
                {
                    if (pixels[y * k_Size + x].a != 0)
                    {
                        continue;
                    }

                    for (var dy = -1; dy <= 1; dy++)
                    {
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            var nx = x + dx;
                            var ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < k_Size && ny < k_Size && pixels[ny * k_Size + nx].a != 0)
                            {
                                outlined[y * k_Size + x] = new Color32(28, 14, 12, 230);
                            }
                        }
                    }
                }
            }

            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, false) { name = "Cigarette cursor", filterMode = FilterMode.Point };
            texture.SetPixels32(outlined);
            texture.Apply();
            return texture;
        }
    }
}
