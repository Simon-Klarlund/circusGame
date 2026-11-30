# Agent guide: Circus and Cigarettes

This file is for AI agents and contributors working in this repo. It explains how the
repo is laid out, the git rules that keep a Unity project healthy, and how the checks
are set up. Keep it up to date when the layout, branches or checks change.

The game is a first-person co-op travelling circus game for 1 to 4 players, built in
Unity. **Milestone 1 is in progress:** a grey-box scene where 2 players (designed for up
to 4) walk around together in first person over LAN or direct IP. See
[docs/milestone-1.md](docs/milestone-1.md) for scope, how to test it and what comes next.

## Engine and packages

- Unity **6000.6.11f1** (Unity 6.6). The source of truth is `ProjectSettings/ProjectVersion.txt`.
  Open the project with exactly this Editor version; don't upgrade it as a side effect of other work.
- Render pipeline: **URP** (`com.unity.render-pipelines.universal` 17.6.0). The project
  has PC and Mobile quality tiers (`Assets/Settings/PC_*` and `Mobile_*`).
- Input: the new **Input System** (`com.unity.inputsystem` 1.20.1). The default actions are in
  `Assets/InputSystem_Actions.inputactions`.
- Networking: **Netcode for GameObjects** (`com.unity.netcode.gameobjects` 2.13.3) on
  **Unity Transport** (`com.unity.transport` 2.6.0), client-server topology, owner-authoritative
  player movement. Connections go through `IConnectionMethod` (`Assets/Scripts/Runtime/Networking/`);
  `DirectIpConnection` is the only one so far, and a Steam lobby method can be added beside it.
- Tests: `com.unity.test-framework`. EditMode tests live in `Assets/Scripts/Tests/EditMode/`.
- UI: uGUI 2.6.0. IDE support for Rider and Visual Studio.
- `com.unity.collab-proxy` (Unity Version Control) came with the template. It isn't used,
  because this repo uses git, and it can be removed.

## Repository layout

The Unity project lives at the **repo root**. Never nest it in a subfolder: the
`.gitignore` rules for Unity's cache folders are anchored at the root.

```
/
├── AGENTS.md            this guide
├── CLAUDE.md            points Claude agents at this guide
├── .github/             CI workflow (workflows/ci.yml) and scripts/repo-hygiene.sh
├── README.md            human setup instructions
├── .gitignore           Unity ignore rules (root-anchored)
├── .gitattributes       line endings, Unity YAML merge, Git LFS rules
├── docs/                design and milestone notes (docs/milestone-1.md)
├── Assets/              all game content (committed)
│   ├── Art/Materials/   Greybox.mat (URP Lit base material for grey-box geometry)
│   ├── Prefabs/         NetworkPlayer.prefab (the networked first-person player)
│   ├── Scenes/          Greybox.unity (milestone 1, first in build), SampleScene.unity (template)
│   ├── Scripts/
│   │   ├── Runtime/     CircusGame.Runtime assembly: Bootstrap/, Networking/, Player/, World/, UI/
│   │   └── Tests/EditMode/  CircusGame.Tests.EditMode assembly
│   ├── Settings/        URP pipeline assets, renderers, volume profiles
│   ├── TutorialInfo/    template readme assets; safe to delete later
│   ├── InputSystem_Actions.inputactions
│   └── Readme.asset
├── Packages/            manifest.json + packages-lock.json (committed)
└── ProjectSettings/     Unity project settings (committed)
```

These folders are created by Unity or the IDE and **must never be committed**:
`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`,
`MemoryCaptures/`, `Recordings/`, `.vs/`, `.vscode/`, `.idea/`, `*.csproj`, `*.sln`, `*.slnx`.
`.gitignore` covers all of these. If `git status` ever shows one, fix `.gitignore`;
don't commit it.

When adding content, use folders under `Assets/` like `Scripts/`, `Prefabs/`,
`Art/`, `Audio/` and `Scenes/`. Runtime code goes in the `CircusGame.Runtime` assembly
(`Assets/Scripts/Runtime/`, namespaces `CircusGame.*`); tests go in a test assembly under
`Assets/Scripts/Tests/`. Player-facing text is Danish; code, comments and logs are English.

### Code notes (milestone 1)

- `GameBootstrap` (on the `Bootstrap` object in `Greybox.unity`) builds the grey-box level in
  code (`GreyboxLevel`), creates the `NetworkManager` + `UnityTransport` in code and adds the
  IMGUI `ConnectionMenu`. Nothing in the scene is networked, so NGO scene management is off.
- `SessionService` is the only class that starts, joins or leaves sessions. It approves
  connections, caps players at `NetworkDefaults.MaxPlayers` (4) via `PlayerSlots` and picks
  spawn points from `SpawnPoints`.
- `NetworkPlayer.prefab` = `NetworkObject` + `OwnerNetworkTransform` (owner-authoritative,
  position + yaw) + `FirstPersonPlayer` (CharacterController movement, camera, body). Input
  comes from the project-wide actions in `InputSystem_Actions.inputactions`.
- Command-line switches for testing: `-host`, `-join <ip[:port]>`, `-port <n>`.

## Git rules for Unity

- **Always commit `.meta` files** together with the asset they belong to. When you move or
  rename an asset, move its `.meta` with it; a lost `.meta` breaks references.
- **Git LFS is required.** Run `git lfs install` once per machine. `.gitattributes` sends
  images, models, audio, video, fonts and zips through LFS: psd, png, jpg/jpeg, tga,
  tif/tiff, exr, hdr, fbx, obj, blend, wav, mp3, ogg, mp4, mov, ttf, otf and zip. When you
  add a new binary type, add an LFS rule for it **before** committing the first file of that type.
- **Unity YAML files** (`*.unity`, `*.prefab`, `*.asset`, `*.mat`, `*.anim`, `*.controller`,
  `*.meta`, `*.physicMaterial`, `*.overrideController`, `*.mask`) are stored as text with
  LF line endings and use the `unityyamlmerge` merge driver. To make that driver work,
  each machine needs it configured once, pointing at the Editor's UnityYAMLMerge tool:
  ```
  git config merge.unityyamlmerge.name "Unity SmartMerge"
  git config merge.unityyamlmerge.driver "\"C:/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Data/Tools/UnityYAMLMerge.exe\" merge -p %O %B %A %A"
  ```
  Adjust the path to wherever the Editor is installed. Avoid two people editing the same
  scene or prefab at once; split work into prefabs or additive scenes instead.
- Don't edit files under `Assets/`, `Packages/` or `ProjectSettings/` while the Unity
  Editor has the project open unless you know Unity will reimport them cleanly. Never move
  or delete project folders while the Editor is running.

## Branches

| Branch    | Purpose                                         |
|-----------|-------------------------------------------------|
| `main`    | Stable, releasable state.                       |
| `staging` | Release candidate / integration testing.        |
| `dev`     | Day-to-day integration of feature work.         |

Intended flow: feature branches → PR into `dev` → PR `dev` → `staging` → PR `staging` → `main`.
Don't push directly to `main`, `staging` or `dev`; open a pull request.

## Checks (CI) and branch protection

All checks live in one workflow, `.github/workflows/ci.yml` ("CI"). It runs on every push
to `main`, `staging` and `dev`, on every pull request into those branches, and by hand
(`workflow_dispatch`). A newer run on the same branch cancels the older one.

| Job (= status check name) | Runs | Needs | What it does |
|---|---|---|---|
| `Repo hygiene` | ubuntu, ~10 s | nothing | Runs `.github/scripts/repo-hygiene.sh`: the Unity project is at the repo root; no `Library/`, `Temp/`, `Logs/`, `UserSettings/`, IDE folders, `*.csproj`/`*.sln`/`*.slnx` are committed; every file and folder under `Assets/` has its `.meta` and no `.meta` is orphaned; every file that `.gitattributes` routes to LFS really is an LFS pointer. |
| `Unity tests` | ubuntu, GameCI `game-ci/unity-test-runner@v4` | `Repo hygiene` | Opens the project in the Editor version from `ProjectVersion.txt`, compiles, and runs all EditMode and PlayMode tests. Results are posted as a "Unity test results" check and uploaded as the `test-results` artifact. |
| `Build Windows` | ubuntu, GameCI `game-ci/unity-builder@v6` | `Unity tests` | Builds `StandaloneWindows64` (Mono). On pushes to `staging` and `main` the build is uploaded as an artifact, `CircusAndCigarettes-Windows-<branch>-<sha>`, kept 14 days. This is the only "delivery" step so far; there is no Steam or other deploy yet. |

The GameCI Docker images are pinned in `ci.yml` (`UNITY_VERSION`, `GAMECI_IMAGE_VERSION`),
because the actions' default image version has no Unity 6.6 images. **When the Editor is
upgraded, update `UNITY_VERSION` in `ci.yml` in the same PR**, and check that
`unityci/editor:ubuntu-<version>-linux-il2cpp-4` and `-windows-mono-4` exist on Docker Hub.

Both Unity jobs start with a "Free disk space" step, because the Unity 6 images don't fit
on a default GitHub runner disk (the job dies with "No space left on device").

The `Library/` folder is cached between runs (keyed on `Assets/`, `Packages/`,
`ProjectSettings/`), so the first run is slow (often 15 to 30 min) and later runs are faster.
Checkout pulls LFS files, which counts against the GitHub LFS bandwidth quota.

### Secrets

The Unity jobs need these repository secrets (Settings → Secrets and variables → Actions).
Never write their values anywhere in the repo.

- `UNITY_EMAIL`: the Unity account email.
- `UNITY_PASSWORD`: the Unity account password.

This is a Unity Personal license: GameCI activates it on the runner from the email and
password alone ("Licensing method: personal" in the job log), so no `UNITY_LICENSE` or
`.ulf` file is needed (Unity no longer issues `.ulf` files for Personal seats). This is
why the build job uses `unity-builder@v6`: v4 and v5 refuse to build without a `.ulf`. A Pro license would use `UNITY_SERIAL` instead.

The workflow grants `GITHUB_TOKEN` `checks: write` so the test runner can post its
"Unity test results" check.

Without them `Unity tests` and `Build Windows` fail, and pull requests can't merge.
`Repo hygiene` needs no secrets.

### Branch protection

`main`, `staging` and `dev` are all protected with the same rules:

- Changes go in through a pull request; direct pushes are rejected. No approving review is
  required (solo project), so the author can merge their own PR once checks pass.
- Required status checks: `Repo hygiene`, `Unity tests`, `Build Windows`. The PR branch must
  be up to date with its target before merging.
- Force pushes and deleting the branch are blocked.
- Conversations on the PR must be resolved before merging.
- Admins (the repo owner) are not forced through these rules and can bypass them in an
  emergency. Agents must never bypass them.

Flow: feature branch → PR into `dev` → PR `dev` → `staging` → PR `staging` → `main`.

### Running the checks locally

- Hygiene: `bash .github/scripts/repo-hygiene.sh` from the repo root (Git Bash works on
  Windows). Exit code 0 means it passed.
- Tests: in the Editor, Window → General → Test Runner, run EditMode and PlayMode.
  Headless: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml`
  (repeat with `PlayMode`).
- Build: File → Build Profiles → Windows, or headless with `-batchmode -quit -buildTarget Win64`
  and a build method.

When you change the workflow, job names or protection rules, update this section and the
required check names in branch protection together. A renamed job leaves the old name
required, which blocks every PR.
