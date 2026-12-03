using System;
using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>Keeps a reskinned station's mesh fitted when something else rescales the object (the caravan layout turns a long table into a narrow counter).</summary>
    sealed class ArenaMeshFit : MonoBehaviour
    {
        MeshFilter m_Filter;
        string m_Key;
        Func<Vector3, MeshData> m_Build;
        Vector3 m_Scale;

        public void Initialize(MeshFilter filter, string key, Func<Vector3, MeshData> build)
        {
            m_Filter = filter;
            m_Key = key;
            m_Build = build;
            m_Scale = transform.lossyScale;
        }

        void LateUpdate()
        {
            var scale = transform.lossyScale;
            if ((scale - m_Scale).sqrMagnitude < 1e-6f || Mathf.Abs(scale.x) < 0.001f || Mathf.Abs(scale.y) < 0.001f || Mathf.Abs(scale.z) < 0.001f)
            {
                return;
            }

            m_Scale = scale;

            // The stations are cubes (1 m), so their size is their scale.
            m_Filter.sharedMesh = ArenaDressing.MeshFor(m_Key, scale, scale, m_Build);
        }
    }
}
