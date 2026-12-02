using System.Collections.Generic;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The big top's front (GFX-20), from the style lock in <c>docs/art-direction.md</c>: Peter's inspo board shows a
    /// striped tent with a proper entrance, red curtains tied back, a red carpet into the ring, a gold star and pennant
    /// lines running from the tent to the ground. Without them the canvas (<see cref="BigTopCanvas"/>) read as an open
    /// shelter on poles. Everything is low-poly and flat-shaded (AD1), built under "Show Arena" as "Tent entrance" and
    /// "Tent bunting", so the lot setup shows it once the tent is up. Looks only: no colliders, nothing networked, no
    /// shadows, and it stays on every quality level because it is what makes the tent read as a circus.
    /// </summary>
    public static class BigTopEntrance
    {
        /// <summary>Compass angle (degrees, as in <see cref="ShowArena"/>) of the entrance: south-west, between two poles.</summary>
        const float k_EntranceDegrees = 255f;
        const float k_EntranceRadius = 14.6f;
        const float k_PoleRadius = 14f;
        const float k_PoleTop = 8.9f;
        const float k_StakeRadius = 20f;
        const float k_PennantSpacing = 0.75f;

        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_CurtainRed = new Color(0.52f, 0.07f, 0.08f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Blue = new Color(0.25f, 0.38f, 0.55f);
        static readonly Color k_Rope = new Color(0.55f, 0.47f, 0.36f);
        static readonly Color k_Stake = new Color(0.45f, 0.32f, 0.22f);

        static readonly Color[] k_PennantColours = { k_Red, k_Cream, k_Gold, k_Blue };

        /// <summary>Builds the entrance and the pennant lines. Returns false if the arena or its materials are missing.</summary>
        public static bool Build(ArtLibrary art)
        {
            var arena = GameObject.Find("Show Arena");
            var template = arena != null ? arena.GetComponentInChildren<MeshRenderer>() : null;
            if (template == null || template.sharedMaterial == null)
            {
                return false;
            }

            BuildEntrance(arena.transform, template.sharedMaterial, art);
            BuildBunting(arena.transform, template.sharedMaterial);
            return true;
        }

        static Vector3 Outward(float degrees)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        static void BuildEntrance(Transform arena, Material template, ArtLibrary art)
        {
            var outward = Outward(k_EntranceDegrees);
            var root = new GameObject("Tent entrance").transform;
            root.SetParent(arena, false);
            root.position = ShowArena.RingCenter + outward * k_EntranceRadius;

            // Local +z points into the tent, so the front faces the yard.
            root.rotation = Quaternion.LookRotation(-outward);

            // Two striped posts.
            for (var side = -1; side <= 1; side += 2)
            {
                var post = Part(PrimitiveType.Cylinder, "Entrance post", root, new Vector3(side * 2.1f, 1.7f, 0f), new Vector3(0.22f, 1.7f, 0.22f), template);
                Skin(post, art, k_Red, 1f);
                foreach (var height in new[] { 0.9f, 2.5f })
                {
                    var band = Part(PrimitiveType.Cylinder, "Entrance post band", root, new Vector3(side * 2.1f, height, 0f), new Vector3(0.25f, 0.08f, 0.25f), template);
                    Tint(band, k_Cream);
                }

                var knob = Part(PrimitiveType.Sphere, "Entrance post knob", root, new Vector3(side * 2.1f, 3.5f, 0f), new Vector3(0.3f, 0.3f, 0.3f), template);
                Tint(knob, k_Gold);

                // A curtain gathered and tied back to each post.
                var curtain = Polygon("Entrance curtain", root, template, k_CurtainRed, new[]
                {
                    // Top: from the post to the middle of the doorway.
                    new[] { new Vector2(side * 2.0f, 3.15f), new Vector2(side * 0.55f, 3.15f), new Vector2(side * 1.7f, 1.25f), new Vector2(side * 2.0f, 1.25f) },
                    // Below the tie: the cloth flares out again to the ground.
                    new[] { new Vector2(side * 2.0f, 1.25f), new Vector2(side * 1.7f, 1.25f), new Vector2(side * 1.25f, 0f), new Vector2(side * 2.0f, 0f) },
                });
                curtain.transform.localPosition = new Vector3(0f, 0f, 0.14f);
                var tie = Part(PrimitiveType.Cube, "Curtain tie", root, new Vector3(side * 1.82f, 1.25f, 0.1f), new Vector3(0.42f, 0.09f, 0.12f), template);
                Tint(tie, k_Gold);
            }

            // The header board with a scalloped edge, the name and a gold star.
            var header = Part(PrimitiveType.Cube, "Entrance header", root, new Vector3(0f, 3.55f, 0f), new Vector3(4.8f, 0.75f, 0.14f), template);
            Skin(header, art, k_Red, 1.5f);
            var panel = Part(PrimitiveType.Cube, "Entrance header panel", root, new Vector3(0f, 3.55f, -0.02f), new Vector3(4.1f, 0.5f, 0.14f), template);
            Skin(panel, art, k_Cream, 1.5f);
            for (var i = 0; i < 6; i++)
            {
                var lobe = Part(PrimitiveType.Sphere, "Entrance scallop", root, new Vector3(-2f + i * 0.8f, 3.16f, 0f), new Vector3(0.8f, 0.32f, 0.12f), template);
                Tint(lobe, i % 2 == 0 ? k_Cream : k_Red);
            }

            var label = ShowArena.Label(root.gameObject, "CIRCUS", new Vector3(0f, 3.56f, -0.1f), 0.08f, Quaternion.identity);
            if (label != null)
            {
                label.color = k_Red;
            }

            var star = Star("Entrance star", root, template, k_Gold, 0.5f, 0.21f);
            star.transform.localPosition = new Vector3(0f, 4.35f, -0.02f);

            // A red carpet from just outside the door to the ring's kerb, with gold edges.
            var start = -1.4f;
            var end = k_EntranceRadius - (ShowArena.RingRadius + 0.6f);
            var length = end - start;
            var carpet = Part(PrimitiveType.Cube, "Entrance carpet", root, new Vector3(0f, 0.02f, (start + end) * 0.5f), new Vector3(1.6f, 0.03f, length), template);
            Tint(carpet, k_CurtainRed);
            for (var side = -1; side <= 1; side += 2)
            {
                var edge = Part(PrimitiveType.Cube, "Entrance carpet edge", root, new Vector3(side * 0.82f, 0.025f, (start + end) * 0.5f), new Vector3(0.07f, 0.03f, length), template);
                Tint(edge, k_Gold);
            }
        }

        /// <summary>
        /// A pennant line from each pole top down to a stake in the yard, like guy ropes dressed for a show. Lines run
        /// only where they can't cross the entrance, the prep room or the night back room behind the tent.
        /// </summary>
        static void BuildBunting(Transform arena, Material template)
        {
            var root = new GameObject("Tent bunting").transform;
            root.SetParent(arena, false);

            var pennants = new List<Vector3>[k_PennantColours.Length];
            for (var c = 0; c < pennants.Length; c++)
            {
                pennants[c] = new List<Vector3>();
            }

            var colour = 0;
            const int poles = 12;
            for (var i = 0; i < poles; i++)
            {
                var degrees = i * 360f / poles;
                var outward = Outward(degrees);
                var top = ShowArena.RingCenter + outward * k_PoleRadius + Vector3.up * k_PoleTop;
                var stake = ShowArena.RingCenter + outward * k_StakeRadius;

                // The same gaps the poles have (prep room, back room), and none across the entrance.
                if (Mathf.Abs(Mathf.DeltaAngle(degrees, 180f)) < 20f || top.z > 19f || stake.z > 19f
                    || Mathf.Abs(Mathf.DeltaAngle(degrees, k_EntranceDegrees)) < 20f)
                {
                    continue;
                }

                var rope = Part(PrimitiveType.Cube, "Bunting rope", root, Vector3.zero, new Vector3(0.03f, 0.03f, Vector3.Distance(top, stake)), template);
                rope.transform.position = (top + stake) * 0.5f;
                rope.transform.rotation = Quaternion.LookRotation(stake - top);
                Tint(rope, k_Rope);

                var peg = Part(PrimitiveType.Cylinder, "Bunting stake", root, Vector3.zero, new Vector3(0.1f, 0.25f, 0.1f), template);
                peg.transform.position = stake + Vector3.up * 0.2f;
                Tint(peg, k_Stake);

                // Pennants hang from the rope, stopping well above head height near the stake.
                var along = stake - top;
                var count = Mathf.FloorToInt(along.magnitude / k_PennantSpacing);
                var side = Vector3.Cross(Vector3.up, along).normalized;
                for (var k = 1; k < count; k++)
                {
                    var point = top + along * (k / (float)count);
                    if (point.y < 2.4f)
                    {
                        break;
                    }

                    var list = pennants[colour++ % pennants.Length];
                    list.Add(point - side * 0.18f);
                    list.Add(point + side * 0.18f);
                    list.Add(point + Vector3.down * 0.42f);
                }
            }

            for (var c = 0; c < pennants.Length; c++)
            {
                Triangles($"Bunting pennants {c}", root, template, k_PennantColours[c], pennants[c], worldSpace: true);
            }
        }

        /// <summary>A flat five-pointed star facing local -z, double-sided.</summary>
        internal static GameObject Star(string name, Transform parent, Material template, Color colour, float outer, float inner)
        {
            var points = new List<Vector3>();
            for (var i = 0; i < 10; i++)
            {
                var angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                var radius = i % 2 == 0 ? outer : inner;
                var next = Mathf.PI * 0.5f + (i + 1) * Mathf.PI / 5f;
                var nextRadius = (i + 1) % 2 == 0 ? outer : inner;
                points.Add(Vector3.zero);
                points.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
                points.Add(new Vector3(Mathf.Cos(next) * nextRadius, Mathf.Sin(next) * nextRadius, 0f));
            }

            return Triangles(name, parent, template, colour, points);
        }

        /// <summary>Convex quads (local x, y) as one flat, double-sided mesh in the parent's xy plane.</summary>
        internal static GameObject Polygon(string name, Transform parent, Material template, Color colour, Vector2[][] quads)
        {
            var points = new List<Vector3>();
            foreach (var quad in quads)
            {
                points.Add(quad[0]);
                points.Add(quad[1]);
                points.Add(quad[2]);
                points.Add(quad[0]);
                points.Add(quad[2]);
                points.Add(quad[3]);
            }

            return Triangles(name, parent, template, colour, points);
        }

        /// <summary>
        /// Loose triangles (three points each, in <paramref name="parent"/>'s space, or world space with
        /// <paramref name="worldSpace"/>) as one double-sided, flat-shaded mesh: each side gets its own face normal.
        /// </summary>
        internal static GameObject Triangles(string name, Transform parent, Material template, Color colour, List<Vector3> points, bool worldSpace = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (points.Count < 3)
            {
                return go;
            }

            var vertices = new List<Vector3>(points.Count * 2);
            var normals = new List<Vector3>(points.Count * 2);
            var triangles = new List<int>(points.Count * 2);
            for (var t = 0; t + 2 < points.Count; t += 3)
            {
                var a = worldSpace ? go.transform.InverseTransformPoint(points[t]) : points[t];
                var b = worldSpace ? go.transform.InverseTransformPoint(points[t + 1]) : points[t + 1];
                var c = worldSpace ? go.transform.InverseTransformPoint(points[t + 2]) : points[t + 2];
                var normal = Vector3.Cross(b - a, c - a).normalized;
                for (var face = 0; face < 2; face++)
                {
                    var start = vertices.Count;
                    vertices.Add(a);
                    vertices.Add(face == 0 ? b : c);
                    vertices.Add(face == 0 ? c : b);
                    for (var k = 0; k < 3; k++)
                    {
                        normals.Add(face == 0 ? normal : -normal);
                    }

                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GreyboxShapes.Tinted(template, colour, name);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        internal static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material template)
        {
            var part = GreyboxShapes.Part(type, name, parent, localPosition, localScale, template);
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        internal static void Tint(GameObject part, Color colour)
        {
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = GreyboxShapes.Tinted(renderer.sharedMaterial, colour, part.name);
        }

        internal static void Skin(GameObject part, ArtLibrary art, Color colour, float metresPerTile)
        {
            if (art != null && art.Hessian != null)
            {
                SurfaceSkin.Apply(part.GetComponent<Renderer>(), art.Hessian, colour, metresPerTile, 0.05f);
            }
            else
            {
                Tint(part, colour);
            }
        }
    }
}
