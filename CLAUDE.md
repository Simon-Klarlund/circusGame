# Claude instructions

Read and follow [AGENTS.md](AGENTS.md) as well as this file. AGENTS.md is the source of truth for
the repo layout, packages, Unity git rules (meta files, LFS, YAML merge), branches, CI checks and
branch protection. This file adds what the game is, how code should look, and how to check your
work. Don't copy AGENTS.md content in here; update AGENTS.md instead and link to it.

@AGENTS.md

## What the game is

**Circus & Cigarettes** is a first-person co-op "friend-slop" game for 1 to 4 players, made by
two developers (Peter and Simown) and aimed at Steam, with no deadline.

- **The red thread:** by day you run a travelling **freakshow**; by night the ring becomes an
  **illegal cigarette factory**. The show earns reputation and launders the money; the factory
  pays for growth (gear, tent, truck, new crew). "The show is what people see. The factory is
  what you earn."
- **Frame:** the crew owes a tobacco baron and tours Europe to pay it off, with the finale in
  Aarhus.
- **Demo = Braila (Romania) only**, about a 4-hour chapter. You arrive broke and meet the
  bearded lady **Stefan Lazar** (the first artist) next to her rusty truck. You leave Braila when
  the truck is level 2, the crew is level 3 and the first debt payment is made.
- **Day:** the players don't perform; the freaks they hire (Stefan first) do. At the planning
  bench the players fill a 30-second timeline with each freak's moves; every move costs time and
  energy and tired freaks have less, so the best moves alone can't fill the show (SP-1 to SP-6).
  The audience rates it. Cigarettes are one card in a show, not the whole mechanic.
- **Night:** crew members staff stations (dry, blend, roll, pack) and get tired; the truck sells
  at drop-off points in town. Blends have effects on the smoker. Tobacco only: cigarettes and
  maybe cigars, no snus, no real or invented drugs.
- **Risk:** carrying illegal goods can get you caught by the police bear: lose inventory and
  money, spend the night in jail, no show. Early pickpocketing has the same risk.
- **Other:** day and night are 20 minutes each; unique abilities (12-slot inventory, common /
  rare / legendary) come from NPCs, deliveries and easter-egg houses.
- **Look:** grubby charm, low-poly with soft rounded edges and warm light. Never 8- or 16-bit
  pixel art.

Milestones (the GitHub milestones are the source of truth): M1) grey-box skeleton where
players walk around together over LAN / direct IP (done), M2) first successful show with Stefan
Lazar (prep room, act, audience, score; `docs/milestone-2.md`), M3) first night: roll and sell
cigarettes in the back room and from the truck so money comes in, M4) the coupling: money from
the night buys things that make the next show better, and a blend can be smoked on stage,
M5) the Braila demo (the whole ~4-hour chapter), M6) after the demo. The stage editor (Q41)
comes after M2. The backlog is GitHub issues (epics with sub-issues, milestones M1 to M6) on
the "Circus & Cigarettes" GitHub Project board.

Design decisions are listed in `docs/decision-tree.md` (details on the scope page the team
keeps); update that file in the same PR as any new decision (see AGENTS.md). When a task touches
game design and the issue doesn't say how it should work, ask instead of inventing it. Don't
build features that the scope has cut: fairground stalls, customs checks and night raids.

## Language

- Player-facing text (menus, prompts, status messages, dialogue) is **English** (CH-1, Peter 2026-12-01). Older code still has Danish strings; translate them when you touch them.
- Code, identifiers, comments, log messages, commit messages and repo docs (like this file) are
  **English**. Design and milestone notes in `docs/` may be Danish.

## Code style

Follow the style already in `Assets/Scripts/`, which is Unity's own C# convention:

- Runtime code lives in the `CircusGame.Runtime` assembly under `Assets/Scripts/Runtime/`, one
  folder per area (`Bootstrap/`, `Networking/`, `Player/`, `World/`, `UI/`, ...) with a matching
  namespace (`CircusGame.Networking`, ...). Tests go in a test assembly under
  `Assets/Scripts/Tests/` (`EditMode/` now, `PlayMode/` when needed). A new area that needs its
  own dependencies gets its own `.asmdef`.
- One public type per file, file named after the type. Allman braces, 4 spaces, block-scoped
  namespaces.
- Private fields: `m_Name`; static private fields: `s_Name`; constants and public members:
  `PascalCase`. Leave out the `private` keyword. Mark classes `sealed` unless they are meant to
  be inherited. Expose inspector fields with `[SerializeField]` on private fields, not public
  fields.
- Keep game rules in plain C# classes with no `MonoBehaviour` or Netcode dependency where
  possible (like `PlayerSlots`, `DayNightClock`). Rules that need nothing from `UnityEngine`
  (not even `Vector3` or `Mathf`) go in the `CircusGame.Logic` assembly under
  `Assets/Scripts/Logic/` (same area folders and namespaces as Runtime), with their tests in
  `Assets/Scripts/Tests/Logic/`. Those tests run with plain `dotnet test` in about a minute
  and are the test gate for PRs into `dev`; Unity tests only run for PRs into `main`. Logic
  code must not reference Runtime (the assembly has `noEngineReferences`). `MonoBehaviour`s
  and `NetworkBehaviour`s stay thin and call into them.
- Add an XML `<summary>` to public types and to anything whose purpose isn't obvious; comments
  explain why, not what.
- **Networking:** Netcode for GameObjects, client-server, the host is server and player. Player
  movement is owner-authoritative; everything else that changes shared game state (money,
  inventory, score, stations) is decided on the server and replicated with `NetworkVariable`s or
  RPCs. Never trust a client for money or score. Only `SessionService` starts, joins or leaves
  sessions, and connection types plug in through `IConnectionMethod`. Design for 4 players and
  test with 2.
- Input goes through the Input System actions in `Assets/InputSystem_Actions.inputactions`, not
  the old `Input` class.
- Reset static state in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`
  method, because Enter Play Mode options can skip domain reload.
- Don't add packages or upgrade the Editor as a side effect. If a task needs a new package, say
  so, add it to `Packages/manifest.json` in its own commit and commit the updated
  `packages-lock.json` once Unity has resolved it.

## Checking your work

Always say in the PR which of these you actually ran. Don't claim something compiles or passes
if you couldn't run it.

1. **Repo hygiene** (always, works anywhere): `bash .github/scripts/repo-hygiene.sh` from the
   repo root must exit 0. It catches missing or orphaned `.meta` files, committed cache folders
   and binaries that aren't LFS pointers.
   **Logic tests** (always, works anywhere with the .NET 8 SDK): `dotnet test DotNet/CircusGame.Logic.Tests`.
2. **Compile and tests with a Unity Editor** (on a machine with Unity 6000.6.11f1 installed, for
   example a desktop session in the repo folder). Close the Editor first, then:
   ```
   Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
   Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml -logFile Logs/playmode.log
   ```
   On Windows the Editor is usually
   `"C:/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe"`. Compile errors show up in
   the log as `error CS....`; the XML holds the test results. `Logs/` is ignored by git.
3. **Without a Unity Editor** (cloud sessions): you can't compile against Unity here. Keep logic
   in plain C# so it can be reasoned about and tested, review Unity API usage carefully, and
   state in the PR that the code was not compiled in Unity. CI (`Unity tests`, `Build Windows`)
   is then the first real compile; read its results before calling the work done.
4. **Multiplayer changes:** describe how to test with two players (two PCs, or two Windows
   builds on one PC with `-host` and `-join 127.0.0.1`) and what to look for.

Scenes, prefabs and materials written by hand as YAML have never been opened by Unity. Say so in
the PR, and expect Unity to rewrite some fields (for example Netcode's `GlobalObjectIdHash`) the
first time it opens them; those changes should be committed.

## Working on a task

- Branch from `dev`, open the PR into `dev`, and link the issue it implements. Keep a PR to one
  issue or one milestone step.
- Every new file or folder under `Assets/` needs its `.meta` in the same commit. If you create
  assets without Unity, generate a fresh random 32-hex-character `guid` for each `.meta` and
  never reuse one.
- Don't edit `Assets/`, `Packages/` or `ProjectSettings/` while the Unity Editor has the project
  open, and don't edit a scene or prefab that someone else is changing in an open PR.
