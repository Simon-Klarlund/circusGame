using System;
using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Gives a grey-box station a generated model (#450): the station's cube keeps its collider and marker (that is what players aim at and
    /// what the caravan layout moves), but stops drawing, and a mesh in real metres takes its place as a child, so it moves and hides with it.
    /// </summary>
    static class StationModels
    {
        /// <summary>Hides the cube of <paramref name="station"/> and draws the mesh from <paramref name="build"/> (cached under <paramref name="key"/>) on it.</summary>
        public static void Dress(Transform station, string key, Func<MeshData> build, Material baseMaterial)
        {
            if (station == null || baseMaterial == null)
            {
                return;
            }

            if (station.TryGetComponent<MeshRenderer>(out var cube))
            {
                cube.enabled = false;
            }

            var part = GeneratedMeshes.Part("Model", station, GeneratedMeshes.Get("station " + key, build),
                GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade"));

            // The cube is scaled to the station's footprint; undo that so the mesh keeps its own metres.
            var scale = station.localScale;
            part.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        }

        public static Rgb ToRgb(Color colour) => new Rgb(colour.r, colour.g, colour.b);
    }
}
