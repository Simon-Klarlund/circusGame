using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// The close-up relief of the town's buildings (#449): framed windows with sills and caps, string courses, gutters and downpipes,
    /// dormers, richer doors, and the neoclassical front with arcade, pilasters, balconies, cornice with modillions, pediment, roof
    /// seams and an optional corner turret with a dome. <see cref="BuildingMeshes.Build"/> adds these to the old simple shapes; the
    /// simple version (<see cref="BuildingMeshes.BuildFar"/>) is what the far LOD draws. Engine-free.
    /// </summary>
    public static class BuildingDetail
    {
        /// <summary>A door with a hood on brackets, four raised panels and two steps.</summary>
        public static void Door(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            var x = BuildingFacade.DoorX(q);
            SolidShapes.RingFrame(p.Trim, f, x, 1.1f, 1.5f, 2.3f, 1f, 2.1f, 0.1f, 0.9f);
            SolidShapes.Pane(p.Trim, f, x, 1.1f, 1f, 2.1f, 0.02f, 0.38f);
            foreach (var py in new[] { 0.6f, 1.6f })
            {
                SolidShapes.Box(p.Trim, f, x - 0.38f, x - 0.06f, py - 0.35f, py + 0.35f, 0.02f, 0.05f, 0.5f, false, false);
                SolidShapes.Box(p.Trim, f, x + 0.06f, x + 0.38f, py - 0.35f, py + 0.35f, 0.02f, 0.05f, 0.5f, false, false);
            }

            SolidShapes.Box(p.Trim, f, x + 0.3f, x + 0.38f, 1f, 1.1f, 0.05f, 0.12f, 0.95f, false, false);
            SolidShapes.Box(p.Trim, f, x - 0.75f, x + 0.75f, 0f, 0.14f, 0f, 0.42f, 0.7f, false, false);
            SolidShapes.Box(p.Trim, f, x - 0.6f, x + 0.6f, 0.14f, 0.28f, 0f, 0.22f, 0.78f, false, false);
            SolidShapes.Box(p.Trim, f, x - 0.9f, x + 0.9f, 2.4f, 2.52f, 0f, 0.5f, 0.95f, false, true);
            foreach (var side in new[] { -1f, 1f })
            {
                SolidShapes.Beam(p.Trim, f.At(x + side * 0.7f, 2.0f, 0.03f), f.At(x + side * 0.7f, 2.4f, 0.45f), 0.08f, 0.8f);
            }
        }

        /// <summary>Framed windows (the same slots as <see cref="BuildingFacade.Windows"/>), string courses between the floors and a cornice on flat roofs.</summary>
        public static void Windows(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            var shutters = BuildingFacade.HasShutters(q);
            var rich = q.Kind != BuildingKind.House;
            foreach (var (x, y) in BuildingFacade.Windows(q))
            {
                var cap = !rich || y < 2.5f ? WindowCap.Plain : (q.Style % 2 == 0 ? WindowCap.Pediment : WindowCap.Segmental);
                FacadeDetail.Window(p.Trim, f, x, y, 0.9f, 1.2f, cap, shutters);
            }

            // The same rows on the back, plain: parks, lanes and farm roads look at the backs, which were blank walls (photo tour 23, park hill 9).
            var back = WallFrame.BackWall(q.Depth);
            foreach (var (x, y) in BuildingFacade.Windows(q))
            {
                FacadeDetail.Window(p.Trim, back, x, y, 0.9f, 1.2f, WindowCap.Plain);
            }

            // Free-standing houses also show their gable sides (photo tour 32, suburb cross west): one plain window per floor on each.
            // Rows stand wall to wall, so they keep blank sides.
            if (q.Kind == BuildingKind.House && q.Depth >= 6f)
            {
                var floorsDone = new System.Collections.Generic.HashSet<float>();
                foreach (var (_, y) in BuildingFacade.Windows(q))
                {
                    if (floorsDone.Add(y))
                    {
                        FacadeDetail.Window(p.Trim, WallFrame.LeftWall(q.Width), 0f, y, 0.9f, 1.2f, WindowCap.Plain);
                        FacadeDetail.Window(p.Trim, WallFrame.RightWall(q.Width), 0f, y, 0.9f, 1.2f, WindowCap.Plain);
                    }
                }
            }

            for (var floor = 1; floor < q.Floors; floor++)
            {
                SolidShapes.Box(p.Trim, f, -q.Width * 0.5f, q.Width * 0.5f, 3f * floor - 0.07f, 3f * floor + 0.07f, 0f, 0.1f, 0.9f, false, false);
            }

            if (q.Roof == RoofKind.Flat)
            {
                SolidShapes.Box(p.Trim, WallFrame.World, -q.Width * 0.5f - 0.2f, q.Width * 0.5f + 0.2f, q.Height - 0.3f, q.Height - 0.05f, -q.Depth * 0.5f - 0.2f,
                    q.Depth * 0.5f + 0.2f, 0.95f, false, false);
            }
        }

        /// <summary>Gutters on the front and back eaves with two downpipes, and dormers on the front slope of a roof with room for them.</summary>
        public static void Roof(BuildingParts p, TownBuilding q)
        {
            if (q.Roof != RoofKind.Pitched)
            {
                return;
            }

            float w = q.Width, d = q.Depth, h = q.Height;
            var hip = BuildingFacade.IsHip(q);
            var zEave = d * 0.5f + (hip ? 0.45f : 0.5f);
            Gutters(p.Trim, w, d, h, zEave);
            var rise = BuildingFacade.RoofRise(q);
            if ((hip && w <= d + 0.1f) || rise < 2f || w < 6.5f)
            {
                return;
            }

            Dormers(p, q, rise, zEave, hip ? (w - d) * 0.5f : w * 0.5f, hip);
        }

        static void Gutters(MeshData m, float w, float d, float h, float zEave)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                SolidShapes.Beam(m, new Pt(-w * 0.5f - 0.3f, h - 0.12f, side * (zEave + 0.03f)), new Pt(w * 0.5f + 0.3f, h - 0.12f, side * (zEave + 0.03f)), 0.12f, 0.7f);
            }

            foreach (var x in new[] { -w * 0.5f + 0.15f, w * 0.5f - 0.15f })
            {
                SolidShapes.Beam(m, new Pt(x, h - 0.15f, zEave), new Pt(x, h - 0.7f, d * 0.5f + 0.1f), 0.08f, 0.7f);
                SolidShapes.Beam(m, new Pt(x, h - 0.7f, d * 0.5f + 0.08f), new Pt(x, 0.15f, d * 0.5f + 0.08f), 0.09f, 0.7f);
            }
        }

        // The front slope runs from the eave (z = zEave, y = h) up to the ridge (z = 0, y = h + rise); a dormer's feet are buried 0.2 m in it.
        static void Dormers(BuildingParts p, TownBuilding q, float rise, float zEave, float availableAtRidge, bool hip)
        {
            var count = q.Width < 10f ? 1 : q.Width < 15f ? 2 : 3;
            var z = zEave * 0.5f;
            var baseY = q.Height + rise * (1f - (z + 0.65f) / zEave) - 0.2f;
            var available = hip ? availableAtRidge + z : availableAtRidge;
            for (var i = 0; i < count; i++)
            {
                var u = (i + 0.5f - count * 0.5f) * (q.Width * 0.8f / count);
                if (Math.Abs(u) + 0.9f <= available)
                {
                    FacadeDetail.Dormer(p.Trim, p.Roof, u, z, baseY, 1.1f);
                }
            }
        }

        /// <summary>
        /// The old centre's front: a rusticated arcade of round-headed shop openings, pilasters between the upper windows (alternating
        /// pediments and arches), balconies on the first floor, string courses, a stepped cornice with modillions, a central pediment
        /// with a round window, and a turret when <see cref="BuildingFacade.HasTurret"/>.
        /// </summary>
        public static void Neoclassical(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            var f = WallFrame.FrontWall(d);
            var (floors, cols, step) = BuildingFacade.NeoBays(q);
            var fh = h / floors;
            var m = p.Trim;
            for (var c = 0; c < cols; c++)
            {
                var u = (c + 0.5f - cols * 0.5f) * step;
                if (BuildingFacade.NeoBayHidden(q, u))
                {
                    continue;
                }

                FacadeDetail.ArchedWindow(m, f, u, 0.15f, step * 0.62f, fh * 0.8f);
                for (var floor = 1; floor < floors; floor++)
                {
                    var v = floor * fh + fh * 0.5f;
                    FacadeDetail.Window(m, f, u, v, 1.1f, 1.8f, floor % 2 == 1 ? WindowCap.Pediment : WindowCap.Segmental);
                    if (floor == 1 && c % 2 == 0)
                    {
                        FacadeDetail.Balcony(m, f, u, v - 1f, 1.9f);
                    }
                }
            }

            for (var c = 0; c <= cols; c++)
            {
                var u = (c - cols * 0.5f) * step;
                if (BuildingFacade.HasTurret(q) && Math.Abs(u - BuildingFacade.TurretX(q)) < 1.9f)
                {
                    continue;
                }

                FacadeDetail.RusticatedPier(m, f, u, 0.3f, 0f, fh * 0.92f);
                FacadeDetail.Pilaster(m, f, u, fh + 0.15f, h - 0.55f, 0.22f);
            }

            SolidShapes.Box(m, f, -w * 0.5f - 0.1f, w * 0.5f + 0.1f, fh - 0.12f, fh + 0.12f, 0f, 0.26f, 0.95f, false, false);
            for (var floor = 2; floor < floors; floor++)
            {
                SolidShapes.Box(m, f, -w * 0.5f, w * 0.5f, floor * fh - 0.06f, floor * fh + 0.06f, 0f, 0.12f, 0.92f, false, false);
            }

            // Side walls face the street at every ring and radial crossing; bare they read as blank slabs (tour 16, radial 150).
            var sideBays = Math.Max(1, (int)(d / 5.5f));
            var sideStep = d / sideBays;
            foreach (var side in new[] { WallFrame.LeftWall(w), WallFrame.RightWall(w) })
            {
                for (var b = 0; b < sideBays; b++)
                {
                    var u = (b + 0.5f - sideBays * 0.5f) * sideStep;
                    for (var floor = 1; floor < floors; floor++)
                    {
                        FacadeDetail.Window(m, side, u, floor * fh + fh * 0.5f, 1f, 1.7f, WindowCap.Plain);
                    }
                }
            }

            // And the back, which faces the parks and the next ring (photo tour 24, park hill 9).
            var backBays = Math.Max(1, (int)(w / 5.5f));
            var backStep = w / backBays;
            var back = WallFrame.BackWall(d);
            for (var b = 0; b < backBays; b++)
            {
                var u = (b + 0.5f - backBays * 0.5f) * backStep;
                for (var floor = 1; floor < floors; floor++)
                {
                    FacadeDetail.Window(m, back, u, floor * fh + fh * 0.5f, 1f, 1.7f, WindowCap.Plain);
                }
            }

            Cornice(m, f, w, d, h);
            if (cols >= 3)
            {
                var top = new WallFrame(f.At(0f, 0f, 0.5f), f.Right, f.Up, f.Out);
                FacadeDetail.Pediment(m, f, 0f, step * 1.4f, h + 0.15f, step * 0.75f, 0.5f);
                SolidShapes.Disc(m, top, 0f, h + 0.15f + 0.12f + step * 0.3f, 0.28f, 0.06f, 8, 0.4f);
            }

            if (BuildingFacade.HasTurret(q))
            {
                var tx = BuildingFacade.TurretX(q);
                var tz = d * 0.5f - 1.1f;
                var rows = new float[floors];
                for (var floor = 1; floor < floors; floor++)
                {
                    rows[floor - 1] = floor * fh + fh * 0.5f;
                }

                rows[floors - 1] = h + 1.1f;
                FacadeDetail.Turret(m, tx, tz, BuildingFacade.TurretRadius, h + 2f, h - 0.35f, rows);
                FacadeDetail.OnionDome(p.Roof, tx, h + 2.2f, tz, BuildingFacade.TurretRadius + 0.2f);
            }
        }

        // Three stepped ledges round the building and a row of modillion blocks under the front ledge.
        static void Cornice(MeshData m, WallFrame f, float w, float d, float h)
        {
            SolidShapes.Box(m, WallFrame.World, -w * 0.5f - 0.3f, w * 0.5f + 0.3f, h - 0.55f, h - 0.3f, -d * 0.5f - 0.3f, d * 0.5f + 0.3f, 0.9f, false, false);
            SolidShapes.Box(m, WallFrame.World, -w * 0.5f - 0.5f, w * 0.5f + 0.5f, h - 0.3f, h - 0.05f, -d * 0.5f - 0.5f, d * 0.5f + 0.5f, 0.97f, false, false);
            SolidShapes.Box(m, WallFrame.World, -w * 0.5f - 0.4f, w * 0.5f + 0.4f, h - 0.05f, h + 0.15f, -d * 0.5f - 0.4f, d * 0.5f + 0.4f, 1f, false, false);
            for (var u = -w * 0.5f + 0.4f; u < w * 0.5f - 0.3f; u += 0.7f)
            {
                SolidShapes.Box(m, f, u - 0.08f, u + 0.08f, h - 0.85f, h - 0.55f, 0f, 0.3f, 0.85f, false, true);
            }
        }

        /// <summary>Standing seams on the front and back slopes of a neoclassical hip roof (ridge along x).</summary>
        public static void NeoRoof(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            if (w <= d + 0.1f)
            {
                return;
            }

            var rise = BuildingFacade.RoofRise(q);
            var zEave = d * 0.5f + 0.45f;
            var hw = w * 0.5f + 0.45f;
            var ridge = hw - zEave;
            var count = (int)(2f * hw / 1.2f);
            foreach (var side in new[] { -1f, 1f })
            {
                for (var i = 0; i < count; i++)
                {
                    var xe = -hw + (i + 0.5f) * 2f * hw / count;
                    Pt On(float z)
                    {
                        var reach = (ridge + (hw - ridge) * z / zEave) / hw;
                        return new Pt(xe * reach, h + rise * (1f - z / zEave) + 0.015f, side * z);
                    }

                    SolidShapes.Beam(p.Roof, On(zEave - 0.08f), On(0.1f), 0.08f, 0.75f);
                }
            }

            Dormers(p, q, rise, zEave, ridge, true);
            Gutters(p.Trim, w, d, h, zEave);
        }
    }
}
