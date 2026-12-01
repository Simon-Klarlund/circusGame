using System.Collections.Generic;
using CircusGame.Bootstrap;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Art
{
    /// <summary>
    /// The big top's striped canvas (MM-1, AD5, #90): until now the tent was twelve poles and ropes around the ring, which
    /// read as an empty frame in the menu shot and in play. This builds a low-poly peaked roof of alternating red and
    /// cream panels (style lock: circus red #B32621, cream #EDDBB8, gold #F2B838) from the pole tops up to a peak over the ring, with a scalloped valance along the eave, a short king
    /// pole and a pennant on top. It hangs under the arena's "Centre crown", so the lot setup (CH-18) hides it and lifts
    /// it with the rest of the tent while the crew raises it. Pure decoration: no colliders, nothing networked. Both sides
    /// of each panel are real faces, so it also reads from underneath.
    /// </summary>
    public static class BigTopCanvas
    {
        const int k_Segments = 24;
        const float k_EaveRadius = 14.4f;
        const float k_EaveHeight = 8.5f;
        const float k_PeakHeight = 14f;
        const float k_PeakRadius = 0.55f;
        const float k_ValanceDrop = 0.95f;

        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Pole = new Color(0.36f, 0.24f, 0.16f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);

        static bool s_Subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Subscribed = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnFirstScene()
        {
            if (!s_Subscribed)
            {
                s_Subscribed = true;
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        static void Install()
        {
            if (Object.FindAnyObjectByType<GameBootstrap>() == null)
            {
                return;
            }

            var crown = GameObject.Find("Centre crown");
            if (crown == null || crown.transform.Find("Big top canvas") != null)
            {
                return;
            }

            var renderer = crown.GetComponent<Renderer>();
            var art = ArtLibrary.Load();
            Build(crown.transform, renderer != null ? renderer.sharedMaterial : null, art != null ? art.Hessian : null);
        }

        static void Build(Transform crown, Material source, Texture2D fabric)
        {
            if (source == null)
            {
                return;
            }

            // Undo the crown's own squashed scale, so the canvas is built in metres around the ring centre.
            var root = new GameObject("Big top canvas").transform;
            root.SetParent(crown, false);
            var scale = crown.lossyScale;
            root.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            root.position = ShowArena.RingCenter;
            root.rotation = Quaternion.identity;

            var red = Fabric(source, fabric, k_Red, "Big top red");
            var cream = Fabric(source, fabric, k_Cream, "Big top cream");

            var redRoof = new MeshBuilder();
            var creamRoof = new MeshBuilder();
            for (var i = 0; i < k_Segments; i++)
            {
                var a0 = i * Mathf.PI * 2f / k_Segments;
                var a1 = (i + 1) * Mathf.PI * 2f / k_Segments;
                var mid = (a0 + a1) * 0.5f;
                var eave0 = Ring(a0, k_EaveRadius, k_EaveHeight);
                var eave1 = Ring(a1, k_EaveRadius, k_EaveHeight);
                var top0 = Ring(a0, k_PeakRadius, k_PeakHeight);
                var top1 = Ring(a1, k_PeakRadius, k_PeakHeight);

                // A slight sag in the middle of each panel, like canvas between ropes.
                var sag = Ring(mid, k_EaveRadius * 0.55f, Mathf.Lerp(k_EaveHeight, k_PeakHeight, 0.45f) - 0.35f);
                var roof = i % 2 == 0 ? redRoof : creamRoof;
                roof.DoubleTriangle(eave0, eave1, sag);
                roof.DoubleTriangle(eave1, top1, sag);
                roof.DoubleTriangle(top1, top0, sag);
                roof.DoubleTriangle(top0, eave0, sag);

                // Scalloped valance: a pennant hanging from each eave segment, in the other colour.
                var tip = Ring(mid, k_EaveRadius + 0.05f, k_EaveHeight - k_ValanceDrop);
                (i % 2 == 0 ? creamRoof : redRoof).DoubleTriangle(eave0 + Outward(a0), eave1 + Outward(a1), tip);
            }

            redRoof.Attach(root, "Canvas red", red);
            creamRoof.Attach(root, "Canvas cream", cream);

            var pole = Fabric(source, null, k_Pole, "Big top king pole");
            var gold = Fabric(source, null, k_Gold, "Big top pennant");
            Primitive(root, PrimitiveType.Cylinder, "King pole", new Vector3(0f, k_PeakHeight + 0.9f, 0f), new Vector3(0.22f, 1.1f, 0.22f), pole);
            Primitive(root, PrimitiveType.Sphere, "King pole knob", new Vector3(0f, k_PeakHeight + 2.05f, 0f), Vector3.one * 0.38f, gold);
            var pennant = Primitive(root, PrimitiveType.Cube, "Tent flag top", new Vector3(0.75f, k_PeakHeight + 1.7f, 0f), new Vector3(1.3f, 0.55f, 0.04f), red);
            pennant.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
        }

        static Vector3 Ring(float angle, float radius, float height) =>
            new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);

        // Pushes the valance's top edge a hair outwards so it doesn't z-fight with the roof's edge.
        static Vector3 Outward(float angle) => new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.04f;

        static Material Fabric(Material source, Texture2D texture, Color color, string name)
        {
            var material = new Material(source) { name = name };
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else
            {
                material.color = color;
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.08f);
            }

            return material;
        }

        static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Collects flat-shaded, two-sided triangles with a simple planar UV, then makes one mesh.</summary>
        sealed class MeshBuilder
        {
            readonly List<Vector3> m_Vertices = new List<Vector3>();
            readonly List<Vector3> m_Normals = new List<Vector3>();
            readonly List<Vector2> m_Uvs = new List<Vector2>();
            readonly List<int> m_Triangles = new List<int>();

            public void DoubleTriangle(Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                // Outside faces up and out; make sure of it whatever order the corners came in.
                if (Vector3.Dot(normal, new Vector3(a.x + b.x + c.x, 0f, a.z + b.z + c.z).normalized + Vector3.up) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }

                Add(a, b, c, normal);
                Add(a, c, b, -normal);
            }

            void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                var start = m_Vertices.Count;
                foreach (var v in new[] { a, b, c })
                {
                    m_Vertices.Add(v);
                    m_Normals.Add(normal);
                    m_Uvs.Add(new Vector2(v.x * 0.1f, (v.z + v.y) * 0.1f));
                }

                m_Triangles.Add(start);
                m_Triangles.Add(start + 1);
                m_Triangles.Add(start + 2);
            }

            public void Attach(Transform parent, string name, Material material)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(m_Vertices);
                mesh.SetNormals(m_Normals);
                mesh.SetUVs(0, m_Uvs);
                mesh.SetTriangles(m_Triangles, 0);
                mesh.RecalculateBounds();

                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
        }
    }
}
