using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The inside of the big top (GFX-25, from Peter's inspo board: a stage portal with curtains and star banners).
    /// A red velvet portal with a gold-trimmed header and a star stands behind the ring on the east side, and star
    /// banners hang from four of the poles. Children of "Show Arena" named "Tent portal" and "Tent banner", so the lot
    /// setup shows them with the tent. Looks only: no colliders, no shadows, nothing networked, and the portal stands
    /// outside the benches and the judge's table so it never blocks a view of the ring.
    /// </summary>
    public static class BigTopInterior
    {
        const float k_PortalDegrees = 20f;
        const float k_PortalRadius = 11.2f;
        const float k_PoleRadius = 13.6f;

        static readonly Color k_Velvet = new Color(0.52f, 0.07f, 0.08f);
        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Dark = new Color(0.12f, 0.08f, 0.07f);

        /// <summary>Builds the portal and the banners. Returns false if the arena or its materials are missing.</summary>
        public static bool Build(ArtLibrary art)
        {
            var arena = GameObject.Find("Show Arena");
            var template = arena != null ? arena.GetComponentInChildren<MeshRenderer>() : null;
            if (template == null || template.sharedMaterial == null)
            {
                return false;
            }

            BuildPortal(arena.transform, template.sharedMaterial);
            BuildBanners(arena.transform, template.sharedMaterial);
            return true;
        }

        static void BuildPortal(Transform arena, Material template)
        {
            var angle = k_PortalDegrees * Mathf.Deg2Rad;
            var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var root = new GameObject("Tent portal").transform;
            root.SetParent(arena, false);
            root.position = ShowArena.RingCenter + outward * k_PortalRadius;

            // Local +z faces the ring.
            root.rotation = Quaternion.LookRotation(-outward);

            // The dark doorway, a velvet curtain either side tied back, and a header with a scalloped edge.
            Piece(PrimitiveType.Cube, "Portal doorway", root, template, new Vector3(0f, 1.6f, 0.05f), new Vector3(2.4f, 3.2f, 0.1f), k_Dark);
            for (var side = -1; side <= 1; side += 2)
            {
                var curtain = BigTopEntrance.Polygon("Portal curtain", root, template, k_Velvet, new[]
                {
                    new[] { new Vector2(side * 2.2f, 3.4f), new Vector2(side * 0.7f, 3.4f), new Vector2(side * 1.45f, 1.5f), new Vector2(side * 2.2f, 1.5f) },
                    new[] { new Vector2(side * 2.2f, 1.5f), new Vector2(side * 1.45f, 1.5f), new Vector2(side * 1.2f, 0f), new Vector2(side * 2.2f, 0f) },
                });
                curtain.transform.localPosition = new Vector3(0f, 0f, 0.12f);
                Piece(PrimitiveType.Cube, "Portal tie", root, template, new Vector3(side * 1.9f, 1.5f, 0.15f), new Vector3(0.45f, 0.1f, 0.12f), k_Gold);
                Piece(PrimitiveType.Cube, "Portal post", root, template, new Vector3(side * 2.35f, 1.8f, 0.1f), new Vector3(0.22f, 3.6f, 0.22f), k_Red);
            }

            Piece(PrimitiveType.Cube, "Portal header", root, template, new Vector3(0f, 3.75f, 0.1f), new Vector3(5.2f, 0.7f, 0.2f), k_Red);
            for (var i = 0; i < 7; i++)
            {
                Piece(PrimitiveType.Sphere, "Portal scallop", root, template, new Vector3(-2.4f + i * 0.8f, 3.38f, 0.2f), new Vector3(0.8f, 0.34f, 0.16f), k_Gold);
            }

            var star = BigTopEntrance.Star("Portal star", root, template, k_Gold, 0.55f, 0.23f);
            star.transform.localPosition = new Vector3(0f, 3.75f, 0.22f);
        }

        static GameObject Piece(PrimitiveType type, string name, Transform parent, Material template, Vector3 position, Vector3 scale, Color colour)
        {
            var part = BigTopEntrance.Part(type, name, parent, position, scale, template);
            BigTopEntrance.Tint(part, colour);
            return part;
        }

        static void BuildBanners(Transform arena, Material template)
        {
            // Four poles round the north and east of the ring, where the audience looks.
            foreach (var degrees in new[] { 60f, 100f, 140f, 340f })
            {
                var angle = degrees * Mathf.Deg2Rad;
                var inward = new Vector3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
                var root = new GameObject("Tent banner").transform;
                root.SetParent(arena, false);
                root.position = ShowArena.RingCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_PoleRadius + Vector3.up * 8.4f;
                root.rotation = Quaternion.LookRotation(inward);

                var cloth = BigTopEntrance.Polygon("Banner cloth", root, template, k_Red, new[]
                {
                    new[] { new Vector2(-0.4f, 0f), new Vector2(0.4f, 0f), new Vector2(0.4f, -2.0f), new Vector2(-0.4f, -2.0f) },
                    new[] { new Vector2(-0.4f, -2.0f), new Vector2(0.4f, -2.0f), new Vector2(0f, -2.5f), new Vector2(0f, -2.5f) },
                });
                cloth.transform.localPosition = new Vector3(0f, 0f, 0.1f);
                var star = BigTopEntrance.Star("Banner star", root, template, k_Gold, 0.26f, 0.11f);
                star.transform.localPosition = new Vector3(0f, -0.95f, 0.08f);
                Piece(PrimitiveType.Cube, "Banner rod", root, template, new Vector3(0f, 0.03f, 0.1f), new Vector3(0.9f, 0.06f, 0.06f), k_Gold);
            }
        }
    }
}
