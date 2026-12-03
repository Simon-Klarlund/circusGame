using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Decor
{
    /// <summary>
    /// Draws the lot's decor on every machine from the synced <see cref="DecorLedger"/> (#502): one object per standing piece with the
    /// shared body mesh, a glow child for lit pieces (bright at night, <see cref="DecorModels.SetNight"/>) and a box collider for the solid
    /// ones. Only pieces that changed are rebuilt. Local only; sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DecorView : MonoBehaviour
    {
        sealed class Spawned
        {
            public GameObject Object;
            public DecorPiece Piece;
        }

        readonly Dictionary<int, Spawned> m_Spawned = new Dictionary<int, Spawned>();
        readonly List<int> m_Gone = new List<int>();
        DecorNetwork m_Network;
        Transform m_Root;
        bool m_Dirty;

        void Awake()
        {
            m_Root = new GameObject("Lot decor").transform;
            m_Root.SetParent(transform, false);
        }

        void Update()
        {
            var network = DecorNetwork.Current;
            if (network != m_Network)
            {
                if (m_Network != null)
                {
                    m_Network.Changed -= OnChanged;
                }

                m_Network = network;
                if (m_Network != null)
                {
                    m_Network.Changed += OnChanged;
                    m_Dirty = true;
                }
            }

            if (m_Dirty)
            {
                m_Dirty = false;
                Sync();
            }

            var cycle = CircusGame.DayNight.DayNightCycle.Current;
            DecorModels.SetNight(cycle != null && cycle.HasLook && cycle.LookState.IsNight);
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Changed -= OnChanged;
            }
        }

        void OnChanged() => m_Dirty = true;

        void Sync()
        {
            var pieces = m_Network != null && m_Network.IsReady ? m_Network.Ledger.Pieces : new DecorPiece[0];
            var seen = new HashSet<int>();
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                seen.Add(piece.Id);
                if (m_Spawned.TryGetValue(piece.Id, out var spawned))
                {
                    if (spawned.Piece.Equals(piece))
                    {
                        continue;
                    }

                    Destroy(spawned.Object);
                }

                m_Spawned[piece.Id] = new Spawned { Object = Build(piece), Piece = piece };
            }

            m_Gone.Clear();
            foreach (var pair in m_Spawned)
            {
                if (!seen.Contains(pair.Key))
                {
                    m_Gone.Add(pair.Key);
                }
            }

            foreach (var id in m_Gone)
            {
                Destroy(m_Spawned[id].Object);
                m_Spawned.Remove(id);
            }
        }

        GameObject Build(DecorPiece piece)
        {
            var definition = DecorCatalog.Get(piece.Kind);
            var go = new GameObject($"{definition.Name} {piece.Id}");
            go.transform.SetParent(m_Root, false);
            go.transform.SetPositionAndRotation(new Vector3(piece.X, 0f, piece.Z), Quaternion.Euler(0f, piece.YawDegrees, 0f));
            Attach(go.transform, "Body", DecorModels.BodyMesh(piece.Kind), DecorModels.Body);
            var glow = DecorModels.GlowMesh(piece.Kind);
            if (glow != null)
            {
                Attach(go.transform, "Glow", glow, DecorModels.Glow);
            }

            var height = CircusGame.Art.DecorMeshes.ColliderHeight(piece.Kind);
            if (height > 0f)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, height * 0.5f, 0f);
                box.size = new Vector3(definition.HalfWidth * 2f, height, definition.HalfDepth * 2f);
            }

            return go;
        }

        static void Attach(Transform parent, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
