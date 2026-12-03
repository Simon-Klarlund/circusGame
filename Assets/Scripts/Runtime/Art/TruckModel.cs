using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The truck's art model (#450): the generated Carpatica flatbed from <see cref="TruckMeshes"/> as two meshes under the grey-box body, the
    /// paint (taking the level's colour or a bought paint job) and the trim (chrome, glass, tyres, lamps, logos). Looks only, no colliders; the
    /// grey-box parts keep colliding. Built once per truck from cached meshes and shared materials.
    /// </summary>
    static class TruckModel
    {
        /// <summary>Adds the model under <paramref name="body"/> and returns true; false if there is no material to draw it with.</summary>
        public static bool Build(Transform body, TruckController truck)
        {
            var baseMaterial = FindBaseMaterial(body);
            if (baseMaterial == null)
            {
                return false;
            }

            var root = new GameObject("Truck model").transform;
            root.SetParent(body, false);

            // The paint material is this truck's own copy, because its colour follows the paint job.
            var shared = GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade");
            var paint = new Material(shared) { name = "Truck paint (instance)" };
            GeneratedMeshes.AddVehicle("truck", root, TruckMeshes.Build, paint, shared);
            root.gameObject.AddComponent<TruckPaintSync>().Initialize(truck, paint);

            // The inside of the cab (#452) is its own object next to the model, so the model's bounds do not change.
            TruckCabInterior.Build(body, baseMaterial);
            return true;
        }

        // The driver seat keeps the plain grey-box material (TruckSkin only retextures other parts), like TruckStyleView borrows it.
        static Material FindBaseMaterial(Transform body)
        {
            var seat = body.Find("Driver Seat");
            if (seat != null && seat.TryGetComponent<Renderer>(out var seatRenderer) && seatRenderer.sharedMaterial != null)
            {
                return seatRenderer.sharedMaterial;
            }

            foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial != null)
                {
                    return renderer.sharedMaterial;
                }
            }

            return null;
        }
    }
}
