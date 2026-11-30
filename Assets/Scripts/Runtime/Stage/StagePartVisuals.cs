using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Builds the grey-box geometry for a part out of Unity primitives. The root sits at the part's bottom centre,
    /// turned by its yaw. Placed parts get colliders (box and capsule only, so they can turn into physics debris);
    /// the builder's ghost preview gets none.
    /// </summary>
    public static class StagePartVisuals
    {
        public static GameObject Build(StagePart part, StagePalette palette, Material overrideMaterial, bool colliders)
        {
            var definition = part.Definition;
            var root = new GameObject($"{definition.Name} #{part.Id}");
            root.transform.SetPositionAndRotation(part.BottomCenterMeters, Quaternion.Euler(0f, part.YawDegrees, 0f));

            var size = (Vector3)part.SizeUnits * StageGrid.MetersPerUnit;
            var color = StagePalette.ColorFor(part.Color);
            var main = overrideMaterial != null ? overrideMaterial : palette.Get(color);
            var dark = overrideMaterial != null ? overrideMaterial : palette.Get(color * 0.6f + new Color(0f, 0f, 0f, 0.4f));
            var b = new Builder(root.transform, colliders);

            switch (part.Kind)
            {
                case StagePartKind.Platform:
                case StagePartKind.Crate:
                    b.Box(new Vector3(0f, size.y * 0.5f, 0f), size, main);
                    break;

                case StagePartKind.Pole:
                    b.Cylinder(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y * 0.5f, size.z), main);
                    break;

                case StagePartKind.Stairs:
                    // Four steps rising towards +Z, each a solid block down to the floor.
                    for (var i = 0; i < 4; i++)
                    {
                        var height = size.y * (i + 1) / 4f;
                        var depth = size.z * (4 - i) / 4f;
                        b.Box(new Vector3(0f, height * 0.5f, size.z * 0.5f - depth * 0.5f), new Vector3(size.x, height, depth), i % 2 == 0 ? main : dark);
                    }

                    break;

                case StagePartKind.Ladder:
                    BuildLadder(b, size, main, dark);
                    break;

                case StagePartKind.Rope:
                    b.Cylinder(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(0.06f, size.y * 0.5f, 0.06f), main);
                    b.Sphere(new Vector3(0f, 0.08f, 0f), 0.16f, dark);
                    break;

                case StagePartKind.Swing:
                    BuildSwing(root, b, size, main, dark, colliders);
                    break;

                case StagePartKind.Ring:
                    BuildRing(b, size, main, dark);
                    break;

                case StagePartKind.Trampoline:
                    BuildTrampoline(root, b, size, main, dark, colliders);
                    break;

                case StagePartKind.SmokeVent:
                    BuildVent(root, b, size, main, dark, palette, overrideMaterial);
                    break;
            }

            return root;
        }

        /// <summary>Puts <paramref name="material"/> on every renderer (the ghost turning green or red).</summary>
        public static void SetMaterial(GameObject root, Material material)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
            }
        }

        static void BuildLadder(Builder b, Vector3 size, Material main, Material dark)
        {
            const float rail = 0.08f;
            var x = size.x * 0.5f - rail;
            b.Box(new Vector3(-x, size.y * 0.5f, 0f), new Vector3(rail, size.y, rail), main);
            b.Box(new Vector3(x, size.y * 0.5f, 0f), new Vector3(rail, size.y, rail), main);
            for (var y = 0.3f; y < size.y - 0.05f; y += 0.3f)
            {
                b.Box(new Vector3(0f, y, 0f), new Vector3(size.x - rail, 0.05f, 0.06f), dark);
            }
        }

        static void BuildSwing(GameObject root, Builder b, Vector3 size, Material main, Material dark, bool colliders)
        {
            // Everything hangs from a pivot at the top, which the animator rocks back and forth.
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, size.y, 0f);
            var hanging = new Builder(pivot, colliders);
            var ropeLength = size.y - 0.15f;
            var x = size.x * 0.4f;
            hanging.Cylinder(new Vector3(-x, -ropeLength * 0.5f, 0f), new Vector3(0.05f, ropeLength * 0.5f, 0.05f), dark);
            hanging.Cylinder(new Vector3(x, -ropeLength * 0.5f, 0f), new Vector3(0.05f, ropeLength * 0.5f, 0.05f), dark);
            hanging.Box(new Vector3(0f, -size.y + 0.1f, 0f), new Vector3(size.x * 0.9f, 0.06f, size.z * 0.8f), main);
            root.AddComponent<StagePartAnimator>().SetupSwing(pivot, ropeLength);
        }

        static void BuildRing(Builder b, Vector3 size, Material main, Material dark)
        {
            const float postHeight = 0.6f;
            b.Box(new Vector3(0f, 0.05f, 0f), new Vector3(size.x * 0.6f, 0.1f, Mathf.Max(size.z, 0.5f)), dark);
            b.Box(new Vector3(0f, postHeight * 0.5f, 0f), new Vector3(0.1f, postHeight, 0.1f), dark);

            var radius = (size.y - postHeight) * 0.5f;
            var center = new Vector3(0f, postHeight + radius, 0f);
            const int segments = 14;
            var segmentLength = 2f * Mathf.PI * radius / segments * 1.05f;
            for (var i = 0; i < segments; i++)
            {
                var angle = (i + 0.5f) * 360f / segments;
                var offset = Quaternion.Euler(0f, 0f, angle) * Vector3.up * radius;
                var segment = b.Box(center + offset, new Vector3(segmentLength, 0.08f, 0.08f), main);
                segment.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        static void BuildTrampoline(GameObject root, Builder b, Vector3 size, Material main, Material dark, bool colliders)
        {
            var legHeight = size.y - 0.1f;
            var lx = size.x * 0.35f;
            var lz = size.z * 0.35f;
            var visuals = new Builder(root.transform, false);
            visuals.Box(new Vector3(-lx, legHeight * 0.5f, -lz), new Vector3(0.1f, legHeight, 0.1f), dark);
            visuals.Box(new Vector3(lx, legHeight * 0.5f, -lz), new Vector3(0.1f, legHeight, 0.1f), dark);
            visuals.Box(new Vector3(-lx, legHeight * 0.5f, lz), new Vector3(0.1f, legHeight, 0.1f), dark);
            visuals.Box(new Vector3(lx, legHeight * 0.5f, lz), new Vector3(0.1f, legHeight, 0.1f), dark);
            visuals.Cylinder(new Vector3(0f, size.y - 0.05f, 0f), new Vector3(size.x, 0.05f, size.z), main);
            visuals.Cylinder(new Vector3(0f, size.y - 0.03f, 0f), new Vector3(size.x * 0.8f, 0.05f, size.z * 0.8f), dark);

            if (colliders)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, size.y * 0.5f, 0f);
                box.size = new Vector3(size.x * 0.9f, size.y, size.z * 0.9f);
            }
        }

        static void BuildVent(GameObject root, Builder b, Vector3 size, Material main, Material dark, StagePalette palette, Material overrideMaterial)
        {
            b.Box(new Vector3(0f, size.y * 0.4f, 0f), new Vector3(size.x, size.y * 0.8f, size.z), main);
            b.Cylinder(new Vector3(0f, size.y * 0.9f, 0f), new Vector3(size.x * 0.6f, size.y * 0.1f, size.z * 0.6f), dark);

            var smoke = overrideMaterial != null ? overrideMaterial : palette.Get(StagePalette.Smoke);
            var visuals = new Builder(root.transform, false);
            var puffs = new Transform[4];
            for (var i = 0; i < puffs.Length; i++)
            {
                puffs[i] = visuals.Sphere(new Vector3(0f, size.y, 0f), 0.5f, smoke).transform;
                puffs[i].name = $"Puff {i + 1}";
            }

            root.AddComponent<StagePartAnimator>().SetupVent(puffs, size.y);
        }

        /// <summary>Adds primitives under one parent, with or without their colliders.</summary>
        readonly struct Builder
        {
            readonly Transform m_Parent;
            readonly bool m_Colliders;

            public Builder(Transform parent, bool colliders)
            {
                m_Parent = parent;
                m_Colliders = colliders;
            }

            public GameObject Box(Vector3 localPosition, Vector3 size, Material material) =>
                Place(GameObject.CreatePrimitive(PrimitiveType.Cube), localPosition, size, material);

            public GameObject Cylinder(Vector3 localPosition, Vector3 scale, Material material) =>
                Place(GameObject.CreatePrimitive(PrimitiveType.Cylinder), localPosition, scale, material);

            public GameObject Sphere(Vector3 localPosition, float diameter, Material material) =>
                Place(GameObject.CreatePrimitive(PrimitiveType.Sphere), localPosition, Vector3.one * diameter, material);

            GameObject Place(GameObject go, Vector3 localPosition, Vector3 scale, Material material)
            {
                if (!m_Colliders)
                {
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                }

                go.transform.SetParent(m_Parent, false);
                go.transform.localPosition = localPosition;
                go.transform.localScale = scale;
                if (material != null)
                {
                    go.GetComponent<Renderer>().sharedMaterial = material;
                }

                return go;
            }
        }
    }
}
