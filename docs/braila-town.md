# Braila: the town plan

Decisions CH-4, CH-4a, CH-4b and CH-4c in `docs/decision-tree.md`; epic #403.

The lot sits in a suburb of Braila. The walkable town is about 200 x 200 m, with the lot in its south-west corner
and the town growing north and east. Coordinates are world metres; +Z is north and +X is east, and the lot's centre
is the origin.

```
 z
200 +------------------------------------------------------------+
    |                 OLD TOWN                    |              |
    |   church sq.    market sq. + clock tower    |   DANUBE     |
150 |   bakery street                             |   PORT       |
    |                                             |  quay, ware- |
100 |   lanes: owl house, creaky house            |  houses,     |
    |   fortune teller near the market            |  the bridge, |
 60 +------------------+  police station          |  Vasile      |
    |                  |  on the main road        |              |
 30 |   THE LOT        |                          |              |
    |  (60 x 60 m,     |   lanes: kiosk, tavern   |              | ~~ river
  0 |   fenced)        |                          |              |
    |                  |                          |              |
-30 +---[gate]---------+--------------------------+--------------+
    |     |  lane (fenced, 20 m)
-50 +=====|========= field fence ===================================
    |     |  the road in from the south, ~700 m over the fields
    |     |  (suburb houses, petrol station, police landmark, AR-6/AR-9)
    v
 -30           0          60                    140      170   x
```

| Place | Where | Status |
|---|---|---|
| The lot (front yard, big top, back yard) | x -30..30, z -30..30 | Built (today's yard) |
| Lot gate, on the south fence | x = -20, 16 m wide | Built (#410) |
| Road in | x = -20, from z ≈ -790 north to the gate | Built (#410, #412) |
| Field fence (edge of the playable fields) | z = -50 | Built (#410) |
| Police cell (until the station exists) | (-400, 0, 400), out of sight | Moved (#410); moves into the station with #409 |
| Lanes around the lot: kiosk, tavern, easter-egg houses | north and east of the lot | #405, #406, #408 |
| Old town: market square with the clock tower, bakery, church | z 100..200 | #405, #406, #408 |
| Danube port: quay, warehouses, bridge | x 140..200 | #405, #406, #408 |
| Police station | on the main road between the lot and the old town | #409 |
| Far backdrop: river, poplars, hills, rooftops | beyond the playable edge | #407 |

## Walking times

A player walks about 5 m/s and sprints faster; the truck does 10 to 15 m/s in town. A sale run (lot -> drop-off -> lot)
should take about 1.5 to 3 minutes on foot, so the far drop-offs sit 120 to 200 m from the lot, and the truck makes
them quicker.

## The drive in (CH-4c)

`RoadTripLevel` builds the arrival road along x = -20 from about z = -790 to the lot's south fence (z = -30). Braila
(the backdrop houses, the street ring and the clock tower) stands ahead the whole way. The arrival's drive phase ends
about 15 m before the field fence; when the trip finishes the truck stays where it stopped and the crew drives through
the gate to the parking field (`HireSpots.ParkZone`). A fenced lane (corrugated iron, like the lot's fence) joins the
road to the gate, and invisible walls round the fields keep players from walking off the edge of the world.
