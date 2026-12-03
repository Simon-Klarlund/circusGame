using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Unity meshes for the engine-free <see cref="MeshData"/> of <see cref="BodyMeshes"/> and <see cref="PrimitiveMeshes"/>, built
    /// once per shape key and shared by every character (and the first-person hands). Nothing here is built per frame.
    /// </summary>
    static class CharacterMeshCache
    {
        static readonly Dictionary<string, Mesh> s_Meshes = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Enter Play Mode can skip the domain reload, so the old meshes would otherwise stay.
            foreach (var mesh in s_Meshes.Values)
            {
                if (mesh != null)
                {
                    UnityEngine.Object.Destroy(mesh);
                }
            }

            s_Meshes.Clear();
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

        /// <summary>The mesh of a body part that depends on the build, such as the torso.</summary>
        public static Mesh Get(string name, BodyBuild build, Func<BodyBuild, MeshData> factory) =>
            Get($"{name}:{build}", () => factory(build));

        /// <summary>A soft low-poly mesh of the same size as Unity's primitive, or null for primitives that are not replaced.</summary>
        public static Mesh Primitive(PrimitiveType type)
        {
            switch (type)
            {
                case PrimitiveType.Sphere: return Get("Primitive:Sphere", () => PrimitiveMeshes.Sphere());
                case PrimitiveType.Capsule: return Get("Primitive:Capsule", () => PrimitiveMeshes.Capsule());
                case PrimitiveType.Cylinder: return Get("Primitive:Cylinder", () => PrimitiveMeshes.Cylinder());
                case PrimitiveType.Cube: return Get("Primitive:Cube", () => PrimitiveMeshes.RoundedBox());
                default: return null;
            }
        }

        /// <summary>Small sphere for eyes: 80 triangles.</summary>
        public static Mesh EyeSphere => Get("EyeSphere", () => PrimitiveMeshes.Sphere(CharacterMeshShapes.SmallLongitudes, 6));

        /// <summary>Tiny sphere for irises, pupils and shoulder caps: 48 triangles.</summary>
        public static Mesh DotSphere => Get("DotSphere", () => PrimitiveMeshes.Sphere(CharacterMeshShapes.SmallLongitudes, 4));

        /// <summary>Hand for the given side (-1 left, 1 right) with fingers down.</summary>
        public static Mesh Hand(float side) =>
            side < 0f ? Get("Hand:L", () => BodyMeshes.Hand()) : Get("Hand:R", () => BodyMeshes.Hand().Mirrored());

        static Mesh ToMesh(MeshData data, string name)
        {
            var count = data.VertexCount;
            // Some generators (port props, the clock tower) never call RecalculateNormals; without this the
            // loop below threw and aborted ArtDressing halfway, so lights, sky and grading were never built (#470).
            if (data.Normals.Length < count * 3)
            {
                data.RecalculateNormals();
            }

            var positions = data.Positions;
            var normals = data.Normals;
            var shades = data.Shades;
            var vertices = new Vector3[count];
            var normalArray = new Vector3[count];
            var colors = new Color[count];
            for (var i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
                normalArray[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
                colors[i] = new Color(shades[i], shades[i], shades[i], 1f);
            }

            var mesh = new Mesh { name = $"Character {name}", hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.normals = normalArray;
            mesh.colors = colors;
            mesh.triangles = data.Triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
