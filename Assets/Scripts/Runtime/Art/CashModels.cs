using UnityEngine;
using UnityEngine.Rendering;
using CircusGame.Show;

namespace CircusGame.Art
{
    /// <summary>
    /// Low-poly money (GFX-24): a banknote bundle with a paper band, loose notes, a coin stack and a cash tin. Pure
    /// decoration for tills, stalls and booths, and the models a future cash item can reuse. Notes are tinted per
    /// denomination so they read as lei at a glance. No colliders and no shadows.
    /// </summary>
    public static class CashModels
    {
        static readonly Color k_Band = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Brass = new Color(0.85f, 0.65f, 0.25f);
        static readonly Color k_Silver = new Color(0.72f, 0.72f, 0.74f);
        static readonly Color k_Tin = new Color(0.55f, 0.18f, 0.14f);

        /// <summary>The colour of a banknote by lei value (10 yellow-brown, 50 green, 100 blue, 200 orange).</summary>
        public static Color NoteColour(int value) =>
            value >= 200 ? new Color(0.88f, 0.55f, 0.25f)
            : value >= 100 ? new Color(0.45f, 0.62f, 0.78f)
            : value >= 50 ? new Color(0.50f, 0.72f, 0.45f)
            : new Color(0.78f, 0.68f, 0.40f);

        /// <summary>A thick bundle of notes held by a band, about 16 x 7 cm.</summary>
        public static void BuildBundle(Transform parent, Material material, int value)
        {
            Part(PrimitiveType.Cube, "Notes", parent, material, Vector3.zero, new Vector3(0.16f, 0.05f, 0.07f), 0f, NoteColour(value));
            Part(PrimitiveType.Cube, "Notes edge", parent, material, new Vector3(0f, 0.0265f, 0f), new Vector3(0.158f, 0.003f, 0.068f), 0f, NoteColour(value) * 1.15f);
            Part(PrimitiveType.Cube, "Band", parent, material, Vector3.zero, new Vector3(0.03f, 0.054f, 0.074f), 0f, k_Band);
        }

        /// <summary>A few notes lying around: fanned out, slightly turned.</summary>
        public static void BuildLooseNotes(Transform parent, Material material, int count)
        {
            for (var i = 0; i < count; i++)
            {
                Part(PrimitiveType.Cube, "Note", parent, material, new Vector3(i * 0.012f, i * 0.0015f, i * 0.02f), new Vector3(0.14f, 0.0015f, 0.065f), i * 17f - 12f,
                    NoteColour(i % 2 == 0 ? 50 : 10));
            }
        }

        /// <summary>A stack of coins: brass and silver discs.</summary>
        public static void BuildCoinStack(Transform parent, Material material, int coins)
        {
            for (var i = 0; i < coins; i++)
            {
                Part(PrimitiveType.Cylinder, "Coin", parent, material, new Vector3(0f, i * 0.004f, 0f), new Vector3(0.026f, 0.002f, 0.026f), 0f, i % 3 == 0 ? k_Silver : k_Brass);
            }
        }

        /// <summary>A red tin box with its lid open, notes sticking out and coins beside it.</summary>
        public static void BuildCashTin(Transform parent, Material material)
        {
            Part(PrimitiveType.Cube, "Tin", parent, material, new Vector3(0f, 0.04f, 0f), new Vector3(0.32f, 0.08f, 0.22f), 0f, k_Tin);
            Part(PrimitiveType.Cube, "Tin lid", parent, material, new Vector3(0f, 0.15f, 0.12f), new Vector3(0.32f, 0.01f, 0.2f), -70f, k_Tin * 0.9f, true);
            var notes = new GameObject("Tin notes").transform;
            notes.SetParent(parent, false);
            notes.localPosition = new Vector3(-0.04f, 0.085f, -0.02f);
            BuildLooseNotes(notes, material, 4);
            var coins = new GameObject("Tin coins").transform;
            coins.SetParent(parent, false);
            coins.localPosition = new Vector3(0.11f, 0.085f, 0.03f);
            BuildCoinStack(coins, material, 6);
        }

        static void Part(PrimitiveType type, string name, Transform parent, Material baseMaterial, Vector3 position, Vector3 scale, float yaw, Color colour, bool tiltX = false)
        {
            var part = GreyboxShapes.Part(type, name, parent, position, scale, GreyboxShapes.Tinted(baseMaterial, colour, "Cash " + ColorUtility.ToHtmlStringRGB(colour)));
            part.transform.localRotation = tiltX ? Quaternion.Euler(yaw, 0f, 0f) : Quaternion.Euler(0f, yaw, 0f);
            var renderer = part.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
