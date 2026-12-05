using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Textures the grey-box yard (<c>GreyboxLevel</c>) and the show arena (<c>ShowArena</c>) after they are built:
    /// dry Braila mud on the ground, a rusty corrugated-iron fence, plank crates, a sawdust ring, painted wooden kerbs,
    /// rusty tent poles and plank benches. It finds parts by the names those builders give them, so it needs no
    /// changes in their code, and it only swaps materials: colliders and gameplay positions are untouched.
    /// </summary>
    public static class YardDressing
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Color k_Fence = new Color(0.85f, 0.78f, 0.70f);
        static readonly Color k_Sawdust = new Color(1f, 0.90f, 0.72f);
        static readonly Color k_Wood = new Color(0.95f, 0.85f, 0.72f);
        static readonly Color k_Room = new Color(0.85f, 0.72f, 0.60f);

        // One mud texture, three grounds (#479): packed earth on the lot, dry grass between the old town's streets, green meadow outside.
        static readonly Color k_PackedEarth = new Color(0.95f, 0.80f, 0.62f);
        static readonly Color k_TownGrass = new Color(0.78f, 0.80f, 0.52f);
        static readonly Color k_Meadow = new Color(0.58f, 0.74f, 0.42f);

        /// <summary>Dresses whatever of the yard and arena exists. Returns how many parts got a texture.</summary>
        public static int Apply(ArtLibrary art, CityPalette palette)
        {
            if (art == null)
            {
                return 0;
            }

            var count = 0;
            var yard = Root("Greybox");
            if (yard != null)
            {
                count += SurfaceSkin.ApplyByName(yard, "Ground", art.DryMud, k_TownGrass * palette.Dust, 5f);
                foreach (var side in new[] { "Ground west", "Ground south", "Ground north" })
                {
                    count += SurfaceSkin.ApplyByName(yard, side, art.DryMud, k_Meadow * palette.Dust, 7f);
                }

                count += LotEarth(yard, art, palette);
                count += SurfaceSkin.ApplyByName(yard, "Street cobble", art.Cobblestone, new Color(0.9f, 0.88f, 0.84f), 2f, 0.2f);
                count += SurfaceSkin.ApplyByName(yard, "Street dirt", art.DryMud, palette.Dust, 4f);
                // No asphalt texture in the library: the worn plaster tinted dark reads as old tarmac (flat grey looked unfinished, photo tour 7).
                count += SurfaceSkin.ApplyByName(yard, "Street asphalt", art.Plaster, new Color(0.55f, 0.55f, 0.57f), CircusGame.World.BrailaTown.AsphaltMetresPerTile, 0.2f);
                count += SurfaceSkin.ApplyByName(yard, "Wall", art.CorrugatedIron, k_Fence, 2.5f, 0.3f);
                count += SurfaceSkin.ApplyByName(yard, "Crate", art.WeatheredPlanks, k_Wood, 1f);
                // The boulevard's painted pavement (BrailaExpansionLevel) keeps each strip's colour but gets the cobbles under it, so it reads as
                // coloured pavers and not as flat candy stripes (photo tour 22, ring 2).
                count += KeepColour(yard, "Paving ", art.Cobblestone, 1.5f);
            }

            var arena = Root("Show Arena");
            if (arena != null)
            {
                count += SurfaceSkin.ApplyByName(arena, "Ring floor", art.Sawdust, k_Sawdust, 2.5f);
                count += KeepColour(arena, "Curb", art.Planks, 0.8f);
                count += SurfaceSkin.ApplyByName(arena, "Tent pole", art.RustyPaint, k_Wood, 1.5f, 0.25f);
                count += KeepColour(arena, "Tent flag", art.Hessian, 0.6f);
                count += SurfaceSkin.ApplyByName(arena, "Bench", art.WeatheredPlanks, k_Wood, 1.2f);
                count += SurfaceSkin.ApplyByName(arena, "Start pedestal", art.RustyMetal, Color.white, 1f, 0.3f);

                var table = arena.Find("Judges' table");
                if (table != null)
                {
                    count += SurfaceSkin.ApplyByName(table, "Top", art.Planks, k_Wood, 1.5f);
                    count += SurfaceSkin.ApplyByName(table, "Front", art.Planks, k_Wood, 1.5f);
                    count += SurfaceSkin.ApplyByName(table, "Tomato basket", art.Hessian, k_Wood, 0.5f);
                }

                var room = arena.Find("Prep room");
                if (room != null)
                {
                    count += SurfaceSkin.ApplyByName(room, "Wall", art.Planks, k_Room, 1.5f);
                    count += SurfaceSkin.ApplyByName(room, "Door lintel", art.Planks, k_Room, 1.5f);
                    count += SurfaceSkin.ApplyByName(room, "Roof", art.CorrugatedIron, k_Fence, 2.5f, 0.3f);
                    count += SurfaceSkin.ApplyByName(room, "Ladder rack", art.WeatheredPlanks, k_Wood, 1f);
                    count += SurfaceSkin.ApplyByName(room, "Cigarette table", art.WeatheredPlanks, k_Wood, 1f);
                }

                foreach (var part in new[] { "Performer sign post", "Judge sign post" })
                {
                    count += SurfaceSkin.ApplyByName(arena, part, art.WeatheredPlanks, k_Wood, 1f);
                }
            }

            return count;
        }

        /// <summary>
        /// A thin slab of packed earth over the lot (the fenced 60 x 60 m yard). It has no collider and sits 8 mm above the ground, under
        /// the ring floor, the parking field and the street strips, so nothing else moves.
        /// </summary>
        static int LotEarth(Transform yard, ArtLibrary art, CityPalette palette)
        {
            if (art.DryMud == null || yard.Find("Lot earth") != null)
            {
                return 0;
            }

            var ground = yard.Find("Ground");
            var template = ground != null ? ground.GetComponent<MeshRenderer>() : null;
            if (template == null)
            {
                return 0;
            }

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "Lot earth";
            Object.Destroy(slab.GetComponent<Collider>());
            slab.transform.SetParent(yard, false);
            const float size = World.GreyboxLevel.YardHalf * 2f;
            slab.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            slab.transform.localScale = new Vector3(size, 0.008f, size);
            var renderer = slab.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = template.sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SurfaceSkin.Apply(renderer, art.DryMud, k_PackedEarth * palette.Dust, 3.5f, 0.1f);
            return 1;
        }

        static Transform Root(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        /// <summary>Textures parts but keeps each one's grey-box colour as the tint (the red and cream kerbs, the flags).</summary>
        static int KeepColour(Transform root, string prefix, Texture2D texture, float metresPerTile)
        {
            if (texture == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.name.StartsWith(prefix, System.StringComparison.Ordinal) || renderer.sharedMaterial == null)
                {
                    continue;
                }

                var material = renderer.sharedMaterial;
                var colour = material.HasProperty(k_BaseColorId) ? material.GetColor(k_BaseColorId) : material.color;
                var tint = colour * 1.15f;
                tint.a = 1f;
                SurfaceSkin.Apply(renderer, texture, tint, metresPerTile);
                count++;
            }

            return count;
        }
    }
}
