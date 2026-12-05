using System;
using System.Collections;
using System.IO;
using CircusGame.Art;
using CircusGame.Character;
using CircusGame.DayNight;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// The <c>-phototour</c> launch switch, for playtest screenshots: once the town is built it renders the local player's camera at every
    /// <see cref="PhotoTourSpots"/> place, in eight directions at eye height and once from above, into JPGs in a <c>PhotoTour</c> folder next
    /// to the build's data folder, then quits. It renders to a texture, so no HUD shows, and the player never moves.
    /// Run it with <c>-host -skipintro -phototour</c>; <c>-phototime 0.4</c> sets the time of day first (0 dawn, 1 dusk, default 0.4).
    /// </summary>
    sealed class PhotoTour : MonoBehaviour
    {
        const int k_Width = 1600;
        const int k_Height = 900;
        const float k_EyeHeight = 1.7f;
        const float k_HighUp = 22f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, "-phototour", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "-roadtour", StringComparison.OrdinalIgnoreCase)))
            {
                DontDestroyOnLoad(new GameObject("Photo tour").AddComponent<PhotoTour>().gameObject);
            }
        }

        IEnumerator Start()
        {
            while (ArtDressing.Building || FirstPersonPlayer.Local == null || FirstPersonPlayer.Local.ViewCamera == null)
            {
                yield return null;
            }

            yield return new WaitForSeconds(4f); // the magenta guard's second pass runs 3 s after the build

            var time = Array.IndexOf(Environment.GetCommandLineArgs(), "-phototime");
            var progress = time >= 0 && time + 1 < Environment.GetCommandLineArgs().Length
                && double.TryParse(Environment.GetCommandLineArgs()[time + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 0.4;
            DayNightCycle.Current?.JumpToDayOne(progress);
            var hands = FindAnyObjectByType<FirstPersonHands>();
            if (hands != null)
            {
                hands.Hidden = true;
            }

            yield return new WaitForSeconds(1f); // the sky, fog and hands follow over a few frames

            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PhotoTour"));
            Directory.CreateDirectory(folder);
            Debug.Log($"Photo tour: writing to {folder}");
            // The light the shots were taken in, to tell a dark ambient from a dark material when reading them.
            var probe = RenderSettings.ambientProbe;
            var sun = RenderSettings.sun;
            Debug.Log($"Photo tour light: ambient {RenderSettings.ambientMode} x{RenderSettings.ambientIntensity:0.00}, probe L0 " +
                $"({probe[0, 0]:0.00}, {probe[1, 0]:0.00}, {probe[2, 0]:0.00}), skybox {(RenderSettings.skybox != null ? RenderSettings.skybox.name : "none")}, " +
                $"sun {(sun != null ? $"{sun.intensity:0.00} {sun.transform.eulerAngles}" : "none")}, vertex shade {(Character.CharacterRig.VertexShadeShader != null)}");

            var camera = FirstPersonPlayer.Local.ViewCamera;
            var target = new RenderTexture(k_Width, k_Height, 24);
            var pixels = new Texture2D(k_Width, k_Height, TextureFormat.RGB24, false);
            // -roadtour: every crossing, street end and a point every 60 m, to check the roads for overlaps.
            var spots = Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, "-roadtour", StringComparison.OrdinalIgnoreCase))
                ? PhotoTourSpots.Roads()
                : PhotoTourSpots.All();
            for (var i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                var ground = Physics.Raycast(new Vector3(spot.X, 200f, spot.Z), Vector3.down, out var hit, 400f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.point.y < 4f ? hit.point.y : 0f; // a roof or bridge over the spot: stand on the ground
                var prefix = $"{i + 1:00}-{Safe(spot.Name)}";
                for (var yaw = 0; yaw < 360; yaw += 45)
                {
                    Shoot(camera, target, pixels, new Vector3(spot.X, ground + k_EyeHeight, spot.Z), Quaternion.Euler(0f, yaw, 0f), Path.Combine(folder, $"{prefix}-yaw{yaw:000}.jpg"));
                    yield return null;
                }

                Shoot(camera, target, pixels, new Vector3(spot.X, ground + k_HighUp, spot.Z - 18f), Quaternion.Euler(40f, 0f, 0f), Path.Combine(folder, $"{prefix}-above.jpg"));
                yield return null;
            }

            camera.targetTexture = null;
            Destroy(target);
            Debug.Log($"Photo tour: {spots.Count} places done");
            Application.Quit();
        }

        // Renders the camera from a pose for one frame and puts it back where it was.
        static void Shoot(Camera camera, RenderTexture target, Texture2D pixels, Vector3 position, Quaternion rotation, string path)
        {
            var view = camera.transform;
            var oldPosition = view.position;
            var oldRotation = view.rotation;
            view.SetPositionAndRotation(position, rotation);
            camera.targetTexture = target;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, k_Width, k_Height), 0, 0);
            pixels.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            view.SetPositionAndRotation(oldPosition, oldRotation);
            File.WriteAllBytes(path, pixels.EncodeToJPG(85));
        }

        static string Safe(string name)
        {
            var chars = name.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = char.IsLetterOrDigit(chars[i]) ? char.ToLowerInvariant(chars[i]) : '-';
            }

            return new string(chars);
        }
    }
}
