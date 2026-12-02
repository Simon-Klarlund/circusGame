using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CircusGame.Character
{
    // Face paint, costume, extra hair and beard, hats and accessories. Split out of CharacterRig.cs with no change in behaviour.
    sealed partial class CharacterRig
    {
        /// <summary>Places the face paint for the look's design. Grey-box: flat cubes and spheres a little in front of the face.</summary>
        void ApplyFacePaint(CharacterLook look, float head, float eye, float eyeX, float eyeY)
        {
            SetColor(m_PaintAccent, look.PaintColor);
            var paint = look.Paint;

            m_PaintMask.gameObject.SetActive(paint == FacePaint.ClownWhite || paint == FacePaint.PierrotTear || paint == FacePaint.Skull);
            m_PaintMask.localPosition = new Vector3(0f, -0.005f, 0.118f);
            m_PaintMask.localScale = new Vector3(0.18f * head, 0.24f, 0.03f);

            m_PaintTear.gameObject.SetActive(paint == FacePaint.PierrotTear);
            m_PaintTear.localPosition = new Vector3(-eyeX, eyeY - 0.03f * eye - 0.03f, 0.137f);
            m_PaintTear.localScale = new Vector3(0.014f, 0.034f, 0.012f);

            for (var i = 0; i < k_MaxPaintParts; i++)
            {
                m_PaintParts[i].gameObject.SetActive(false);
                m_PaintParts[i].localRotation = Quaternion.identity;
            }

            switch (paint)
            {
                case FacePaint.TigerStripes:
                    // Three slanted stripes on each cheek.
                    for (var i = 0; i < 6; i++)
                    {
                        var side = i < 3 ? -1f : 1f;
                        var row = i % 3;
                        PaintPart(i, new Vector3(side * 0.088f * head, 0.012f - 0.026f * row, 0.118f),
                            new Vector3(0.04f, 0.008f, 0.012f), side * (row - 1) * 14f);
                    }

                    break;
                case FacePaint.DrawnMoustache:
                    // A handlebar: two bars either side of the lip and a curled tip on each.
                    PaintPart(0, new Vector3(-0.03f, -0.044f, 0.146f), new Vector3(0.045f, 0.01f, 0.01f), 12f);
                    PaintPart(1, new Vector3(0.03f, -0.044f, 0.146f), new Vector3(0.045f, 0.01f, 0.01f), -12f);
                    PaintPart(2, new Vector3(-0.06f, -0.036f, 0.142f), new Vector3(0.026f, 0.008f, 0.01f), -55f);
                    PaintPart(3, new Vector3(0.06f, -0.036f, 0.142f), new Vector3(0.026f, 0.008f, 0.01f), 55f);
                    break;
                case FacePaint.StarAroundEye:
                    // Five spikes round the right eye.
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = (90f + 72f * i) * Mathf.Deg2Rad;
                        var radius = 0.048f * eye;
                        PaintPart(i, new Vector3(eyeX + Mathf.Cos(angle) * radius, eyeY + Mathf.Sin(angle) * radius, 0.135f),
                            new Vector3(0.04f, 0.011f, 0.01f), angle * Mathf.Rad2Deg);
                    }

                    break;
                case FacePaint.Harlequin:
                    // A diamond above and below each eye; the eyeball pokes through between them.
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i < 2 ? -1f : 1f) * eyeX;
                        var y = eyeY + (i % 2 == 0 ? 0.048f : -0.048f) * eye;
                        PaintPart(i, new Vector3(x, y, 0.13f), new Vector3(0.042f * eye, 0.042f * eye, 0.008f), 45f);
                    }

                    break;
                case FacePaint.Skull:
                    // White mask (above), dark diamond sockets round the eyes and stitched teeth over the mouth.
                    PaintPart(0, new Vector3(-eyeX, eyeY, 0.128f), new Vector3(0.068f * eye, 0.068f * eye, 0.008f), 45f);
                    PaintPart(1, new Vector3(eyeX, eyeY, 0.128f), new Vector3(0.068f * eye, 0.068f * eye, 0.008f), 45f);
                    for (var i = 0; i < 4; i++)
                    {
                        PaintPart(2 + i, new Vector3((i - 1.5f) * 0.02f, -0.06f, 0.142f), new Vector3(0.004f, 0.034f, 0.006f), 0f);
                    }

                    break;
                case FacePaint.RosyCheeks:
                    // Two round blushes, like a painted doll.
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Paint cheek {i}", PrimitiveType.Sphere, m_Face, m_PaintAccent),
                            new Vector3(side * 0.085f * head, -0.028f, 0.112f), new Vector3(0.05f, 0.04f, 0.02f));
                    }

                    break;
            }
        }

        void PaintPart(int index, Vector3 position, Vector3 scale, float roll)
        {
            var part = m_PaintParts[index];
            part.gameObject.SetActive(true);
            part.localPosition = position;
            part.localScale = scale;
            part.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        /// <summary>
        /// Lays the costume over the torso as a thin shell (the torso mesh, a little bigger). The sleeves and the neck keep the player's
        /// slot-coloured shirt and skin, so friends can still tell each other apart (CC-3). <paramref name="width"/> is the body scale.
        /// </summary>
        void ApplyCostume(CharacterLook look, float width)
        {
            var costume = look.Costume;
            var on = costume != Costume.Everyday;
            m_CostumeBody.gameObject.SetActive(on);
            for (var i = 0; i < k_MaxTrimParts; i++)
            {
                m_CostumeTrim[i].gameObject.SetActive(false);
                m_CostumeTrim[i].localRotation = Quaternion.identity;
            }

            if (!on)
            {
                return;
            }

            SetColor(m_Costume, look.CostumeColor);
            m_CostumeBody.localPosition = Vector3.zero;

            var frontZ = TorsoFront(1.0f, width);
            switch (costume)
            {
                case Costume.RingmasterCoat:
                    // Gold buttons down the front.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    for (var i = 0; i < 3; i++)
                    {
                        TrimPart(i, new Vector3(0f, 0.95f + 0.1f * i, frontZ), Vector3.one * 0.04f, 0f);
                    }

                    break;
                case Costume.StrongmanSuit:
                    // White hoop stripes round the chest.
                    SetColor(m_Trim, CharacterPalette.PaintWhite);
                    for (var i = 0; i < 3; i++)
                    {
                        // Each hoop wraps the torso at its own height.
                        var y = 0.72f + 0.17f * i;
                        BodyMeshes.TorsoAt(m_Build, y, out var rx, out var rz, out var cz);
                        TrimPart(3 + i, new Vector3(0f, y, cz * width), new Vector3(2f * (rx * width + 0.02f), 0.07f, 2f * (rz * width + 0.02f)), 0f);
                    }

                    break;
                case Costume.SequinVest:
                    // A scatter of gold sequins on the chest.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    for (var i = 0; i < 6; i++)
                    {
                        var x = (i % 3 - 1) * 0.11f * width;
                        var y = 0.95f + 0.1f * (i / 3) + (i % 2) * 0.04f;
                        if (i < 3)
                        {
                            TrimPart(i, new Vector3(x, y, frontZ), Vector3.one * 0.035f, 0f);
                        }
                        else
                        {
                            TrimPart(i, new Vector3(x, y, frontZ), new Vector3(0.035f, 0.035f, 0.015f), 45f);
                        }
                    }

                    break;
                case Costume.ClownSuit:
                    // Big white pompom buttons and a frilly ruff at the neck.
                    SetColor(m_Trim, CharacterPalette.PaintWhite);
                    for (var i = 0; i < 3; i++)
                    {
                        TrimPart(i, new Vector3(0f, 0.75f + 0.17f * i, frontZ + 0.02f), Vector3.one * 0.07f, 0f);
                    }

                    for (var i = 0; i < 8; i++)
                    {
                        // The ruff: eight puffs in a ring under the chin.
                        var angle = i * Mathf.PI / 4f;
                        Place(Piece($"Ruff {i}", PrimitiveType.Sphere, m_Root.transform, m_Trim),
                            new Vector3(Mathf.Sin(angle) * 0.15f * width, 1.42f, Mathf.Cos(angle) * 0.13f * width), new Vector3(0.11f, 0.06f, 0.11f));
                    }

                    break;
                case Costume.AcrobatLeotard:
                    // A gold sash across the chest and a gold belt.
                    SetColor(m_Trim, CharacterPalette.CostumeGold);
                    BodyMeshes.TorsoAt(m_Build, 0.84f, out var beltRx, out var beltRz, out var beltCz);
                    TrimPart(3, new Vector3(0f, 0.84f, beltCz * width), new Vector3(2f * (beltRx * width + 0.03f), 0.06f, 2f * (beltRz * width + 0.03f)), 0f);
                    Place(Piece("Sash", PrimitiveType.Cube, m_Root.transform, m_Trim),
                        new Vector3(0f, 1.0f, frontZ - 0.01f), new Vector3(0.07f, 0.62f * width, 0.03f), new Vector3(0f, 0f, 38f));
                    break;
                case Costume.MagicianCape:
                    // A long cape behind the body with a tall collar, held by a gold clasp.
                    Place(Piece("Cape", PrimitiveType.Cube, m_Root.transform, m_Costume),
                        new Vector3(0f, 0.8f, TorsoBack(0.95f, width) - 0.03f), new Vector3(0.72f * width, 1.15f, 0.025f), new Vector3(-6f, 0f, 0f));
                    Place(Piece("Cape collar", PrimitiveType.Cube, m_Root.transform, m_Costume),
                        new Vector3(0f, 1.5f, TorsoBack(1.4f, width) - 0.02f), new Vector3(0.34f * width, 0.16f, 0.02f), new Vector3(-20f, 0f, 0f));
                    Place(Piece("Cape clasp", PrimitiveType.Sphere, m_Root.transform, m_Gold),
                        new Vector3(0f, 1.36f, TorsoFront(1.36f, width)), Vector3.one * 0.045f);
                    break;
            }
        }

        /// <summary>Z of the torso's front at height <paramref name="y"/>, a little outside, for trim to sit on.</summary>
        float TorsoFront(float y, float scale)
        {
            BodyMeshes.TorsoAt(m_Build, y, out _, out var rz, out var cz);
            return (cz + rz) * scale + 0.02f;
        }

        /// <summary>Z of the torso's back at height <paramref name="y"/>.</summary>
        float TorsoBack(float y, float scale)
        {
            BodyMeshes.TorsoAt(m_Build, y, out _, out var rz, out var cz);
            return (cz - rz) * scale;
        }

        /// <summary>The newer hair styles (CU-1), built from spheres and capsules around the skull.</summary>
        void ApplyExtraHair(CharacterLook look, float head, bool hatOn)
        {
            switch (look.Hair)
            {
                case HairStyle.Curly:
                    // A cloud of curls round the top and back, leaving the face free. Under a hat only the low ring shows.
                    if (!hatOn)
                    {
                        Place(Piece("Curl top", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.14f, -0.02f), new Vector3(0.24f * head, 0.16f, 0.24f));
                    }

                    for (var i = 0; i < 6; i++)
                    {
                        var angle = (55f + 50f * i) * Mathf.Deg2Rad;
                        Place(Piece($"Curl {i}", PrimitiveType.Sphere, m_Head, m_Hair),
                            new Vector3(Mathf.Sin(angle) * 0.13f * head, 0.07f, Mathf.Cos(angle) * 0.12f), Vector3.one * 0.12f);
                    }

                    break;
                case HairStyle.TopKnot:
                    if (!hatOn)
                    {
                        Place(Piece("Top knot", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.2f, -0.04f), Vector3.one * 0.09f);
                    }

                    break;
                case HairStyle.Slicked:
                    // A shiny quiff swept to one side.
                    Place(Piece("Quiff", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(-0.045f * head, 0.145f, 0.07f),
                        new Vector3(0.14f, 0.05f, 0.09f), new Vector3(0f, 0f, 12f));
                    break;
                case HairStyle.Ponytail:
                    Place(Piece("Ponytail tie", PrimitiveType.Sphere, m_Head, m_Hair), new Vector3(0f, 0.06f, -0.15f), Vector3.one * 0.055f);
                    Place(Piece("Ponytail", PrimitiveType.Capsule, m_Head, m_Hair), new Vector3(0f, -0.05f, -0.175f),
                        new Vector3(0.05f, 0.09f, 0.05f), new Vector3(18f, 0f, 0f));
                    break;
            }
        }

        /// <summary>The newer beards (CU-1).</summary>
        void ApplyExtraBeard(CharacterLook look, float head, float mouth)
        {
            switch (look.Beard)
            {
                case FacialHair.Handlebar:
                    // A thick moustache with waxed tips curling up.
                    Place(Piece("Handlebar", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(0f, -0.04f, 0.15f), new Vector3(0.09f * mouth, 0.024f, 0.024f));
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Handlebar tip {i}", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(side * (0.045f * mouth + 0.02f), -0.03f, 0.145f),
                            new Vector3(0.045f, 0.012f, 0.014f), new Vector3(0f, 0f, side * 40f));
                        Place(Piece($"Handlebar curl {i}", PrimitiveType.Sphere, m_Face, m_Hair), new Vector3(side * (0.045f * mouth + 0.038f), -0.012f, 0.142f),
                            Vector3.one * 0.016f);
                    }

                    break;
                case FacialHair.Goatee:
                    Place(Piece("Goatee", PrimitiveType.Sphere, m_Face, m_Hair), new Vector3(0f, -0.115f, 0.115f), new Vector3(0.055f, 0.075f, 0.05f));
                    Place(Piece("Goatee moustache", PrimitiveType.Cube, m_Face, m_Hair), new Vector3(0f, -0.042f, 0.148f), new Vector3(0.07f * mouth, 0.012f, 0.016f));
                    break;
                case FacialHair.Sideburns:
                    for (var i = 0; i < 2; i++)
                    {
                        var side = i == 0 ? -1f : 1f;
                        Place(Piece($"Sideburn {i}", PrimitiveType.Cube, m_Head, m_Hair), new Vector3(side * 0.138f * head, -0.035f, 0.035f),
                            new Vector3(0.03f, 0.1f, 0.06f));
                    }

                    break;
            }
        }

        /// <summary>Hats (CU-2). They sit on the head pivot, so they follow the melt and the camera like the hair does.</summary>
        void ApplyHat(CharacterLook look, float head)
        {
            if (look.Hat == Hat.None)
            {
                return;
            }

            SetColor(m_HatMaterial, look.HatColor);
            var h = m_Head;
            switch (look.Hat)
            {
                case Hat.TopHat:
                    Place(Piece("Top hat brim", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.15f, 0f), new Vector3(0.38f * head, 0.008f, 0.38f));
                    Place(Piece("Top hat crown", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.27f, 0f), new Vector3(0.23f * head, 0.12f, 0.23f));
                    Place(Piece("Top hat band", PrimitiveType.Cylinder, h, m_Dark), new Vector3(0f, 0.175f, 0f), new Vector3(0.235f * head, 0.02f, 0.235f));
                    break;
                case Hat.Bowler:
                    Place(Piece("Bowler brim", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.135f, 0f), new Vector3(0.34f * head, 0.007f, 0.34f));
                    Place(Piece("Bowler dome", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.15f, 0f), new Vector3(0.27f * head, 0.22f, 0.27f));
                    Place(Piece("Bowler band", PrimitiveType.Cylinder, h, m_Dark), new Vector3(0f, 0.15f, 0f), new Vector3(0.272f * head, 0.016f, 0.272f));
                    break;
                case Hat.Fez:
                    Place(Piece("Fez", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.18f, -0.01f), new Vector3(0.19f * head, 0.065f, 0.19f));
                    Place(Piece("Fez tassel cord", PrimitiveType.Cube, h, m_Dark), new Vector3(0.05f, 0.235f, -0.01f), new Vector3(0.1f, 0.006f, 0.006f));
                    Place(Piece("Fez tassel", PrimitiveType.Capsule, h, m_Dark), new Vector3(0.1f, 0.2f, -0.01f), new Vector3(0.015f, 0.03f, 0.015f));
                    break;
                case Hat.ClownCone:
                    // A stack of shrinking discs reads as a cone; tipped to one side with a white pompom.
                    for (var i = 0; i < 4; i++)
                    {
                        var r = Mathf.Lerp(0.2f, 0.05f, i / 3f);
                        Place(Piece($"Clown cone {i}", PrimitiveType.Cylinder, h, m_HatMaterial),
                            Tilted(new Vector3(0f, 0.17f + 0.06f * i, 0f), -14f), new Vector3(r * head, 0.03f, r), new Vector3(0f, 0f, -14f));
                    }

                    Place(Piece("Clown pompom", PrimitiveType.Sphere, h, m_PaintWhite), Tilted(new Vector3(0f, 0.4f, 0f), -14f), Vector3.one * 0.06f);
                    break;
                case Hat.FlatCap:
                    Place(Piece("Cap", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.12f, -0.005f), new Vector3(0.33f * head, 0.12f, 0.32f));
                    Place(Piece("Cap peak", PrimitiveType.Cube, h, m_HatMaterial), new Vector3(0f, 0.115f, 0.15f), new Vector3(0.2f * head, 0.012f, 0.09f), new Vector3(8f, 0f, 0f));
                    break;
                case Hat.Beanie:
                    Place(Piece("Beanie", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.095f, -0.01f), new Vector3(0.325f * head, 0.25f, 0.315f));
                    Place(Piece("Beanie cuff", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.065f, -0.01f), new Vector3(0.33f * head, 0.03f, 0.32f));
                    Place(Piece("Beanie pompom", PrimitiveType.Sphere, h, m_HatMaterial), new Vector3(0f, 0.23f, -0.01f), Vector3.one * 0.07f);
                    break;
                case Hat.PaperCrown:
                    // Folded newspaper crown: a band with five points. Always gold-ish paper with the hat colour as the band.
                    Place(Piece("Crown band", PrimitiveType.Cylinder, h, m_HatMaterial), new Vector3(0f, 0.13f, 0f), new Vector3(0.3f * head, 0.03f, 0.3f));
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = i * Mathf.PI * 2f / 5f;
                        var x = Mathf.Sin(angle) * 0.145f * head;
                        var z = Mathf.Cos(angle) * 0.145f;
                        Place(Piece($"Crown point {i}", PrimitiveType.Cube, h, m_Gold), new Vector3(x, 0.175f, z), new Vector3(0.05f, 0.05f, 0.008f),
                            new Vector3(0f, angle * Mathf.Rad2Deg, 45f));
                    }

                    break;
            }
        }

        /// <summary>Accessories (CU-2): face pieces sit on the face pivot so a crooked face twists them too.</summary>
        void ApplyAccessory(CharacterLook look, float head, float width, float eye, float eyeX, float eyeY)
        {
            // Bow tie and scarf follow the costume colour, so a look stays matched without another colour row.
            SetColor(m_AccessoryMaterial, look.Costume != Costume.Everyday ? look.CostumeColor : look.HatColor);
            switch (look.Accessory)
            {
                case Accessory.Monocle:
                    Ring("Monocle", eyeX, eyeY, 0.042f * eye, 0.152f, m_Gold);
                    Place(Piece("Monocle chain", PrimitiveType.Cube, m_Face, m_Gold), new Vector3(eyeX + 0.03f, eyeY - 0.09f, 0.135f),
                        new Vector3(0.004f, 0.1f, 0.004f), new Vector3(0f, 0f, 12f));
                    break;
                case Accessory.RoundGlasses:
                    Ring("Glasses L", -eyeX, eyeY, 0.038f * eye, 0.155f, m_Dark);
                    Ring("Glasses R", eyeX, eyeY, 0.038f * eye, 0.155f, m_Dark);
                    Place(Piece("Glasses bridge", PrimitiveType.Cube, m_Face, m_Dark), new Vector3(0f, eyeY + 0.01f, 0.158f),
                        new Vector3(Mathf.Max(0.01f, 2f * eyeX - 0.076f * eye), 0.006f, 0.006f));
                    break;
                case Accessory.EyePatch:
                    Place(Piece("Eye patch", PrimitiveType.Sphere, m_Face, m_Dark), new Vector3(-eyeX, eyeY, 0.145f),
                        new Vector3(0.07f * eye, 0.064f * eye, 0.03f));
                    // A thin tilted disc through the head shows only where it pokes out: the strap.
                    Place(Piece("Eye patch strap", PrimitiveType.Cylinder, m_Head, m_Dark), new Vector3(0f, 0.06f, 0f),
                        new Vector3(0.315f * head, 0.004f, 0.315f), new Vector3(0f, 0f, 20f));
                    break;
                case Accessory.BowTie:
                    var bowZ = TorsoFront(1.36f, width) + 0.005f;
                    Place(Piece("Bow tie L", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(-0.04f, 1.36f, bowZ),
                        new Vector3(0.06f, 0.05f, 0.02f), new Vector3(0f, 0f, 12f));
                    Place(Piece("Bow tie R", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0.04f, 1.36f, bowZ),
                        new Vector3(0.06f, 0.05f, 0.02f), new Vector3(0f, 0f, -12f));
                    Place(Piece("Bow tie knot", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0f, 1.36f, bowZ + 0.008f),
                        new Vector3(0.025f, 0.03f, 0.02f));
                    break;
                case Accessory.Scarf:
                    Place(Piece("Scarf", PrimitiveType.Cylinder, m_Root.transform, m_AccessoryMaterial), new Vector3(0f, 1.42f, 0f),
                        new Vector3(0.22f * width, 0.045f, 0.2f * width));
                    Place(Piece("Scarf end", PrimitiveType.Cube, m_Root.transform, m_AccessoryMaterial), new Vector3(0.06f, 1.27f, TorsoFront(1.27f, width)),
                        new Vector3(0.07f, 0.22f, 0.025f), new Vector3(0f, 0f, 8f));
                    break;
                case Accessory.GoldEarring:
                    Place(Piece("Earring", PrimitiveType.Sphere, m_Head, m_Gold), new Vector3(-0.15f * head - 0.008f, -0.05f * look.EarScale, 0.005f),
                        Vector3.one * 0.022f);
                    break;
            }
        }

        /// <summary>
        /// The prison face tattoo (#55, FG-4): small dark-ink marks just proud of the skin on the face pivot, so a crooked
        /// face twists them too. Placed where face paint mostly doesn't go, so both can be worn at once.
        /// </summary>
        void ApplyFaceTattoo(CharacterLook look, float head, float eye, float eyeX, float eyeY)
        {
            switch (look.Tattoo)
            {
                case FaceTattoo.Teardrop:
                    // One drop under the right eye: a round bottom and a pointed top.
                    var dropY = eyeY - 0.05f * eye - 0.022f;
                    Place(Piece("Tattoo tear", PrimitiveType.Sphere, m_Face, m_Ink), new Vector3(eyeX, dropY, 0.136f), new Vector3(0.014f, 0.016f, 0.01f));
                    Place(Piece("Tattoo tear tip", PrimitiveType.Cube, m_Face, m_Ink), new Vector3(eyeX, dropY + 0.01f, 0.137f),
                        new Vector3(0.007f, 0.007f, 0.008f), new Vector3(0f, 0f, 45f));
                    break;
                case FaceTattoo.ThreeDots:
                    // A small triangle of dots by the outer corner of the left eye.
                    var dotX = -eyeX - 0.04f * eye - 0.01f;
                    for (var i = 0; i < 3; i++)
                    {
                        var offset = i == 0 ? new Vector3(0f, 0.008f, 0f) : new Vector3(i == 1 ? -0.008f : 0.008f, -0.006f, 0f);
                        Place(Piece($"Tattoo dot {i}", PrimitiveType.Sphere, m_Face, m_Ink),
                            new Vector3(dotX, eyeY - 0.03f, 0.124f) + offset, Vector3.one * 0.008f);
                    }

                    break;
                case FaceTattoo.CheekStar:
                    // A little five-pointed star on the left cheek.
                    var star = new Vector3(-0.07f * head, -0.035f, 0.126f);
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = 90f + 72f * i;
                        var radians = angle * Mathf.Deg2Rad;
                        Place(Piece($"Tattoo star {i}", PrimitiveType.Cube, m_Face, m_Ink),
                            star + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * 0.008f,
                            new Vector3(0.016f, 0.004f, 0.008f), new Vector3(0f, 0f, angle));
                    }

                    break;
                case FaceTattoo.Anchor:
                    // A sailor's anchor on the right cheek: ring, stock, shank and two flukes.
                    var anchor = new Vector3(0.072f * head, -0.035f, 0.126f);
                    Place(Piece("Tattoo anchor ring", PrimitiveType.Sphere, m_Face, m_Ink), anchor + new Vector3(0f, 0.022f, 0f), Vector3.one * 0.008f);
                    Place(Piece("Tattoo anchor stock", PrimitiveType.Cube, m_Face, m_Ink), anchor + new Vector3(0f, 0.014f, 0f), new Vector3(0.02f, 0.004f, 0.008f));
                    Place(Piece("Tattoo anchor shank", PrimitiveType.Cube, m_Face, m_Ink), anchor, new Vector3(0.004f, 0.036f, 0.008f));
                    Place(Piece("Tattoo anchor fluke L", PrimitiveType.Cube, m_Face, m_Ink), anchor + new Vector3(-0.007f, -0.016f, 0f),
                        new Vector3(0.016f, 0.004f, 0.008f), new Vector3(0f, 0f, 35f));
                    Place(Piece("Tattoo anchor fluke R", PrimitiveType.Cube, m_Face, m_Ink), anchor + new Vector3(0.007f, -0.016f, 0f),
                        new Vector3(0.016f, 0.004f, 0.008f), new Vector3(0f, 0f, -35f));
                    break;
                case FaceTattoo.Lightning:
                    // A zigzag bolt on the right temple, beside the eye.
                    var bolt = new Vector3(eyeX + 0.04f * eye + 0.012f, eyeY + 0.012f, 0.12f);
                    Place(Piece("Tattoo bolt 0", PrimitiveType.Cube, m_Face, m_Ink), bolt + new Vector3(0.002f, 0.012f, 0f),
                        new Vector3(0.004f, 0.018f, 0.012f), new Vector3(0f, 0f, -25f));
                    Place(Piece("Tattoo bolt 1", PrimitiveType.Cube, m_Face, m_Ink), bolt, new Vector3(0.012f, 0.004f, 0.012f));
                    Place(Piece("Tattoo bolt 2", PrimitiveType.Cube, m_Face, m_Ink), bolt + new Vector3(-0.002f, -0.012f, 0f),
                        new Vector3(0.004f, 0.018f, 0.012f), new Vector3(0f, 0f, -25f));
                    break;
            }
        }

        /// <summary>A round frame of eight small cubes around a point on the face (glasses, monocle).</summary>
        void Ring(string name, float x, float y, float radius, float z, Material material)
        {
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI / 4f;
                Place(Piece($"{name} {i}", PrimitiveType.Cube, m_Face, material),
                    new Vector3(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius, z),
                    new Vector3(0.006f, radius * 0.85f, 0.006f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg));
            }
        }

        /// <summary>Rotates a point on the head about the head's forward axis (for hats worn at a slant).</summary>
        static Vector3 Tilted(Vector3 position, float roll) => Quaternion.Euler(0f, 0f, roll) * position;
    }
}
