using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Dresses the inside of the truck cab (#452) on top of the driver's view from #422: the quilted bench, the worn painted dashboard with its
    /// speedometer, dials, knobs, radio and glovebox, door panels, a thin two-spoke wheel, pedals, the mirror, visor and dome light, and the
    /// dangling charm, pouch and wires, all from <see cref="CabInteriorMeshes"/> (cached meshes, one shared vertex-shade material). The grey-box
    /// seats, wheel, gauge hood, pedals, gear stick and mirror stay as the fallback and are only hidden once this is in place, so the seat points,
    /// the wheel's pivot that the hands turn, the door panes and the roof, pillars and windscreen frame stay as they were. Looks only: no
    /// colliders, and it never leaves the cab, so the art model's bounds do not change. Far away the whole interior is culled.
    /// </summary>
    static class TruckCabInterior
    {
        const float k_CullDistance = 40f;

        // The grey-box parts this replaces: hidden, not deleted (the seat's material is still borrowed by the other truck views).
        static readonly HashSet<string> s_Replaced = new HashSet<string>
        {
            "Driver Seat", "Driver Seat Back", "Passenger Seat", "Passenger Seat Back", "Dashboard",
            "Rim", "Hub", "Spoke", "Steering Column", "Gauge Hood", "Gauge", "Pedal", "Gear Stick", "Gear Knob", "Mirror",
        };

        /// <summary>Adds the interior under <paramref name="body"/> (the truck's "Body"), drawn with a material made from <paramref name="baseMaterial"/>.</summary>
        public static void Build(Transform body, Material baseMaterial)
        {
            if (body == null || baseMaterial == null || body.Find("Interior") != null)
            {
                return;
            }

            var shaded = GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade");
            var root = new GameObject("Interior").transform;
            root.SetParent(body, false);

            var renderers = new List<Renderer>
            {
                GeneratedMeshes.Part("Interior mesh", root, GeneratedMeshes.Get("cab:interior", CabInteriorMeshes.Build), shaded).GetComponent<Renderer>(),
            };

            // The wheel turns with the driver's steering, so it hangs on the existing pivot and the hands keep gripping the same rim.
            var wheel = body.Find("Steering Wheel");
            if (wheel != null)
            {
                GeneratedMeshes.Part("Wheel mesh", wheel, GeneratedMeshes.Get("cab:wheel", CabInteriorMeshes.Wheel), shaded);
            }

            var speedo = Needle(root, renderers, shaded, "Speedometer needle", "cab:needle-speedo", CabInteriorMeshes.SpeedoHub, CabInteriorMeshes.SpeedoFrame,
                () => CabInteriorMeshes.Needle(CabInteriorMeshes.SpeedoNeedleLength, 0.012f, new Rgb(0.95f, 0.92f, 0.82f)));
            var fuel = Needle(root, renderers, shaded, "Fuel needle", "cab:needle-small", CabInteriorMeshes.FuelHub, CabInteriorMeshes.DashFront,
                () => CabInteriorMeshes.Needle(CabInteriorMeshes.SmallNeedleLength, 0.006f, Rgb.Red));
            var temperature = Needle(root, renderers, shaded, "Temperature needle", "cab:needle-small", CabInteriorMeshes.TemperatureHub, CabInteriorMeshes.DashFront,
                () => CabInteriorMeshes.Needle(CabInteriorMeshes.SmallNeedleLength, 0.006f, Rgb.Red));

            var charm = GeneratedMeshes.Part("Charm", root, GeneratedMeshes.Get("cab:charm", CabInteriorMeshes.Charm), shaded, false);
            charm.transform.localPosition = ToVector(CabInteriorMeshes.CharmAttach);
            renderers.Add(charm.GetComponent<Renderer>());

            DistanceCull.Apply(root.gameObject, renderers.ToArray(), k_CullDistance);
            root.gameObject.AddComponent<TruckCabGauges>().Initialize(speedo, fuel, temperature, charm.transform);

            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (s_Replaced.Contains(renderer.name) && !renderer.transform.IsChildOf(root))
                {
                    renderer.enabled = false;
                }
            }
        }

        static Transform Needle(Transform root, List<Renderer> renderers, Material material, string name, string key, Pt hub, WallFrame frame, System.Func<MeshData> build)
        {
            var needle = GeneratedMeshes.Part(name, root, GeneratedMeshes.Get(key, build), material, false);
            needle.transform.localPosition = ToVector(hub);

            // The needle's own z is the dial's out and its y is the dial's up; a positive turn about z then goes clockwise for the person looking at it.
            needle.transform.localRotation = Quaternion.LookRotation(ToVector(frame.Out), ToVector(frame.Up));
            renderers.Add(needle.GetComponent<Renderer>());
            return needle.transform;
        }

        static Vector3 ToVector(Pt p) => new Vector3(p.X, p.Y, p.Z);
    }
}
