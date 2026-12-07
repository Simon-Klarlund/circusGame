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
- Tests: `com.unity.test-framework`. Tests of the engine-free logic live in `Assets/Scripts/Tests/Logic/`
  and also run outside Unity with plain `dotnet test` (see "Logic tests" below); tests that need
  Unity types live in `Assets/Scripts/Tests/EditMode/`.
- UI: uGUI 2.6.0. IDE support for Rider and Visual Studio.
- `com.unity.collab-proxy` (Unity Version Control) came with the template. It isn't used,
  because this repo uses git, and it can be removed.

## Repository layout

The Unity project lives at the **repo root**. Never nest it in a subfolder: the
`.gitignore` rules for Unity's cache folders are anchored at the root.

```
/
├── AGENTS.md            this guide
├── CLAUDE.md            Claude notes: what the game is, code style, how to check work
├── .github/             CI workflow (workflows/ci.yml) and scripts/repo-hygiene.sh
├── README.md            human setup instructions
├── DotNet/            .NET projects that compile Scripts/Logic and Tests/Logic for `dotnet test` (no Unity)
├── docs/                design docs: HANDOVER.md (current state, start here), decision-tree.md (all design decisions) and milestone-N.md specs
├── .gitignore           Unity ignore rules (root-anchored)
├── .gitattributes       line endings, Unity YAML merge, Git LFS rules
├── Assets/              all game content (committed)
│   ├── Art/Materials/   Greybox.mat (URP Lit base material for grey-box geometry)
│   ├── Art/Materials/Sky/  cubemap skybox materials from the Poly Haven HDRIs
│   ├── Resources/       ArtLibrary.asset: the textures, skies and models the Art code dresses the grey-box with
│   ├── ThirdParty/      free CC0 assets and OFL fonts (Kenney, Quaternius, Poly Haven, ambientCG); see ThirdParty/CREDITS.md
│   ├── Prefabs/         NetworkPlayer.prefab (networked first-person player), Truck.prefab (drivable truck)
│   ├── Scenes/          Greybox.unity (milestone 1, first in build), SampleScene.unity (template)
│   ├── Scripts/
│   │   ├── Logic/       CircusGame.Logic assembly: engine-free rules (no UnityEngine), same area folders and namespaces
│   │   ├── Runtime/     CircusGame.Runtime assembly (references Logic): Art/, Bootstrap/, Coupling/, DayNight/, Economy/, Networking/, Night/, Player/, Vehicles/, World/, UI/
│   │   ├── Tests/Logic/     CircusGame.Tests.Logic assembly: tests of Logic only, also run by `dotnet test`
│   │   └── Tests/EditMode/  CircusGame.Tests.EditMode assembly: tests that need Unity types
│   ├── Settings/        URP pipeline assets, renderers, volume profiles
│   ├── TutorialInfo/    template readme assets; safe to delete later
│   ├── InputSystem_Actions.inputactions
│   └── Readme.asset
├── Packages/            manifest.json + packages-lock.json (committed)
└── ProjectSettings/     Unity project settings (committed)
```

These folders are created by Unity or the IDE and **must never be committed**:
`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`,
`MemoryCaptures/`, `Recordings/`, `.vs/`, `.vscode/`, `.idea/`, and the `*.csproj`, `*.sln`, `*.slnx` files Unity writes at the repo
root. The only committed `.csproj` files are the hand-written ones under `DotNet/`; their `bin/` and
`obj/` folders are ignored.
`.gitignore` covers all of these. If `git status` ever shows one, fix `.gitignore`;
don't commit it.

When adding content, use folders under `Assets/` like `Scripts/`, `Prefabs/`,
`Art/`, `Audio/` and `Scenes/`. Runtime code goes in the `CircusGame.Runtime` assembly
(`Assets/Scripts/Runtime/`, namespaces `CircusGame.*`); tests go in a test assembly under
`Assets/Scripts/Tests/`. Player-facing text, code, comments and logs are English (CH-1).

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
- Command-line switches for testing: `-host`, `-join <ip[:port]>`, `-port <n>`, `-skipintro`, `-finale` (start the host in the finale), `-showtest` (`ShowTest`: hires two freaks, fills the planning bench, starts the show and saves HUD screenshots to `ShowTest/`, then quits; use with `-host -skipintro`), `-phototour` (`PhotoTour`: renders 9 shots at each of the 150 `PhotoTourSpots` into `PhotoTour/` next to the build, then quits; use with `-host -skipintro`).
- Testing with 3 to 4 players (#96): the manual checklist is [docs/multiplayer-testing.md](docs/multiplayer-testing.md); the engine-free rules with a full crew of four are in `FourPlayerTests`.
- `DayNightCycle` (added by `GameBootstrap`, namespace `CircusGame.DayNight`) runs the shared
  20 min day / 20 min night (Q35). Time of day = Netcode server time + an offset that only the
  server sets and sends to clients as a named message, so it needs no NetworkObject. The pure
  math is in `DayNightClock`, the sleep rule in `SleepRoster` (both EditMode tests). At night
  each player can sleep (`SetAsleep`, Z or the button in the placeholder `DayNightHud`); when
  every connected player sleeps, the server jumps to the next morning. Other systems can listen to
  `DayNightCycle.Current.PhaseChanged`.
- Character customization (`Assets/Scripts/Runtime/Character/`, namespace `CircusGame.Character`):
  `CharacterAppearance` (8 sliders + 4 choices, packed) and `SicknessState` (AD3 effects, 4 bits each) are
  plain data; `CharacterLook.Resolve` combines them into numbers for the grey-box `CharacterRig` (data and Resolve are EditMode
  tested). `CharacterAppearanceNetwork` syncs looks with named messages (owner sends its look, the host relays
  it and alone sets sickness via `SetSickness`) and adds a `CharacterAvatar` to every spawned player, which hides
  the milestone 1 capsule. `WardrobeMenu` (O key) is the placeholder IMGUI wardrobe. Both are added by
  `CharacterCustomizationInstaller` after the scene loads, not by `GameBootstrap`, to avoid merge conflicts.
  AD3 sickness triggers (SY-1–SY-7): the engine-free rules are `SicknessModel` + `SicknessTuning` in
  `Assets/Scripts/Logic/Character/` (with `SicknessState`, dotnet-tested). The host-side `SicknessDirector`
  (added by the same installer) runs them and feeds `SetSickness`; other systems report through its static
  `ReportSmoked(clientId, quality)` (quality ≤ 15 = bad batch) and `ReportShowMishap(clientId, FailType)`.
  Face paint and costume (#19, FP-1–FP-6): `AppearanceExtras` (engine-free, `Logic/Character/`, dotnet-tested) packs paint, costume
  and their colours into one `uint` carried as `CharacterAppearance.Extras` (save format 2; format 1 still loads). `CharacterRig`
  draws them as quads and primitives on the head and over the torso. The changing room is a mirror corner in the prep room
  (`ShowArena.ChangingMirror`): E there opens `WardrobeMenu` on the face paint tab (O still works anywhere). Numbers are in
  `ChangingRoomTuning`. Show hook idea: `AppearanceExtras.IsDressedUp` for a first-entrance hype bonus (not wired, FP-6).
  More options (CU-1–CU-6): `AppearanceExtras` is now a `ulong` that also holds hat, hat colour and accessory (save format 3; the low
  four bytes are the old format). New enum values always go at the end. `CharacterPresets` holds the six ready-made looks.
  `CharacterRig` builds hats, accessories and the newer hair, beard, paint and costume shapes lazily through `Piece`, and
  hides what the current look doesn't use.
  Soft faces and idle life (GFX-30): `CharacterRig.Life.cs` adds the neck, shoulder caps, breathing/head bob and a sprint lean (`m_Run` from `TickLimbs`).
  Real hair and the full beard (#472, `Logic/Character/Mesh/HairMeshes.cs`, dotnet-tested in `HairMeshTests`): hair and beards are thin closed shells over the skull (`HairMeshes.Shell`: rows of ellipses, an outer and an inner skin joined at the rim) instead of one stretched sphere. `HairMeshes.Hair(style, hatOn, lowDetail)` gives a scalp with hairline and back of the head per style (short, slicked with a quiff, long hair falling over the shoulders, curls, bun, ponytail, mohawk spikes); `FullBeard` (also `BodyMeshes.Beard()`) is the bearded lady's beard on cheeks, jaw and chin hanging down the chest with the mouth free (the rig also shows the moustache with it). `CharacterRig` swaps one `Hair` part's mesh per style through `CharacterMeshCache`; `lowDetail` is the cheap tessellation the audience uses. No parting yet.
  Detailed low-poly bodies (GFX-31, #435): characters are no longer primitives. The engine-free generators are in `Assets/Scripts/Logic/Character/Mesh/`
  (`MeshData` = positions, smooth normals, a grey vertex shade and triangles; `RingLoft` lofts elliptical `LoftRing`s along Y into a closed
  mesh; `PrimitiveMeshes` = soft stand-ins for Unity's sphere/capsule/cylinder/cube with the same sizes; `BodyMeshes` = torso, pelvis, belt and
  buckle, neck, upper arm, forearm, cuff, thigh, flared shin, boot, sole, toe cap, hand with thumb, head with jaw, chin and brow ridge, nose,
  pointy ears, eyebrow, beard and moustache). `BodyBuild` (Lanky, Average, Broad, Heavy) is picked from `CharacterLook.Fatness`
  (`BodyBuilds.Pick`) and gives each build its own torso, limb thickness, shoulder and hip spots and arm length (`BodyDims`), so silhouettes
  differ and not only the scale; `CharacterLook.BodyWidth / BodyBuilds.NominalWidth` fine-tunes. `CharacterMeshCache` (Runtime) turns each
  `MeshData` into a Unity `Mesh` once per key (reset in `SubsystemRegistration`) and also swaps Unity's primitives in `CharacterRig.Part`
  and `FirstPersonHands` for the soft ones. `CharacterMeshBudget` and `CharacterMeshTests` keep the always-visible parts between 1.5k and 4k
  triangles (about 3.7k with hair excluded) and check every part is closed, outward wound and symmetric where it should be. The arms use a
  two-bone solve in `CharacterRig.Limbs.cs` (`UpdateArms`: elbow from shoulder, hand and the bone lengths), the legs bend at the knee
  (`KneeBend`), and boots have their own sole and toe cap parts. Vertex shade (creases, highlights) shows through URP's `Particles/Lit` shader
  when it is in the build (`CharacterRig.VertexShadeShader`; `-flatcharacters` turns it off); otherwise the same meshes are lit flat.
  Costumes are a thin shell (`TorsoShell`) over the torso; `TorsoFront`/`TorsoBack` place trim on any build.
  Faces and expressions (GFX-31, `CharacterRig.Face.cs`): eyes with whites, irises (`CharacterLook.Iris`, from the skin and hair choices),
  pupils and upper lids (blinking), heavy brows and a mouth that is one fixed mesh whose 18 vertices move every time the pose changes
  (`MouthShape`, every point on `BodyMeshes.HeadSurfaceZ`). `FaceExpression` (Neutral, Smile, Laugh, Frown, Shock, Sick, Cough, Smoking) and
  its numbers `FacePoses.For` are engine-free; `ExpressionRules.Pick` chooses by priority cough, smoking (inhaling), a timed reaction, sickness
  (`CharacterLook.FaceSickness`), then a quiet idle with a short smile; `ExpressionMood` holds the timed reaction. The rig reads only state
  that is already synced: sickness from the look, `ShowParticipant.InhaleProgress`, its own cough timer and `ShowDirector.ReactionPlayed`
  (`ExpressionRules.TryFromReaction`: cheers smile, laughs laugh, boos frown, gasps shock), so there is no new network message. The pose
  blends with `FacePose.Approach` (no allocations). Tests: `FaceExpressionTests`, `CharacterMeshTests`.
  Crew, customers, audience and Stefan on the new look (#443): the fixed looks are engine-free data in `Logic/Character/` (`NpcLook`, `CrewLooks.For(CrewId)`,
  `CustomerLooks.For(index)`, `AudienceLooks.For(seed, seat)` with `AudienceLook`; dotnet-tested in `NpcLookTests`). `NpcFigure.Spawn` turns a look into a
  `CharacterAvatar` (full rig, `NpcFigure.ToAppearance`, `CharacterAvatar.SetShirt` for a fixed shirt colour, scaled by `NpcLook.Height`, so the dwarf is short).
  `CrewView` builds each human's figure the first time they are hired (the body is only an invisible capsule with the `FactoryTargetMarker`, same size as before) and
  adds the freakshow props the look has no slot for in `DecorateHuman`; the bear, tiger and smallest horse stay primitives, softened by `NpcParts.Soften` (soft shared
  meshes, vertex-shaded shared materials). `StefanView` uses Stefan's crew look and poses her arms through `CharacterAvatar.SetArms` (`CharacterRig.SetArmAngles`,
  two-bone solve) next to the beard rope. `DropOffLevel` puts a customer figure at each spot. `AudienceCrowd` builds a simplified seated figure per seat (torso, hips,
  arms, head, nose, eyes, mouth, hair, hat) from the same cached meshes and `NpcParts` shared materials; only the root moves per frame, and the mouth opens from the
  shared mood and reaction (`AudienceCrowd.MouthOpen`). `NpcFace` is gone.
  First-person hands (#69, HD-1, GFX-31): `FirstPersonHands` (added by the same installer) builds two big low-poly hands (`BodyMeshes.Hand`, the avatar's mesh) with sleeves under the
  local player's camera, coloured from `CharacterLook.Resolve(LocalAppearance, sickness)` (skin, sickness tint, costume colour), with a
  walk sway. Local only, no colliders or shadows; hidden when the camera leaves the player's head or when `Hidden` is set.
  Yellow fingers (#44, GF-1–GF-6): `SicknessModel` also keeps a slow, almost permanent nicotine stain per smoker (`NicotineStainTuning`,
  reached as `SicknessTuning.Stain`; every cigarette adds, only a tiny fade and a night's 3 % remove it; about 60 cigarettes = full). The host
  sends it in bits 44–47 of the same `SicknessState` (`StainLevel`/`Stain`, not an effect, so `IsHealthy` ignores it), so it needs no new
  message. `CharacterLook.HandSkin` tints the hands (`FirstPersonHands` and `CharacterRig`'s hand spheres, which have their own material).
- `SharedWalletNetwork` (added by `GameBootstrap`, namespace `CircusGame.Economy`) holds the
  crew's shared wallet (#82): dirty and clean lei. Only the server has a `SharedWallet`; it sends
  the balance to clients as a named message, and clients have no way to change it. Game systems on
  the host change money through `SharedWalletNetwork.Current.Wallet`. The rules are in
  `SharedWallet` (EditMode tests); the placeholder `WalletHud` shows the balance bottom-right.
- The phone shop (#83, `CircusGame.Economy`): `PhoneShopNetwork` takes buy requests from any
  player as named messages; the server alone runs `PhoneShop.TryBuy` (clean money only), records
  the crew's items in `CrewItems` and sends them to all clients. Items are in `ShopCatalog`
  (EditMode tests). `PhoneMenu` (Tab) is the placeholder IMGUI phone. Both are added by
  `PhoneShopInstaller` after the scene loads, not by `GameBootstrap`. Other systems read what the
  crew owns with `PhoneShopNetwork.Current.Items`. Details: `docs/phone-shop.md`.
- Braila's money balance (#84, `CircusGame.Economy` in Logic): `BrailaEconomy` holds the cross-system money
  numbers (first debt payment, laundering cap M4-1, target day) and `EconomyProjection` runs a paper Braila with the
  real ticket, pack-price and shop rules; `BrailaEconomyTests` fail if tuning makes Braila far too fast or slow.
  Details: `docs/economy.md`.
- The run, ticket sales and laundering (#35, milestone 4, HV-1–HV-6, `CircusGame.Coupling`): the engine-free rules are in
  `Assets/Scripts/Logic/Coupling/` (`TicketSales` = seats × fill from reputation × price, the only ticket formula;
  `LaunderingModel` caps at ticket sales × `BrailaEconomy` factor; `ReputationModel` = average stars of the last 3 shows;
  `RunState` = day, one show a day, reputation, today's cap; numbers in `CouplingTuning`; dotnet-tested). The host-side
  `RunDirector` (added with the `DayBoard` by `CouplingInstaller` after the scene loads) listens to
  `DayNightCycle.PhaseChanged` and `ShowDirector.ShowFinished` (server, fills in the paid `TicketSalesLei` for the result
  board), pays tickets as clean money, launders through `SharedWallet.TryLaunder`, sets `ShowDirector.StartLockedReason`
  (M4-8) and the show's start hype, and syncs the run and the host's slider to clients as named messages. Other systems
  read `RunDirector.Current.State`.
  Reputation per town (#104, RY-1–RY-4): `RunState.Towns` is a `TownReputation` (one `ReputationModel` per tour city id, word of mouth for a new
  town from `CouplingTuning.WordOfMouthShare`, dotnet-tested in `TownReputationTests`); `RunState.Reputation` is always the current town's.
  `RunDirector`'s state message ends with every visited town (tour index + reputation) and the current town's index. `RunState.ArriveIn` is not
  called yet, because no town after Braila is playable.
- `Truck.prefab` = `NetworkObject` (`DontDestroyWithOwner` on) + `OwnerNetworkTransform` + `TruckController`
  (`Assets/Scripts/Runtime/Vehicles/`). `TruckSpawner` (added by `GameBootstrap`) registers it and spawns one
  truck on the server when a session starts. Hold E by the cab to drive or by the bed to ride (2 in the cab, driver + passenger,
  and 2 on the bed, CH-3; `TruckSeats(count, cabSeats)`); the server owns the seats (`TruckSeats`) and hands ownership of the truck to the driver.
  Driving is the plain-C# `TruckDriveModel`; seated players are pinned with `FirstPersonPlayer.Sit`/`StandUp`.
  The hidden crate (#77) is `TruckStash` (6 packs, one upgrade to 10, M4-11), owned by the server as
  `TruckController.Stash`; tap E at the tailgate to load or unload a carried pack (through
  `BackRoomFactory.TryTakeHeld`/`TryGiveToHands`). Sales read and take from `Stash` on the host; the shop calls
  `TruckController.TryUpgradeStash()`.
  Truck levels (#76, LB-1–LB-4): `TruckLevels` (plain C#, level 1 and 2 in the demo) on the server as
  `TruckController.Levels`; the shop calls `TruckController.TryLevelUp()`. Level 2 grows the crate (12/16),
  raises top speed by 25 % and repaints the truck. Every machine reads `TruckController.Level` and
  `CanLeaveBraila` (Q36).
- Audience faces and the last low-detail items (#468, `CircusGame.Show`/`CircusGame.Art`): seated audience figures have brows and lids (shared meshes) driven every frame by the engine-free `AudienceFace.For(mood, reaction, t)` (`Logic/Show/`, `AudienceFaceTests`): raised or angry brows, squinting or wide eyes, a blink on each figure's own clock; nothing is allocated per frame, and their hair and beard are the low-detail `HairMeshes`. `ItemMeshes.RollingPapers` (the "Foiță Dunărea" booklet, `Brands.RollingPapers`), `DriedClump` and `Pouch` replace the primitive models in `ItemModels`; `FarmMeshes.Tractor` (with its hay trailer) and `FarmMeshes.HorseCart` (cart and horse) replace the box tractor and cart on the road (`RoadTraffic`) and the roadside tractor. Tests in `FarmItemMeshTests`.
- The caravan's painted name and clown (#508): `CaravanMeshes` builds "Circul Lazar" and the ugly clown on the -X wall just outside its outer face (`CaravanMeshTests.NameAndClownAreOnTheOuterSideOfTheWallNotInsideOrInTheSkin` keeps them there, off the inner skin and readable left to right); `CaravanView` draws the same meshes hitched and parked.
- The cab on the drive (#255, AR-4, AR-4b, `CircusGame.Vehicles`): the engine-free `TruckCab` (radio channel and windows, one byte; `TruckCabTests`) is owned by the host's `TruckCabNetwork` (added by `TruckCabInstaller`); only `TruckCab.PassengerSeat` may change it (R radio, T windows, named messages `CircusGame.Vehicles.CabRequest`/`CabState`). The seat's keys (horn, radio, windows) are in the truck's chip row (`TruckController.Prompts`); the network only draws the radio/window notice. `TruckCabView` (put on the truck by the network) plays the radio from `ShowMusicSounds` and rolls a pane in each door.
- Inside the cab (#452, `CircusGame.Art`): `CabInteriorMeshes` (Logic/Art, dotnet-tested in `CabInteriorTests`) builds the worn 1950s pickup cab as cached
  vertex-shaded meshes (about 3k triangles): a quilted bench, a painted dashboard worn to bare metal and rust (`CabShapes.Patches`) with a chrome-framed fan-shaped red
  speedometer, fuel and temperature dials, knobs, toggles, an ignition with a key, a radio and a glovebox with a Carpatica badge (`ManualNetwork.CanReachGlovebox` is
  seat-based, so it works as before), door panels with window cranks and handles, a thin two-spoke wheel with a horn ring, pedals, mirror, visor, dome light, mat, and
  dangling bits (a charm with a medallion and a fuzzy pom, a pouch, tangled wires). `TruckModel.Build` calls `TruckCabInterior.Build`, which puts the interior under
  `Body/Interior` (a separate object, so the "Truck model" bounds do not change; `CabInteriorTests` keeps every vertex inside the cab's room `CabMinX`..`CabMaxZ` and out of the
  driver's line of sight) and hides the #422 grey-box seats, rim, hub, spoke, column, gauge hood, pedals, gear stick and mirror (kept as the fallback; the "Steering Wheel"
  pivot, the seat anchors, the roof, pillars, windscreen frame and `TruckCabView` panes stay). `TruckCabGauges` (local, no message) turns the needles from how far the truck
  moved (`CabGaugeMath.EstimateSpeed`, km/h scale 0 to 60, teleports ignored) and swings the charm on a spring pushed by the acceleration. `FirstPersonHands` grips the new
  rim (`CabInteriorMeshes.WheelRadius`). Handedness: Unity is left-handed, so lettering needs a frame whose right is `Out x Up` (`CabShapes.Tilted`/`DashFace`/`DoorInside`);
  the older `Frames` in `VehicleParts.cs` follow the right-handed rule and may show lettering mirrored in Unity (not checked).
- Truck styling and cargo (#79, TR-1–TR-6, `CircusGame.Vehicles`): paint (3 colours), a circus sign, string lights and a circus horn are
  `ShopItemKind.Cosmetic` items in `ShopCatalog` (prices in `TruckStyleTuning`). `TruckStyle.Resolve(CrewItems)` (Logic, dotnet-tested in
  `TruckStyleTests`) works the look out from the crew's items, which are already synced, so `TruckStyleView` (added to the truck by
  `TruckStyleDirector`, installed by `TruckStyleInstaller`) draws it on every machine with no new message; `TruckAudio.Honk` picks the
  circus horn from `TruckStyleView.CurrentStyle`. Fun on the drive (AR-4c, #255): `TruckRideNetwork` (added with `TruckCabNetwork` by `TruckCabInstaller`) lets seated players drink a beer (B), throw the empty can (click, a `ThrownProp`) and smoke (C); the host checks `TruckRideRules` (Logic, `TruckRideRulesTests`) and broadcasts each event as a named message. AR-4d: riders may hop off while driving and are not pulled back (`RoadTripRiders.MayHopOff`; only a teleport seats them again), and a can that reaches a traffic car (`TruckRideRules.HitsCar`, `TrafficVehicle.HitBy`) honks and wobbles it locally, free. The open cargo area for legal goods is `TruckCargo` (Logic, `TruckCargoTests`; slots from
  `TruckLevelSpec.CargoSlots`: 4 / 8), separate from the hidden crate and never illegal. `TruckCargoNetwork` owns it on the server (rolling
  paper in hands <-> cargo with Y near the bed, the crew's ladders ride along) and syncs it as named messages; `TruckCargoView` draws the goods.
- Vehicle and item art with fictional brands (#450, `CircusGame.Art`): the engine-free meshes are in `Assets/Scripts/Logic/Art/` (dotnet-tested in
  `VehicleItemMeshTests`). `MeshData` now also carries a vertex tint (`SetTint`, `Tints`); the Unity vertex colour is tint x shade and the
  characters' vertex-shade material (`CharacterRig.VertexShadeShader`) multiplies it in, so logos, glass and chrome need no texture. `BlockFont`
  (3 x 5 capitals and digits, Romanian letters fold to a base letter plus a mark pixel) and `Decals` (`Text`, `TextAround` a cylinder, `Logo` shapes
  `LogoShape`) write lettering as merged quads standing a hair off a surface. `Brands` holds the fictional brands (no real ones): a cigarette brand per
  blend (`ForAdditive`: Dunarea = plain, Lazar Lights = cherry, Baragan Gold = chili, Vrajitor = wizard dust), the beer Ursul Brun, the truck make
  Carpatica, the car make Cerbul and the crew's circus Circul Lazar, with colours, pack lines and a logo shape. `PartShapes` (drums along any axis,
  `Tyre` with alternating tread blocks, `ArchLip`) builds on `SolidShapes`. `TruckMeshes.Build()` (3.3k triangles), `CarMeshes.Sedan(plate, police)` and
  `Van(plate)` (about 2k each) return `VehicleParts`: a Paint mesh (white tint, takes the material colour) and a Trim mesh (own vertex colours).
  `ItemMeshes` has the cigarette, flip-top pack, cigar, seed packet, leaf, jar, bowl, beer can and stencilled crate (about 80 to 350 triangles each).
  Runtime: `GeneratedMeshes` (cached Unity meshes and shared vertex-shade materials, reset on `SubsystemRegistration`), `TruckModel` (built by `TruckSkin`
  in place of the imported Kenney truck, which is only the fallback; `TruckPaintSync` keeps its paint material on `TruckController.PaintColor`, so the
  level paint and the shop's paint jobs still work; the grey-box colliders, seats, cab interior, `TruckLights`, `TruckCabView` panes and `TruckStyleView`
  stay as they were), `TruckStyleView` adds the circus name on the bought sign (`TruckMeshes.CircusSign`), `RoadTraffic` cars and vans and the road block's
  police car are generated, `ItemModels` builds the held and bench cigarette, pack, cigar, seed packet and leaves from `ItemMeshes`, `StationModels.Dress`
  swaps the back room's jars and bowl for generated models (the cube keeps its collider and marker), `TruckCargoView` draws the HARTIE crate and
  `ThrownProp` throws the Ursul Brun can. The model is looks only. Not compiled in Unity when it was written.
- The planned show (SP-1 to SP-8, `CircusGame.Show`): players don't perform any more; the hired freaks do. The engine-free rules are in `Logic/Show/`:
  `ShowMove`/`ShowMoves` (each freak's cards: seconds, energy, hype, family; bow, pose and smoke for all, Stefan's beard moves, one signature move
  for every other `CrewId`), `ShowPlan` (one lane per freak on the 30 s timeline, `Check`/`TryPlace`/`RemoveAt`, energy per freak), `ShowPlanScore`
  (repeats 0.7×, duo 1.15×, smoke by pack quality, empty seconds cost hype) and `ShowPlanTuning` (all numbers, `EnergyFor(fatigue)`); dotnet-tested in
  `ShowPlanTests`. `ShowPlanNetwork` (added by `ShowShelfInstaller`) is the planning bench in the prep room: the host owns the plan, its lanes follow the
  hired crew and their fatigue, clients send place/remove/clear as named messages (`CircusGame.Show.PlanRequest`, state in `CircusGame.Show.PlanState`)
  and check the same rules first; `ShowPlanBoard` is the IMGUI paper (E at the bench, `UiMenus.PlanOpen`). The red button (host) starts the show:
  `ShowDirector.Plan.cs` copies the paper (smoke cards take packs off the show shelf), scores it once, walks Stefan in (Entre) and plays the act for
  `ShowPlanTuning.ShowSeconds` (`ShowDirector.ActSecond`), each card's hype landing at its start with a crowd reaction and a line; Stefan's pose follows
  her card and `CrewView` puts the other planned freaks in the ring (`ShowPlanNetwork.TryGetRingSpot`). The performer and judge signs are gone, so
  nobody gets a role; the old player act (ladder, beats, cigarette and stage tricks, judges, replay, `ShowParticipant` input) is dormant and still to be deleted.
  The freaks act each card out (SP-7): `ActMotion.For(freak, moveId)` picks a `MoveMotion` and `ActMotion.Evaluate` gives the `MotionPose` (offsets, turns, stretch, arm angles, prop progress; engine-free, `ActMotionTests`); `ShowPlanNetwork.TryGetMotion` reads it from the synced plan and `ShowDirector.ActSecond`, `CrewView` and `StefanView` apply it, and `ActProps` (added by `ShowWorld`) draws the hoop, bicycle, ladder, crate, stilts, juggling balls, knife board, cannon, fire, nail bed, barbell and pocket watch. The crew table (SP-8) replaced the judges' table at `ShowArena.CrewTable`: `CrewTable` (added by `ShowWorld`) sits the local player in one of four seats with E (feet sunk 0.45 m so the eyes are at sitting height), and `TruckRideNetwork` accepts beer and smoke from a table seat as from a truck seat.
- Blends on stage (#40, #42, M4-4/M4-5, SC-1–SC-5, `CircusGame.Show`): the engine-free `StageBlendEffects` turns a
  pack's blend and quality into `StageBlendModifiers` (ladder sway, speed, jump height and points, coughs, ring hype, bad
  batch); numbers in `StageBlendTuning`, shelf rules in `ShowShelf`, English text in `StageBlendTexts` (all dotnet-tested).
  `ShowParticipant` carries the pack's blend, quality and "has smoked" as NetworkVariables; the server-side hooks are in
  `ShowDirector.StageBlends.cs` (a partial of the director, so `ShowDirector.cs` only has one-line hooks). Each smoke ring
  reports the pack's quality to `SicknessDirector.ReportSmoked`. `ShowShelfNetwork` (added by `ShowShelfInstaller` after
  the scene loads) is the server-owned shelf in the prep room, synced with named messages; packs move between the shelf
  and hands through `BackRoomFactory.TryTakeHeld`/`TryGiveToHands`. `ShowShelfView` (added by `ShowWorld`) draws it.
- Wizard dust (#41, Q33, TS-1–TS-6, `CircusGame.Show`): a wizard-dust cigarette rolls one of four effects. The engine-free rules are
  `WizardDust` (weighted `Roll`, durations, melt curve), `WizardEffect`, `WizardDustTuning` (reached as `StageBlendTuning.Wizard`) and
  `WizardDustTexts` (dotnet-tested in `WizardDustTests`). `ShowDirector.StageBlends.cs` rolls on the host at the first cigarette and
  expires it; the result is `ShowParticipant.ActiveWizardEffect` (NetworkVariable). `StageBlendEffects.For(additive, quality, wizard)`
  gives the jump only for mega jump and the slowdown for the bear. `WizardEffectView` (added by `WizardEffectInstaller`) draws it on
  every machine: melting face through `CharacterAvatar.SetWizardLook`/`CharacterRig.SetMelt`, a grey-box bear body, and local-only
  paranoia (sirens from `WizardSounds`, screen-edge flashes, whispers). `WizardEffectQuery.IsBear(clientId)` makes the police bear
  ignore a bear. There is no night smoking action yet, so it works on stage and in the prep room only (TS-6).
- Cigarette tricks (#43, CT-1–CT-6, `CircusGame.Show`): bonus tricks on top of a plain smoke ring (`TrickType.RingThroughRing`, `DoubleRing`,
  `SmokeFromTop`, `StefanHop`, and `SmokeDive` = jumping through your own ring, PT-10, `CigaretteTrickTracker.TryDive`, ticked by
  `ShowDirector.UpdateSmokeDives`). The engine-free rules are in `Assets/Scripts/Logic/Show/`: `CigaretteTrickTracker` (one per performer,
  remembers the last ring), `CigaretteTrickRules` (ray through a `SmokeHoop`), `SmokeRingFlight` (mirrors `SmokeRingEffect`'s path) and
  all numbers in `CigaretteTrickTuning` (dotnet-tested in `CigaretteTrickTests`). The server hook is `ShowDirector.CigaretteTricks.cs`
  (called from `HandleSmokeRing`); tricks are scored through `HypeModel.ApplyTrick`, so repeats get boring, and
  `HypeModel.FromCigaretteTricks` feeds the "røgtricks" note on the result board. `StefanView` hops on `ShowDirector.StefanHopped`.
- Stage act, stage combos and crowd cues (SB-11–SB-14, `CircusGame.Show`): with a trick part in the ring, `ActDefinition.Build(..., hasStage)`
  adds `BeatType.StageAct` after the free act. `StageComboTracker` (one per performer, server) chains paid stage tricks into the combo tricks
  `Cannonball`, `SwingThroughRing`, `ClimbAndDive` and `BounceStreak` (numbers in `StageComboTuning`); `CrowdCues` decides the new
  `CrowdReaction`s (`Chant`, `Whistle`, `Wave`, `Faint`, `Encore`). Both are dotnet-tested. The server hooks are in
  `ShowDirector.StageActs.cs`; `AudienceCrowd`, `ProceduralSounds` and `ShowEffects` draw and play the reactions.
- Town tastes and bored audiences (#105, TA-1–TA-5, `CircusGame.Show`): the engine-free `AudienceMemory` (per town, the tricks of its last 2
  shows), `TownTaste` (each tour town loves one `TrickFamily` and finds one dull; `TrickFamilies` maps tricks), `AudienceTuning` and
  `AudienceTexts` (dotnet-tested in `AudienceMemoryTests`). `ShowDirector.TownTaste.cs` multiplies every trick through
  `ShowDirector.ApplyTrick` by `AudienceMemory.Multiplier` (taste × boredom × novelty), announces the town's taste at the start and the first
  bored trick, and appends the town's note to the result board's hype line. The town is `RunDirector.Current.State.Towns.CurrentTownId` (#104).
- Show replay and highlight reel (#20, #21, RP-1–RP-8, `CircusGame.Show`): the engine-free rules are in `Assets/Scripts/Logic/Show/`
  (`ShowMoment`, `MomentLog`, `HighlightReel.Pick` with the fail weights, `HighlightClip`, the English `HighlightTexts`, the 10 Hz ring
  buffer `ReplayBuffer`/`ReplayFrame`/`ReplayPose`, `ReplayPlayback` with slow motion and skipping, all numbers in `ReplayTuning`;
  dotnet-tested in `ShowReplayTests`). `ShowDirector.ApplyTrick`/`ApplyFail` take the performer and raise the server-only
  `ShowDirector.MomentMarked` (`ShowDirector.Replay.cs`). `ShowReplayNetwork` (added with `ShowReplayView` by `ShowReplayInstaller`)
  records the act and finale on every machine from the synced transforms, `LadderView.Visual` and `StefanView.Root`; on the host it
  picks the reel at `ShowFinished` and sends it as the named message `CircusGame.Show.Reel`. `ShowReplayView` plays it in Results with
  its own camera and capsule ghosts, hiding the live players only for that camera (`Renderer.forceRenderingOff` around its render);
  `ShowHud` holds the result board while `ShowReplayNetwork.IsPlaying`. Enter = next clip, P = skip; `GameSettings.ShowReplay` turns it off.
- The police bear, the cell and bail (#52, #53, #54, PB-1–PB-7, `CircusGame.Police`): the rules are plain C# in
  `Assets/Scripts/Logic/Police/` (`PoliceRules`, `PoliceBear`, `JailRoster`, `BailRules`, all numbers in
  `PoliceTuning`, dotnet-tested). `PoliceNetwork` (added by `PoliceInstaller` after the scene loads) ticks the bear on
  the server at night, takes the carried item through the back room factory and 20 % of the dirty money through
  `SharedWalletNetwork.Current.Wallet`, jails the player until noon of the next day and handles bail (100 dirty lei,
  key K or the button in `PoliceHud`). Clients get the bear's pose, the roster and event messages as named messages;
  a jailed local player is teleported into the grey-box cell and pinned with
  `FirstPersonPlayer.MovementLocked`. Police station (#409, CH-4d, CH-4g): `PoliceCellLevel.Build` builds the station shell on Strada Mare
  (footprint, door (90, 18) and cell centre (92, 25) in `PoliceTuning`) with the cell and cellmates inside it; release puts the player at the
  door facing the street. The bear's beat `PoliceTuning.PatrolRoute` starts at the door and stays on `BrailaTownLayout` streets (tested). Other systems read `PoliceJail.IsJailed(clientId)`; `ShowDirector` uses it to
  keep jailed players out of the show. Debug keys (dev builds): F11 bear by day, F12 jail the host.
  Cellmates and face tattoos (#55, Q32, FG-1–FG-6): two grey-box NPCs stand in the cell (`CellmateFigures`, built from
  `CharacterAvatar` with fixed looks). The engine-free rules are `CellmateRules` (one gift per cellmate per jail stay, facing and
  reach, the artist's design pick), `CellmateTuning` and the English `CellmateTexts` in `Logic/Police/` (dotnet-tested in
  `CellmateTests`). `CellmateNetwork` (added with `CellmateHud` by `PoliceInstaller`) works like the easter-egg houses: a jailed
  player faces a cellmate and presses E, the host checks the roster and where they stand, then the old-timer grants a legendary
  ability (`AbilityNetwork.GrantAbility(clientId, AbilitySource.Jail)`) and the tattoo artist a `FaceTattoo` through
  `CharacterAppearanceNetwork.ServerGrantFaceTattoo`. The tattoo is the top byte of `AppearanceExtras` (save format 3 unchanged)
  and travels in the existing look message; the host's `FaceTattooLedger` drops any tattoo a player wasn't given, and the
  wardrobe can only remove it. `CharacterRig` draws it in ink on the face. Pranks (#73) are not wired; the hook is in `ServerTalk`.
- Pickpocketing the audience (#51, LT-1–LT-4, `CircusGame.Pickpocket`): the engine-free rules are in `Assets/Scripts/Logic/Pickpocket/`
  (`PickpocketRules` reach, "is the audience member looking" and notice chance, `PickpocketLedger` tries per player and robbed
  seats per day, numbers in `PickpocketTuning`, English lines in `PickpocketTexts`; dotnet-tested). `PickpocketNetwork` (added with
  `PickpocketHud` by `PickpocketInstaller` after the scene loads) measures the E hold on the local player near a
  `ShowArena.AudienceSeats` seat and sends the try as a named message; the server alone checks day, role, jail and reach, adds
  dirty lei to `SharedWalletNetwork.Current.Wallet`, and on a noticed try calls `ShowDirector.NotifyPickpocketNoticed` (hype
  penalty, gasp) and `PoliceNetwork.ReportThief` (bear sent from the yard's edge, thief is "wanted": `PoliceTarget.IsWanted`
  lifts the tent yard's cover, `PoliceBear.SendAfter`).
- Braila progress (#5, #6, #60, `CircusGame.Progress`/`CircusGame.Economy`): the engine-free rules are `TobaccoDebt` (debt,
  instalments paid with clean money), `CrewLevels` (shared crew XP, level 1–3, BR-1) and `LeaveTownRequirement` (truck 2, crew 3,
  first payment, each checked separately, English lines), tested in `BrailaProgressTests`. `BrailaProgressNetwork` (added by
  `BrailaProgressInstaller`) holds them on the server, gives crew XP for finished shows (`ShowDirector.LastResults`) and nights
  with sales, and syncs with named messages (`CircusGame.Progress.State`, `PayRequest`, `PayResult`). The phone has a second
  page, `PhoneProgressPage` ("Debt & departure"), with the pay button and the three requirements; the host's "Leave Braila"
  shows `DemoEndScreen` to everyone. Numbers: `BrailaEconomy.TotalDebtLei`/`FirstDebtPaymentLei` and the constants in `CrewLevels`.
  The morning board (MB-1–MB-4): `MorningBoard` (added by the same installer) shows on every machine at dawn what the night gave,
  what needs care today and the leave requirements with one next step. The lines come from the engine-free `MorningReport`
  (built from `MorningFacts`) and `BrailaNextStep` (dotnet-tested in `MorningReportTests`, which also walks a paper Braila to leaving).
  Each machine measures the night from the synced wallet and crew XP, so there is no message. N toggles it.
  The same board draws the first-night objective (#373, `FirstNightObjective` in Logic/Progress): on day 1 after the show and at night it points the crew to the caravan, since the hire scene skips the old intro.
- Abilities (#71, #72, EV-1–EV-7, `CircusGame.Abilities`): the engine-free rules are in `Assets/Scripts/Logic/Abilities/`
  (`AbilityCatalog` with the 9 demo abilities, `AbilityInventory` with 12 slots, cooldowns and the swap-when-full rule,
  `AbilityInventories` per client, `AbilityEffects` for timed effects, all numbers in `AbilityTuning`; dotnet-tested).
  `AbilityNetwork` (added by `AbilityInstaller` after the scene loads) keeps the real inventories on the host and syncs each
  owner's with named messages; the hold-X `AbilityMenu` is the IMGUI grid. Host-side systems hand out abilities with
  `AbilityNetwork.Current.GrantAbility(clientId, AbilitySource)` (the source picks the rarity, Q40); the drop-off sale in
  `BackRoomNetwork.OnServerSold` already calls it for rare abilities. Other systems read running effects through the static
  `AbilityEffectQuery` (show bonus, laugh, sale price, jump, police blind). F6/F7 grant abilities on the host in debug builds; the
  townsfolk give the common ones for real now (#74, see below), and F5 still works for testing.
  Pranks (#73, PK-1–PK-5): three pranks in the same pool (`AbilityCatalog.SmokeInEyes`, `JellyLegs`, `UpsideDown`, `AbilityDefinition.IsPrank`).
  The host aims them in `AbilityNetwork.Pranks.cs` with the engine-free `PrankRules` (target in front within `PrankTuning.Range`, lobby setting
  `PrankMode`, player lines in `PrankTexts`; dotnet-tested in `PrankTests`); a miss costs no cooldown. The "used" message carries the target, and the
  effect runs on the target in `AbilityEffects`. `PrankEffectView` makes the local target feel it through `FirstPersonPlayer.PrankRoll` and
  `PrankSpeedMultiplier` (kept apart from `CameraRoll`/`MoveSpeedMultiplier`, which the show writes every frame) and a smoke overlay. The lobby
  setting lives in the host's PlayerPrefs (`settings.pranks`), is synced as a named message and is changed in the Esc panel (`ConnectionMenu`). PageUp grants the pranks (debug builds).
- The map (#492, #497, `CircusGame.UI`): one renderer, `TownMapPanel` (IMGUI, clipped to its rect, reads bounds and places from `MapTuning`/`TownMap`/`BrailaTownLayout`, so a smaller town needs no change), used by the full-screen `FullMapScreen` (M, self-installing, closes on Esc, not during `HudContext.Cinematic`, sets `UiMenus.MapOpen`) and the phone's `PhoneMapPage`. Wheel zooms, drag pans, click a place = waypoint to it, click bare ground = drop or remove a pin, right click = free waypoint (or clear it), buttons centre on you / whole town / clear pins. Waypoint and pins are local per player in `MapState` (`MapNavigation` now also holds a free point; `MissionHud.Waypoint` is still drawn by `PhoneMapPage.DrawWaypoint`, cleared on arrival). Engine-free rules in `Logic/World/`: `MapView` (centre, pixels per metre, zoom at cursor, pan, clamp to the area), `MapLabels` (declutter by priority, drop clipped and overlapping boxes, per-kind min zoom), `MapPins`; tests in `MapTests`. Viorel's manual moved from M to U.
- Phone map and marketing (#85, TM-1–TM-6): `PhoneMenu` has four pages (shop, `PhoneProgressPage`, `PhoneMarketingPage`, `PhoneMapPage`). The map
  is local IMGUI over the whole 200 x 200 m town (#411: `MapTuning` bounds = `BrailaTownLayout`; draws the streets, squares, quay/Danube and district names from the layout). `TownMap` (`Logic/World/`) lists the named places (lot, 3 drop-offs with a risk and pay hint, police station, kiosk, tavern, church, clock tower, townsfolk by day) and `TownMap.Pick` finds the tapped marker; `MapNavigation` holds the local waypoint: a click on a marker sets `MissionHud.Waypoint` ("map", drawn by `PhoneMapPage.DrawWaypoint` from `PhoneMenu.OnGUI` even with the phone away), a second click or arriving within 6 m clears it. No scrollbar on the page (#421). Drop-off pay multipliers shown are the suggested ones from `docs/braila-town.md` until #384. Rules: (`MapProjector` and `MapVisibility` in `Logic/World/`, numbers in `MapTuning`; the bear is only drawn
  within 20 m of a player). Marketing promotions (`Promotion`, `PromotionCatalog`, `MarketingCampaign`, numbers in `MarketingTuning`, `Logic/Coupling/`,
  dotnet-tested in `MarketingTests`) are bought with clean money through `MarketingNetwork` (added by `MarketingInstaller`; named messages, server decides).
  `RunDirector.OnShowFinished` asks it for the fill bonus (`TicketSales.Audience(..., fillBonus, ...)`, `RunState.TryRecordShow(..., fillBonus)`) and uses the promotion up.
- Growing and drying tobacco (#37, GD-1–GD-6, `CircusGame.Night`): the engine-free rules are `PlantBox` (empty, growing, ready; watered on time, late
  or never sets the leaf quality), `DryingRack` (6 hooks, dry, then brittle) and every number in `GrowTuning` (dotnet-tested in
  `TobaccoGrowingTests`). They are owned by `BackRoomFactory` (`PlantBoxes`, `Rack`) and ticked in `BackRoomFactory.Tick` while the
  factory is open. New `NightItemKind.Seed`/`FreshLeaves`, `FactoryTarget.SeedTray`/`PlantBox1`–`4`/`DryingRack` and the matching
  `FactoryAction`s reuse the one-item-in-hands rule; the grown dried tobacco feeds the existing blending bowl. The state travels at the end
  of the existing back room state message; `GardenView` (added by `NightFactoryInstaller`) draws the plants and hanging bundles. The
  starter tobacco on the shelf stays; only starter-quality tobacco (`BackRoomFactory.GoesToShelf`) can go back on it.
- Easter-egg houses (#50, EE-1–EE-5, `CircusGame.EasterEggs`): three grey-box houses inside the yard's west and east edges, each
  with a small secret and a legendary ability (`AbilitySource.EasterEgg`) once per player and session. The engine-free rules
  are in `Assets/Scripts/Logic/EasterEggs/` (`EasterEggRules` with the claims and the three puzzles, `PressurePlate`,
  `EasterEggLines` in English, numbers in `EasterEggTuning`; dotnet-tested): the owl house's door opens only at night, the
  creaky house's hatch opens when someone stands on a hidden plate for 2.5 s, the fortune teller wants a top-quality pack.
  `EasterEggNetwork` (added with `EasterEggLevel`, `EasterEggView` and `EasterEggHud` by `EasterEggInstaller` after the scene
  loads) keeps the rules on the host only: players press E at a door and ask with a named message, the host checks where they
  stand, the time of day and what they carry, grants through `AbilityNetwork.Current.GrantAbility` and answers; the plate's
  state is synced to everyone. Positions are in `EasterEggLocations`.
- Townsfolk and town-unique abilities (#74, NA-1–NA-5, `CircusGame.Townsfolk`): three grey-box Braila townsfolk (Vasile the
  fisherman, Rodica the baker, old Petru the accordion player) stand in the south half of the yard by day and go home at night.
  The engine-free rules are in `Assets/Scripts/Logic/Townsfolk/` (`TownsfolkRules`: a common ability per townsperson, player and
  in-game day, the town NPC's gift once per player and session, `Check` then `Record` so a failed grant claims nothing;
  `TownsfolkCatalog`: who, where (x/z) and which one is the town's NPC; English lines in `TownsfolkTexts`, numbers in
  `TownsfolkTuning`; dotnet-tested in `TownsfolkTests`, which also keeps them clear of the other E spots). Braila's
  `TourCity.Npc` is Stefan, who is already crew, so Petru stands in and gives `AbilityCatalog.BrailaCharm` (the first
  town-unique ability: `AbilityDefinition.TownId`, `AbilityCatalog.TownAbilityFor`; `AbilityCatalog.PoolOf` and so `Pick` leave
  town-unique abilities out of the random pools). `TownsfolkNetwork` (added with `TownsfolkLevel`, `TownsfolkView` and
  `TownsfolkHud` by `TownsfolkInstaller`) works like the easter-egg houses: E within reach, a named message, the host checks
  position and time, grants through `AbilityNetwork.GrantAbility(..., AbilitySource.NpcTalk)` or the new
  `AbilityNetwork.GrantSpecific(clientId, abilityId)`, and answers only the talking player. Grant notices are English now (`AbilityTexts`).
- Truck, smoking and night factory sounds (#101, LY-1–LY-8, `Assets/Scripts/Runtime/Audio/`, namespace
  `CircusGame.Audio`): all made in code (`SoundSynth` helpers, clips in `TruckSounds`, `SmokingSounds`,
  `FactorySounds`; no audio files). `SoundEffectsInstaller` adds them after the scene loads. `TruckAudio` goes on the truck
  on every machine and only reads its position and `SeatOf`, so it needs no sync; the engine and skid levels come from
  the engine-free `EngineSoundModel` (`Logic/Audio`, with every number in `AudioTuning`). The horn (V) is the only synced
  sound: a named message through `TruckAudioDirector`, checked on the host. `SmokingAudio` watches
  `ShowParticipant.InhaleProgress` and `ShowDirector.SmokeRingBlown`; `FactoryAudio` diffs the factory state on
  `BackRoomNetwork.FactoryChanged`. The settings volume (UI-5) is `AudioListener.volume`, so new sources need no code for it.
- Crew hiring (#58, #59, CR-1–CR-3, `CircusGame.Night`/`CircusGame.Economy`): the crew starts with Stefan only. `CrewRoster` (Logic, owned by
  `BackRoomFactory.Roster`, with every price and `MaxCrew`) says who is hired; the mouse, the blind man and the new snake man
  (`CrewId.SnakeMan`, `FactoryTarget.CrewSnakeMan`) are `ShopItemKind.Crew` items in the phone shop, bought with clean money.
  `PhoneShopNetwork` hooks each hire to `BackRoomFactory.HireCrew` through `SetEffect`; the roster mask is sent in the back room state
  message, so late joiners get it. `Plan` ignores unhired crew and `CrewView` hides them. Tests: `CrewRosterTests`.
- The later crew artists and hidden talents (#61–#66, CA-1–CA-8, `CircusGame.Night`): `CrewId.Bear`, `Tiger`, `Dwarf`, `FatMan` (ids 4–7,
  `FactoryTarget.CrewBear`–`CrewFatMan`) are more `CrewDefinition` rows; their traits are data on the definition (`CanStaffPosts`,
  `FatigueFactor`, `MachineJobFactor`, `CanCarryToTruck`), and every number (prices, wages, `MaxCrew` = 6, talent thresholds) is in
  `ArtistTuning`. The tiger never takes a post; `BackRoomFactory.TigerOnGuard` makes `PoliceNetwork` shorten `PoliceBear.SightRange`
  (`PoliceRules.SightRange`). `CrewTalents` (on `BackRoomFactory.Talents`) unlocks one talent each for the fat man (top-quality blend smoked
  on stage, reported by `ShowDirector.CrewTalents.cs`, which also gives the show-start hype), the blind man (hand rolls) and the dwarf (jobs);
  its mask is one byte at the very end of the back room state message. The phone shop and the crew prompt show the talent line;
  `CrewView` builds the animals from primitives and the people as rigs (#443). Tests: `CrewArtistTests`.
- The 14 approved freakshow artists (#67, FA-1–FA-7, `CircusGame.Night`/`CircusGame.Show`): the snake person is the existing
  `CrewId.SnakeMan`; the other 13 are `CrewId` 8–20 (`KnifeThrower` … `Clown`, `FactoryTarget.CrewKnifeThrower`–`CrewClown` = 30–42), more
  `CrewDefinition` rows with one night trait each (job time, roll range, `FatigueFactor`, `MachineJobFactor`, the new `BowlJobFactor`, `CanStaffPosts`,
  and `CanCarryToTruck`, which is now data). Every number (prices, wages, traits, stage numbers) is in `FreakshowTuning`; they are `ShopItemKind.Crew`
  items, so they stay out of Braila's "buy everything" target, and `MaxCrew` stays 6. Their stage side is `FreakshowActs` (Logic/Show): opening hype,
  a crowd reaction and an announcer line (`Opening`, capped), and a ×1.1 boost on a favourite `TrickFamily` (`FamilyFactor`, capped, never on fixed
  steps). `ShowDirector.FreakshowArtists.cs` snapshots the roster at show start and multiplies it in `ApplyTrick`. The roster and paid masks' bits 8–23
  ride as two `ushort`s at the very end of the back room state message. `CrewView` builds each artist (rig plus props, #443) and fills the bunks in id order
  of the hired crew. Tests: `FreakshowArtistTests`.
- Back room expansions (#38, UD-1–UD-6, `CircusGame.Night`): three one-time phone shop items (`ShopItemKind.Expansion`, clean money, not in the
  "buy everything" target). `FactoryExpansions` (flag enum `Expansion`) lives on `BackRoomFactory.Expansions`; the shop's `SetEffect` calls
  `BackRoomFactory.UnlockExpansion`. The rolling machine is `FactoryTarget.RollingMachine` (`FactoryAction.MachineRoll`; steady quality 50–75 from
  `RollQuality.MachineQuality`, 2 s cooldown, also a crew post at half job time), the bigger rack is `DryingRack.MakeBigger` (10 hooks, 25 % faster),
  the secret room is `SecretStash` (4 packs, `FactoryTarget.SecretRoom`) plus a smaller fine (`PoliceRules.FinePercentFor`). All numbers in
  `ExpansionTuning`; tests in `ExpansionTests`. The state is appended at the very end of the back room state message (mask, 4 extra hooks, stash count
  and 4 item slots, fixed size). `ExpansionView` hides the machine and hatch until bought and widens the rack.
- Cigars (#46, CG-1–CG-7, `CircusGame.Night`): a fourth one-time expansion, `Expansion.CigarBench` (`ShopCatalog.CigarBenchId`, clean money,
  `ShopItemKind.Expansion`). `CigarBench` (Logic, on `BackRoomFactory.Cigars`) takes one home-grown dried leaf (`CigarBench.IsWrapLeaf`: dried
  tobacco that `GoesToShelf` rejects), is wrapped in turns with a rest between them (`FactoryAction.WrapCigar`), presses while the factory is open
  and gives a `NightItemKind.Cigar`. Drop-offs buy it with `FactoryAction.SellCigar` (`SalePricing.CigarPrice`, one of the customer's nightly sales);
  it is illegal to carry and fits nowhere but hands and the workbench. All numbers in `CigarTuning`; tests in `CigarTests`. The bench state is 4 bytes
  appended after the expansions in the back room state message. `ExpansionView` hides the bench until bought; `CigarBenchView` draws the leaf and cigar.
  No crew post and no stage effect yet (CG-7).
- Crew wages in cigarettes (#36, WG-1–WG-7, `CircusGame.Night`): every morning each hired crew member expects a wage (`CrewWages`, `WagePayment`,
  `WageMood`, all numbers in `WageTuning`; Logic, dotnet-tested in `CrewWagesTests`). The wage is taken from finished packs on the back room
  workbench (lowest quality first, good cigarettes count double). Unpaid crew get grumpy (slower, sloppier, more tired) and strike after 3 unpaid
  mornings. `BackRoomFactory.Wages` holds it (server decides; `StartNewMorning` is called by `NightDirector` at dawn, `PayWages` by the host through
  `BackRoomNetwork.RequestPayWages`); the state travels at the end of the back room state message. `WagePanel` (added by `NightFactoryInstaller`)
  shows what is owed by day on every machine; the host pays with its button or J.
- The first-day intro (issue #4, IN-1–IN-8): the engine-free `IntroScript` state machine, `IntroDialogue` (English text) and
  `IntroTuning` are in `Assets/Scripts/Logic/Intro/` (dotnet-tested). `IntroNetwork` (`CircusGame.Intro`, added with
  `IntroHud` by `IntroInstaller` after the scene loads) runs it on the host, confirms events (player near Stefan, E near her,
  tent reached, `DayNightCycle.PhaseChanged` night 1, station reached) and syncs step + line as a named message; clients
  only send "talk" and late joiners get the current step. Stefan is not a new figure: `CrewView` asks
  `IntroNetwork.TryGetStefanSpot` for a temporary position by the truck and in the back room. Host skips with F10 or
  `-skipintro` (`LaunchOptions.SkipIntro`).
- Game HUD (UI-9–UI-12, CH-7–CH-9, `CircusGame.UI`): every interact prompt goes through `InteractPrompt.Draw(prompt, title)` (key chip +
  verb under the crosshair; "E: verb", "Hold E: verb" or "[E] verb", a trailing "(...)" becomes the detail line), never a boxed label.
  `HotbarHud` (self-installs, adds `InventoryScreen`) shows the bag and a small ability strip; bottom-centre HUD should start above
  `HotbarHud.ReservedHeight`. All IMGUI scales through `UiTheme.BeginScaled()` (`ScaleFactor` = height / 720 × `GameSettings.UiScale`,
  also below 1). `DisplaySettings` owns window mode, resolution and Alt+Enter (Unity's own switch is off in the player settings).
  Esc opens the centred pause menu in `ConnectionMenu.DrawHud`.
  Missions (UI-16, POL-19, POL-20): `MissionHud` (self-installing, `CircusGame.UI`) is the one place that draws the objective line
  (`MissionHud.Objective(source, text)`), the GTA-style banner (`Announce` for a new objective, `Complete` for a finished one) and the
  smoothed waypoint (`Waypoint(source, world)`). `IntroHud`, `HireHud`, `LotSetupHud` and `RoadTripHud` call it instead of drawing their own.
  The Esc pause menu (UI-15) is `PauseMenu` (poster look via `MenuBackdrop`, pages Controls, Settings, Invite, confirm for the host), drawn by
  `ConnectionMenu.DrawHud` while the cursor is free and no other panel is open; it never touches `Time.timeScale`.
  Context (UI-13): `HudContext` says what fits the moment (`Cinematic`, `Seated`, `Busy`, `SettingUpLot`, `NearRing`, `NearBackRoom`,
  `ShowsShowHud`); new HUD pieces should ask it instead of drawing everywhere.
  The bag (BAG-1–BAG-3): what a player carries is a `PlayerBag` (6 slots, `Logic/Night/`) per player on `BackRoomFactory.Bags`; the selected
  slot is "the hands", so `GetHeld`, `Plan` and every one-item rule only see that slot. `FactoryInteractor` picks slots (1–6, scroll) and uses
  `BackRoomFactory.PlanAnySlot` so E falls back to a free or matching slot; the slot rides along in the interact message. Stations outside the
  back room call `PrepareHands(clientId, kind)` on the host and `HeldFor` in their prompts. The police use `Carries`/`TakeWhere` over the whole
  bag. The state message sends every bag (client id, selected slot, 6 items). Abilities are no longer on the number keys (X wheel, inventory).
- HUD zones (#475, #471, `CircusGame.UI`): the engine-free `HudLayout.Compute(width, height)` (`Logic/UI/`, dotnet-tested in `HudLayoutTests` at UI scale 0.75 to 1.5, 16:9 and 16:10, minimum 768 x 480
  virtual px) gives the fixed zones `Clock`, `Objective` (top, left of the clock), `DevHints`, `Banner`, `Notices` (left column: tip card, "Press B" note), `Wallet`
  (right column, beside the hotbar when it clears it, above it when not), `Prompt` (centre between the columns, low), `Hotbar` and `WaypointArea`. No two zones overlap. After
  `UiTheme.BeginScaled()` read them as `UiTheme.Hud`; a new HUD piece picks a zone (or adds one to `HudLayout` and its test) and draws inside it. `MissionHud` wraps long objectives in the objective
  zone (a second objective source in the same frame is not drawn), `OnboardingHud` hides during shows. Start-up (#495): `ArtDressing` builds the town one step per frame in a coroutine
  (`ArtDressing.Building`, `BuildProgress`) and `LoadingScreen` shows its poster card with "Building Braila N%" and eats clicks until it is done. `GameBootstrap.Awake` (level, `ShowWorld`) still runs before the first frame.
- HUD pass 2 (#475, #477): `UiTheme.Panel` draws the poster frame (hard shadow, inner rule, red top strip) for every panel. `ShowHud` keeps the show status panel in the `HudLayout.Notices` zone (clipped, above the "Press B" note; tip cards are hidden near the ring and in shows), the prep timer and the feed in the `Banner` zone, and shows `ShowDirector.StartLock` instead of "Start the show at the red button" once the day's show is used. `DayBoard` hides while the result board is up. `StefanView` lifts her body a little when she tilts (bow 30 degrees), so the boots stay above the ring floor.
- Onboarding hint cards (OB-1–OB-4, `CircusGame.Onboarding`): the engine-free `HintTracker` (queue, shown once, stale drop, pause,
  save/load), `HintRules` + `HintSituation` (when each hint applies), `HintCatalog` (English text) and `HintTuning` are in
  `Assets/Scripts/Logic/Onboarding/` (dotnet-tested in `OnboardingHintTests`). `OnboardingHud` (added by `OnboardingInstaller` after
  the scene loads) is local only: it reads state other systems already replicate, sends nothing, and draws one card bottom left.
  `OnboardingHints` keeps the seen set in PlayerPrefs; F1 dismisses, F2 turns all off, `GameSettings` has the toggle and reset.
- Main menu and lobby (CH-2, CH-15, `CircusGame.Lobby` / `CircusGame.UI`): while offline `ConnectionMenu` draws `MainMenuScreen`
  (New Game, greyed Continue until autosave exists, Join Game, Settings, Quit) on `MenuBackdrop` (poster treatment over the live shot,
  which `MenuCameraDrift` swings slowly). Hosting opens the lobby: the engine-free `LobbyRoster` (players, Ready flags, Started; texts in
  `MainMenuTexts`; dotnet-tested in `LobbyRosterTests`) is owned by the host's `LobbyNetwork` and synced as named messages (clients only send
  Ready). `LobbyScreen` covers the game while `LobbyNetwork.InLobby` (`UiMenus.LobbyOpen` frees the mouse and blocks movement); Play calls
  `DayNightCycle.RestartDayOne`. Late joiners after Play skip the lobby; `-host` skips it too. All three are added by `LobbyInstaller`.
- The road between towns (#80, K3, VJ-1–VJ-6, `CircusGame.Travel`): the engine-free `RoadTrip` state machine (Leaving, Cutscene,
  Arriving, Arrived, Finished), `RoadTripTuning`, `RoadTripCaptions` (English cards) and `RoadTripRiders` (pull-back of anyone who
  leaves the truck) are in `Assets/Scripts/Logic/Travel/` (dotnet-tested). `RoadTripNetwork` (added with `RoadTripHud` and the
  grey-box roads `RoadTripLevel`: the road out 4000 m from the yard, by `RoadTripInstaller`; the drive in has no road of its own since #496) runs it on the server, teleports the truck
  (`TruckController.TeleportTo`), puts stragglers back (`TruckController.TryForceSeat`), holds the truck still in the cutscene
  and at the arrival (`TruckController.DriveLocked`) and syncs phase, time and distance as a named message. `BrailaProgressNetwork.TryLeaveBraila`
  starts the trip first when `RoadTrip.Enabled` (default on, `-noroadtrip` switches it off) and shows `DemoEndScreen` when it is over.
  The host skips the cutscene with Enter.
  The arrival in Braila (CH-3, CH-16): `RoadTrip.BeginArrival` starts straight in the cutscene with `IsArrival` set (sent at the end of the
  state message); `RoadTripNetwork.TryBeginArrival` force-seats everyone (host at the wheel), plays the city flyover and English `ArrivalCaptions`
  in `RoadTripHud`, and ends with the truck where it stopped, just short of the lot's south gate: the truck starts on the port square facing west (`RoadTripLevel.ArriveStart`/`ArriveYaw`) and the crew drives `BrailaTownLayout.ArrivalRoute` (west down the Boulevard and the circus road, north up the circus lane; `TryMeasureArrival` measures progress along it), then through `GreyboxLevel`'s south gate (`GateX`) to the parking field. No teleport or fade at the end. `ArrivalDirector` starts it on the host when `LobbyNetwork.Started` fires.
  Opening mood (AR-1): the engine-free `OpeningMood` (Logic/Travel) says when it is on (arrival trip running or the hire scene still locking the phones) and fades it; `OpeningMoodDirector` (added by `SoundEffectsInstaller`, local only) sets `ScreenGrade.DuskBlend` (golden light in the sky fog and colour grade) and plays the code-made `RadioSounds` Romanian pop loop quietly under it.
  Uncle Viorel's call (AR-5, AR-8): the engine-free `ArrivalCall` runs on every machine from the synced trip progress; `RoadTripHud` draws it
  with the reusable `CallCard` (poster portrait from `Resources/Portraits`, pop-in, shake while ringing, typed subtitle) and plays it through
  `CallVoice` (code-made car-phone ring and phone-filtered gibberish per line). Later calls can reuse both.
  Viorel's manual (LOT-2, LOT-2b, `CircusGame.Manual`): the engine-free `ViorelManual` (five `ManualPage`s with a `ManualDoodle` each, English text,
  dotnet-tested in `ViorelManualTests`) and `ManualTuning`. `ManualNetwork` (added with `ManualScreen` by `ManualInstaller`) holds one crew flag
  "the book is found" (host decides, named messages `CircusGame.Manual.State`/`Found`); it starts false when the lobby's Play fires (not with
  `-skipintro`, and `-host` keeps the book). A tap of E in the passenger seat or at the cab's passenger door opens the glovebox
  (`ManualNetwork.CanReachGlovebox`), U opens the book once found (M is the map since #497). `ManualScreen` draws the pages and doodles with IMGUI lines (no art files).
- Setting up the empty lot (CH-6, CH-17, CH-18, `CircusGame.Lot`): the engine-free `LotSetup` (tent and three pieces of prep room gear on the
  truck bed, one item carried per player, the crew raises the tent together, `LotSetupTuning`, English `LotSetupTexts`; dotnet-tested in
  `LotSetupTests`). `LotSetupNetwork` (added with `LotSetupView`, `LotSetupInteractor` and `LotSetupHud` by `LotSetupInstaller`) packs the lot on
  the host when `LobbyNetwork.Started` fires (not with `-skipintro`; `-host` never fires it), takes pick-up, put-down and raise requests as named
  messages, checks positions with `LotSpots` and syncs the state. Every machine sets `ShowDirector.SetupLockedReason` (read through
  `ShowDirector.StartLock`) and `AudienceCrowd.Hidden` from its copy. `LotSetupView` hides `ShowArena`'s parts by name until they are built.
  The tent spot is fixed (the ring's centre) until the bigger suburb lot exists. The raise is staged in `LotSetupView` (poles, then canvas, then flags, POL-29), and `TentRaiseFx` adds the peg knocks with dust and a camera jolt (`FirstPersonPlayer.ShakeRoll`) and the fanfare and confetti when the tent stands (POL-30, POL-31), all local from the synced `Workers` count. The ring, the benches and the ticket booth are lot items too (#261, LOT-6, LOT-6b): `LotSetup.PlaceFor` sends them to `LotPlace.BigTop` (inside the poles) and `LotPlace.Entrance` (`ShowArena.TicketBoothSpot`, where `ShowArena` builds the grey-box booth); `LotSetupView` hides their arena parts by name until they are unpacked. F4 finishes the setup on the host in debug builds. `CaravanView` (#262, LOT-7, local only, added by `LotSetupInstaller`) draws the caravan hitched behind the truck while the setup is active and parked at `CaravanView.ParkedSpot` (-14, 25, yaw 270, #476/#501: west of the back room, clear of the big top's canopy) afterwards; its rear doorway, lit by the door lamp at night, is the factory entrance. `CaravanView` is exception-safe (#491): the glow shader is `UsableOrNull(URP/Unlit)` or the vertex-shade shader, colours are looked up with a fallback, a failed build is logged once and the caravan is skipped. Its look (#453): the engine-free `CaravanMeshes.Build` (`Logic/Lot/`, dotnet-tested in `CaravanMeshTests`) returns one `MeshData` per `CaravanPart` (body panels, trim rails and seams, barrel roof with ribs, framed windows with uneven curtains, door with steps and lamp, chimney, twin axles with mudguards, A-frame drawbar, stabiliser jacks that `CaravanView` shows only while parked, the rear star roundel, rust and paint chips) in the same flat-shaded `SolidShapes` style as the town; about 3.5k triangles. The circus is "Circul Lazar" (`CaravanLettering`, a stroke alphabet with slant and wobble for the brushed name) and the ugly painted clown is flat polygons on the -X wall, the side door (+X) is only painted; the way in is the rear (-Z). `CaravanView` builds the parts once through `CharacterMeshCache` with one shared vertex-shade material per part colour; `Glass` and `Lamp` share the unlit glow material that goes warm at night. Local axes: +Z to the hitch, y = 0 the ground; keep the width inside 1.8 m of the centre (the gap beside the back room). The caravan is the back room from the start (LOT-7, LOT-7b): `CaravanStages.NeedsBigTopRoom` (Logic/Night, dotnet-tested in `CaravanStagesTests`) lists the stations that only exist once the crew buys `Expansion.BigTopRoom` (phone shop item `ShopCatalog.BigTopRoomId`, `ExpansionTuning.BigTopRoomPrice`): seed tray, plant boxes, drying rack, rolling machine, secret room and cigar bench. `BackRoomFactory.IsStationAvailable` and `Plan` enforce it on the server, `ExpansionView` hides the stations on every machine, and the extras can only be bought once the big top room is owned. Blending and rolling (with shelf, jars, workbench and pack holder) work from the start. The caravan interior (LOT-7, #501): the caravan is the room. `CaravanMeshes` builds real wall slabs with an inner skin (`CaravanPart.Inner`), a floor at `FloorTop` (0.58), a ceiling and a 1 m rear doorway with two steps (the star roundel moved to the front wall). `CaravanView` adds box colliders (walls, floor, ceiling, steps, chassis) and two inside lights, enabled only while `CaravanView.IsParked` (hitched it must not catch the truck). The engine-free `CaravanInterior` (Logic/Night, dotnet-tested in `CaravanInteriorTests`: inside the box, no overlap, aisle free, no big-top stations, clear of tent and back room) holds the parked pose, the interior box and a `CaravanSlot` per station in caravan axes (shelf, workbench, bowl and jars on the blending table, rolling table, pack holder). `CaravanLayout` (Runtime/Night, added by `NightFactoryInstaller`, local on every machine from the synced expansions and `CaravanView.IsParked`) moves those markers to the slots' world poses (the server reads the markers' colliders, so reach checks follow), hides them and makes them triggers while the caravan is hitched, and puts them back with the big top room. Crew posts and idle bunks come from `CaravanInterior.CrewSpot`/`BunkSpot` through `CaravanLayout.CrewSpot`/`BunkSpot` (idle crew wait beside the caravan). `HudContext.NearBackRoom` is also true by the caravan. The old "Caravan wall" strip is gone. Until then the back room building itself (walls, floor, roof, lamps) is hidden too (`ExpansionView`, LOT-11), so the lot starts with no building. Buying the big top room puts everything back and removes the wallPeg beat (#260, LOT-5, LOT-5c): one beat, `PegHammering` (Logic/Lot, `PegHammeringTests`; 0.9 s, good window 0.22 s) on the network's server time (`LotSetupNetwork.BeatClock`). `TentRaiseFx` knocks pegs on every beat on every machine and draws the closing ring near the tent; a click (the `Player/Attack` action, read by `LotSetupInteractor`) gives instant local feedback (bigger knock, dust, jolt, "Bang on the beat!") but only sends the claimed beat phase (request kind `Hammer`). The host alone judges it against its own beat clock (`PegHammering.Hit`, lag tolerance `MaxLagSeconds`), and a good hit makes that player count as one more worker (the same `HelperShare`) for `ActiveSeconds`, only while someone holds E and still capped by `MaxWorkers`, so the beat is the only thing that changes the raise speed . Unpacking the tent (#451): the steps are now `CarryTent` -> `SpreadTent` -> `DrivePegs` -> `RaiseTent` -> `UnpackGear`. `LotSetup` (Logic/Lot, `LotSetupTests`) holds `SpreadProgress` (hold E at the spot, `Spread(workers, dt)`, `LotSetupTuning.SpreadSeconds`, same helper share as the raise) and four corner pegs (`PegCorners`, `TryHammerPeg(corner)`, `PegHits`/`PegDepth`/`PegsDriven`, `PegHitsNeeded` good knocks each); `Raise` only works once all four are in. Corner `i` is `LotSpots.PegCorner(i)` (tent spot ± `PegCornerOffset` on both axes, `LotSetup.CornerSigns`), and `LotSpots.NearestOpenPeg` picks the open corner in `PegReach`, used by the host and the prompt alike. A click near a corner sends the existing `Hammer` request; the host picks the corner itself, judges the click with `PegHammering.Hit` on `BeatClock` and calls `TryHammerPeg`, so different players can do different corners at once. The lot state message ends with the spread float and the four peg hit bytes (after the posters). `LotSetupView` shrinks the bundle as the canvas spreads on the ground, shows the pegs (they sink with each knock), a pulsing spot where a peg is missing and a rope per driven peg until the tent is up; `TentRaiseFx.PegFeedback` plays the thud and dust at the peg on every machine; `LotSetupHud` puts a `MissionHud` waypoint on each open corner. F4 still finishes everything.
  The tent spot is fixed (the ring's centre) until the bigger suburb lot exists. The raise is staged in `LotSetupView` (poles, then canvas, then flags, POL-29), and `TentRaiseFx` adds the peg knocks with dust and a camera jolt (`FirstPersonPlayer.ShakeRoll`) and the fanfare and confetti when the tent stands (POL-30, POL-31), all local from the synced `Workers` count. The tent's marker is hidden once the tent lies on its spot, and `AudienceCrowd.PresentCount` is 0 while the lot setup runs or posters are left to hang, so the benches stay empty until the pre-show lets people in (#473). The ring, the benches and the ticket booth are lot items too (#261, LOT-6, LOT-6b): `LotSetup.PlaceFor` sends them to `LotPlace.BigTop` (inside the poles) and `LotPlace.Entrance` (`ShowArena.TicketBoothSpot`, where `ShowArena` builds the grey-box booth); `LotSetupView` hides their arena parts by name until they are unpacked. F4 finishes the setup on the host in debug builds. `CaravanView` (#262, LOT-7, local only, added by `LotSetupInstaller`) draws the caravan hitched behind the truck while the setup is active and parked at `CaravanView.ParkedSpot` outside the back room's east door afterwards (its lit door is the factory entrance, #378). Its look (#453): the engine-free `CaravanMeshes.Build` (`Logic/Lot/`, dotnet-tested in `CaravanMeshTests`) returns one `MeshData` per `CaravanPart` (body panels, trim rails and seams, barrel roof with ribs, framed windows with uneven curtains, door with steps and lamp, chimney, twin axles with mudguards, A-frame drawbar, stabiliser jacks that `CaravanView` shows only while parked, the rear star roundel, rust and paint chips) in the same flat-shaded `SolidShapes` style as the town; about 3.5k triangles. The circus is "Circul Lazar" (`CaravanLettering`, a stroke alphabet with slant and wobble for the brushed name) and the ugly painted clown is flat polygons on the -X wall, so the door (+X) still faces the back room. `CaravanView` builds the parts once through `CharacterMeshCache` with one shared vertex-shade material per part colour; `Glass` and `Lamp` share the unlit glow material that goes warm at night. Local axes: +Z to the hitch, y = 0 the ground; keep the width inside 1.8 m of the centre (the gap beside the back room). The caravan is the back room from the start (LOT-7, LOT-7b): `CaravanStages.NeedsBigTopRoom` (Logic/Night, dotnet-tested in `CaravanStagesTests`) lists the stations that only exist once the crew buys `Expansion.BigTopRoom` (phone shop item `ShopCatalog.BigTopRoomId`, `ExpansionTuning.BigTopRoomPrice`): seed tray, plant boxes, drying rack, rolling machine, secret room and cigar bench. `BackRoomFactory.IsStationAvailable` and `Plan` enforce it on the server, `ExpansionView` hides the stations on every machine, and the extras can only be bought once the big top room is owned. Blending and rolling (with shelf, jars, workbench and pack holder) work from the start. The caravan interior (LOT-7): `CaravanLayout` (Runtime/Night, added by `NightFactoryInstaller`, local on every machine from the synced expansions) shows the "Caravan wall" `BackRoomLevel` builds at x = 2.5 and moves the shelf, workbench, blending table (bowl and jars), rolling table and pack holder into the narrow strip east of it; the server reads the moved markers, so reach checks follow. Crew post spots and the idle bunks come from `CaravanLayout.CrewSpot`/`BunkSpot` (idle crew wait outside the caravan's door). Buying the big top room puts everything back and removes the wallPeg beat (#260, LOT-5, LOT-5c): one beat, `PegHammering` (Logic/Lot, `PegHammeringTests`; 0.9 s, good window 0.22 s) on the network's server time (`LotSetupNetwork.BeatClock`). `TentRaiseFx` knocks pegs on every beat on every machine and draws the closing ring near the tent; a click (the `Player/Attack` action, read by `LotSetupInteractor`) gives instant local feedback (bigger knock, dust, jolt, "Bang on the beat!") but only sends the claimed beat phase (request kind `Hammer`). The host alone judges it against its own beat clock (`PegHammering.Hit`, lag tolerance `MaxLagSeconds`), and a good hit makes that player count as one more worker (the same `HelperShare`) for `ActiveSeconds`, only while someone holds E and still capped by `MaxWorkers`, so the beat is the only thing that changes the raise speed . Unpacking the tent (#451): the steps are now `CarryTent` -> `SpreadTent` -> `DrivePegs` -> `RaiseTent` -> `UnpackGear`. `LotSetup` (Logic/Lot, `LotSetupTests`) holds `SpreadProgress` (hold E at the spot, `Spread(workers, dt)`, `LotSetupTuning.SpreadSeconds`, same helper share as the raise) and four corner pegs (`PegCorners`, `TryHammerPeg(corner)`, `PegHits`/`PegDepth`/`PegsDriven`, `PegHitsNeeded` good knocks each); `Raise` only works once all four are in. Corner `i` is `LotSpots.PegCorner(i)` (tent spot ± `PegCornerOffset` on both axes, `LotSetup.CornerSigns`), and `LotSpots.NearestOpenPeg` picks the open corner in `PegReach`, used by the host and the prompt alike. A click near a corner sends the existing `Hammer` request; the host picks the corner itself, judges the click with `PegHammering.Hit` on `BeatClock` and calls `TryHammerPeg`, so different players can do different corners at once. The lot state message ends with the spread float and the four peg hit bytes (after the posters). `LotSetupView` shrinks the bundle as the canvas spreads on the ground, shows the pegs (they sink with each knock), a pulsing spot where a peg is missing and a rope per driven peg until the tent is up; `TentRaiseFx.PegFeedback` plays the thud and dust at the peg on every machine; `LotSetupHud` puts a `MissionHud` waypoint on each open corner. F4 still finishes everything.
  Posters in town (#263, LOT-8, LOT-8b, SH-1): the engine-free `TownPosters` (Logic/Lot, `TownPostersTests`) lives on `LotSetupNetwork.Posters`; a new game hands out `LotSetupTuning.PostersPerGame`, E at a free board in `LotSpots.PosterSpots` hangs one (request `HangPoster`, works after the setup too), the count and mask ride at the end of the lot state message, and `RunDirector` adds `Posters.FillBonus` to the show's fill bonus. F4 finishes the setup on the host in debug builds.
- Building and decorating the lot (#502, `CircusGame.Decor`): the crew dresses the lot itself. The engine-free rules are in `Assets/Scripts/Logic/Decor/`
  (`DecorCatalog` of 10 `DecorKind`s in three tabs: string lights, bunting, torches / entrance gate "Circul Lazar", arrow signs, poster columns /
  cages, glass cabinets, artist banners, hay bales; no stalls; `DecorLedger` = standing `DecorPiece`s + the stock of wood, fabric and paint;
  `DecorRules.CheckSpot` = inside the lot, off the `DecorZones` (big top, back room, caravan, truck parking field, booth plaza, gate lane, east
  gate; only the gate may straddle path zones) and off other pieces, using the turned-rectangle `DecorFootprint`; `DecorScore` = points per kind
  with 0.75 diminishing returns and a total cap, turned into a fill bonus (max +20 %) and start hype (max +6); every number in `DecorTuning`;
  dotnet-tested in `DecorTests`). Materials are bought in bundles of 5 with clean money (`SharedWallet.TrySpendClean`, never dirty); each piece
  costs some of each, taking one down gives back half. The meshes are `DecorMeshes` (Logic/Art: low-poly, vertex shade, a body mesh and a glow
  mesh for lit pieces, the gate lettered with `Decals.Text` on both faces). `DecorNetwork` (added with `DecorView` and `DecorBuilder` by
  `DecorInstaller` after the scene loads) is the host's: named messages `CircusGame.Decor.Request` (buy / place / move / remove), `.Result`
  and `.State` (stock and next id first, every piece at the very end, also for late joiners); the host also checks the lot is open, the
  builder is not jailed and stands within `DecorTuning.BuildReach`. `DecorView` draws the pieces on every machine (shared materials from
  `DecorModels`, box colliders for solid ones, the glow material turns bright at night). `DecorBuilder` is local: key 0 opens the build menu
  (materials, pieces, "Move or take down a piece"), the ghost snaps to a 0.5 m grid and is green or red from the same `DecorRules` check,
  scroll or , / . turn it in 15 degree steps, click places, right click stops, in move mode a click picks a piece up and Delete takes it down.
  While a piece is placed the wheel does not change the bag slot (`DecorBuilder.IsPlacing` is read by `FactoryInteractor`). `RunDirector`
  adds `DecorNetwork.FillBonus` to the show's fill bonus (like posters and marketing) and `StartHype` to the start hype, and the result board
  shows `DecorTexts.BoardLine`. Key check: every letter key and 1-6 were already bound, so the menu is on 0 and turning also on , and . .
- Stefan's hire scene (#258, LOT-1, LOT-3, `CircusGame.Hire`): the engine-free `StefanHire` (phases Off, Pending, Walking, Waiting, Handout, Done; `HireTuning`, English `HireTexts`; dotnet-tested in `StefanHireTests`) runs on the host in `HireNetwork` (added with `HireView` and `HireHud` by `HireInstaller`; named messages `CircusGame.Hire.State`/`Hire`). A new game from the lobby (not `-skipintro`) skips the old first-day intro (`IntroNetwork.SkipForEveryone`), locks the phone (`HireNetwork.PhonesUnlocked`, read by `PhoneMenu`) and the lot's crates (`HireNetwork.LotOpen`, read by `LotSetupInteractor`/`LotSetupHud`) until Stefan, who walks in after the drive, is hired with a tap of E and hands out the phones. `CrewView` places her through `HireNetwork.TryGetStefanSpot`. `HireView` also puts up the "LOT FOR RENT" board at the lot's edge (AR-7) until the phones are unlocked. Stefan only starts to walk in once the drive is over and the truck has stood still inside the marked parking field (`ParkingZone`, Logic/Hire; centre `HireSpots.ParkZone`, yaw `ParkZoneYaw`; painted by `HireView` and pointed at with a `MissionHud.Waypoint` while Pending) for `ParkSeconds` (objective "Park the truck in the marked field"; host-side `HireNetwork.TruckParked`). Stefan waits beside the parked truck (`HireSpots.Waiting` = `ParkZone` + (4.6, -1.6), #493); `HireHud` sets a waypoint for each step (park field, Stefan, landlord) and clamps the speech bubbles on screen. The phone shop keeps the rent: `PhoneShop.ReservedClean` (set by `PhoneShopNetwork` to `HireTuning.RentLei` while `HireNetwork.Rent.IsOwed`) makes a purchase that would eat into it answer `PurchaseResult.RentReserved` (#490), and the landlord's prompt says "You need 150 clean lei" when the wallet is short. The arrival cutscene opens on black and fades in over 4 s (`RoadTripHud`).
  Walk-offs (#473): the landlord strolls 14 m back down the lane for 5 s after the rent is paid (`HireView.UpdateLandlord`, local), and for `k_WalkOffSeconds` after the hand-out `HireNetwork.TryGetStefanSpot` walks Stefan to `CrewView.StefanRestSpot()` (her bunk) instead of popping there.
  The landlord's rent (#259, LOT-4, LOT-4b): the engine-free `LandlordRent` (Logic/Hire, dotnet-tested in `LandlordRentTests`) is owned by `HireNetwork` next to `StefanHire`. The scene's start puts Viorel's envelope (`HireTuning.RentLei` clean lei) in the wallet; once Stefan is hired the landlord (`HireView`, at `HireSpots.Landlord`) takes exactly that with a tap of E. `HireNetwork.LotOpen` stays false until the rent is paid. The rent flag rides at the end of `CircusGame.Hire.State`, and the pay request reuses `CircusGame.Hire.Hire` with request byte 2.
- The finale (#9, FN-1–FN-6, `CircusGame.Progress`): the engine-free `FinaleRun` (phases `WaitingForShow`, `ShowWon`, `PaidOff`;
  the last instalment only after a successful show, all of it at once, clean money) and `FinaleTexts` (English epilogue and status
  lines) are in `Assets/Scripts/Logic/Progress/` (dotnet-tested in `FinaleTests`). `BrailaProgressNetwork` owns it on the server when
  the host starts with `-finale` (`LaunchOptions.Finale`): the debt starts with only the last instalment left, finished shows go to
  `FinaleRun.RecordShow`, the pay request goes through `FinaleRun.TryPayFinal`, "Leave Braila" is off, and the state message carries
  the finale at its end. `PhoneProgressPage` shows the finale instead of the Braila requirements; `FinaleEndScreen` (added by
  `BrailaProgressInstaller`) draws the status line and the ending. When Aarhus exists, start the finale on arrival there instead.
  New seasons (#10, NS-1–NS-7): the engine-free `Season` (season number, cups, career shows, `TrophyCase` of `Trophy` bits, `Keeps(SeasonPart)`),
  `SeasonTuning` and English `SeasonTexts` are in `Logic/Progress/`; the harder audience is `AudienceDifficulty` (`Logic/Coupling/`), the one
  place a season reaches the rules (`RunState.SetDifficulty` -> fill in `TryRecordShow`; `RunDirector` applies start hype and idle loss to
  `ShowDirector.Tuning`). Dotnet-tested in `SeasonTests`. `BrailaProgressNetwork.Season.cs` finishes the season when the finale is paid
  (shelf saved in the host's PlayerPrefs, `season.*`), and `TryStartNewSeason` (host; button on `FinaleEndScreen` and `PhoneProgressPage`)
  empties the wallet, resets debt, crew XP and finale, calls `DayNightCycle.RestartDayOne` and `RunDirector.ServerStartNewSeason`. The season
  and shelf are appended to `CircusGame.Progress.State`. Gear is kept for now (NS-4).
- Mallet (#473): `TentRaiseFx` shows a local-only mallet under the camera while the beat ring shows (pegs and raising) and swings it on every click. The crew camp (fire, chairs, tent B, bucket, radio, `NightLights.CampfirePosition`) and the front-yard poster board stand outside the arrival lane (x -24..-16) so the truck never drives through them (#494).
- The time before the first show (#264, #265, SH-1–SH-4, `CircusGame.PreShow`): the engine-free rules are in `Assets/Scripts/Logic/PreShow/` (`PreShowCrowd` queue, people inside, snacks, helper prep; `PreShowRoles` one player per job; `PreShowTuning`, English `PreShowTexts`; dotnet-tested in `PreShowTests`). `PreShowNetwork` (added with `PreShowView`, `PreShowInteractor` and `PreShowHud` by `PreShowInstaller`) starts on the host when every poster is hung and the lot is set up, ticks the crowd, takes tap-E requests as named messages (`CircusGame.PreShow.Request`), checks reach with `PreShowSpots`, pays kiosk sales as clean lei and syncs state (`CircusGame.PreShow.State`). It sets `ShowDirector.PreShowLockedReason` on every machine until `ReadyToStart`, and `RunDirector.UpdateStartHype` adds `PreShowNetwork.StartHypeBonus`. The first show's audience is the people it let in (HV-7): `RunDirector` passes `PreShowNetwork.TakeAdmittedServer()` to `RunState.TryRecordShow`, `AudienceCrowd.PresentCount` seats only them (and limits pickpocketing to those seats), and they go home at nightfall. The line at the booth (SH-3): `PreShowQueueView` (local, grey-box figures walking in, shuffling forward and into the tent or running off) draws the host's queue count at `PreShowSpots.QueueSlot`; holding E behind one sends a `Steal` request, and the host settles it with `QueueTheft` over the shared `PickpocketLedger` (same reach, notice chance and loot as the seated audience; people in the line face the booth, so only a thief in front is seen; `PreShowCrowd.SerialAt` keeps a robbed person robbed while the line moves, `Scare` sends the front of the line off). The result comes back as `CircusGame.PreShow.Result`. The barker picks one of three shouts (Left/Right) and presses E on the marker (`BarkerShout`, Logic/PreShow: perfect/ok/miss judged by the host against its own clock from the phase in the request's new third byte; more people for a better hit, numbers in `PreShowTuning`). The seller's change-making (SH-2d, `ChangeMaking`, `PreShowCrowd.TryMakeChange`: the host works out what is due, unnoticed short change is clean profit, noticed cheats cost the customer, start hype and sometimes part of the line) and the helper's comb, powder, dye sequence (SH-2e, `BeardCare`, `TryCare`: 3 to 5 start hype) use the barker's timing bar and the same request message; `CircusGame.PreShow.State` also carries care tenths, noticed cheats and the left-the-line count. Not built yet: proximity chat.
  The ticket booth is walk-in (#499, `ShowArena.BuildTicketBooth`: floor, back and east wall, counter window toward the line, open west door, all with colliders); the seller's place `PreShowSpots.TicketSeller` is inside behind the counter, the kiosk moved to +3.4 m so the two reaches don't overlap. Holding E at your own station quits the job (`RequestLeave`, host frees the role in the synced state); the work prompts say so. "Lights down" (#477): `ShowSpotlight` sets `ScreenGrade.ShowDim`, which lowers exposure and raises the vignette while the spotlight is on. The opening radio now fades with the arrival drive only (`OpeningMoodDirector`, #507); the dusk light stays until the phones are out.
- The town's ground (#405, CH-4a to CH-4h, `docs/braila-town.md`): the engine-free `BrailaTownLayout` (`Logic/World/`, dotnet-tested in
  `BrailaTownLayoutTests`) holds the town bounds (x -30..170, z -30..170), the quay edge (x = 168), the streets (`Streets`, axis-aligned centre
  lines with width and `StreetKind`), the squares, the east gate and the plan's spots; houses, police beat and map should read the streets from
  there. `BrailaTown` (Runtime/World, built by `GreyboxLevel.Build`) draws one flat ground slab (`Ground`, y = 0, so the truck never slides), street
  and kerb strips without colliders (`YardDressing` textures `Street cobble`/`Street dirt`), the Danube plane east of the quay, the east gate posts,
  the truck's night parking patch and the quay rail (the old town's other three edge walls are gone, see the open world below). The lot has no walls or fences any more (#500): `GreyboxLevel.Build` only builds the crates, so the lot opens onto the town and the road in runs on over open ground (`GateX`, `SouthFenceZ` and `LaneEndZ` stay as the road's line; `InGateLane` still keeps decoration off it). `BrailaBackdrop` now only draws
  its ring outside the town (fields). No slopes yet.
- The town's houses (#406, CH-4b, CH-4f): the engine-free `BrailaTownBlocks.Generate` (`Logic/World/`, seeded, dotnet-tested in
  `BrailaTownBlocksTests`) places the plan's unique pieces first (kiosk, tavern, bakery, church with tower, clock tower collider, three
  warehouses, bridge piers) and then plots along both sides of every street and around both squares, per district (`DistrictAt`: suburb
  lanes = low houses with fenced gardens, sheds and trees; old town = dense 2 to 3 storey `Row`s with awnings; port = big blocks). A plot is
  skipped when it would touch a street, square, the lot, a plan spot, a reserved ground (police station, easter-egg houses, poster boards, the
  quay) or another building, so streets and alleys stay open. `BrailaHouses` (Runtime/Art, built by `ArtDressing`) draws it as primitives and
  two generated roof meshes, tinted with `CityPalette` and static-batched; houses and walls have box colliders, nobody can enter. `TownWindows`
  and `TownSmoke` read `BrailaHouses.Placed` for night windows and chimneys. The clock tower moved to (100, 128). No street lamps yet.
- Detailed low-poly environment (#437, `CircusGame.World`/`CircusGame.Art`): houses, farms, landmarks, fences and garden walls are generated
  faceted meshes in the characters' look (vertex shade painted into creases and highlights, drawn with `CharacterRig.VertexShadeShader`, falling back
  to the flat grey-box material). The engine-free parts are in `Assets/Scripts/Logic/World/Mesh/` (dotnet-tested in `BuildingMeshTests`):
  `SolidShapes` (chamfer box, ring frame, pane, arch, disc, pyramid, stripes; faces are flat and wound from a reference point, so callers never
  think about winding), `RoofMeshes` (gable with sag and tilt, hip and spire, lean-to, parapet), `BuildingMeshes.Build` (walls, roof with chimney,
  trim = plinth/door/window frames/sills/shutters/landmark details, striped awning; `Key` is the cache key), `StreetMeshes` (fence, garden wall) and
  `LandmarkMeshes.ClockTower`. `BuildingFacade` (`Logic/World/`) is the one place that says where windows, door and chimney are, so the meshes,
  `TownWindows` (lit windows) and `TownSmoke` agree. `BrailaHouses` builds one mesh per quantised size (0.5 m wide and deep, 0.1 m high, style mod 4) via
  `CharacterMeshCache.Get`, stretches it to the exact size on the house object, which also carries the exact `BoxCollider`; four tinted parts per
  house (Walls, Roof, Trim, Awning) share a handful of materials and are static-batched. Budget: a house is a few hundred triangles (limit
  `BuildingMeshes.HouseTriangles` 1200, landmarks 2000), fences about 17 triangles per metre. Not done yet: police station, ticket booth, big top,
  poster boards and the asset-pack props (barrels, crates, benches) keep their old look.
- Detailed houses, lamps and roundabouts (#449, `docs/braila-town.md` "Looking like Braila"): `BuildingMeshes.Build` is now the close-up version (old simple shapes plus
  `BuildingDetail`: framed windows, string courses, gutters, dormers, hooded door, and for `BuildingKind.Neoclassical` the arcade, pilasters, balconies,
  cornice with modillions, pediment, roof seams and an optional corner turret with an onion dome) and `BuildingMeshes.BuildFar` the old simple one
  (`HasDetail` says which kinds have both: House, Row, Tavern, Bakery, Neoclassical). Pieces live in `FacadeDetail` (`Window`, `ArchedWindow`, `Pilaster`,
  `Balcony`, `Dormer`, `Turret`, `OnionDome`, `Lathe`), all in a `WallFrame` and engine-free. Budgets: `HouseTriangles` 3000 / `LandmarkTriangles` 6500 near,
  `FarHouseTriangles` 1200 / `FarLandmarkTriangles` 2000 far (`BuildingMeshTests`). The cache key uses 3 style bits for neoclassical (turret =
  `BuildingFacade.HasTurret`, awning = `BuildingMeshes.AwningFor`). `BrailaHouses` gives each detailed house a two-level LODGroup
  (`DistanceCull.ApplyLod`: detail to 130 m, simple to 950 m; walls and awning shared). `BuildingFacade.LitWindows` is the one list of lit panes (houses and
  neoclassical bays) that `TownWindows` uses; `TownWindows.AddLamps` makes a glow and a ground pool for every `PortPropKind.Lamp` (cast-iron lamp mesh in
  `PortMeshes`). New props `PortPropKind.Roundabout` (`BrailaExpansion.RoundaboutX`, obelisk collider only) and `FlowerBed` stand on the boulevard.
- The far backdrop (#407, CH-4, `CircusGame.Art`/`CircusGame.World`): `BrailaBackdrop` builds what lies beyond the 200 m town: flat fields in two pieces (the Danube channel x 168..`BrailaFarBackdrop.FarBankX` 300 stays open for the water that `BrailaTown` lays 2400 m long), two rings of low hills, poplar lines and a few distant house boxes (meshes in `FarBackdropMeshes`, one static batch, shared materials, no colliders). Where things stand is engine-free in `Logic/World/BrailaFarBackdrop` (`IsClear` keeps every piece out of the town, the river and the road in; dotnet-tested in `BrailaFarBackdropTests`). Braila's fog now ends at 900 m. Since #442 the backdrop lies beyond the water that rings the 2 km island (see the open world below); `IsClear` measures from the island and the water.
- The open world (Braila, `docs/braila-town.md` "Open world", #442): the play area is 2 x 2 km, `BrailaTownLayout.AreaMinX..AreaMaxX` x `AreaMinZ..AreaMaxZ` (-1500..500, -700..1300), and the island inside it is `BrailaWater.Land*` (x -1300..168, z -500..1130; `IsWalkable` = `BrailaWater.IsLand`). The border is water, not ridges: `BrailaWater.Bodies` (Danube east, north channel, salt lake west, south channel) are drawn by `BrailaWaterLevel` at y = -1.2 with invisible 8 m shore walls 0.5 m outside the land, plus the safety net; the only gap is the 16 m causeway (`BrailaWater.OnCauseway`, z -640..-500) that carries `RoadTripLevel`'s road in, with piers and parapets. `RoadBlockGate` stands on it at `BrailaCountryside.RoadBlockZ` (-570). `BrailaTownLayout.AllStreets` = old `Streets` + `OuterStreets` + `CentreStreets` (the radial fan, see below) + `PortStreets` + `FarSuburbStreets` + `CountryRoads`. `BrailaTownBlocks.Generate` adds, after the old town and suburb ring and each with its own random stream, `PlaceCentre` (`BuildingKind.Neoclassical`, `TownDistrict.Centre`), `PlacePort` (`BrailaExpansion.UniqueBuildings`: `Mill`, `MillChimney`, `Silo`) and `PlaceFarSuburb`, so the old town generates exactly as before. `BrailaExpansion` (Logic/World, `BrailaExpansionTests`) holds the boxes, `Props()` (cranes, pontoons, boats, lamps, the far suspension bridge; meshes in `PortMeshes`), `TreeLines()` and `BoulevardPaving()`; `BrailaHouses.BuildProps` draws the props and `BrailaExpansionLevel` the paving and avenue trees. `BrailaCountryside` has 14 farms, fields, groves and `ShoreTrees()`; `CountrysideLevel` makes the ground slabs, fields combined per material and 400 m cell, groves and trunks. Grove and avenue trees are the faceted `TreeMeshes.Round`/`Pine` (Logic/World/Mesh, at most `TreeMeshes.MaxTriangles` each, brown trunk in the vertex tint, leaves take the patch colour through `GeneratedMeshes.Shaded`; `TreeMeshTests`). Everything far away gets a one-level LODGroup through `DistanceCull`. Fog ends at 900 m. The far backdrop (`BrailaFarBackdrop.IsClear`) now keeps clear of the island, every water body and the road in; `BrailaBackdrop` draws ground only outside the water (`BrailaWater.GroundPieces`). The phone map shows the whole area and every water body (`PhoneMapPage.DrawRiver`). Tests: `BrailaWaterTests`, `BrailaCountrysideTests`, `BrailaExpansionTests`.
- The compact waterfront town (#496, CH-23, `docs/braila-town.md` "Compact waterfront town"): the fan below now sits on the river south-east of the lot (`FanX/FanZ` = (150, -150), rings 40/74/108, five radials, the Boulevard along z = -150, x 42..110), the port and mill just north of the old town (`BrailaExpansion.PortBox`), the far suburb is the south suburb west of the fan (`FarSuburbStreets`: circus road, circus lane, south lanes), the outer lanes north-west of the lot grow plots (`SuburbLaneCount` 6), and the farms stand on two farm roads at the town's edge (`BrailaTownLayout.FarmRoadX/Z`). Numbers in the bullets below that disagree are from before #496.
- The radial old centre (#461, `docs/braila-town.md` "Radial old centre"): `StreetSegment` is now a straight street or an arc (`StreetSegment.Arc(name, cx, cz, radius, startDeg, endDeg, width, kind)`;
  angles run from +x towards +z, `X0..Z1` are the arc's ends). `At(distance)` gives point + tangent, `NearestPoint`, `DistanceTo`, `Length` and `Bounds` work for both, so `IsOnStreet`,
  `TryFaceNearestStreet` and the clearance maths read arcs like lines; `IsAxisAligned` is true only for the old grid. `BrailaTownLayout.CentreStreets` (built in `BuildCentre`) is four semicircular rings round the fan's centre `FanX/FanZ` = (150, 340) on the quay road (`RingRadii` 40/77/113/150, 90 to 270 degrees, ending on the quay road; ring 4 meets
  the Ridge road at (30, 430)) and seven radial streets (`RadialAngles`; 180 is the 20 m `Boulevard` along z = 340, x 0..110, written out so it stays axis-aligned). The old port's square (cobble half disc, radius 35) is `BrailaTownLayout.PortSquare` (a thick arc for the mesh and map) with `IsInPortSquare` as the test: it is not in `AllStreets`, because an arc's round ends would reach over the quay road into the river; `IsOnStreet` and the plot laying (`HitsSquare`) know it. Use `BrailaTownBlocks.StreetRects`
  (a chain of boxes about 8 m long) instead of `StreetRect` for anything that is not axis-aligned (`Blockers`, the plot laying). `TownBuilding.Yaw` may be any angle on the rings and radials:
  `Rect` is then the box round the turned footprint, `Overlaps(TownBuilding)` (separating axis) and `DistanceTo(x, z)` are exact, `BrailaTownBlocks.ClearanceTo(building, street)` samples the centre line.
  `PlaceCentre` lays plots with `LayCurved` (both sides of every ring except the plaza side of ring 1, then the radials, then the quay road's west side) and `MarkCornerTurrets` gives a wide
  front the dome (style 7 of 8) when its front-right corner stands at a ring/radial crossing (`BrailaTownLayout.FanJunctions`). `BrailaExpansion` has the boulevard along x: `BoulevardZ`,
  `RoundaboutX` (rings 2 to 4), trees, lamps, beds and the paving moved onto it. `BrailaTown.CurvedStreet` builds a ring or radial from `StreetStrip.Build` (Logic, flat quads in steps of
  3 m, up-facing) as a generated mesh plus kerb strips; `PhoneMapPage` draws non-axis-aligned streets as squares along the centre line. Tests: `CurvedStreetTests`, `BrailaTownBlocksTests`, `BrailaExpansionTests`.
- Look pass (#479): the light and post were already in place (`ScreenGrade` bloom, tonemapping, grade, split toning, vignette; `SkyAtmosphere` fog; `PC_Renderer.asset` has the SSAO feature, now stronger: intensity 0.8, radius 0.5; the Mobile renderer has none on purpose). Tuned: warm sun (`DayNightCycle.FindSun` tints the scene sun), brighter blue night (`SunPath.NightAmbient` 0.55, `MoonHighIntensity` 0.3, Braila night fog `#1C2645`-ish), paler sky-matched day haze. Hero interiors: `ArenaMeshes` (Logic/Art, dotnet-tested in `ArenaMeshTests`) builds planked walls, tables, shelves, planters, drying frame, rolling machine, hatch, bench stands, striped tent poles, pennants, kerbs, pedestal and button, rug, mirror frame and cigarette packs in real metres; `ArenaDressing` (Runtime/Art, an `ArtDressing` step after `PropDressing`) swaps only the mesh and material of the grey-box part with that name (collider, name, scale and renderer stay, so `LotSetupView`, `CaravanLayout` and `ExpansionView` keep working) and divides the mesh by the object's scale. Back-room stations that `CaravanLayout` rescales get an `ArenaMeshFit` that rebuilds (cached) the mesh for the new size. Ground (`YardDressing`): one mud texture in three tints, packed earth on the lot (`Lot earth`, a collider-free slab 8 mm above the ground), dry grass for the old town's ground slab, meadow green for the countryside slabs. Left as primitives: ring floor (textured sawdust), tent ropes, mirror glass, the judges' table beer and tomato stand-ins (replaced by models when the art exists), `GardenView` plants, `CigarBenchView`, crew figures, the police station, easter-egg houses, roadside scenery, drop-off props and the ticket-line figures.
- Arrival fixes (#509, #510, #511): the roundabout obelisk has no collider (the drive follows the Boulevard's centre line); `TryMeasureArrival` skips a later leg until the point is past its start, so overshooting the turn adds nothing; the flyover goes lot -> port square (`RoadTripHud.PlaceCityFlyover`); `TruckController.IsBlocked` also refuses a turn whose new pose overlaps a solid collider (`OverlapsSolid`), so the cab can't swing into the back room and the camera stays out of walls.
- The tour route and city looks (K8 draft, RU-1–RU-6, `docs/cities.md`): `TourRoute`/`TourCity` (`Assets/Scripts/Logic/World/`,
  dotnet-tested in `TourRouteTests`) hold the 12 stops from Braila to Aarhus with NPC ideas, road kilometres and the demo rule (only
  `InDemo` cities are playable, so only Braila). `CityPalette.For(id)` has a first palette per city (AD2); `BrailaLandmarks` builds
  Braila's grey-box clock tower behind the north street. The route shows on the phone's "Debt & departure" page, and `DemoEndScreen`
  names the next city. `RoadTripCaptions` could later name `TourRoute.Next` instead of "the next town".

- Town placement and risk pay (#408, #384, CH-4g/CH-4i): townsfolk, easter-egg houses, drop-offs and three poster boards stand at the coordinates of
  `docs/braila-town.md` (`TownsfolkCatalog`, `EasterEggLocations`, `DropOffLevel.Spots`, `LotSpots.PosterSpots`; a test ties townsfolk to `BrailaTownLayout.Spots`).
  Drop-off pay is `BasePrice` x `CustomerDefinition.RiskFactor` (`SalePricing.BakerRiskFactor` 1.5, `ChurchRiskFactor` 1.25, `BridgeRiskFactor` 1.0); the bear's beat
  (`PoliceTuning.PatrolRoute`) covers the bakery and never the bridge. The phone map (`MapTuning`) still shows only the yard until #411.

- Town greens and street life (`TownGreens`, Logic/World, dotnet-tested in `TownGreensTests`): every 8 m cell of open ground in the town boxes (off streets,
  squares, buildings, walls, the lot, plan spots and `BrailaTownBlocks.IsReserved` ground) is a lawn; a 3 x 3 block of open cells gets a low walkable `TownHill`
  (height / radius at most 0.25, `FarBackdropMeshes.Mound` with a `MeshCollider`) with a few trees round it, other cells a tree, a `PortPropKind.Bench` or a
  flower bed (`AddLaneLife` adds trees and benches along the dirt lanes, `AddPortSquare` a monument, benches, lamps and trees on the port square; suburb fronts are a fence, a low wall or open, picked from the plot's position). About half the houses, rows, bakery and tavern get two `PortPropKind.FlowerPot`s by the door, and every street (not the boulevard) gets a lamp every
  30 m clear of crossings. `BrailaHouses.Greens.cs` draws it; `BrailaHouses.PlacedProps` (expansion props + greens) is what `TownWindows` lights at night. Benches
  and pots have no colliders, like the flower beds. Street ends that meet another street are drawn half a width longer (`BrailaTown`, no corner notches), and
  `BrailaTownLayoutTests.EveryStreetIsConnectedToTheLotByOtherStreets` keeps the road network in one piece.
- Town life (#479, `TownGreens.Life.cs`, looks in `TownLifeMeshes`, dotnet-tested in `TownLifeTests`): two park camps (`PortPropKind.Campfire` with log benches and three tents, on a free 2 x 2 block of open cells; `NightLights` gives every town campfire the crew fire's flames, smoke, sparks and a flickering night light), posters on the blank side walls of rows and small houses and big ones on warehouse fronts, billboards along the country and south suburb roads, green poster columns and bunting or bulbs across the cobbled and asphalt streets (`StreetBunting`, its `Variant` is the span in metres, odd = bulbs, at least 4 m clear for the truck), café tables beside the tavern, bakery and kiosk, washing lines behind houses, cats on doorsteps, pigeons, swings and seesaws in the parks, crates and barrels by the warehouses and hay bales at the farms. `PortProp.Variant` picks the poster design (10 fictional ones, `TownLifeMeshes.PosterDesigns`), tent colour and so on; `BrailaHouses.BuildProps` caches meshes per kind and variant and gives tents, columns and crates a box collider (`TownLifeMeshes.ColliderSize`). All colours are in the vertex tint. `-phototour` now visits 150 spots, 20 m apart.
- Light and vertex colours in builds (#545, #527, #560): `Assets/Resources/VertexShade.mat` (a plain Particles/Lit material) is what puts the vertex-shade shader into player builds; without it `Shader.Find` found nothing and every generated mesh lost its vertex colours. Day ambient is the sky probe ×2.2 (`DayNightCycle.k_DayAmbientBoost`, fading out with `SunPath.MoonBlend`), because the day sky's probe is only ~0.22 against a sun of ~2. At night `SkyAtmosphere` uses a dim blue Trilight ambient, because the night sky's probe is black. `-phototour` logs this light (`Photo tour light: ...`); `-phototime 1.5` shoots the tour mid-night. The police station wears a generated `Row` facade (`PoliceCellLevel.Facade`) around its grey-box walls, which stay as colliders and as the cell's inside.
- Magenta guard (#456): `MaterialGuard` (Runtime/Art, called at the end of `ArtDressing.Initialize` and again 3 s later; its log names the first replaced materials) swaps every renderer material whose shader is null, unsupported or the error shader (and every empty slot) for a copy of the grey-box material in the same colour; `MaterialGuard.UsableOrNull` is how `CharacterRig.VertexShadeShader` vets a `Shader.Find` result. New runtime-made materials should start from the grey-box material, not `new Material(Shader.Find(...))`.

## Design decisions

`docs/decision-tree.md` lists every design decision (decided, open or waiting; demo or later).
Several devs work at the same time, so **whenever a new design decision is made, update
`docs/decision-tree.md` in the same PR** that records it (for example a milestone doc). Give it a
reference (like `M2-3`) and point to where the details are.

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
| `dev`     | Day-to-day integration of feature work.         |

Flow: feature branches → PR into `dev` → PR `dev` → `main`. There is no `staging` branch.
Don't push directly to `main` or `dev`; open a pull request.

## Checks (CI) and branch protection

All checks live in one workflow, `.github/workflows/ci.yml` ("CI"). It runs on every push
to `main` and `dev`, on every pull request into those branches, and by hand
(`workflow_dispatch`). A newer run on the same branch cancels the older one.

| Job (= status check name) | Runs | Needs | What it does |
|---|---|---|---|
| `Repo hygiene` | ubuntu, ~10 s | nothing | Runs `.github/scripts/repo-hygiene.sh`: the Unity project is at the repo root; no `Library/`, `Temp/`, `Logs/`, `UserSettings/`, IDE folders, `*.csproj`/`*.sln`/`*.slnx` are committed; every file and folder under `Assets/` has its `.meta` and no `.meta` is orphaned; every file that `.gitattributes` routes to LFS really is an LFS pointer. |
| `Logic tests` | ubuntu, about 1 min | nothing | `dotnet test DotNet/CircusGame.Logic.Tests`: compiles `Assets/Scripts/Logic` as a netstandard2.1 / C# 9 library (what Unity 6 accepts) and runs the NUnit tests in `Assets/Scripts/Tests/Logic`. No Unity and no license. Runs on every PR and push; it is the test gate for PRs into `dev`. Results are uploaded as the `logic-test-results` artifact. |
| `Detect Unity changes` | ubuntu, ~10 s | nothing | `dorny/paths-filter`: did the push or PR touch `Assets/`, `Packages/` or `ProjectSettings/`? If not, both Unity jobs are skipped. Changes to the CI workflow itself also skip them, so after editing `ci.yml` start a manual run (Actions → CI → Run workflow) to check the Unity jobs still work. |
| `Unity tests` | ubuntu, GameCI `game-ci/unity-test-runner@v4` (game-ci CLI pinned to `v0.1.77` via `cliVersion`; `latest` gets rate-limited) | `Repo hygiene`, `Detect Unity changes` | **Runs only on PRs into `main`, pushes to `main` and manual runs.** Opens the project in the Editor version from `ProjectVersion.txt`, compiles, and runs all EditMode and PlayMode tests (including the Logic tests). Results are posted as a "Unity test results" check and uploaded as the `test-results` artifact. |
| `Build Windows` | ubuntu, GameCI `game-ci/unity-builder@v6` | `Repo hygiene`, `Detect Unity changes` | Builds `StandaloneWindows64` (Mono), **in parallel with the tests**. Runs on PRs into `main`, pushes to `main` and manual runs, like `Unity tests`. On pushes to `main`, and on manual runs (`workflow_dispatch`, Actions → CI → Run workflow) on any branch, the build is uploaded as an artifact, `CircusAndCigarettes-Windows-<branch>-<short sha>` (slashes in the branch name become `-`), kept 14 days. Use a manual run to play-test a feature branch before merging it. This is the only "delivery" step so far; there is no Steam or other deploy yet. |

How long a run takes (measured 2026-11-30, warm `Library/` cache):

| Change | Jobs that run | Wall time |
|---|---|---|
| Any PR into `dev`, or a push to `dev` | hygiene, logic, changes | about 1 min |
| Unity change, PR into `main`, or a push to `main` | + Unity tests and Build Windows in parallel | about 11 min |

A skipped job counts as passed for required status checks, so the skipped Unity jobs on `dev`
never block merging. That also means **nothing on `dev` compiles the project in Unity**: a
Unity compile error or a broken EditMode/PlayMode test first shows up on the PR from `dev` into
`main`, or on a manual run. Run the Unity tests locally (or start a manual run on your branch)
when a change touches Unity code, scenes or prefabs. `workflow_dispatch` always runs everything.

The GameCI Docker images are pinned in `ci.yml` (`UNITY_VERSION`, `GAMECI_IMAGE_VERSION`),
because the actions' default image version has no Unity 6.6 images. **When the Editor is
upgraded, update `UNITY_VERSION` in `ci.yml` in the same PR**, and check that
`unityci/editor:ubuntu-<version>-linux-il2cpp-4` and `-windows-mono-4` exist on Docker Hub.

The game-ci CLI that both GameCI actions download is pinned too (`GAMECI_CLI_VERSION`).
With the default `latest`, the action looks up the newest release through the GitHub API
without a token and fails with "GitHub API returned 403" when shared runners hit the rate
limit. Bump the pin on purpose, not by switching back to `latest`.

A Unity Personal license only allows a couple of activations at once, and overlapping runs
failed with "Unity did not grant a Personal seat". So each Unity job has its own concurrency
group (`unity-license-tests`, `unity-license-build`, `cancel-in-progress: false`): at most one
test run and one build run hold a seat at a time, and the rest wait. GitHub keeps only one
waiting run per group, so a third run replaces (cancels) the waiting one; re-run it if needed.

Both Unity jobs start with a "Free disk space" step, because the Unity 6 images don't fit
on a default GitHub runner disk (the job dies with "No space left on device").

The `Library/` folder is cached between runs with `actions/cache`, one cache per job
(`Library-tests-*`, `Library-StandaloneWindows64-*`), keyed on a hash of `Assets/`,
`Packages/` and `ProjectSettings/`. A changed hash falls back to the newest cache with the
same prefix, so only changed assets reimport. **Only `main` saves a cache** (pushes,
and manual runs on `main`); PRs and manual runs on other branches only restore. A branch
can only read its own caches and `main`'s, so saves from other branches were never reused:
until 2026-12-07 manual builds saved about 925 MB each, filled the 10 GB repo limit,
evicted `main`'s cache and made every build cold (about 17 min). The first run on a new key is slow (15 to
30 min); later runs are much faster. Caches made on `main` are visible to every branch.
Each Unity job spends about 1.5 min freeing disk space and about 2 min pulling the Unity
Docker image; those can't be cached on GitHub-hosted runners.
LFS files are cached in `.git/lfs` (keyed on the list of LFS object ids, saved only on pushes),
so a run only downloads LFS files that are new since the cached set. Every download counts
against the GitHub LFS bandwidth quota, so keep large third-party content out of the repo.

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

`main` is protected (set 2026-11-30). `dev` is **not** protected yet. Rules on `main`:

- Changes go in through a pull request; direct pushes are rejected. No approving review is
  required (solo project), so the author can merge their own PR once checks pass.
- Required status checks: `Repo hygiene`, `Logic tests`, `Unity tests`, `Build Windows`. The PR branch must
  be up to date with its target before merging.
- Force pushes and deleting the branch are blocked.
- Conversations on the PR must be resolved before merging.
- Admins (the repo owner) are not forced through these rules and can bypass them in an
  emergency. Agents must never bypass them.

Flow: feature branch → PR into `dev` → PR `dev` → `main`.

### Running the checks locally

- Hygiene: `bash .github/scripts/repo-hygiene.sh` from the repo root (Git Bash works on
  Windows). Exit code 0 means it passed.
- Logic tests (no Unity needed, .NET 8 SDK): `dotnet test DotNet/CircusGame.Logic.Tests` from the
  repo root. Takes seconds. The same tests also show up in Unity's Test Runner.
- Unity tests: in the Editor, Window → General → Test Runner, run EditMode and PlayMode.
  Headless: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml`
  (repeat with `PlayMode`).
- Build: File → Build Profiles → Windows, or headless with `-batchmode -quit -buildTarget Win64`
  and a build method.

When you change the workflow, job names or protection rules, update this section and the
required check names in branch protection together. A renamed job leaves the old name
required, which blocks every PR.
