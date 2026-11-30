using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>The colours a part can be painted, and one material per colour made from the grey-box base material.</summary>
    public sealed class StagePalette
    {
        /// <summary>Paint colours, cycled with C in the builder. Index 0 is the default.</summary>
        public static readonly Color[] Colors =
        {
            new Color(0.70f, 0.68f, 0.64f), // scrap grey
            new Color(0.80f, 0.30f, 0.26f), // circus red
            new Color(0.93f, 0.87f, 0.74f), // cream
            new Color(0.90f, 0.70f, 0.24f), // mustard
            new Color(0.22f, 0.58f, 0.62f), // teal
            new Color(0.52f, 0.38f, 0.70f), // violet
            new Color(0.55f, 0.38f, 0.24f), // rust brown
            new Color(0.20f, 0.20f, 0.22f), // soot
        };

        public static readonly Color ValidGhost = new Color(0.35f, 0.85f, 0.40f);
        public static readonly Color InvalidGhost = new Color(0.95f, 0.30f, 0.25f);
        public static readonly Color Smoke = new Color(0.85f, 0.85f, 0.85f);

        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly Material m_Base;
        readonly Dictionary<Color, Material> m_Materials = new Dictionary<Color, Material>();

        public StagePalette(Material baseMaterial)
        {
            m_Base = baseMaterial;
        }

        public static Color ColorFor(int index) => Colors[Mathf.Clamp(index, 0, Colors.Length - 1)];

        /// <summary>A material in this colour, or null when there is no base material (Unity's default is used).</summary>
        public Material Get(Color color)
        {
            if (m_Base == null)
            {
                return null;
            }

            if (!m_Materials.TryGetValue(color, out var material))
            {
                material = new Material(m_Base) { name = $"Stage {ColorUtility.ToHtmlStringRGB(color)}" };
                if (material.HasProperty(k_BaseColorId))
                {
                    material.SetColor(k_BaseColorId, color);
                }
                else
                {
                    material.color = color;
                }

                m_Materials.Add(color, material);
            }

            return material;
        }
    }
}
