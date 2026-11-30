# Agent guide: Circus and Cigarettes

This file is for AI agents and contributors working in this repo. It explains how the
repo is laid out, the git rules that keep a Unity project healthy, and how the checks
are set up. Keep it up to date when the layout, branches or checks change.

The game is a first-person co-op travelling circus game for 1 to 4 players, built in
Unity. **No gameplay or prototype work has started yet.** The project is still the
stock Unity URP template.

## Engine and packages

- Unity **6000.6.11f1** (Unity 6.6). The source of truth is `ProjectSettings/ProjectVersion.txt`.
  Open the project with exactly this Editor version; don't upgrade it as a side effect of other work.
- Render pipeline: **URP** (`com.unity.render-pipelines.universal` 17.6.0). The project
  has PC and Mobile quality tiers (`Assets/Settings/PC_*` and `Mobile_*`).
- Input: the new **Input System** (`com.unity.inputsystem` 1.20.1). The default actions are in
  `Assets/InputSystem_Actions.inputactions`.
- UI: uGUI 2.6.0. IDE support for Rider and Visual Studio.
- `com.unity.collab-proxy` (Unity Version Control) came with the template. It isn't used,
  because this repo uses git, and it can be removed.

## Repository layout

The Unity project lives at the **repo root**. Never nest it in a subfolder: the
`.gitignore` rules for Unity's cache folders are anchored at the root.

```
/
├── AGENTS.md            this guide
├── README.md            human setup instructions
├── .gitignore           Unity ignore rules (root-anchored)
├── .gitattributes       line endings, Unity YAML merge, Git LFS rules
├── Assets/              all game content (committed)
│   ├── Scenes/          SampleScene.unity (template scene)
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

When adding content, plan to use folders under `Assets/` like `Scripts/`, `Prefabs/`,
`Art/`, `Audio/` and `Scenes/`. Put runtime code in assembly definitions once there's real code.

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

**Current state (2026-11-30): set up separately and not yet recorded here.** The repo has no
CI workflow files yet (`.github/workflows/` doesn't exist). Branch protection for `main`,
`staging` and `dev` is being configured outside this repo.

Whoever adds the workflows or protection rules must update this section with:

- each workflow file in `.github/workflows/`, what it runs and on which branches and events;
- the exact names of the required status checks for each protected branch;
- the protection rules per branch (required reviews, linear history, force-push and delete
  rules, who can bypass);
- any secrets the workflows need (names only, never values), for example a Unity license
  for GameCI test or build jobs;
- how to run the same checks locally.

Until that's written down, treat every PR as needing to: open cleanly in Unity
6000.6.11f1 with no console errors, compile, and keep `git status` free of ignored or cache folders.
