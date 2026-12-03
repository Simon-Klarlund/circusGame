using System;
using System.Collections.Generic;
using CircusGame.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// Unity meshes and materials for the engine-free <see cref="MeshData"/> of vehicles and items (#450), built once per key and shared.
    /// A vertex colour is the tint times the hand-painted shade; the vertex-shade material (the characters' Particles/Lit) multiplies it into
    /// the albedo, so logos, glass and chrome need no texture. Nothing here is built per frame.
    /// </summary>
    static class GeneratedMeshes
    {
        static readonly Dictionary<string, Mesh> s_Meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, VehicleParts> s_Parts = new Dictionary<string, VehicleParts>();
        static readonly Dictionary<(Material, Color), Material> s_Materials = new Dictionary<(Material, Color), Material>();
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Enter Play Mode can skip the domain reload, so the old meshes and materials would otherwise stay.
            foreach (var mesh in s_Meshes.Values)
            {
                if (mesh != null)
                {
                    UnityEngine.Object.Destroy(mesh);
                }
            }

            foreach (var material in s_Materials.Values)
            {
                if (material != null)
                {
                    UnityEngine.Object.Destroy(material);
                }
            }

            s_Meshes.Clear();
            s_Materials.Clear();
            s_Parts.Clear();
        }

        /// <summary>The mesh for <paramref name="key"/>, built with <paramref name="build"/> the first time.</summary>
        public static Mesh Get(string key, Func<MeshData> build)
        {
            if (!s_Meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = ToMesh(build(), key);
                s_Meshes[key] = mesh;
            }

            return mesh;
        }

        static Mesh ToMesh(MeshData data, string name)
        {
            data.RecalculateNormals();
            var positions = data.Positions;
            var normals = data.Normals;
            var shades = data.Shades;
            var tints = data.Tints;
            var count = data.VertexCount;
            var vertices = new Vector3[count];
            var normalArray = new Vector3[count];
            var colors = new Color[count];
            for (var i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
                normalArray[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
                colors[i] = new Color(tints[i * 3] * shades[i], tints[i * 3 + 1] * shades[i], tints[i * 3 + 2] * shades[i], 1f);
            }

            var mesh = new Mesh { name = $"Generated {name}", hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.normals = normalArray;
            mesh.colors = colors;
            mesh.triangles = data.Triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A shared material in <paramref name="color"/> that draws the vertex colours of generated meshes: the base material switched to the
        /// vertex-shade shader. Without that shader (started with <c>-flatcharacters</c>) it is the plain tinted base material, so vertex colours
        /// are lost (shortcut: flat look is a debug switch, so the trim is not baked into a texture).
        /// </summary>
        public static Material Shaded(Material baseMaterial, Color color, string name)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            if (s_Materials.TryGetValue((baseMaterial, color), out var cached) && cached != null)
            {
                return cached;
            }

            var material = new Material(baseMaterial) { name = name };
            var shader = CharacterRig.VertexShadeShader;
            if (shader != null)
            {
                material.shader = shader;
            }

            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            s_Materials[(baseMaterial, color)] = material;
            return material;
        }

        /// <summary>A child object drawing <paramref name="mesh"/>: no collider. Shadows are cast unless <paramref name="shadows"/> is false.</summary>
        public static GameObject Part(string name, Transform parent, Mesh mesh, Material material, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!shadows)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go;
        }

        /// <summary>Sets the base colour on an instance of a material (not a shared one).</summary>
        public static void SetColor(Material material, Color color)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }
        }

        /// <summary>
        /// A vehicle's two meshes under <paramref name="parent"/>: the paint (in <paramref name="paint"/>'s material) and the trim. The parts are
        /// built the first time <paramref name="key"/> is asked for, never again.
        /// </summary>
        public static void AddVehicle(string key, Transform parent, Func<VehicleParts> build, Material paint, Material trim, bool shadows = true)
        {
            if (!s_Parts.TryGetValue(key, out var parts))
            {
                parts = build();
                s_Parts[key] = parts;
            }

            Part("Paint", parent, Get(key + ":paint", () => parts.Paint), paint, shadows);
            Part("Trim", parent, Get(key + ":trim", () => parts.TrimData), trim, shadows);
        }
    }
}
