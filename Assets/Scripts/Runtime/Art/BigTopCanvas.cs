using System.Collections.Generic;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The big top's striped canvas (GFX-19, after Peter's circus inspo board): a low-poly cone of red and cream panels
    /// over the ring, resting on the tent poles and rising to a peak with a flag, with a scalloped valance hanging from
    /// its edge. It is a child of "Show Arena" named "Tent canvas" and "Tent flag top", so the lot setup hides it until
    /// the crew raises the tent and lifts it with the poles, and the flag waves with the others. Flat-shaded panels on
    /// purpose (low-poly, AD1), canvas texture tinted per panel. It casts no shadow, so the act in the ring stays as
    /// light as before; no colliders, nothing networked.
    /// </summary>
    public static class BigTopCanvas
    {
        const int k_Panels = 24;
        const float k_EdgeRadius = 14.4f;
        const float k_EdgeHeight = 8.95f;
        const float k_PeakRadius = 0.5f;
        const float k_PeakHeight = 12.6f;
        const float k_ValanceDrop = 0.7f;
        const float k_MetresPerTile = 3f;

        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);

        /// <summary>Builds the canvas under the show arena. Returns false if the arena or its materials are missing.</summary>
        public static bool Build(ArtLibrary art)
        {
            var arena = GameObject.Find("Show Arena");
            var template = arena != null ? arena.GetComponentInChildren<MeshRenderer>() : null;
            if (template == null || template.sharedMaterial == null)
            {
                return false;
            }

            var canvas = new GameObject("Tent canvas");
            canvas.transform.SetParent(arena.transform, false);
            canvas.transform.position = ShowArena.RingCenter;

            Panels(canvas.transform, "Canvas red", 0, k_Red, template.sharedMaterial, art);
            Panels(canvas.transform, "Canvas cream", 1, k_Cream, template.sharedMaterial, art);
            Valance(canvas.transform, template.sharedMaterial, art);

            // The peak: a cream cap with a pole and a red pennant on top.
            var cap = Part(PrimitiveType.Cylinder, "Peak cap", canvas.transform, new Vector3(0f, k_PeakHeight + 0.1f, 0f),
                new Vector3(k_PeakRadius * 2.2f, 0.2f, k_PeakRadius * 2.2f), template.sharedMaterial);
            Skin(cap, art, k_Cream, 1f);
            var pole = Part(PrimitiveType.Cylinder, "Peak pole", canvas.transform, new Vector3(0f, k_PeakHeight + 0.9f, 0f),
                new Vector3(0.08f, 0.8f, 0.08f), template.sharedMaterial);
            Skin(pole, art, new Color(0.45f, 0.33f, 0.22f), 1f);

            var flag = Part(PrimitiveType.Cube, "Tent flag top", arena.transform, Vector3.zero, new Vector3(0.04f, 0.5f, 1.1f), template.sharedMaterial);
            flag.transform.position = ShowArena.RingCenter + new Vector3(0f, k_PeakHeight + 1.45f, 0.5f);
            Skin(flag, art, k_Red, 1f);
            return true;
        }

        /// <summary>Every other panel of the cone, starting at <paramref name="first"/>, as one double-sided mesh.</summary>
        static void Panels(Transform parent, string name, int first, Color colour, Material template, ArtLibrary art)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var slant = Mathf.Sqrt((k_EdgeRadius - k_PeakRadius) * (k_EdgeRadius - k_PeakRadius) + (k_PeakHeight - k_EdgeHeight) * (k_PeakHeight - k_EdgeHeight));
            var edgeWidth = 2f * Mathf.PI * k_EdgeRadius / k_Panels;

            for (var i = first; i < k_Panels; i += 2)
            {
                var a0 = i * Mathf.PI * 2f / k_Panels;
                var a1 = (i + 1) * Mathf.PI * 2f / k_Panels;
                var mid = (a0 + a1) * 0.5f;
                var outer = new Vector3(Mathf.Cos(mid) * (k_PeakHeight - k_EdgeHeight), k_EdgeRadius - k_PeakRadius, Mathf.Sin(mid) * (k_PeakHeight - k_EdgeHeight)).normalized;

                var e0 = new Vector3(Mathf.Cos(a0) * k_EdgeRadius, k_EdgeHeight, Mathf.Sin(a0) * k_EdgeRadius);
                var e1 = new Vector3(Mathf.Cos(a1) * k_EdgeRadius, k_EdgeHeight, Mathf.Sin(a1) * k_EdgeRadius);
                var p0 = new Vector3(Mathf.Cos(a0) * k_PeakRadius, k_PeakHeight, Mathf.Sin(a0) * k_PeakRadius);
                var p1 = new Vector3(Mathf.Cos(a1) * k_PeakRadius, k_PeakHeight, Mathf.Sin(a1) * k_PeakRadius);

                var u = edgeWidth / k_MetresPerTile;
                var v = slant / k_MetresPerTile;
                var quad = new[] { e0, e1, p1, p0 };
                var quadUv = new[] { new Vector2(0f, 0f), new Vector2(u, 0f), new Vector2(u * 0.55f, v), new Vector2(u * 0.45f, v) };

                // Outside, then inside with the winding and normal flipped, so the canvas reads from under the tent too.
                for (var side = 0; side < 2; side++)
                {
                    var start = vertices.Count;
                    for (var k = 0; k < 4; k++)
                    {
                        vertices.Add(quad[k]);
                        normals.Add(side == 0 ? outer : -outer);
                        uvs.Add(quadUv[k]);
                    }

                    if (side == 0)
                    {
                        triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                    }
                    else
                    {
                        triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = template;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            SurfaceSkin.Apply(renderer, art != null ? art.Hessian : null, colour, 1f, 0.05f);
            if (art == null || art.Hessian == null)
            {
                renderer.sharedMaterial = GreyboxShapes.Tinted(template, colour, name);
            }
        }

        /// <summary>A hanging scalloped border: one short flap per panel, in the opposite colour to the panel above.</summary>
        static void Valance(Transform parent, Material template, ArtLibrary art)
        {
            var chord = 2f * k_EdgeRadius * Mathf.Sin(Mathf.PI / k_Panels);
            for (var i = 0; i < k_Panels; i++)
            {
                var mid = (i + 0.5f) * Mathf.PI * 2f / k_Panels;
                var position = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid)) * (k_EdgeRadius * Mathf.Cos(Mathf.PI / k_Panels))
                    + Vector3.up * (k_EdgeHeight - k_ValanceDrop * 0.5f);
                var flap = Part(PrimitiveType.Cube, $"Valance {i}", parent, position, new Vector3(chord, k_ValanceDrop, 0.04f), template);
                flap.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid)));
                Skin(flap, art, i % 2 == 0 ? k_Cream : k_Red, 1.5f);

                // The scallop: a round lobe under each flap.
                var lobe = Part(PrimitiveType.Sphere, $"Valance lobe {i}", flap.transform, new Vector3(0f, -0.5f, 0f), new Vector3(0.55f, 0.45f, 1f), template);
                Skin(lobe, art, i % 2 == 0 ? k_Cream : k_Red, 1.5f);
            }
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material template)
        {
            var part = GreyboxShapes.Part(type, name, parent, localPosition, localScale, template);
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        static void Skin(GameObject part, ArtLibrary art, Color colour, float metresPerTile)
        {
            var renderer = part.GetComponent<Renderer>();
            if (art != null && art.Hessian != null)
            {
                SurfaceSkin.Apply(renderer, art.Hessian, colour, metresPerTile, 0.05f);
            }
            else
            {
                renderer.sharedMaterial = GreyboxShapes.Tinted(renderer.sharedMaterial, colour, part.name);
            }
        }
    }
}
