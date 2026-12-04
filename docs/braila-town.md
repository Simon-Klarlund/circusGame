# Braila: the town plan

Decisions CH-4, CH-4a to CH-4h in `docs/decision-tree.md`; epic #403, plan issue #404 (Peter/Claude, 2 Dec 2026).
This file is the layout every town issue (#405 to #412) builds against. Change a coordinate here first.

World metres, +Z north, +X east. The lot's centre is the origin, exactly where today's 60 x 60 m yard is, so the
existing lot code (`ShowArena`, `BackRoomLevel`, `HireSpots`, `LotSpots`) keeps its numbers. The playable town is the
200 x 200 m square x -30..170, z -30..170, with the lot in its south-west corner. Round it lies the open world (see "Open
world" below): an island of about 1.3 x 1.6 km inside a 2 x 2 km play area (x -1500..500, z -700..1300), ringed by water, with the Danube east of x = 168.

## Compact waterfront town (#496, CH-23)

Simon, 3 Dec 2026: Braila is one compact, cozy waterfront town round the old port's half circle. This section overrides the
positions in "Open world" and "Radial old centre" below where they differ; the lot, the old town and every plan spot in the tables keep
their numbers.

- **The centre is the fan on the river, south-east of the lot:** port square (cobble half disc, r 35) at (150, -150) on the quay road,
  three rings (r 40 / 74 / 108, 10 m cobble then 8 m asphalt) and five radials (120, 150, 180, 210, 240 degrees). The 180 degree radial is
  the 20 m Boulevard along z = -150 (x 42..110) with its trees, lamps, flower beds and two roundabouts (rings 2 and 3). The quay road runs
  on south past the fan (x = 150, z -258..14, no plots of its own). The fan keeps clear of a lot of 120 x 120 m (x, z -64..64).
- **Everything else stands west and north of it:** the lot north-west; the old town north (unchanged); the port and mill just north of the
  old town (x 92..146, z 172..366: mill 7 to 14 m, chimney (136, 201) 28 m, six silos 16 m at z 260/271, elevator, cranes at z 262/300/340);
  the south suburb west of the fan and south of the lot (x -156..56, z -236..-66: the circus road along z = -150 to x = -150, the circus lane
  along x = -20, south lanes A (z = -100) and B (z = -200) and two cross lanes); new suburb lanes north-west of the lot (Lane E at z = 100 to
  x = 28, Lane F at z = 140 to x = 14, the Field road and the Ridge road at z = 175 all grow plots); the 14 farms on the west farm road
  (x = -220, z -290..60) and the south farm road (z = -290, x -220..130).
- **One family of sizes:** neoclassical fronts 11 to 16 m wide, 9 to 11 m deep, 3 storeys (10.8 m); port houses 8 to 11 m wide, 2 to 3
  storeys; suburb houses 7 to 10 m wide, 1 to 2 storeys, 2 m from the lane, 0.8 m apart. The clock tower (36 m) and the church tower stay
  the tall landmarks. 616 buildings in all (was 469), all within x -246..156, z -280..359.
- **The drive in:** see "The drive in" below.
- **NPCs round the town:** Vasile fishes off the quay by the port square (164, -162); Petru plays on the port square (126, -132); Rodica
  stays by the bakery.
- **Next step (same issue):** the lot doubles to 120 x 120 m, with the tent, ring, benches, prep room, booth, back room and caravan at twice
  the size. What stands on that ground today (Lane A, part of Lane B, the kiosk, the owl house, two poster boards, the west suburb ring's
  east end) moves then.

## Connected streets and greens (Simon, 5 Dec 2026)

- **No dead-end streets in town:** the South-east lane runs on to the quay road (x 150), the West lane goes south to South lane A (z -100), Lane E runs
  on to Lane B (x 45), the Suburb cross west goes north to the West track (z 44), the quay road south runs down to the south farm road (z -290) and
  the farm road east to it, and a new Port end street (z 360, x 96..150) closes the port's grid. Alleys A1 and A2, Lane F (church row) and the
  West farm road stay dead ends on purpose.
- **Greens:** open ground between houses is lawn; bigger patches are little parks with a low hill, trees, benches and flower beds. Houses get
  flower pots by the door and the streets get lamps (`TownGreens`).

## Districts (CH-4e)

- **The lot** (x -30..30, z -30..30, fenced): front yard in the south half (ticket booth, poster boards, truck on
  arrival), the big top at the ring centre, back yard in the north half (back room, caravan, truck night parking).
  Gates: the south gate for the road in (x = -20, built, #410) and a new east gate to the town at (30, 14).
- **Lanes around the lot:** Lane A runs west-east at z = 44 north of the lot, Lane B north-south at x = 45 east of it.
  Low houses with gardens, the kiosk at (50, 8), the tavern at (110, -10) and the owl and creaky easter-egg houses.
- **Main road (Strada Mare):** from the east gate along z = 14 to the port at x = 150. The **police station** stands on
  it at (90, 22), so the bear's beat starts there.
- **Old town (north, a small centre in the demo):** market square x 80..120, z 90..130 with the clock tower on its north
  edge; the bakery street runs west from the square at z = 104; the church square lies north-west at x 30..62,
  z 112..148.
- **Danube port (east):** quay road at x = 150, quay edge at x = 168, warehouses x 128..145, z 24..80, and the bridge
  over the quay at z = 92 where the dock worker waits "under the bridge". Vasile fishes off the quay.
- **Outskirts:** fields south of z = -30 and west of x = -30. The road in comes from the south along x = -20 (built).

## Top-down map

One column is 5 m and one row is 10 m, so a letter can be up to 5 m off its true spot; the tables hold the real numbers.
`=` is a street you can drive, `:` a lane or alley, `|` and `-` the lot's fence. The river is east of the right edge.

```
 170 
     
 150 
                    +
 130                           K
                    2
 110                :          M
                    : ::b:::
  90                :  f       :         3
                    :          :         =
  70                :          :         =
        o           :          :         =
  50                :          :     W   =  V
     ::::::::::::::::          :         =
  30 |--C--------|  :          :         =
     |        P  |  :        X :         =
  10 |     T     G==:k========1:==========
     |           |
 -10 |     B     |       h       t
     |           |
 -30 |-S---------|
           |         |         |         |    
     -30       20        70        120       170   x (m)
```

T tent, C caravan, P truck night park, B ticket booth, G east gate, S south gate, X police station, 1/2/3 drop-offs
(bakery, church, bridge), K clock tower, M market square, + church, b bakery, V Vasile, o owl house, h creaky house,
f fortune teller, k kiosk, t tavern, W warehouses.

## Coordinates of every placed spot

"Today" is the position in the current code; "Plan" is where it goes. Spots with no change keep their code.

| Spot | Today | Plan (x, z) | Moved by |
|---|---|---|---|
| Lot centre, fence | walls at +-30 | (0, 0), x/z +-30 | unchanged |
| South gate (road in) | x = -20 | (-20, -30), 16 m wide | built (#410) |
| East gate (new) | none | (30, 14), 8 m wide, truck-wide | #405 |
| Road in, field fence, arrival stop | x = -20, z -790..-30, fence z = -50, stop z = -65 | unchanged | built (#410, #412) |
| Arrival parking field (`HireSpots.ParkZone`) | (-21, 5) | unchanged | - |
| Stefan walks in (`HireSpots.Entrance`), landlord | (-26, -22), (-22.5, -19.5) | unchanged | - |
| Tent spot, ring centre (`ShowArena.RingCenter`) | (0, 12) | unchanged | - |
| Ticket booth (`ShowArena.TicketBoothSpot`) | (-0.6, -5.0) | unchanged | - |
| Prep room centre | (-11.5, 12) | unchanged | - |
| Back room centre (`BackRoomLevel.Center`) | (0, 24.75) | unchanged | - |
| Caravan parked (`CaravanView.ParkedSpot`) | (-14, 25) | unchanged | - |
| Truck on arrival (`GreyboxLevel.TruckPosition`) | (-12, -4) | unchanged | - |
| Truck night parking, back yard | none | (14, 24) | #405 |
| Poster board 1 | (12, -22) | (12, -22), front yard | unchanged |
| Poster board 2 | (-20.5, -16) | (-27.5, -16), front yard | moved out of the arrival lane (#494) |
| Poster board 3 | (-20.5, 22.5) | (36, 20), outside the east gate | #408 |
| Poster board 4 | (20.5, 25) | (50, 38), kiosk corner of Lane B | #408 |
| Poster board 5 | (14, 27) | (84, 98), market square | #408 |
| Drop-off 1, nervous baker, on the bakery street in front of the bakery | (-26.5, -26.5) | (59, 103) | #408, moved from (96, 6) |
| Drop-off 2, old lady by the church | (26.5, -26.5) | (46, 120) | #408 |
| Drop-off 3, dock worker under the bridge | (26.5, 6) | (150, 90) | #408 |
| Vasile the fisherman (`TownsfolkCatalog`) | (10, -22) | (166, 52), on the quay | #408 |
| Rodica the baker | (-3, -20) | (66, 108), bakery street | #408 |
| Petru the accordion player | (18, -14) | (108, 98), market square | #408 |
| Owl house (night door), door +3.5 x | (-24, 18) | (-16, 56), Lane A | #408 |
| Creaky house (plate), door -3.5 x, plate z -4.5 | (24, 20) | (72, -12), south-east lane | #408 |
| Fortune teller, door +3.5 x | (-24, -12) | (58, 88), lane west of the market | #408 |
| Kiosk, tavern | none | (50, 8), (110, -10) | #406 |
| Police station, door | none | (90, 22), door (90, 18) | #409 |
| Police cell and release spot | (-400, 0, 400), (0, -12) | inside the station at (92, 25) (station footprint x 84..96, z 20..29); release at the door (90, 18) | #409 |
| Bear's beat (`PoliceTuning.PatrolRoute`) | yard ring +-24 | see below | #409 |
| Clock tower (`BrailaLandmarks.ClockTowerPosition`) | (-8, 60) | (100, 128) | #406 |
| Church building | none | (46, 138) | #406 |
| Bakery building | none | (66, 100) | #406 |
| Church square marker (phone map) | none | (53, 125), open square in front of the church | #411 |
| Bridge deck | none | z 88..96 across the quay road at x = 150 | #406 |
| Warehouses | none | x 128..145, z 24..80 | #406 |

Bear's beat (a loop starting at the station): (90, 18), the east gate (36, 14), Lane B corner (45, 14), up Lane B to
(45, 104), east along the bakery street to (58, 104) and back, down to (45, 14), east to the crossroads (100, 14),
(96, 14), and back to the station. The port and the bridge are not on it, the bakery drop-off is, and the church
drop-off (46, 120) is only sometimes in sight. Poster boards outside the lot face the nearest street.

## Movement (CH-4f)

You walk along streets. Gardens are fenced, houses are solid, and low walls close the blocks, so there is no free
roaming across every garden. Streets are 8 m wide on the main road and the quay and 5 m on lanes. Two alleys are
shortcuts: A1 from the end of Lane A (45, 44) east to (60, 44) and north to (60, 86), and A2 from the main road at
(130, 14) north behind the warehouses to the quay road at (130, 80). The market and church squares are open.

## Drop-offs and risk (CH-4g, #384)

| Drop-off | Place | Distance on foot from the back room | Risk | Pay (suggested, set in #384) |
|---|---|---|---|---|
| 1, nervous baker | bakery street, in front of the bakery | 124 m + 50 m | close, on the bear's beat | highest (x1.5) |
| 2, old lady by the church | church square, up Lane B | 171 m + 50 m | in between, the beat reaches Lane B | middle (x1.25) |
| 3, dock worker | under the bridge on the quay | 246 m + 50 m | safe, off the beat, but far | base (x1.0), the truck makes it quick |

## Walking times

Player speed is 4 m/s walking and 6.5 m/s sprinting (`FirstPersonPlayer`); a sale takes about 30 s at the drop-off.
The 50 m is the walk from the caravan to the east gate. Round trip = 2 x path / speed + 30 s.

| Run | Path one way | Walking | Sprinting | By truck |
|---|---|---|---|---|
| Back room to the east gate | 50 m | 13 s | 8 s | - |
| Drop-off 1 (bakery) | about 170 m | 1 min 57 s | 1 min 24 s | not worth it |
| Drop-off 2 (church) | 221 m | 2 min 20 s | 1 min 38 s | about 1 min 20 s |
| Drop-off 3 (bridge) | 296 m | 2 min 58 s | 2 min 01 s | about 1 min 36 s |

The goal of 1.5 to 3 minutes holds for all three on foot (the bridge is right at the top, which is why the truck matters there). The truck column assumes 8 m/s on average through town from the night parking (14, 24). Crossing the whole town corner to corner is about 60 s on
foot. Everything hangs on the east gate, 19 m from the night parking.

## Order of the sub-issues

1. **#404** this plan. Nothing moves in code.
2. **#405 Terrain:** ground for x -30..170, z -30..170, the bank to the river, street surfaces, the east gate in
   `GreyboxLevel`, the truck night parking. Replaces `BrailaBackdrop`'s inner ring where streets now run.
3. **#406 Houses and blocks:** solid houses, fences, lanes, kiosk, tavern, bakery, church, warehouses, bridge, the clock
   tower moves to (100, 128) (`BrailaLandmarks`). Replaces the decorative ring.
4. **#408 Place people and spots:** `TownsfolkCatalog`, `EasterEggLocations`, `DropOffLevel`, `LotSpots.PosterSpots`;
   update `TownsfolkTests`, `EasterEggTests`, `LotSetupTests`. Needs #405 and #406.
5. **#409 Police (done):** `PoliceTuning.PatrolRoute`, station building, cell moves from (-400, 400) into it (`PoliceCellLevel`);
   update `PoliceTests`. Needs the streets from #406.
6. **#411 Phone map:** `MapProjector` bounds from the 60 m yard to the 200 m town, new landmarks, `MapTests`. Needs the
   final positions from #408 and #409.
7. **#407 Far backdrop:** hills, river, poplars and haze beyond the edge; independent of the above after #405.
8. **#410 Road in** and **#412 the drive** are built as far as the road, gate and drive (#413); #412's last part, the
   town ahead of you, needs #406 and #407.

## The drive in (CH-4c, #496)

There is no road in any more. After the city flyover the truck starts on the port square at (130, -150) facing west, drives
down the Boulevard and the circus road along z = -150, turns north at x = -20 and drives up the circus lane to the lot's
south gate (`BrailaTownLayout.ArrivalRoute`, an L of about 270 m). The trip measures progress along that route; the drive
phase ends after 240 m (`RoadTripTuning.ArriveRoadMeters`), just short of the fenced lane (corrugated iron) that joins the
circus lane to the gate, and Viorel's call rings as the drive starts. When the trip finishes the truck stays where it
stopped and the crew drives through the gate to the parking field (`HireSpots.ParkZone`). The causeway over the south
water keeps its deck, a barrier at its far end and the road block, but no road leads to it from the mainland.

## Open world (2 x 2 km, #442)

Braila is an open island, not a walled town. Everything in the tables above stays exactly where it is.

- **Play area:** x -1500..500, z -700..1300 (`BrailaTownLayout.Area*`). The island (`BrailaWater.LandMinX..LandMaxX`, `LandMinZ..LandMaxZ`)
  is x -1300..168, z -500..1130. `BrailaTownLayout.IsWalkable` = `BrailaWater.IsLand`.
- **Water border (data in `BrailaWater.Bodies`):** the Danube east of the quay (x 168..300 and on to the far bank), a north channel, a
  salt lake west (x -1500..-1300) and a south channel (z -640..-500). The water is drawn at y = -1.2 with no collider; 8 m high invisible
  shore walls stand 0.5 m outside the land on the west, north and south edges, the quay rail and the bank collider hold the east, and the
  safety net (floor at y = -30) catches the rest. The ring is closed except one gap.
- **Causeway:** the road in crosses the south channel on a 16 m wide causeway (x -28..-12, z -640..-500) with concrete piers, a rail and
  invisible 4 m parapets. It is the road-in asphalt of `RoadTripLevel`, so the arrival drive is unchanged. The road block (boom gate, police
  car, cones) stands on it at z = -570 (`BrailaCountryside.RoadBlockZ`).
- **Old centre (x -22..146, z 145..534):** a radial plan round the old port (#461, see "Radial old centre" below), lined with 3 to 4 storey
  neoclassical facades (arcade, pilasters, cornice, pediment, pastel walls, grey metal hip roofs).
- **Danube promenade:** the quay road x = 150 runs north to z = 900; trees at x = 158, lamps at x = 165, from z = 140 to 895.
- **Mill and port (x 92..146, z 534..912):** the old mill (three brick blocks and a 46 m chimney at (136, 572) that smokes), six grain silos
  (x 116/127/138, z 690/701), a grain elevator, four port cranes (x = 162, z 660/735/820/880), pontoons at x = 171.5 and moored boats
  (static) at x 176..182, and a suspension bridge silhouette far north at (234, 1450). `BrailaExpansion` holds the places, `PortMeshes` the meshes.
- **Suburb and country:** the suburb ring west of the lot stays; a far suburb with three lanes at x -346..-154, z 214..316; country roads
  (Suburb link, Far west track, West bridle road, Salt lake road, North ring road, Field road north, North track); 14 farms; fields and
  groves in a grid that skips roads, farms, the centre, the port and the shore band; shore trees along the water.
- **The map:** the phone map shows the whole area with every water body; new districts OLD CENTRE, BOULEVARD, MILL, PORT NORTH,
  FAR SUBURB and SALT LAKE. The bear's beat stays in town.
- **Performance:** one combined mesh per grove or avenue patch, fields combined per material and 400 m cell, houses and props in
  `BrailaHouses`' static batch, each with a one-level LODGroup (`DistanceCull`: sheds 350 m, houses and props 950 m, lamps 400 m);
  fog ends at 900 m (camera far clip 1000 m).

## Looking like Braila (#449)

Reference: the pedestrian boulevard (cream, ochre and white neoclassical fronts, pilasters, balconies, arched ground floors, grey metal and
red tile roofs with dormers, a corner building with a grey dome, tree rows, cast-iron lamps, flower beds, painted paving), the dusk and night
photos (lit facades, lamp pools) and the map (a radial plan: semicircular streets round the old port, radial streets fanning out).

- **Houses have relief close up.** Every house, row house, tavern, bakery and neoclassical front has a detailed mesh (windows with surround,
  casement frame, mullions, sill and a lintel, pediment or arch; string courses; gutters and downpipes; dormers on roofs with room for them;
  chimney pots; a hooded door with panels and steps) and a simple one (the old look). The detailed one is drawn inside 130 m, the simple one
  to 950 m, then nothing (`DistanceCull.ApplyLod`; the walls and awning are the same in both). Budgets: ordinary house up to 3000 triangles
  (about 1000 to 1500 typical), neoclassical front up to 6500 (about 3500 to 4500), simple versions keep the old 1200 / 2000.
- **Neoclassical front (old centre):** rusticated piers and round-headed shop openings with keystones on the ground floor, pilasters, pediments
  and arches on the upper windows, balconies with railings on the first floor, string courses, a stepped cornice with modillions, a central
  pediment with a round window, standing-seam roof (grey metal, or red tile on some), dormers and gutters. About one in eight wide fronts is a
  corner building: a round turret with windows and a grey onion dome on the front-right corner. Every other front has a striped shop awning.
- **Lit at night:** the old centre's windows and arches light up like the houses (`BuildingFacade.LitWindows`); the cast-iron lamps (base,
  collared shaft, scroll arms with small lanterns, big lantern) glow at the lantern and throw a soft pool on the ground from dusk to dawn.
- **Roundabouts and flower beds:** on the boulevard's crossings with rings 2, 3 and 4 (x 73, 37 and 0 on z = 340) a roundabout of
  painted concentric paving rings in a polar checker (the radial plan in miniature), a curbed flower bed with tufts and an obelisk (only the
  obelisk is solid). Flower beds line both tree rows between the lamps.
- **Not done:** landmarks (church, tower, warehouses, mill) and the far suburb keep their old meshes; side walls and backs of the neoclassical
  fronts have no relief (the plots nearly touch, so only end plots show them).

## Radial old centre (#461)

Reference: the map of real Braila (concentric semicircles round the old port, radial streets fanning out) and the pedestrian boulevard photos.
The extension north of the original town box (nothing inside x -30..170, z -30..170 and no plan spot moved) is laid out like that.

- **Centre of the fan:** (150, 340) on the quay road, the Danube to the east. Everything is a half disc on the land side (angles 90 to 270 degrees).
- **Old port square:** a cobbled half disc of radius 35 against the quay (`Port square`), open ground, no houses.
- **Four rings** (semicircular boulevards, radius 40 / 77 / 113 / 150, 10 m cobble then 9 m asphalt): each starts and ends on the quay road
  (x = 150; ring 1 reaches z 300..380, ring 4 z 190..490). Ring 4 meets the Ridge road at (30, 430), so the road network stays connected.
- **Seven radials** from ring 1 to ring 4 at 105, 130, 155, 180, 205, 230 and 255 degrees (7 m asphalt). The one at 180 degrees is the
  20 m pedestrian **Boulevard** along z = 340 (x 0..110): tree rows at z 332.5 and 347.5, cast-iron lamps on the kerbs, painted pavement
  (six stripes along it, a cream band every 24 m), flower beds, and a roundabout where it crosses rings 2, 3 and 4.
- **Plots:** neoclassical fronts 14 to 22 m wide and 10.5 to 12.5 m deep along both sides of every ring (not the plaza side of ring 1) and radial,
  turned to look back at the street (any yaw), 1 m from the kerb (a little more on the inside of a bend, where a straight front bulges towards the
  street). Wide fronts at a ring/radial crossing get the corner turret and dome of #458 when their front-right corner stands there. Plots that
  would touch a street, the square, each other or the quay road are skipped, so the wedges between streets stay open in places.
- **Ground:** each ring and radial is a generated flat strip (3 m steps) with a lighter kerb strip down each side, same heights as the old boxes.
- **Map:** the phone map draws rings and radials as a chain of squares along the centre line; new district labels OLD PORT, BOULEVARD, OLD CENTRE.
- **Budgets (unchanged from #458):** the same house meshes, LOD (detailed inside 130 m, simple to 950 m), static batching and cull distances;
  the centre stays at roughly 70 to 100 fronts plus the quay road's plots (tests cap the Neoclassical count at 260).
- **Not done:** the quay road's west side still has axis-aligned plots; houses are boxes turned to any angle, so the backs of fronts at the
  inside of a bend can show a gap; no street lamps or trees along the rings; the south edge of the old centre (z 145..190) is open ground.
