using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Builds the three drop-off points (#32, #49) as grey-box customers: a capsule with a hat beside a small sign
    /// post. Until the Braila town blockout (#48) exists they stand in the yard's corners, far enough from the back
    /// room that driving the truck there is worth it. Every machine builds them locally; sales go through the host.
    /// </summary>
    public static class DropOffLevel
    {
        static readonly Color k_Coat = new Color(0.30f, 0.30f, 0.36f);
        static readonly Color k_Hat = new Color(0.16f, 0.14f, 0.12f);
        static readonly Color k_Post = new Color(0.55f, 0.42f, 0.28f);
        static readonly Color k_Lamp = new Color(1f, 0.72f, 0.45f);

        /// <summary>Where each customer stands, in the order of <see cref="CustomerDefinition.All"/>.</summary>
        static readonly Vector3[] k_Spots =
        {
            new Vector3(-26.5f, 0f, -26.5f), // behind the bakery
            new Vector3(26.5f, 0f, -26.5f), // by the church
            new Vector3(26.5f, 0f, 6f), // under the bridge
        };

        /// <summary>Where each customer stands, in the order of <see cref="CustomerDefinition.All"/>, for the phone map (#85).</summary>
        public static IReadOnlyList<Vector3> Spots => k_Spots;

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Drop-off points");
            var materials = new Dictionary<Color, Material>();
            Material Get(Color color) => BackRoomLevel.GetMaterial(baseMaterial, materials, color);

            for (var i = 0; i < CustomerDefinition.All.Count && i < k_Spots.Length; i++)
            {
                var customer = CustomerDefinition.All[i];
                var spot = new GameObject(customer.Name);
                spot.transform.SetParent(root.transform, false);
                spot.transform.localPosition = k_Spots[i];

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Customer";
                body.transform.SetParent(spot.transform, false);
                body.transform.localPosition = new Vector3(0f, 1f, 0f);
                var coat = Get(k_Coat);
                if (coat != null)
                {
                    body.GetComponent<Renderer>().sharedMaterial = coat;
                }

                body.AddComponent<FactoryTargetMarker>().Initialize(customer.Target);

                BackRoomLevel.Box(spot, "Hat", new Vector3(0f, 2.05f, 0f), new Vector3(0.6f, 0.18f, 0.6f), Get(k_Hat));
                BackRoomLevel.Box(spot, "Sign post", new Vector3(1.2f, 1f, 0f), new Vector3(0.15f, 2f, 0.15f), Get(k_Post));

                // A small warm light so the customer can be found at night.
                var lamp = new GameObject("Lamp");
                lamp.transform.SetParent(spot.transform, false);
                lamp.transform.localPosition = new Vector3(1.2f, 2.2f, 0f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = k_Lamp;
                light.range = 6f;
                light.intensity = 1.5f;
            }

            return root;
        }
    }
}
