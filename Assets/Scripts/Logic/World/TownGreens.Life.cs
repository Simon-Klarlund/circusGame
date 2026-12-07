using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>
    /// Town life (#479): the town felt empty, so it gets campers round a fire in a park, posters on blank walls, billboards along the
    /// roads, poster columns and bunting across the cobbled streets, café tables at the tavern, bakery and kiosk, washing in the back
    /// gardens, cats on doorsteps, pigeons, crates by the warehouses and hay at the farms. Placed from the same layout, so every client
    /// builds the same town. The looks are <see cref="TownLifeMeshes"/>.
    /// </summary>
    public static partial class TownGreens
    {
        /// <summary>How many camps (fire, log benches, tents) the parks get, and how far apart they are at least.</summary>
        public const int CampCount = 2;
        public const float CampSpacing = 200f;

        /// <summary>Tents stand this far from the fire, the log benches this far.</summary>
        public const float TentRing = 5.2f;
        public const float BenchRing = 2.4f;

        // A 2 x 2 block of free open cells (16 m) becomes a camp: the one nearest the lot first, then one far from it.
        static void AddCamps(bool[,] open, bool[,] used, float originX, float originZ, int columns, int rows, TownGreenContent content)
        {
            var candidates = new List<(int C, int R, float X, float Z)>();
            for (var r = 0; r + 1 < rows; r++)
            {
                for (var c = 0; c + 1 < columns; c++)
                {
                    if (Block(open, used, c, r, 2))
                    {
                        candidates.Add((c, r, originX + (c + 1) * Cell, originZ + (r + 1) * Cell));
                    }
                }
            }

            candidates.Sort((a, b) => (a.X * a.X + a.Z * a.Z).CompareTo(b.X * b.X + b.Z * b.Z));
            var camps = new List<(float X, float Z)>();
            foreach (var candidate in candidates)
            {
                if (camps.Count >= CampCount || !Block(open, used, candidate.C, candidate.R, 2) ||
                    camps.Exists(c => (c.X - candidate.X) * (c.X - candidate.X) + (c.Z - candidate.Z) * (c.Z - candidate.Z) < CampSpacing * CampSpacing))
                {
                    continue;
                }

                for (var dc = 0; dc < 2; dc++)
                {
                    for (var dr = 0; dr < 2; dr++)
                    {
                        used[candidate.C + dc, candidate.R + dr] = true;
                    }
                }

                camps.Add((candidate.X, candidate.Z));
                AddCamp(content, candidate.X, candidate.Z, camps.Count);
            }
        }

        static void AddCamp(TownGreenContent content, float x, float z, int index)
        {
            content.Props.Add(new PortProp(PortPropKind.Campfire, x, z, 0f, 1f));
            for (var i = 0; i < 3; i++)
            {
                // Benches and tents both face the fire; tents sit in the gaps between benches.
                var bench = (30.0 + i * 120.0 + index * 17.0) * Math.PI / 180.0;
                var bx = x + (float)Math.Cos(bench) * BenchRing;
                var bz = z + (float)Math.Sin(bench) * BenchRing;
                content.Props.Add(new PortProp(PortPropKind.LogBench, bx, bz, Facing(bx, bz, x, z) + 90f, 1f));
                var tent = bench + Math.PI / 3.0;
                var tx = x + (float)Math.Cos(tent) * TentRing;
                var tz = z + (float)Math.Sin(tent) * TentRing;
                content.Props.Add(new PortProp(PortPropKind.Tent, tx, tz, Facing(tx, tz, x, z), 1f, i + index));
            }
        }

        // Yaw (degrees) that turns local +z from (x, z) towards (tx, tz).
        static float Facing(float x, float z, float tx, float tz) => (float)(Math.Atan2(tx - x, tz - z) * 180.0 / Math.PI);

        static void AddTownLife(TownBlocks blocks, TownGreenContent content)
        {
            var designs = 0;
            AddWallPosters(blocks, content, ref designs);
            AddBillboards(blocks, content, ref designs);
            AddPosterColumns(blocks, content, ref designs);
            AddArrivalTrail(blocks, content);
            AddBunting(blocks, content);
            AddFrontLife(blocks, content);
            AddPigeons(content);
            AddHay(content);
        }

        // A building's local +x and +z in the world.
        static ((float X, float Z) Right, (float X, float Z) Forward) Axes(TownBuilding b)
        {
            var yaw = b.Yaw * Math.PI / 180.0;
            return (((float)Math.Cos(yaw), (float)-Math.Sin(yaw)), ((float)Math.Sin(yaw), (float)Math.Cos(yaw)));
        }

        static (float X, float Z) Local(TownBuilding b, float u, float w)
        {
            var (right, forward) = Axes(b);
            return (b.X + right.X * u + forward.X * w, b.Z + right.Z * u + forward.Z * w);
        }

        /// <summary>True when a wall at (x, z) facing (outX, outZ) looks onto open ground: no other building or garden wall right in front.</summary>
        static bool WallIsOpen(TownBlocks blocks, TownBuilding own, float x, float z, float outX, float outZ)
        {
            var px = x + outX * 1.5f;
            var pz = z + outZ * 1.5f;
            if (!BrailaWater.IsLand(px, pz))
            {
                return false;
            }

            foreach (var b in blocks.Buildings)
            {
                if (!Same(b, own) && b.DistanceTo(px, pz) < 1.2f)
                {
                    return false;
                }
            }

            foreach (var wall in blocks.Walls)
            {
                if (wall.Rect.Inflated(0.3f).Contains(px, pz))
                {
                    return false;
                }
            }

            return true;
        }

        // Posters on the blank side walls of rows and small houses (their gable ends have no windows), big ones on the warehouses' fronts.
        static void AddWallPosters(TownBlocks blocks, TownGreenContent content, ref int designs)
        {
            for (var i = 0; i < blocks.Buildings.Count; i++)
            {
                var b = blocks.Buildings[i];
                var (right, forward) = Axes(b);
                if (b.Kind == BuildingKind.Row || (b.Kind == BuildingKind.House && b.Depth < 6f))
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        if ((i * 7 + (side > 0 ? 3 : 0)) % 5 > 1)
                        {
                            continue;
                        }

                        var (x, z) = Local(b, side * b.Width * 0.5f, 0f);
                        var outX = right.X * side;
                        var outZ = right.Z * side;
                        if (WallIsOpen(blocks, b, x, z, outX, outZ))
                        {
                            content.Props.Add(new PortProp(PortPropKind.Poster, x + outX * 0.03f, z + outZ * 0.03f, (float)(Math.Atan2(outX, outZ) * 180.0 / Math.PI), 1f, designs++));
                        }
                    }
                }
                else if (b.Kind == BuildingKind.Warehouse && b.Width >= 10f)
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var (x, z) = Local(b, side * b.Width * 0.36f, b.Depth * 0.5f);
                        if (WallIsOpen(blocks, b, x, z, forward.X, forward.Z))
                        {
                            // Out past the warehouse's wall ribs, which cut through a poster pasted flat (photo tour 59).
                            content.Props.Add(new PortProp(PortPropKind.Poster, x + forward.X * 0.2f, z + forward.Z * 0.2f, b.Yaw, 1.8f, designs++));
                        }
                    }
                }
            }
        }

        /// <summary>Billboards stand along the country and suburb roads this far apart.</summary>
        public const float BillboardSpacing = 90f;

        static void AddBillboards(TownBlocks blocks, TownGreenContent content, ref int designs)
        {
            var farms = BrailaCountryside.FarmYards();
            foreach (var street in Combine(BrailaTownLayout.CountryRoads, BrailaTownLayout.FarSuburbStreets))
            {
                var side = 1f;
                for (var d = BillboardSpacing * 0.5f; d < street.Length; d += BillboardSpacing, side = -side)
                {
                    var p = street.At(d);
                    var offset = street.Width * 0.5f + 3f;
                    var x = p.X + p.TangentZ * offset * side;
                    var z = p.Z - p.TangentX * offset * side;
                    if (NearOtherStreet(street, x, z) || !IsClearForProp(x, z, 2.4f, blocks, null) || farms.Exists(f => f.Inflated(2f).Contains(x, z)))
                    {
                        continue;
                    }

                    content.Props.Add(new PortProp(PortPropKind.Billboard, x, z, Facing(x, z, p.X, p.Z), 1f, designs++));
                }
            }
        }

        static StreetSegment[] Combine(StreetSegment[] a, StreetSegment[] b)
        {
            var all = new StreetSegment[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        /// <summary>Poster columns stand along the cobbled and asphalt streets this far apart.</summary>
        public const float ColumnSpacing = 45f;

        static void AddPosterColumns(TownBlocks blocks, TownGreenContent content, ref int designs)
        {
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.Kind != StreetKind.Cobble && street.Kind != StreetKind.Asphalt)
                {
                    continue;
                }

                var side = -1f;
                for (var d = 20f; d < street.Length; d += ColumnSpacing, side = -side)
                {
                    var p = street.At(d);
                    var offset = street.Width * 0.5f + 1.4f;
                    var x = p.X + p.TangentZ * offset * side;
                    var z = p.Z - p.TangentX * offset * side;
                    if (!InTown(new TownRect(x, z, x, z)) || Lot.Contains(x, z) || NearOtherStreet(street, x, z) || Near(content.Props, x, z, 2.5f) ||
                        !IsClearForProp(x, z, 0.7f, blocks, null))
                    {
                        continue;
                    }

                    content.Props.Add(new PortProp(PortPropKind.PosterColumn, x, z, d * 7f, 1f, designs++));
                }
            }
        }

        /// <summary>The arrival drive's trail of flags spans the road this often, closer than the town's own bunting so it reads as a path.</summary>
        public const float TrailSpacing = 18f;

        // Flags and bulbs over the road all along BrailaTownLayout.ArrivalRoute, so the way to the lot is the one that is dressed up and turns
        // where the trail turns: a guide with no arrows and nothing in the lane (the boulevard's roundabouts stood in it).
        static void AddArrivalTrail(TownBlocks blocks, TownGreenContent content)
        {
            var route = BrailaTownLayout.ArrivalRoute;
            var n = 0;
            for (var i = 0; i + 1 < route.Length; i++)
            {
                var (ax, az) = route[i];
                var (bx, bz) = route[i + 1];
                var length = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                var tx = (bx - ax) / length;
                var tz = (bz - az) / length;
                for (var d = TrailSpacing * 0.5f; d < length - 4f; d += TrailSpacing)
                {
                    // A blocked spot (a crossing, a garden wall, a lamp) tries a little further along before it gives up.
                    foreach (var shift in new[] { 0f, 4f, -4f })
                    {
                        var x = ax + tx * (d + shift);
                        var z = az + tz * (d + shift);
                        var street = NearestStreet(x, z);
                        if (street.DistanceTo(x, z) > street.Width * 0.5f || Lot.Contains(x, z))
                        {
                            break;
                        }

                        // Poles stand right on the kerb line like the lamps, so the garden walls along the lanes leave room for them.
                        var span = (int)Math.Ceiling(street.Width + 0.6f);
                        if ((span % 2 == 1) != (n % 2 == 1))
                        {
                            span++; // odd spans carry bulbs: alternate flags and bulbs
                        }

                        var ok = true;
                        foreach (var s in new[] { -0.5f, 0.5f })
                        {
                            ok &= PoleFits(street, x + tz * span * s, z - tx * span * s, blocks, content);
                        }

                        if (ok)
                        {
                            n++;
                            content.Props.Add(new PortProp(PortPropKind.StreetBunting, x, z, (float)(Math.Atan2(tx, tz) * 180.0 / Math.PI), 1f, span));
                            break;
                        }
                    }
                }
            }
        }

        // Garden fences and walls line the lanes right at the kerb, so a pole may stand in one, like a post set into it.
        static bool PoleFits(StreetSegment street, float x, float z, TownBlocks blocks, TownGreenContent content) =>
            BrailaWater.IsLand(x, z) && !NearOtherStreet(street, x, z) && !Near(content.Props, x, z, 1f) && blocks.Buildings.TrueForAll(b => b.DistanceTo(x, z) > 0.3f);

        static StreetSegment NearestStreet(float x, float z)
        {
            var best = BrailaTownLayout.AllStreets[0];
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.DistanceTo(x, z) - street.Width * 0.5f < best.DistanceTo(x, z) - best.Width * 0.5f)
                {
                    best = street;
                }
            }

            return best;
        }

        /// <summary>Strings of flags or bulbs cross the cobbled and asphalt town streets this far apart.</summary>
        public const float BuntingSpacing = 22f;

        static void AddBunting(TownBlocks blocks, TownGreenContent content)
        {
            var n = 0;
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.Kind != StreetKind.Cobble && street.Kind != StreetKind.Asphalt)
                {
                    continue;
                }

                for (var d = BuntingSpacing * 0.5f + 7f; d < street.Length - 5f; d += BuntingSpacing)
                {
                    var p = street.At(d);
                    var bulbs = n % 2 == 1;
                    var span = (int)Math.Round(street.Width + 1.4f);
                    if ((span % 2 == 1) != bulbs)
                    {
                        span++;
                    }

                    var half = span * 0.5f;
                    var ok = InTown(new TownRect(p.X, p.Z, p.X, p.Z)) && !Lot.Contains(p.X, p.Z) && !Near(content.Props.FindAll(q => q.Kind == PortPropKind.StreetBunting), p.X, p.Z, 12f);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var x = p.X + p.TangentZ * half * s;
                        var z = p.Z - p.TangentX * half * s;
                        ok &= !NearOtherStreet(street, x, z) && !Near(content.Props, x, z, 1.5f) && IsClearForProp(x, z, 0.2f, blocks, null);
                    }

                    if (!ok)
                    {
                        continue;
                    }

                    n++;
                    content.Props.Add(new PortProp(PortPropKind.StreetBunting, p.X, p.Z, (float)(Math.Atan2(p.TangentX, p.TangentZ) * 180.0 / Math.PI), 1f, span));
                }
            }
        }

        // Café tables at the tavern, bakery and kiosk, crates at the warehouses, washing behind houses and cats on doorsteps.
        static void AddFrontLife(TownBlocks blocks, TownGreenContent content)
        {
            for (var i = 0; i < blocks.Buildings.Count; i++)
            {
                var b = blocks.Buildings[i];
                var front = b.Depth * 0.5f;
                var door = BuildingFacade.DoorX(b);
                switch (b.Kind)
                {
                    case BuildingKind.Tavern:
                    case BuildingKind.Bakery:
                    case BuildingKind.Kiosk:
                        var tables = 0;
                        // The streets run right past their fronts, so the tables stand beside the building, by the front corner first.
                        var beside = b.Width * 0.5f + 1.6f;
                        foreach (var (u, w) in new[] { (-beside, front - 1.3f), (beside, front - 1.3f), (-beside, front - 3.8f), (beside, front - 3.8f), (-beside - 2.6f, front - 1.3f), (beside + 2.6f, front - 1.3f) })
                        {
                            var (x, z) = Local(b, u, w);
                            if (tables < 3 && !Near(content.Props, x, z, 2.2f) && IsClearBeside(x, z, 0.9f, blocks))
                            {
                                content.Props.Add(new PortProp(PortPropKind.CafeTable, x, z, b.Yaw + 25f * tables, 1f, i + tables));
                                tables++;
                            }
                        }

                        break;
                    case BuildingKind.Warehouse:
                        foreach (var side in new[] { -1f, 1f })
                        {
                            var (x, z) = Local(b, side * (b.Width * 0.5f + 1.6f), front - 1.5f); // beside the front corner, the street runs past the front
                            if (IsClearBeside(x, z, 1.3f, blocks))
                            {
                                content.Props.Add(new PortProp(PortPropKind.CrateStack, x, z, b.Yaw, 1f, i + (side > 0 ? 1 : 0)));
                            }
                        }

                        break;
                    case BuildingKind.House:
                    case BuildingKind.Row:
                        if (b.Kind == BuildingKind.House && i % 5 < 2)
                        {
                            var (lx, lz) = Local(b, 0f, -front - 2.4f);
                            var (ax, az) = Local(b, -1.6f, -front - 2.4f);
                            var (bx, bz) = Local(b, 1.6f, -front - 2.4f);
                            if (IsClearForProp(lx, lz, 0.6f, blocks, null) && IsClearForProp(ax, az, 0.2f, blocks, null) && IsClearForProp(bx, bz, 0.2f, blocks, null))
                            {
                                content.Props.Add(new PortProp(PortPropKind.Laundry, lx, lz, b.Yaw, 1f, i));
                            }
                        }

                        if (i % 8 == 3)
                        {
                            var (cx, cz) = Local(b, door, front + 0.45f);
                            if (!Near(content.Props, cx, cz, 0.5f) && IsClearForProp(cx, cz, 0.15f, blocks, b))
                            {
                                content.Props.Add(new PortProp(PortPropKind.Cat, cx, cz, b.Yaw + (i % 3 - 1) * 30f, 1f, i));
                            }
                        }

                        break;
                }
            }
        }

        // Pigeons round the port square's monument and in front of every fourth bench.
        static void AddPigeons(TownGreenContent content)
        {
            var (mx, mz) = PortMonument;
            for (var i = 0; i < 3; i++)
            {
                var a = (40.0 + i * 110.0) * Math.PI / 180.0;
                var (x, z) = (mx + (float)Math.Cos(a) * 11f, mz + (float)Math.Sin(a) * 11f);
                if (OffStreets(x, z, 1f))
                {
                    content.Props.Add(new PortProp(PortPropKind.Pigeons, x, z, i * 50f, 1f, i));
                }
            }

            var benches = content.Props.FindAll(p => p.Kind == PortPropKind.Bench);
            for (var i = 0; i < benches.Count; i += 4)
            {
                var yaw = benches[i].Yaw * Math.PI / 180.0;
                var (x, z) = (benches[i].X + (float)Math.Sin(yaw) * 1.6f, benches[i].Z + (float)Math.Cos(yaw) * 1.6f);
                if (OffStreets(x, z, 1f))
                {
                    content.Props.Add(new PortProp(PortPropKind.Pigeons, x, z, i * 37f, 1f, i));
                }
            }
        }

        // Round bales in two corners of each farm yard.
        static void AddHay(TownGreenContent content)
        {
            var buildings = BrailaCountryside.FarmBuildings();
            foreach (var yard in BrailaCountryside.FarmYards())
            {
                foreach (var (x, z, yaw) in new[] { (yard.MinX + 1.8f, yard.MinZ + 1.8f, 0f), (yard.MaxX - 1.8f, yard.MaxZ - 1.8f, 90f) })
                {
                    if (buildings.TrueForAll(b => b.DistanceTo(x, z) > 2.2f) && BrailaWater.IsLand(x, z) &&
                        Array.TrueForAll(BrailaTownLayout.AllStreets, s => s.DistanceTo(x, z) > s.Width * 0.5f + 2f))
                    {
                        content.Props.Add(new PortProp(PortPropKind.HayBale, x, z, yaw, 1f));
                    }
                }
            }
        }

        static bool OffStreets(float x, float z, float radius) =>
            BrailaWater.IsLand(x, z) && Array.TrueForAll(BrailaTownLayout.AllStreets, s => s.DistanceTo(x, z) > s.Width * 0.5f + radius);

        // A café table or a crate stack may stand right beside a building: off the streets and other houses, clear of the plan's people.
        static bool IsClearBeside(float x, float z, float radius, TownBlocks blocks) =>
            OffStreets(x, z, radius) && blocks.Buildings.TrueForAll(b => b.DistanceTo(x, z) > radius) &&
            Array.TrueForAll(BrailaTownLayout.Spots, s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) > 2.5f * 2.5f);
    }
}
