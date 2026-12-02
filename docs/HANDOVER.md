# Handover: Circus & Cigarettes

Status 1 Dec 2026 (late evening, CET). Written for whoever picks the project up next: a new
Claude session, a new collaborator, or Simon and Peter after a break. It is a snapshot, so check
GitHub for anything newer than this date. The rules themselves live in [AGENTS.md](../AGENTS.md)
and [CLAUDE.md](../CLAUDE.md); this file points to them instead of repeating them.

## 1. The game in one minute

**Circus & Cigarettes** is a first-person co-op "friend-slop" game for 1 to 4 players, made in
Unity by two developers, **Simon** (GitHub `Simon-Klarlund`) and **Peter** (`peterfpo`), for
Steam, with no deadline.

- By day the crew runs a travelling **freakshow**; by night the ring becomes an **illegal
  cigarette factory**. The show earns reputation and launders money; the factory pays for growth.
- The crew owes a tobacco baron and tours Europe to pay him off; the finale is in Aarhus.
- **The demo is Braila (Romania) only**, about 4 hours. You arrive broke, meet the bearded lady
  Stefan Lazar, and leave when the truck is level 2, the crew level 3 and the first debt
  payment is made.
- Look: grubby charm, low-poly with soft edges and warm light. Never pixel art.

Where the design lives:

| What | Where |
|---|---|
| Every design decision (decided, open, waiting), in Danish | [docs/decision-tree.md](decision-tree.md) |
| The scope page with the reasons behind decisions | https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7 |
| Interactive version of the decision tree | https://claude.ai/artifact/N3Nfi4WaE1vgeRbxN3LyPU |
| Original design doc | `Circus and Cigarettes.docx` in the Claude project files |
| Chapter 1 (main menu, arrival, building the lot, first show) | [docs/chapter-1.md](chapter-1.md), polish list [docs/chapter-1-polish.md](chapter-1-polish.md) (POL-1 to POL-43) |
| Milestone specs | [milestone-1.md](milestone-1.md) to [milestone-4.md](milestone-4.md) |
| Economy and prices | [docs/economy.md](economy.md), [docs/phone-shop.md](phone-shop.md) |
| Tour cities, art direction, stage builder | [cities.md](cities.md), [art-direction.md](art-direction.md), [stage-builder.md](stage-builder.md) |
| Testing with 2 to 4 players | [docs/multiplayer-testing.md](multiplayer-testing.md) |

## 2. Project rules (read these first)

1. **Every decision goes in `docs/decision-tree.md`**, in the same PR that makes it, with a
   reference id (like `M2-3`, `LOT-4`). Choices Claude made on its own are marked
   "Claudes valg (kan rettes)" so the team can overrule them.
2. **Every GitHub issue belongs to Simon or Peter.** Claude only works on issues assigned to
   Simon and never touches Peter's issues or Peter's open PRs.
3. When a task touches game design and the issue doesn't say how it should work, **ask** instead
   of inventing it. Don't build what scope has cut: fairground stalls, customs checks, night raids.
4. Branch from `dev`, open the PR into `dev`, link the issue. One issue or milestone step per PR.
   Simon's standing rule: merge a PR into `dev` once its checks are green.
5. Player-facing text is **English** (CH-1). Older code still has Danish strings: translate them
   when you touch them. Code, comments and commits are English; design notes in `docs/` may be Danish.
6. For Claude sessions: use smaller models (Sonnet, Haiku) for simple jobs such as merging PRs,
   small conflicts, closing issues and lookups; keep the larger models for features and architecture.

## 3. Repo, branches and CI

- Repo: `simon-klarlund/circusgame`. Unity **6000.6.11f1** (Unity 6.6), URP, Input System,
  Netcode for GameObjects on Unity Transport. Git LFS is required.
- The Unity project is at the repo root. Code is split in two assemblies:
  - `Assets/Scripts/Logic/` (`CircusGame.Logic`): engine-free rules, no `UnityEngine` at all.
    Tests in `Assets/Scripts/Tests/Logic/`, runnable with plain `dotnet test`.
  - `Assets/Scripts/Runtime/` (`CircusGame.Runtime`): thin MonoBehaviours and networking that
    call into Logic. One folder per area (Show, Night, Police, Travel, Lot, ...).
  - AGENTS.md's "Code notes" section has a paragraph for every system: read the one for the area
    you are about to touch.
- Branches: feature branch → PR into **`dev`** → release PR `dev` → **`main`**. `main` is
  protected; `dev` is not, but still only takes PRs.
- CI (`.github/workflows/ci.yml`):
  - PRs into `dev`: Repo hygiene + **Logic tests** (`dotnet test`), about 1 minute. Unity does
    **not** compile anything on `dev` PRs.
  - PRs into `main`, pushes to `main` and manual runs (Actions → CI → Run workflow): also
    **Unity tests** and **Build Windows** (about 11 minutes). A manual run on any branch uploads
    a Windows build as an artifact, kept 14 days. Use that to play-test a branch.
- Local checks you can always run: `bash .github/scripts/repo-hygiene.sh` and
  `dotnet test DotNet/CircusGame.Logic.Tests`.

## 4. Running the game

- **In the Editor:** open `Assets/Scenes/Greybox.unity` and press Play. The whole level is built
  in code by `GameBootstrap`; most systems install themselves through `*Installer` classes after
  the scene loads.
- **Windows build:** File → Build Profiles → Windows, build into `Builds/` (ignored by git).
  Command-line switches:
  - `-host` hosts at once and skips the lobby, `-join 127.0.0.1` (or `-join ip:port`) joins,
    `-port <n>` changes the UDP port (default 7777).
  - `-skipintro` skips the first-day intro and the lot setup, `-finale` starts the host in the
    Aarhus finale, `-noroadtrip` turns the drive between towns off.
- Two players on one PC: start one build with `-host` and another with `-join 127.0.0.1`.
  Over the internet use Tailscale or forward UDP 7777.

Useful keys (placeholder UI, see AGENTS.md for the full list): E interact (hold E for some),
Tab phone, **hold X** ability menu (V is the truck horn), Y truck cargo, Z sleep at night,
O wardrobe, N morning board, L day board, J pay wages (host), **K** pay police bail, 1–6 bag
slots, Esc pause menu. Debug keys in dev builds: F1/F2 hints, F4 finish lot setup,
F5–F7 grant abilities, PageUp the pranks, F10 skip intro, **F11** bear patrols by day, **F12** jail the host.

## 5. Where things stand (1 Dec 2026)

### Milestones

| Milestone | State |
|---|---|
| M1 Grey-box skeleton over LAN | Done |
| M2 First show with Stefan Lazar | Code done; 3 open issues are Peter's (show music #99, crowd sounds #100, starter tent art #90) |
| M3 First night | Done (all issues closed) |
| M4 The coupling | Done (all issues closed) |
| M5 Braila demo | 21 closed, 16 open: mostly the chapter 1 opening (#252 to #266) and the 4-player test #96 |
| M6 After the demo | Much of it is already built (see below), but the issues are still open |

### Recently merged into `dev`

- Townsfolk and town-unique abilities #74 (PR #268); later crew artists and hidden talents
  #61 to #66 (PR #269); show replay and highlight reel #20/#21 (PR #270, which also renamed the
  crew artist decisions AR-n to CA-n); new seasons after the finale #10 (PR #271); the 14
  freakshow artists #67 (PR #272).
- Chapter 1 opening: intro drive shortened to 700 m and Uncle Viorel's phone call (PR #273,
  AR-5/AR-8), his portrait, voice and arrival story cards (PR #278, #256/#254), Viorel's manual in
  the glovebox (PR #279, #257), Stefan's hire scene and phone handout (PR #281, #258).
- Art: striped big top canvas and Peter's inspo board (PR #275, GFX-19, AD7). Decision tree
  updates from the evening playtest (PR #274).

### Release state and Unity compile

- The release PR **#243 (dev → main) was merged on 1 Dec 2026**, and the run on `main` passed
  Unity tests and Build Windows. (The older release PR #167 was closed without merging.)
- `dev` is 8 commits ahead of `main`. A manual CI run on the newest `dev` commit (`bd58791`)
  passed everything, including Unity tests and the Windows build. So `dev` compiles in Unity as of
  this writing. Anything merged after that has only had the Logic tests.
- Hand-written scenes, prefabs and materials have still never been opened in the Editor by a
  person; expect Unity to rewrite fields (like `GlobalObjectIdHash`) the first time, and commit those.

### Open PRs (all Peter's, don't touch)

- #276 Opening splash and first-launch player name (ST-1, ST-6)
- #277 Context-aware HUD, new clock and wallet (UI-13, UI-14)
- #280 Big top entrance, carpet, bunting and style lock (GFX-20)

### Who is doing what

- **Peter**: art and assets, sound (#99, #100), and the chapter 1 opening polish (#252 to #266,
  epic #266). Note that #252 to #266 have no assignee on GitHub yet; ask Peter or Simon before
  picking any of them up.
- **Simon**: almost all issues assigned to Simon are built and merged into `dev`. Several of them
  are still open on GitHub because PRs into `dev` don't auto-close issues (for example #36, #37,
  #38, #44, #46, #55, #73, #74, #79, #80, #85, #104, #105). Close them once Simon has played them.
  #96 (test with up to 4 players) is shared with Peter and needs a real 3 to 4 player session.

## 6. Waiting on Simon

These need a decision from Simon before any code is written:

- Rival circus #106
- More blend effects and better names #45, #110
- Tools beyond the ladder #22, #109
- Cities and route after Braila #103, #112
- Frame story for the whole tour #8
- How the Aarhus finale ends, the twist #108
- Steam lobbies #97 needs Simon's yes (it adds the Steamworks package; a new `IConnectionMethod`
  next to `DirectIpConnection`)

There is also a list of smaller "is this number right?" questions from the overnight run
(abilities, debt, police, laundering, wages, prices and more) in `overnight/open-questions.md` in
the Claude project files. Every one of those choices is already built and marked as
"Claudes valg (kan rettes)" in the decision tree, so they can be answered at any time.

## 7. Known loose ends

- Simon's local checkout (`D:\git\circusGame`) has uncommitted Unity settings files and a build
  profile. Committing them from a Claude session was blocked on his PC. Simon should look at
  `git status` there and commit what belongs in the repo (settings under `ProjectSettings/`, the
  build profile under `Assets/` with its `.meta`) in its own PR.
- Much of the game is placeholder IMGUI over grey-box geometry. That is on purpose until the art
  pass; don't polish UI that Peter's HUD work (#277) replaces.
- Night smoking is not built, so wizard dust and blends only work on stage (TS-6). Cigars have no
  crew post or stage effect yet (CG-7). Pranks in jail are not wired.
- Only Braila is playable. `RunState.ArriveIn` and the per-town reputation switch get wired when
  a second town exists.

## 8. How to pick up a task

1. Read AGENTS.md and CLAUDE.md, then the AGENTS.md code note for your area.
2. Check the issue's assignee (Simon only, for Claude) and the decision tree for its ids.
3. Branch from `dev`, keep game rules in `Assets/Scripts/Logic/` with tests, keep Unity code thin.
4. Run the hygiene script and `dotnet test`. If you touched Unity code or scenes, start a manual
   CI run on your branch, because nothing on `dev` compiles Unity otherwise.
5. Open the PR into `dev`, say which checks you ran, record any new decision in the decision tree,
   and merge when green.
