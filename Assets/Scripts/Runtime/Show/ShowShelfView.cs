using System.Collections.Generic;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The grey-box show shelf in the prep room (M4-4): a small rack with one pack per pack on the shelf, tinted by its
    /// blend (SC-5), a sign, and the local player's prompt while they stand at it. Purely visual and local; the
    /// contents come from <see cref="ShowShelfNetwork"/>. Added by <see cref="ShowWorld"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowShelfView : MonoBehaviour
    {
        const int k_PacksPerBoard = 3;

        static readonly Vector3 k_PackSize = new Vector3(0.12f, 0.16f, 0.05f);

        readonly List<GameObject> m_Packs = new List<GameObject>();
        Material[] m_PackMaterials;
        Transform m_Root;
        ShowShelfNetwork m_Network;
        GUIStyle m_Style;

        public void Initialize(Material baseMaterial)
        {
            m_PackMaterials = StageBlendColors.Materials(baseMaterial, StageBlendColors.Pack, "Shelf pack");
            var wood = GreyboxShapes.Tinted(baseMaterial, new Color(0.45f, 0.30f, 0.18f), "Show shelf");

            m_Root = new GameObject("Show shelf").transform;
            m_Root.SetParent(transform, false);
            m_Root.position = ShowShelfNetwork.Spot;

            // Two boards on legs against the south wall; the players stand north of it and look south.
            GreyboxShapes.Part(PrimitiveType.Cube, "Shelf board low", m_Root, new Vector3(0f, 0.8f, 0f), new Vector3(1.1f, 0.05f, 0.35f), wood, true);
            GreyboxShapes.Part(PrimitiveType.Cube, "Shelf board high", m_Root, new Vector3(0f, 1.25f, 0f), new Vector3(1.1f, 0.05f, 0.35f), wood);
            GreyboxShapes.Part(PrimitiveType.Cube, "Shelf leg west", m_Root, new Vector3(-0.53f, 0.65f, -0.12f), new Vector3(0.05f, 1.3f, 0.05f), wood);
            GreyboxShapes.Part(PrimitiveType.Cube, "Shelf leg east", m_Root, new Vector3(0.53f, 0.65f, -0.12f), new Vector3(0.05f, 1.3f, 0.05f), wood);
            ShowArena.Label(m_Root.gameObject, "SHOWHYLDE (E)", new Vector3(0f, 1.75f, 0f), 0.07f, Quaternion.Euler(0f, 180f, 0f));
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Shelf.Changed -= Rebuild;
            }
        }

        void Update()
        {
            var network = ShowShelfNetwork.Current;
            if (network == m_Network)
            {
                return;
            }

            if (m_Network != null)
            {
                m_Network.Shelf.Changed -= Rebuild;
            }

            m_Network = network;
            if (m_Network != null)
            {
                m_Network.Shelf.Changed += Rebuild;
            }

            Rebuild();
        }

        void Rebuild()
        {
            foreach (var pack in m_Packs)
            {
                if (pack != null)
                {
                    Destroy(pack);
                }
            }

            m_Packs.Clear();
            if (m_Network == null || m_Root == null)
            {
                return;
            }

            var packs = m_Network.Shelf.Packs;
            for (var i = 0; i < packs.Count; i++)
            {
                var board = i / k_PacksPerBoard;
                var slot = i % k_PacksPerBoard;
                var y = (board == 0 ? 0.8f : 1.25f) + 0.025f + k_PackSize.y * 0.5f;
                var x = (slot - (k_PacksPerBoard - 1) * 0.5f) * 0.3f;
                var material = m_PackMaterials != null ? m_PackMaterials[StageBlendColors.Index(packs[i].Additive, packs[i].Quality)] : null;
                m_Packs.Add(GreyboxShapes.Part(PrimitiveType.Cube, $"Shelf pack {i}", m_Root, new Vector3(x, y, 0f), k_PackSize, material));
            }
        }

        void OnGUI()
        {
            var network = ShowShelfNetwork.Current;
            if (network == null || !network.LocalInReach || string.IsNullOrEmpty(network.LocalPrompt))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Style ??= new GUIStyle(UiTheme.Center) { wordWrap = true };

            var text = network.LocalPrompt;
            var shelf = network.Shelf;
            if (shelf.Count > 0)
            {
                text += $"\nPå hylden: {shelf.Count}/{shelf.Capacity} pakker";
            }

            var width = 520f;
            var area = new Rect((UiTheme.Width - width) * 0.5f, UiTheme.Height * 0.5f + 48f, width, 56f);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 10f, area.y + 4f, area.width - 20f, area.height - 8f), text, m_Style);
        }
    }
}
