# HALF-SEEN setup log

## Project setup
- Unity 6000.7.0f1, URP 17.7.0, Input System 6.7.0, Test Framework 1.9.0.
- FishNet 4.7.5 comes from the official GitHub repo, pinned in `Packages/manifest.json`. Do not import it again from the Asset Store.
- Removed unused packages that Unity added by itself: Analytics, Purchasing, Version Control (collab-proxy), Multiplayer Center, XR Legacy Input Helpers.
- Batchmode needs the Unity Editor to be closed for this project.
- If batchmode hangs at "Compiling Scripts" with no CPU use: stop Unity, move `Library/Bee/1900b0aE*` away, run again. Happened twice during the first import; cause unknown.

## Phase 1 - Structure, BalanceConfig, Editor menu
Created: folders, 3 asmdefs (`HalfSeen.Runtime`, `HalfSeen.Editor`, `HalfSeen.Tests.EditMode`), `BalanceConfig`, `GameLayers`, `RoleType`, `Outcome`, `TraitorOverride`, `UIText`, `HalfSeenSetupMenu`.

Already run in batchmode: Setup Layers, Create BalanceConfig, Validate Project.

Steps in the Editor:
1. Unity Hub > Projects > Add > Add project from disk > `C:\Dev\HALF-SEEN`, then open it.
2. Run `Tools > HALF-SEEN > Validate Project`.
3. Expected in the Console: every line [OK] except the scenes `Title` and `Game`, which Phase 2 creates.

Known: Unity warns that `HalfSeen.Tests.EditMode` has no scripts. Tests arrive in Phase 8.

## Phase 2 - LAN lobby and first-person player
Created: `LanLobby` (host/join/leave, max 3, "Room is full", no joining after start), `NetBootstrap` (spawns players when everyone has loaded the Game scene), `LocalAddress` (shows the host's LAN IP), `FirstPersonController`, `PlayerLook` (pitch synced for the replay), `PlayerIdentity` (player number + head colour), `TitleUI`, `LobbyUI`, `UiFactory` (UI is built from code, no prefabs to wire), `NetAutoTest` (development builds only).
Editor menu: `Tools > HALF-SEEN > Create Network Scenes` (Player prefab, Title + Game scenes, Build Settings) and `Tools > HALF-SEEN > Build Windows (Development)` (to `Builds/HALF-SEEN/`).
TextMesh Pro Essentials are already imported into `Assets/TextMesh Pro`.
Player movement numbers are in BalanceConfig under "Player movement".

Verified automatically: 1 host + 3 clients over 127.0.0.1. Three players spawn, each sees the others move, the 4th gets "Room is full".

### Test on one PC (Editor + build)
1. Open `Builds/HALF-SEEN/HALF-SEEN.exe`, click HOST.
2. In Unity open `Assets/_HalfSeen/Scenes/Title.unity`, press Play, leave the IP empty (or type 127.0.0.1), click JOIN.
3. In the build click START (demoMode allows 1-2 players).
4. Walk with WASD in both windows and check that each sees the other capsule move.
Controls: WASD, mouse, Shift sprint, Ctrl crouch, E interact, Q ability, Esc frees the cursor, left click captures it again.

### Windows Firewall
The first time HOST is clicked, Windows asks whether HALF-SEEN may use the network. Tick **Private networks** and click **Allow access**.
If you clicked Cancel: Windows Security > Firewall & network protection > Allow an app through firewall > Change settings > Allow another app > browse to `HALF-SEEN.exe` > tick Private > OK.
Do this on the host laptop at least. The game uses UDP port 7770.

### Join from another laptop
1. All laptops on the same Wi-Fi, or on one phone hotspot (university Wi-Fi often blocks laptops from seeing each other; the hotspot is the safe option).
2. Host laptop: HOST. The title and lobby screens show "Your IP: ...".
3. Other laptops: type that IP, JOIN.
4. If it does not connect: check the firewall step on the host, and that the Wi-Fi network is set to Private, not Public.

## Phase 3 - Greybox Vault 01
Created: `VaultBuilder` (`Tools > HALF-SEEN > Build Vault 01`), `VaultPathCheck` (`Tools > HALF-SEEN > Check Vault 01 Paths`), `Materials` helper, `BatchTasks` (command-line checks and the top-down picture `Docs/vault01_top.png`).
The vault is built into the Game scene under the root object `Vault01`. `Create Network Scenes` also builds it.

Layout (metres, +Z from spawn to vault): spawn room (8x8) > corridor > laser hall (8x24, four `LaserSlot_01..04` on the west wall at heights 0.4 / 1.3 / 0.9 / 1.7 m) > antechamber (code panel `CodePanelSlot` beside the vault door) > side corridor east > Cipher room with `CipherWallSlot` (out of sight from the antechamber) > vault (pedestal, `LootPedestal`) > return corridor along the west side > lift room (`LiftZone` trigger, lit pad).
`VaultDoor` exists but is switched off until Phase 7 makes it open and close.
Main route: 121 m, about 35 s of plain walking; with carrying, lasers and the code it should take 60-90 s. Tune by editing the numbers in `VaultBuilder.BuildRooms`.

Verified automatically: a 1.2 m wide load fits along spawn > vault > lift and to the Cipher wall; every collider is on Environment; all 12 markers exist; the check itself detects walls (built-in probe).

### Test
1. Open `Assets/_HalfSeen/Scenes/Title.unity`, Play, HOST, START.
2. Walk the route: up the laser hall, through the antechamber into the vault, out of the vault's west exit, down the long corridor to the yellow lift pad. Also visit the Cipher room (door on the antechamber's east side).
Hand edits (ProBuilder etc.) are fine, but `Build Vault 01` overwrites everything under `Vault01`.

## Phase 4 - Roles and role vision
Created: `RoundPhase`, `RoleAssigner` (plain C#, always includes ATLAS), `RoundManager` (scene NetworkObject in the Game scene; host assigns roles, then Briefing > Heist with synced seconds left), `RoleVision` (owner camera culling mask per role), `BriefingUI` (full-screen role, goal, controls, countdown), `HudUI` (role badge, frame in role colour, timer). Movement is frozen outside the Heist.
`PlayerIdentity` now has a synced `Role`. The traitor is not stored there (Phase 8).
Debug: F2 on the host re-rolls roles (Editor and development builds only). `LayerTest_LaserVisuals` (red) and `LayerTest_CipherUV` (blue) cubes on the spawn room's north wall show the layer split; they cast no shadow so other roles cannot spot them.

Fixes found while testing:
- Scene NetworkObjects need a scene id, which FishNet only sets in `OnValidate` (not in batchmode). `NetworkSceneBuilder` now calls FishNet's own generator.
- The NetworkManager needs an `ObserverManager` with FishNet's `SceneCondition`, otherwise clients get scene objects before loading the Game scene ("SceneId ... not found").

Verified with 3 windows on one PC (`-hs-host 3`, `-hs-join 127.0.0.1`, `-hs-shot file.png`): roles all different, Briefing 20 s then Heist 180 s on all three, PRISM sees only the red cube, CIPHER only the blue one, ATLAS neither, 0 errors. Screenshots in `Docs/phase4/`.

### Test
Play `Title.unity` in the Editor, HOST, START: the briefing shows your role for 20 s (demo mode), then the HUD. Press F2 to get another role and look at the two cubes on the wall ahead.

## Phase 5 - Fragile loot and carrying
Created: `Loot/FragileLoot` (scene NetworkObject on the vault pedestal; synced value and shattered flag; host clamps and applies damage), `Loot/CrackVisuals` (clean / cracked / red glow / shards, dark mark at each hit point), `Loot/CarryInteractor` (on the player; E to pick up or drop, PD spring exactly as 7.1), `Editor/LootBuilder` (built by `Create Network Scenes`).
New BalanceConfig fields: `interactRange` 2.5 m, `carryBreakDistance` 3 m (loot stuck behind a wall drops), `carryAngularDamping` 6, `lootMass` 1 kg, `lootFragility` 1.
Ownership: pick-up asks the host, which checks role ATLAS, heist phase and distance, then `GiveOwnership`. Drop sends the current velocity and `RemoveOwnership` (host simulates again). NetworkTransform runs in Rigidbody mode, so FishNet makes the body kinematic everywhere except on the simulating machine. `PreventDespawnOnDisconnect` keeps the loot if ATLAS leaves.
HUD: `LOOT $value (percent)` under the timer, red flash on every drop, "E Pick up" / "E Drop" prompt, "Only ATLAS can carry this." for others.
Gentle set-down = look down, then press E: the loot is then only a few cm above the floor.

Verified with 3 windows (`-hs-carry`, and `-hs-atlas 2` so a joining client is ATLAS): PRISM and CIPHER are refused with the hint; ATLAS lifts the loot ($25,000), sets it down gently ($25,000), lifts it again and runs into a wall at 5.5-5.7 m/s (about -$4,500); all three windows show the same value and position; 0 errors. Both with ATLAS as host and as a joining client.
Not verified automatically: jitter while carrying (needs eyes) and the shatter at $0.

### Test
Play `Title.unity`, HOST, START (alone you are ATLAS). Walk to the vault, look at the gold cube, E. Carry it, bump it into a wall and watch the value drop. Look down and E to set it down.

## Phase 6 - Lasers and Laser Ping
Created: `Lasers/LaserEmitter` (host moves and raycasts every FixedUpdate with `GameLayers.LaserHitMask`; walls stop the beam; per-laser `laserHitCooldown`), `Lasers/LaserHitFx` (spark particles + a zap sound generated in code, for everyone), `Lasers/LaserPing` (PRISM, Q; host checks role and cooldown; outlines on the Default layer for everyone), `Editor/LaserBuilder` (`Tools > HALF-SEEN > Place Lasers`, also run by `Create Network Scenes`).
New BalanceConfig fields: `laserHitCooldown` 1 s, `laserMaxLength` 12 m, `knockbackDecay` 6/s. `FirstPersonController.AddKnockback`, `FragileLoot.ServerApplyPenalty`. Vault 01 got a `LaserPillar` in the laser hall; the path check goes around it.
The four lasers (beam along +X across the hall):
- 01 static at 1.4 m: crouch under it (ATLAS must lower the loot too).
- 02 at 1.3 m, sweeps 3.5 m along the hall every 5 s: crouch, or walk behind it.
- 03 static at 0.9 m: the pillar blocks its west half; pass on the east side.
- 04 rises from 0.3 m to 1.9 m every 4 s: pass while it is high.
The laser housings on the wall are visible to everyone, the beams only to PRISM.
Penalty: $1,500 when the beam hits the loot or the player carrying it; any player hit is pushed back across the beam. The layer test cubes from Phase 4 are still in the spawn room.

Verified with 3 windows (`-hs-laser`): beams on LaserVisuals (only PRISM renders them), laser 03 ends at the pillar and the others at the east wall, CIPHER walking into laser 01 is hit once and pushed back, the loot dropped through laser 01 loses $1,500 (then the fall damage), sparks logged on all three machines, the ping shows the outlines on every machine and a second Q inside the cooldown is refused, 0 errors. Screenshots in `Docs/phase6/`.

### Test
Play `Title.unity`, HOST, START. Alone you are ATLAS and see no beams: walk into the laser hall and watch the sparks and the push. Press F2 until you are PRISM to see the beams and use Q.

## Phase 7 - Cipher wall, code panel, alarm
Created: `Cipher/CipherWall` (host makes a 4-digit code 1000-9999 per round; `ObserversRpc` clears the wall everywhere, then a `TargetRpc` sends the code to the CIPHER player only; text on the CipherUV layer), `Cipher/CodePanel` (any player looking at it types 0-9, Backspace, Enter; the host checks distance, phase and lock-out; right code opens the vault door, synced; wrong code costs `alarmPenaltySeconds` and locks the panel for `alarmSeconds`), `Cipher/AlarmFx` (flashing red lights + generated two-tone siren), `Editor/CipherBuilder`.
The panel log ("Last code: 0000 by P1 at 2:58 WRONG") shows on the panel and on everyone's HUD for `panelLogSeconds`.
New BalanceConfig fields: `alarmSeconds` 5, `doorOpenSeconds` 1.5. `RoundManager.ServerReduceTime`. The code is re-sent when roles change (F2).
`VaultDoor` is now active (blocks the vault until opened). `Build Vault 01` now also rebuilds the loot, lasers, wall and panel, since they hang on its markers. The path check treats the door as open.
Also replaced deprecated Unity calls (`FindObjectsByType` without sort mode, `RealtimeIndirectEmission`).

Verified with 3 windows (`-hs-code`): only the CIPHER client shows the code (the other clients hold an empty string), a wrong code from ATLAS sounds the alarm and drops the timer by 45 s on all three, a second code inside the lock-out is ignored, CIPHER's right code opens the door on all three, the log appears everywhere, 0 errors. Screenshots in `Docs/phase7/`.

### Test
Play `Title.unity`, HOST, START. Press F2 until you are CIPHER, go into the side room east of the antechamber and read the code. Walk to the keypad left of the vault door, look at it, type the code, Enter. Try a wrong code first to hear the alarm.
Removed (with Kenan's OK): the Phase 4 layer test cubes and their materials `LayerTest_LaserVisuals.mat` / `LayerTest_CipherUV.mat`; the real lasers and UV wall replace them.

## UI style pass (before Phase 8, Kenan's request)
`UiFactory` now has one style for every screen: palette (dark surfaces, gold accent, role colours), rounded cards and buttons with hover/pressed colours, a dark gradient background, input field styling, progress bars, key caps and dots. The rounded, circle and gradient sprites are generated at runtime, so there are no UI assets.
- Title: pitch and the three role cards on the left, HOST / join / QUIT card on the right.
- Lobby: host IP in large gold text, three player slots with the player colour and YOU / HOST / READY / WAITING tags, "Waiting for players 2/3" when Start is not yet allowed.
- Briefing: card with a role-colour stripe, role name, tagline, goal, controls and a countdown bar.
- HUD: role badge, timer pill (red under 30 s), loot card with a condition bar (gold / orange / red), ping banner and panel log pills, crosshair, prompt with a key cap, PRISM ability card with a cooldown bar, pulsing red frame during the alarm.
New UIText strings for these; `LanLobby.MinPlayersToStart`; `PlayerIdentity.ColorFor`. Removed the old unused `UIText.LobbySlot`, `LootValue`, `PingReady`, `PingCooldown`.
Auto test: `-hs-ui folder` saves title, lobby, briefing and HUD screenshots. Screenshots in `Docs/ui/`.

## Phase 8: Round manager, lift, Double Agent, vote, outcome, tests
- `RoundManager` (host) runs Briefing → Heist → Vote → Result. The heist ends when:
  - ATLAS presses E on the lift with the loot aboard (`ExtractionLift` on `LiftZone`), giving V = value ÷ start;
  - the loot shatters (V = 0);
  - time runs out (V counts only if the loot is on the lift).
- Double Agent (7.5): the host chooses a traitor only from PRISM or CIPHER, using `traitorChance` or `forceTraitorForDemo`. The traitor's number exists only in a private host field. Each player gets a TargetRpc saying only whether they themself are the traitor. The traitor's briefing shows a red secret goal and their HUD shows a small "DOUBLE AGENT" tag.
- `VoteManager` + `VoteUI`: 30 s vote with one button per other player plus "There was no traitor". Everyone sees a live count of how many have voted, but not who voted for whom. The vote ends early once everyone has voted.
- `VoteCounter` and `OutcomeResolver` are plain C#, exactly matching the 7.8 table.
- `ResultUI` shows the outcome, a one-line explanation, team and agent payouts, the traitor (or "There was no traitor"), and who voted for whom. The host's PLAY AGAIN loads Title as a FishNet global scene, so everyone lands back in the lobby still connected.
- The mouse cursor is free during Vote and Result.
- Fix: UI canvases are now parented to their owner, so they leave with their scene. Before this, the lobby stayed visible behind round 2.
- EditMode tests in batchmode: **34/34 passed**. They cover all 9 table rows, V at exactly 0.40 / 0.70 and just below, V = 0, ties, "No traitor" with a traitor present, self-vote, second vote, unknown voter, and roles.
- 3-window tests (`-hs-traitor`, `-hs-endheist`, `-hs-extract`, `-hs-vote`, `-hs-again`):
  - Host-ATLAS on the lift saw the prompt and E ended the heist with V = 0.964. E away from the lift did nothing.
  - Traitor P2 voted for themself and was refused. Votes 1 against 1 → tie → HiddenAgent, $12,050 / $12,050.
  - Traitor caught 2/3 at V 0.9 → CleanHeist, $22,500.
  - No traitor at V 0.3 → FailedHeist.
  - Play Again → lobby (3 players) → second round played through. Same summary on all 3 machines, 0 errors.
- Screenshots in `Docs/phase8/`.

## Phase 9: Split-screen replay
- `ReplayBuffer` (plain C#): a fixed ring of float rows. With 3 players and 4 lasers that is 450 frames × 48 floats, and nothing grows after it is built. It holds up to 64 events in its own ring, can export the frames oldest first, and quantises each field to shorts (time 1 ms, positions 1 cm, angles 0.01°, rotation /30000, value $1). `ReplayLayout` says where each value sits.
- `ReplayRecorder` (host, on the RoundManager object):
  - samples at `replayHz` during the heist: each player's eye position, yaw and pitch; the loot's pose and value; each laser's start and beam end;
  - records events from lasers, loot damage, the code panel and Laser Ping;
  - when the heist ends, sends the replay in 8 KB chunks. FishNet 4.7.5 refuses split messages bigger than `TransportManager.MaximumClientPacketSize` (20,480 bytes). A full 15 s window is 42 KB, sent as 6 chunks.
- `ReplayPlayer` (every machine): hides the real players, loot and beams, and builds ghosts (coloured players, a copy of the loot mesh, beams on LaserVisuals, and ping outlines visible to everyone while a ping is active). It shows one camera per player side by side, ordered PRISM / CIPHER / ATLAS, each with that role's culling mask, so only the PRISM view shows the beams.
- `ReplayUI`: a role label on each view and a red DOUBLE AGENT tag on the traitor's view, a timeline with coloured event markers and a playhead, the event just passed ("LASER HIT Player 2"), the loot value at that moment, and Pause / Restart / Skip. Skip on the host returns everyone to the lobby; on a client it only leaves the replay.
- Result screen: the host gets WATCH REPLAY next to PLAY AGAIN when `replayEnabled` is on.
- EditMode tests: 42/42 passed, including 8 new ReplayBuffer tests (wrapping, export order, lookup, event ring, quantise round-trip and clamp, size).
- 3-window tests:
  - Run 1, 12 s heist: 284 frames and 5 events reached all three machines, and each showed 3 views. Screenshots in `Docs/phase9/`.
  - Run 2, after a sampling fix: 450 frames = 15.0 s, 42.2 KB in 6 chunks, identical on all three. 0 errors.

## Phase 10: Stats, polish, build
- `RoundStats` (plain C#, 5 new tests, 47/47 in total) counts each player's laser hits, wrong codes and pings, plus loot damage events and dollars and heist time.
- `RoundLogger` (host, on the RoundManager object) gets its counts from the same calls that feed the replay (`ReplayRecorder.ServerEvent` now forwards first). After the vote it writes `persistentDataPath/rounds/round_<date>.json` with date, roles, traitor, V, outcome, payouts and every count, and sends the numbers to everyone.
- The Result screen now has a ROUND STATS column next to VOTES: most laser hits, wrong codes, loot damage, heist time. The team payout card is centred when there is no traitor.
- Sounds, made in code like the laser zap: pick-up and drop (on every machine, at the loot), vault door rumble, a lift chime when ATLAS extracts. The alarm siren comes from Phase 7.
- `ScreenFade` fades in from black on scene load and on every phase change. Crosshair and "E ..." hints were already in from the UI pass.
- `DisplayToggle`: F11 switches between a 1920×1080 window and borderless fullscreen.
- Build:
  - company and product name "HALF-SEEN", windowed 1920×1080, resizable, runs in the background;
  - `Tools > HALF-SEEN > Build Windows` makes the release build in `Builds/HALF-SEEN/` (102 MB);
  - the development build used by the auto tests moved to `Builds/HALF-SEEN-Dev/`.
  - Do not ship the `HALF-SEEN_BackUpThisFolder_ButDontShipItWithYourGame` folder.
- 3-window test: CleanHeist; the JSON log was written (1 laser hit for P1, 1 ping for P3, $5,226 damage in 2 hits, 12 s); the stats showed on every client; 0 errors.
- Not verified: the build on a laptop without Unity, and a full round across 3 laptops.

## Phase 11: Demo checklist
- `Docs/DEMO_CHECKLIST.md` (in Azerbaijani) covers:
  - preparing the build (`demoMode` on, `forceTraitorForDemo = Prism`, `replayEnabled` on);
  - the day before (USB copy, firewall with a `netsh` fallback for UDP 7770, testing on Wi-Fi and on a phone hotspot, chargers, mice, audio, OBS video);
  - 30 minutes before;
  - a minute-by-minute 3-minute script;
  - Plan B, Plan C, and a table of known problems with how to avoid each.
- `DemoDebugUI`: F9 opens a panel on the host only, and only in demoMode. It shows FPS, round-trip ping, the phase, every player's role and the traitor. `RoundManager.ServerTraitor` returns the traitor only on the host; on clients it is always 0.
- Final regression: compiled clean; 47/47 EditMode tests passed; release build (102 MB) and dev build built. 3-window round with the traitor forced: HiddenAgent; 241-frame replay with 5 events on all three machines; 0 errors.
- Still for the team (MASTER_PROMPT 12): test on 3 real laptops, record the OBS backup video, playtest feel and balance.

## Design D1: render and post-processing foundation
- `Tools > HALF-SEEN > Art > Setup Render` (`Editor/Art/ArtRender.cs`), also run by Create Network Scenes:
  - **High** preset (`Assets/Settings/PC_RPAsset`): HDR, MSAA 2x, soft shadows, shadow distance 40 m, 2 cascades, additional lights per pixel with shadows. A Decal feature was added to PC_Renderer; SSAO was already there.
  - **Laptop** preset (`Art/Render/HS_Laptop_RPAsset` + `HS_Laptop_Renderer`): copies of High with MSAA off, shadow distance 20 m, 1 cascade, SSAO off.
  - `Resources/RenderPresets.asset` points at both presets.
  - Volume profiles in `Art/Volumes/`:
    - `PP_Global`: Neutral tonemapping, bloom (threshold 1, intensity 0.8, half resolution), contrast +8, vignette 0.22, no film grain. Neutral was chosen over ACES because ACES pushes bright red lasers towards orange.
    - `PP_ZoneA_BankHall`: warm.
    - `PP_ZoneD_Corridor`: cold teal, -0.35 EV.
    - `PP_ZoneC_Vault`: cold and crisp.
- `Tools > HALF-SEEN > Art > Build Volumes` (`ArtVolumes.cs`) adds the object `ART_Volumes`, with one global volume and three local box volumes (blend 3 m, priority 10). They are trigger colliders on Default, a layer that no gameplay ray uses.
- Post-processing is on for the player eye camera, the scene cameras and the replay cameras.
- Laser beam emission was raised from (2, 0.1, 0.1) to (8, 0.35, 0.25), so the beams cross the bloom threshold.
- `Scripts/Art/QualityToggle.cs`: F10 switches High / Laptop through `QualitySettings.renderPipeline`. Laptop also sets bloom to quarter resolution. The choice is saved in PlayerPrefs, and a corner label shows it for 2 s.
- Verified:
  - compiled clean; 47/47 EditMode tests passed; dev build built;
  - 2-window run (CIPHER and ATLAS), 0 errors, "Render preset High" in the log;
  - screenshots are in `Docs/art/D1/`.
- Not verified: laser glow, because no player had the PRISM role in the run; F10 by hand.
- RAM note: this machine has 7.4 GB, so test runs now use 2 windows at 1280×720.

## Design D2: material library and metric-UV meshes
- `Tools > HALF-SEEN > Art > Build Materials` (`Editor/Art/ArtMaterials.cs`):
  - Scans `Assets/_HalfSeen/Textures/<Name>/`. It recognises ambientCG and Poly Haven file names by tokens: Color/diff/albedo, NormalGL/nor_gl, NormalDX/nor_dx, Roughness/rough, AmbientOcclusion/ao, Metalness/metal.
  - When a GL normal map exists it ignores the DX one; a DX-only normal map is imported with flipGreenChannel.
  - Writes `<Name>_MaskPacked.png` (R = metal, G = AO, A = 1 − roughness), used both as the metallic map (smoothness from metallic alpha) and as the occlusion map.
  - Creates or updates `Materials/Art/M_<Name>.mat` in place, with GPU instancing on.
  - A missing folder gives a solid-colour fallback with a sensible smoothness and metallic value. The optional SteelPlates folder is picked up the same way.
  - Extras: M_Brass, M_Glass (transparent), M_BlackRubber, M_EmissiveWarm/Cold/Red, M_HazardStripes (procedural `Art/Generated/HazardStripes.png`).
  - Gotcha: URP's material postprocessor re-derives keywords on import. `_EMISSION` stays on only when the material has the RealtimeIndirectEmission GI flag, so emissives use Realtime | Baked.
- `ArtMeshBuilder` (Editor only) builds meshes with world-metric UVs (tile = metres per material, via `ArtMaterials.TileMeters`) and lightmap UV2:
  - shapes: Box (UVs continuous across pieces via `uvOrigin`), Panel, Cylinder (smooth or faceted, optional caps), Ring (any arc, extruded), Arch, Combine;
  - placement: `Place` / `PlaceBox` with static flags and an optional box or mesh collider;
  - quads flip themselves to face their normals.
- `Tools > HALF-SEEN > Art > Preview Materials` (`ArtPreview.cs`) renders `Docs/art/D2/materials.png` and `materials_close.png`. It turns async shader compilation off and does a warm-up render first; without that, the first offscreen render came out wrong.
- Textures: none provided yet, so all 9 materials use the fallback colours. Re-run Build Materials once the folders exist.
- Bloom does not show in the offscreen preview render; it does in builds (D1).

## Design D3: Zone D, security corridor
- `Tools > HALF-SEEN > Art > Build Zone D (Corridor)` (`Editor/Art/ArtZoneD.cs`), also run by Create Network Scenes. It replaces `ART_ZoneD`.
- Shell:
  - The greybox boxes `LaserHall_*`, `Corridor_*`, `LaserPillar` and `Antechamber_S` have their renderers off but keep their colliders. In their place sit art boxes with metric UVs and the same size, so lasers and players behave exactly as before.
  - Concrete floor slabs, a ceiling (3.0 m in the hall, 2.8 m in the corridor) and lintels over both doors.
  - Dark skirting, a yellow wall band at 2.05–2.15 m, yellow floor lines, hazard stripes at both ends and a faded "B2" on the floor.
- Services: cable trays on both walls with arms, hangers and four cables each; three pipe runs (brushed, painted, red sprinkler) with clamps and hangers.
- Light:
  - Fluorescent fixtures every 4 m, plus two in the corridor. Two tubes are off. One flickers through `Scripts/Art/LightFlicker.cs`, a visual-only component that uses a MaterialPropertyBlock.
  - Point lights are cool white; two of them cast shadows.
  - Two red emergency lamps with low-intensity red point lights near the vault end.
- Details: stencil text "B2 - SECURE AREA", "NO ENTRY WITHOUT CLEARANCE" and "VAULT >"; 3 CCTV cameras with a red LED; 2 closed doors with signs; a fire extinguisher cabinet; grime decals (URP decal projector with the generated `M_DecalStain`). Every wall item sits outside the lasers' z bands, and everything above 2.0 m stays clear of the beams.
- `Tools > HALF-SEEN > Validate Laser Paths` (`LaserPathValidator.cs`), also run at the end of Create Network Scenes and as `BatchTasks.ValidateLaserPaths`:
  - samples each laser 9 times along its movement;
  - reports any collider (any layer) and any ART_* renderer bounds before the greybox wall that should stop the beam.
  - Result: OK, 4 lasers, 193 art renderers.
- Test flag `-hs-prism N` (NetAutoTest, host only) forces a player to be PRISM, so screenshots show the beams.
- Verified: 47/47 EditMode tests passed; dev build built; 2-window run (PRISM + ATLAS), 0 errors; beams end where they did before (east wall and pillar). Screenshots are in `Docs/art/D3/`.
- Known issues, for D7:
  - The ambient light is still the flat global grey.
  - With the Laptop preset (20 m shadow distance), the far end of the ceiling could let some sun through.

## Design D4: Zone C, vault, antechamber and Cipher room
- `Tools > HALF-SEEN > Art > Build Zone C (Vault)` (`Editor/Art/ArtZoneC.cs`), also run by Create Network Scenes. It replaces `ART_ZoneC` and the door's `ArtVisual` child.
- Shell:
  - The greybox boxes `Antechamber_N/E/W`, `CipherCorridor_*` and `CipherRoom_*` get concrete; `Vault_*` gets painted steel. Their colliders are kept.
  - Floors: concrete, and diamond plate in the vault. Ceilings at 3.4 m, 3.0 m in the Cipher room and 2.8 m in its corridor. There is a 1 m slot over the door line, capped at 3.5 m, so the door can slide up into it. Lintels over the side openings.
  - Brushed-steel cladding with seams on the vault wall, jambs, a hazard strip and a "VAULT 01" sign.
- Vault door:
  - The `VaultDoor` renderer is off. A child `ArtVisual` with inverse scale holds three combined meshes in metres: a painted slab; a brushed round face with a ring, 24 bolts and corner locking bars; a brass wheel with three spokes and a hub. They are not static, because the door moves.
  - CodePanel's slide-up logic is unchanged; the test gives doorY 4.70, as before.
  - Fixed frame: riveted pilasters at |x| 1.25–1.62 m and a hinge block with three knuckles. A round wall ring was tried and dropped, because the rising wheel would pass through it.
- Safe-deposit walls: on the east (8.6 m), west (4.4 m, stops before the return corridor) and north (9.4 m) walls, a 7-row grid of 0.46 × 0.30 m boxes. Each box has a door, a brass handle, a keyhole and a brass number plate, merged into one mesh per material per wall. Each carcass has a box collider on Default, and a brass cornice runs along the top.
  - Engraved TMP numbers were dropped: the default TMP font is dynamic, so baked glyph UVs point at the wrong glyphs at runtime.
- Pedestal: the greybox `LootPedestalBase` is hidden (collider kept). A tiered dark-marble plinth with a brass band and plaque replaces it; its top is at 1.0 m, as before. A spotlight hangs above (soft shadows), with a faint additive cone (`M_LightShaft`, from the new `ArtMeshBuilder.Cone`).
- Cipher wall: a matte black field behind the plate, a painted steel frame and an "ARCHIVE C-3" sign. The UV digits read clearly for CIPHER.
- Code panel: a backplate, hood, rails, a screen frame and a status LED. `Scripts/Art/DoorStatusLed.cs` reads `CodePanel.DoorOpen` and shows red when locked, green when open; it only reads.
- Light: cold ceiling panels (4 in the vault, 2 in the antechamber, 1 in the Cipher room), each with a point light.
- `ArtPreview.GameViews` / `VaultViews` render fixed editor views to `Docs/art/D4/`.
- Verified:
  - laser paths OK (310 art renderers); 47/47 EditMode tests passed; dev build built;
  - 2-window code test: CIPHER reads 4392; the wrong code sounds the alarm; the right code opens the door (doorY 4.70); 0 errors.
  - Screenshots are in `Docs/art/D4/game/`.

## Design D5: Zone A, bank hall (spawn room)
- `Tools > HALF-SEEN > Art > Build Zone A (Bank Hall)` (`Editor/Art/ArtZoneA.cs`), also run by Create Network Scenes. It replaces `ART_ZoneA`.
- The room stays 8 × 8 m (option a). The greybox `SpawnRoom_*` walls get plaster with their colliders kept. Art walls raise them to a 6 m ceiling, and a lintel closes the slot above the corridor ceiling.
- Walls:
  - dark wood wainscot to 1.1 m, with panel mouldings and a rail;
  - marble skirting, a brass picture rail at 3.2 m, a plaster cornice with a wood lip.
- Floor: light marble with a dark border band, a brass pinstripe and a medallion in front of the spawn line (dark disc, brass ring, light diamond, brass core). The layers are about 3 mm apart, which avoids z-fighting.
- Columns: four at (±3.25, ±3.25), each a marble plinth, a 20-sided faceted shaft, brass rings, a flared capital and an abacus. Each is three merged meshes, with a capsule collider on Default.
- Ceiling: plaster with a 3 × 3 coffer grid, wood beam edges and a brass rosette.
- Doorway: a dark wood arch over the corridor opening, with a dark marble tympanum reading "VAULT / AUTHORISED PERSONNEL ONLY" in brass.
- Teller counter on the south wall (z −3.2..−2.6, x ±2.5): wood body with panels and brass trim, marble top, three glass windows with brass posts and header, number plates 1–2–3 and banker's lamps. Its box collider is on Default and 1.9 m tall.
- Other furniture:
  - queue stanchions with sagging red ropes on the west side (one thin blocker collider);
  - a bench on the east wall (collider);
  - a wall clock at ten to two.
- Sign: "VALEMONT RESERVE BANK" on a dark marble board in a brass frame, with a V monogram (two bars in a ring).
- Light:
  - a brass chandelier with a warm bowl and bulbs; one warm point light with soft shadows;
  - six brass sconces, of which the four on the side walls give light;
  - two fill lights.
- Fix in Zone D (from D3): the "FIRE" cabinet text and the door sign texts were moved with `localPosition` under a rotated parent. After the scene was saved they came back at the world origin, which put mirrored "FIRE" text on the bank hall floor. They are now placed in world space when created.
- `ArtPreview.GameViews` hides the `Lasers` root in editor renders, because laser lines only get their points at runtime. `ArtPreview.BankViews` renders to `Docs/art/D5/`.
- Verified:
  - laser paths OK (555 art renderers); 47/47 EditMode tests passed; dev build built (180 MB);
  - 2-window run: both players spawn at x −2 and 0, z −1.5; 0 errors. Screenshot in `Docs/art/D5/game/`.

## Design D8: UI style and title screen
- Palette in `UiFactory` (all screens share it): navy `#0E1420` background, navy surfaces, brass accent `#C9A45C`, off-white text `#EDE8DF`. Role colours are PRISM `#E5484D`, CIPHER `#3E8BFF` and ATLAS `#F5C842`. Small text grew from 24 to 26.
- Every main surface card (`Card` with `UiFactory.Surface`) gets a thin brass outline (`AddFrame`, a generated rounded-outline sprite). This covers title, lobby, briefing, HUD, vote, result, replay and the F10 label in one place.
- Fonts:
  - `Scripts/UI/UiFonts.cs` (`UiFontSet` in `Resources/UiFontSet`). Labels at heading size or larger use the title face; everything else uses the body face. Input fields use the body face.
  - `Tools > HALF-SEEN > Art > Build Fonts` (`Editor/Art/ArtFonts.cs`), also run by Create Network Scenes. It makes dynamic TMP SDF assets from `Assets/_HalfSeen/Fonts/Cinzel-*.ttf` and `Inter-*.ttf`, in `Art/Fonts`, with the TMP default as fallback.
  - The font files are not in the project yet, so both faces stay on the TMP default. After adding the `.ttf` files, run Build Fonts (or Create Network Scenes).
  - Bank hall signs use the title face as well.
- Title screen:
  - The Title scene now has the bank hall (`ArtZoneA.BuildStandalone`): its own lower walls and a short lit corridor stub behind the arch, with no greybox.
  - It also gets the global and bank hall post-processing (`ArtVolumes.BuildTitle`).
  - `Scripts/Art/TitleFlythrough.cs` drifts the camera on a 64-second closed Catmull-Rom loop from the counter side towards the arch, so the plain west wall sits behind the logo.
  - `TitleUI` draws a horizontal scrim over the 3D view instead of the flat gradient: dark behind the pitch, clearer in the middle.
  - The pitch line "Everyone sees half. Someone is lying." is in italic off-white, with a brass underline and hairline.
- No UI logic or text keys changed.
- Verified:
  - 47/47 EditMode tests passed; dev build built (181 MB); laser paths OK.
  - 2-window round with `-hs-ui`: title, lobby, briefing, HUD, vote, result and replay screenshots taken on both windows, 0 errors. They are in `Docs/art/D8/`.

## Design D7: light and atmosphere
- `Editor/Art/ArtLighting.cs`. Create Network Scenes now calls `SetupGame` and `SetupTitle`, which set up:
  - Trilight ambient (warm-grey sky, dark ground) instead of the flat grey.
  - Sky reflection intensity 0.25, which stops the blue tint on marble and brass.
  - Exponential fog: 0.016 in the Game scene, 0.012 in the Title scene.
  - Box-projected reflection probes, one per zone: bank hall, corridor, laser hall, antechamber, vault and Cipher room (one in the Title scene). They are baked to `Art/Probes/*.exr` during the scene build. Role-only sensor layers and players are left out of the probes.
  - `ART_Lighting/AlarmBeacons`: 4 rotating red beacons (corridor end, antechamber, vault). `Scripts/Art/AlarmBeacons.cs` only reads `CodePanel.AlarmActive` and spins the lights while it is on; the alarm logic is unchanged.
- `Tools > HALF-SEEN > Art > Bake Lighting`:
  - Art lights become Mixed (baked indirect light; direct light and shadows stay realtime). The flickering tube and the alarm lights stay Realtime.
  - Meshes under 0.6 m take their light from light probes. A grid of 382 light probes covers the walkable rooms.
  - Settings asset: `Art/Render/HS_Lighting.lighting`. It uses the CPU lightmapper, because this PC has no OpenCL device for the GPU one.
  - The bake takes about 1 minute here, and the result is in `Scenes/Game/`.
  - **Re-run Bake Lighting after every Create Network Scenes**, because the scene rebuild drops the baked data.
- Adaptive Probe Volumes were not used: the URP asset has the classic light probe system, and switching it would touch every scene.
- Vault ceiling panels are a bit brighter.
- Verified:
  - 47/47 EditMode tests passed; laser paths OK; dev build built (188 MB; the first build recompiled the fog and lightmap shader variants, about 17 minutes).
  - 2-window code test: a wrong code starts the alarm, the red beacons light up, the right code opens the door, 0 errors.
  - Screenshots in `Docs/art/D7/` and `Docs/art/D7/game/`.
