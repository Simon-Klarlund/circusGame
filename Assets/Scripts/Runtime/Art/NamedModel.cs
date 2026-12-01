using System;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>A model with the name code looks it up by in <see cref="ArtLibrary.Prop"/>.</summary>
    [Serializable]
    public struct NamedModel
    {
        [SerializeField] string m_Name;
        [SerializeField] GameObject m_Model;

        public NamedModel(string name, GameObject model)
        {
            m_Name = name;
            m_Model = model;
        }

        public string Name => m_Name;
        public GameObject Model => m_Model;
    }
}
