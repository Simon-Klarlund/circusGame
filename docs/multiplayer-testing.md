# Multiplayer test checklist (1 to 4 players)

Issue #96. The game is built for 1 to 4 players. The rules were audited for 3 to 4 players in code
(decisions MP-1, MP-2 in `decision-tree.md`; engine-free rules covered by `FourPlayerTests`), but nobody has run
four real clients yet. Use this list for that.

## Setup

Four Windows builds on one PC (use the `Build Windows` artifact from a manual CI run), or two PCs with two builds each.

```
Game.exe -host -skipintro            # window 1 (host)
Game.exe -join 127.0.0.1             # windows 2, 3, 4  (use the host's LAN IP from another PC)
```

Add `-port 7777` if you changed the port. Drop `-skipintro` when you test the intro. Each window grabs the mouse, so
press Esc to release it and Alt+Tab. Expected: the Esc pause menu's Invite page shows "n/4 players are in." and the lobby lists the crew as "Player 1" to "Player 4".
A fifth client must be refused with "The game is full (4/4 players).".

## What to check, per system

| System | Check with 4 players |
|---|---|
| Spawn and colours | Four players spawn in a ring (about 4 m apart, facing the centre), not inside each other. Four different body colours: red, teal, mustard, violet. Names are "Player 1" to "Player 4". |
| Join and leave order | Player 2 leaves, a new client joins: it takes slot 2 (same colour and spawn spot). Nobody else is moved. |
| Look (wardrobe, O) | Each player changes the look; all four see all four. A player who joins late sees everyone's current look and sickness. |
| Day/night | HUD shows "x/4 asleep" at night. Three sleep (Z): night continues. The fourth sleeps: everyone wakes next morning. One awake player leaves while the other three sleep: the night is skipped. A late joiner at night is awake and stops a skip. |
| Wallet and phone shop (Tab) | All four see the same balance. Two players buy at the same time: money is only spent once per purchase and all four see the new items. A late joiner sees the balance and bought items at once. |
| Truck | One drives, three ride on the bed, a fifth action is refused. Driver leaves while driving: the truck rolls to a stop, a rider can take the wheel. A rider leaving frees the seat. Two players load and unload the tailgate crate at once. |
| Back room | Each of four players carries one item (G drops). Three players call one crew member each (Stefan Lazar, The Mouse, The Blind Man); the fourth cannot call anyone. Two players use the blending bowl and rolling table in turn. A player leaves holding an item: it lands on the workbench; their crew member goes to rest. |
| Intro | The intro advances when any player reaches the spot or talks to Stefan. A late joiner sees the current step, not step 1. |
| Show | Lobby: two players pick perform, a third is told "There are already 2 performers. <name> has to judge.". Start with 4: 2 perform (prep room), 2 judge (seats at the table, no overlap). One performer plus three judges also works. Judge cards and the judges' list show all names without overflow. A performer carrying the ladder leaves: the ladder falls. The last performer leaves: the show stops. Join mid-show: you stand in the yard without a role. Join on the result board: you get the board. |
| Stage builder | Four players place and remove parts; all see the same layout; a late joiner gets the whole layout. |
| Sickness | Smoke with two players: each gets only their own effects; late joiners see everyone's. |
| Host leaves | Clients land on the main menu with "The connection to the host was lost.". Host again and join again: no leftover state (wallet, items, show, back room). |

## Known limits and unsure points

- No automatic test runs four real clients; this list is the test.
- A client approved by the host but failing before it is connected might keep its slot until the next session
  (the slot is only freed in the disconnect callback). Not seen, only suspected.
- Clients keep the look of a player who left in memory until the session ends (harmless; client ids are not reused).
- Joiners in the middle of a show have no role and cannot take part until the next show.
- The back room, intro and day/night treat "any player" or "every player" as the crew; one idle player (alt-tabbed)
  blocks a night skip. That is by design (Q35 reading).
- Network quality is not simulated: test packet loss and latency separately.
