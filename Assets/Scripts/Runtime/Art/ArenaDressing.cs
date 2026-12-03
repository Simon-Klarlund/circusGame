using System;
using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Swaps the look of the grey-box big top, prep room, judges' table, ticket booth and the back room's stations for the generated
    /// meshes of <see cref="ArenaMeshes"/> (#479). Only the mesh and material of the existing object change: its name, collider, scale and
    /// renderer stay, so the lot setup, the caravan layout and the expansion view keep finding and toggling it. The mesh is built at the
    /// object's real size and divided by its scale; a station that the caravan layout rescales gets a fitting mesh for each size
    /// (<see cref="ArenaMeshFit"/>). Local only, nothing networked.
    /// </summary>
    public static class ArenaDressing
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Rgb k_Wood = new Rgb(0.64f, 0.48f, 0.33f);
        static readonly Rgb k_TableWood = new Rgb(0.58f, 0.42f, 0.28f);
        static readonly Rgb k_RoomWall = new Rgb(0.70f, 0.56f, 0.40f);
        static readonly Rgb k_RoomRoof = new Rgb(0.46f, 0.30f, 0.22f);
        static readonly Rgb k_Soil = new Rgb(0.34f, 0.26f, 0.18f);

        /// <summary>Dresses what exists. Returns how many parts got a generated mesh.</summary>
        public static int Apply()
        {
            var baseMaterial = BrailaLandmarks.FindGreyboxMaterial();
            if (baseMaterial == null)
            {
                return 0;
            }

            var count = 0;
            var arena = GameObject.Find("Show Arena");
            if (arena != null)
            {
                count += Arena(arena.transform, baseMaterial);
            }

            var room = GameObject.Find("Back room (night factory)");
            if (room != null)
            {
                count += BackRoom(room.transform, baseMaterial);
            }

            return count;
        }

        static int Arena(Transform arena, Material baseMaterial)
        {
            var count = 0;
            foreach (var renderer in arena.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponent<TextMesh>() != null || !renderer.TryGetComponent<MeshFilter>(out var filter))
                {
                    continue;
                }

                var name = renderer.name;
                var parent = renderer.transform.parent != null ? renderer.transform.parent.name : "";
                Func<Vector3, MeshData> build = null;
                if (Starts(name, "Tent pole"))
                {
                    build = s => ArenaMeshes.Pole(s.y, s.x * 0.5f);
                }
                else if (Starts(name, "Tent flag"))
                {
                    var c = ColourOf(renderer, new Rgb(0.70f, 0.15f, 0.13f));
                    build = s => ArenaMeshes.Pennant(s.x, s.y, s.z, c);
                }
                else if (Starts(name, "Centre crown"))
                {
                    build = s => ArenaMeshes.Pedestal(s.x, s.y, Rgb.Steel);
                }
                else if (Starts(name, "Curb"))
                {
                    var c = ColourOf(renderer, new Rgb(0.78f, 0.30f, 0.26f));
                    build = s => ArenaMeshes.Curb(s.x, s.y, s.z, c);
                }
                else if (Starts(name, "Bench"))
                {
                    build = s => ArenaMeshes.Bench(s.x, s.y, s.z, k_Wood);
                }
                else if (Starts(name, "Start pedestal"))
                {
                    build = s => ArenaMeshes.Pedestal(s.x, s.y, new Rgb(0.46f, 0.47f, 0.50f));
                }
                else if (Starts(name, "Start button"))
                {
                    var c = ColourOf(renderer, new Rgb(0.85f, 0.15f, 0.15f));
                    build = s => ArenaMeshes.Button(s.x, s.y, c);
                }
                else if (parent == "Judges' table" && (name == "Top" || name == "Front"))
                {
                    build = s => ArenaMeshes.Planked(s.x, s.y, s.z, k_TableWood);
                }
                else if (Starts(name, "Tomato basket"))
                {
                    build = s => ArenaMeshes.Planked(s.x, s.y, s.z, new Rgb(0.75f, 0.60f, 0.35f));
                }
                else if (parent == "Prep room")
                {
                    build = PrepRoomPart(name, renderer);
                }
                else if (Starts(name, "Ticket booth"))
                {
                    var c = ColourOf(renderer, k_Wood);
                    build = s => ArenaMeshes.Planked(s.x, s.y, s.z, c, (uint)name.Length);
                }
                else if (Starts(name, "Performer sign") || Starts(name, "Judge sign"))
                {
                    var c = ColourOf(renderer, k_Wood);
                    if (name.EndsWith(" post", StringComparison.Ordinal))
                    {
                        c = k_Wood;
                    }

                    build = s => ArenaMeshes.Planked(s.x, s.y, s.z, c, (uint)name.Length);
                }

                if (build != null && Reskin(renderer, filter, Key(renderer), build, baseMaterial))
                {
                    count++;
                }
            }

            return count;
        }

        static Func<Vector3, MeshData> PrepRoomPart(string name, MeshRenderer renderer)
        {
            if (Starts(name, "Wall") || Starts(name, "Door lintel"))
            {
                return s => ArenaMeshes.Planked(s.x, s.y, s.z, k_RoomWall, (uint)name.Length);
            }

            if (Starts(name, "Roof"))
            {
                return s => ArenaMeshes.Planked(s.x, s.y, s.z, k_RoomRoof);
            }

            if (Starts(name, "Ladder rack"))
            {
                return s => ArenaMeshes.Rack(s.x, s.y, s.z, k_Wood);
            }

            if (Starts(name, "Cigarette table"))
            {
                return s => ArenaMeshes.Table(s.x, s.y, s.z, k_Wood);
            }

            if (Starts(name, "Cigarette pack"))
            {
                return s => ArenaMeshes.Pack(s.x, s.y, s.z, Rgb.Cream);
            }

            if (Starts(name, "Changing rug"))
            {
                return s => ArenaMeshes.Rug(s.x, s.y, s.z, new Rgb(0.62f, 0.2f, 0.18f));
            }

            if (Starts(name, "Mirror frame"))
            {
                return s => ArenaMeshes.MirrorFrame(s.x, s.y, s.z, k_Wood);
            }

            return null;
        }

        static int BackRoom(Transform room, Material baseMaterial)
        {
            var count = 0;
            foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var filter))
                {
                    continue;
                }

                var name = renderer.name;
                Func<Vector3, MeshData> build = null;
                if (name == "Workbench" || name == "Rolling table" || name == "Blending table" || name == "Cigar bench")
                {
                    build = s => ArenaMeshes.Table(s.x, s.y, s.z, k_Wood);
                }
                else if (name == "Tobacco shelf" || name == "Pack holder")
                {
                    build = s => ArenaMeshes.Shelf(s.x, s.y, s.z, k_Wood);
                }
                else if (name == "Seed tray" || name.StartsWith("Plant box", StringComparison.Ordinal))
                {
                    build = s => ArenaMeshes.Planter(s.x, s.y, s.z, k_Wood);
                }
                else if (name == "Drying rack")
                {
                    build = s => ArenaMeshes.DryingFrame(s.x, s.y, s.z, k_Wood);
                }
                else if (name == "Rolling machine")
                {
                    build = s => ArenaMeshes.Machine(s.x, s.y, s.z, new Rgb(0.46f, 0.47f, 0.50f));
                }
                else if (name == "Secret room hatch")
                {
                    build = s => ArenaMeshes.Hatch(s.x, s.y, s.z, k_Wood);
                }

                var key = Key(renderer);
                if (build == null || !Reskin(renderer, filter, key, build, baseMaterial))
                {
                    continue;
                }

                count++;

                // The caravan layout rescales these (a long table becomes a narrow counter), so the mesh follows the size.
                var fit = renderer.gameObject.AddComponent<ArenaMeshFit>();
                fit.Initialize(filter, key, build);
            }

            return count;
        }

        // Parts that differ only by a number or a colour-free name share meshes: "Bench 0-3" and "Bench 0-4" are one mesh.
        static string Key(Renderer renderer)
        {
            var name = renderer.name;
            var chars = new System.Text.StringBuilder(name.Length);
            foreach (var c in name)
            {
                if (!char.IsDigit(c))
                {
                    chars.Append(c);
                }
            }

            var material = renderer.sharedMaterial;
            var colour = material == null ? Color.white : material.HasProperty(k_BaseColorId) ? material.GetColor(k_BaseColorId) : material.color;
            return chars + ColorUtility.ToHtmlStringRGB(colour);
        }

        static bool Starts(string name, string prefix) => name.StartsWith(prefix, StringComparison.Ordinal);

        static Rgb ColourOf(Renderer renderer, Rgb fallback)
        {
            var material = renderer.sharedMaterial;
            if (material == null)
            {
                return fallback;
            }

            var colour = material.HasProperty(k_BaseColorId) ? material.GetColor(k_BaseColorId) : material.color;
            return new Rgb(Mathf.Clamp01(colour.r), Mathf.Clamp01(colour.g), Mathf.Clamp01(colour.b));
        }

        /// <summary>The size a primitive's mesh has at its current scale (cube 1 m, cylinder 1 x 2 x 1 m before scaling).</summary>
        static Vector3 SizeOf(Transform transform, MeshFilter filter) => Vector3.Scale(filter.sharedMesh.bounds.size, transform.lossyScale);

        /// <summary>The cached mesh for <paramref name="size"/>: built in metres, divided by <paramref name="scale"/> so scaling the object restores the size.</summary>
        internal static Mesh MeshFor(string key, Vector3 size, Vector3 scale, Func<Vector3, MeshData> build)
        {
            var id = $"arena {key} {size.x:0.00}x{size.y:0.00}x{size.z:0.00}";
            return GeneratedMeshes.Get(id, () => build(size).Scale(1f / scale.x, 1f / scale.y, 1f / scale.z));
        }

        internal static bool Reskin(MeshRenderer renderer, MeshFilter filter, string key, Func<Vector3, MeshData> build, Material baseMaterial)
        {
            var transform = renderer.transform;
            var scale = transform.lossyScale;
            if (filter.sharedMesh == null || Mathf.Abs(scale.x) < 0.001f || Mathf.Abs(scale.y) < 0.001f || Mathf.Abs(scale.z) < 0.001f)
            {
                return false;
            }

            var size = SizeOf(transform, filter);
            filter.sharedMesh = MeshFor(key, size, scale, build);
            renderer.sharedMaterial = GeneratedMeshes.Shaded(baseMaterial, Color.white, "Arena vertex shade");
            return true;
        }
    }
}
