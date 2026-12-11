# HALF-SEEN — MASTER PROMPT FOR CLAUDE CODE

> Paste this whole file into Claude Code as your first message, from the Unity project's root folder.
> Reply to me in **Azerbaijani**. Write all code, comments, file names and identifiers in **English**.

---

## 0. Who I am and what we are doing

I am Kenan, the only developer on a 6-person student team. We are making **HALF-SEEN** for a game jam (the Digiage hackathon). It ends on **Sunday**, and I have **about 35 hours of real working time**.

The judges score **market and sales potential** first and the prototype second. So the prototype has one job: in a 3-minute live demo on 3 laptops, prove that the core idea works and is fun. **Stability beats features.** A small game that never crashes wins. A big game that crashes in front of the judges loses.

You will build the game **phase by phase** (Phases 1–11 below). You **must stop after every phase**, report, and wait until I write `davam` (continue). Never start the next phase on your own.

---

## 1. First actions in this session (do these before Phase 1)

1. Save this entire prompt **unchanged** as `Docs/MASTER_PROMPT.md`.
2. Create `CLAUDE.md` in the project root with **this content only**:
   ```
   # HALF-SEEN
   Read Docs/MASTER_PROMPT.md fully before doing anything. It is the single source of truth.
   Then read Docs/PROGRESS.md to see which phase is done and which is next.
   Reply to Kenan in Azerbaijani. Code in English.
   ```
   If an older `CLAUDE.md` exists (from the project's old name "SCHISM"), rename it to `Docs/OLD_CLAUDE_SCHISM.md` first. Do not delete it.
3. Create `Docs/PROGRESS.md` with a checklist of Phases 1–11, all unchecked, plus a "Time used" column that I will fill in.
4. Inspect the project and report in Azerbaijani:
   - Unity version (from `ProjectSettings/ProjectVersion.txt`). Expected: **6000.7.0f1 (Unity 6.7 LTS)**.
   - Render pipeline: must be **URP**.
   - Installed packages (from `Packages/manifest.json`), and whether **FishNet** is in `Assets/FishNet` or in Packages. Note its version.
   - Whether `git` is initialised.
   - Whether you can find the Unity executable for batchmode (see Section 9).
5. If anything required is missing, **stop** and tell me exactly what to install or click. Do not try to work around a missing package.

---

## 2. The game in one paragraph

HALF-SEEN is a **3-player, first-person, 3D co-op heist**. Each player sees a different half of the world:
- **PRISM** (laser sensor) sees only the lasers.
- **CIPHER** (code sensor) sees only the hidden UV codes on the walls.
- **ATLAS** (blind carrier) sees no hazards at all, but is the **only one who can carry the fragile loot**.

They must talk to each other to get the loot to the extraction lift. In **50%** of rounds, one of the two sensors (never ATLAS) is a secret **Double Agent** who gives false information. Every sabotage leaves a visible **trace**. At the end of the round the team votes, the outcome table decides the result, and a **split-screen replay** shows what each player really saw.

Pitch sentence (use it on the title screen): **"Everyone sees half. Someone is lying."**

---

## 3. Fixed technical stack (do not change)

| Item | Choice |
| --- | --- |
| Engine | Unity **6000.7.0f1** (6.7 LTS), **URP**, 3D |
| Networking | **FishNet** + **Tugboat** transport, LAN only, connect by IP. Max 3 players. Host is also a player. |
| Input | Unity Input System (new) |
| UI text | TextMeshPro |
| Language | **English only** for the jam. Put all UI strings in one static class `UIText` so we can localise later. **Do not** install the Localization package. |
| Tests | Unity Test Framework, EditMode |
| Optional | ProBuilder (I may use it to edit the greybox by hand) |

**Not in scope (never write these):** Steam/Steamworks, voice chat, procedural generation, secret contracts, personal money, extra roles (SONAR/FLUX), extra maps, MP4 export, Unity Recorder, cloud servers, AI, accounts, login, monetisation code.

**FishNet API rule:** FishNet's API differs between versions (for example a `[SyncVar]` attribute vs the `SyncVar<T>` class, and the names of `ServerRpc`, `ObserversRpc` and `TargetRpc` attributes and parameters). **Before writing any networked code, open the installed FishNet source and check the real API.** Never guess from memory. If FishNet does not compile on Unity 6.7, stop and tell me. Do not patch FishNet's source code.

---

## 4. Project structure

```
Assets/_HalfSeen/
  Scripts/
    Core/        BalanceConfig, GameLayers, RoleType, Enums, UIText
    Net/         LanLobby, NetBootstrap
    Player/      FirstPersonController, PlayerIdentity, PlayerLook
    Roles/       RoleAssigner, RoleVision
    Loot/        FragileLoot, CarryInteractor, CrackVisuals
    Hazards/     LaserEmitter, LaserPing, LaserHitFx
    Puzzle/      CipherWall, CodePanel
    Round/       RoundManager, ExtractionLift, VoteManager, OutcomeResolver (plain C#), VoteCounter (plain C#)
    Replay/      ReplayBuffer (plain C#), ReplayRecorder, ReplayPlayer
    Stats/       RoundLogger
    UI/          TitleUI, LobbyUI, HudUI, BriefingUI, VoteUI, ResultUI, ReplayUI
  Editor/        HalfSeenSetupMenu  (menu: Tools > HALF-SEEN)
  Tests/EditMode/ OutcomeResolverTests, VoteCounterTests, ReplayBufferTests
  Config/  Prefabs/  Scenes/  Materials/  Audio/
Docs/  MASTER_PROMPT.md  PROGRESS.md  SETUP_LOG.md  DEMO_CHECKLIST.md
```

- Assembly definitions: `HalfSeen.Runtime`, `HalfSeen.Editor`, `HalfSeen.Tests.EditMode`. The Runtime asmdef must reference FishNet's runtime assembly; find the correct assembly name in the installed FishNet.
- Namespaces: `HalfSeen.<Folder>` (for example `HalfSeen.Loot`).
- One class per file.

---

## 5. Layers (fixed)

| Index | Name | Who renders it |
| --- | --- | --- |
| 8 | LaserVisuals | PRISM only |
| 9 | CipherUV | CIPHER only |
| 10 | AcousticWaves | reserved, unused |
| 11 | PowerCables | reserved, unused |
| 12 | Environment | everyone (walls and floor, blocks lasers) |
| 13 | Player | everyone |
| 14 | Loot | everyone |

- The **geometry** of a laser exists on every machine (for physics and replay). Only its **visual** (LineRenderer) sits on `LaserVisuals`.
- The **text** of a UV code is sent only to the CIPHER client with a `TargetRpc`. Other clients never receive the code value.
- Each role's camera uses a Culling Mask: everyone renders 12, 13 and 14 plus default UI; PRISM adds 8; CIPHER adds 9; ATLAS adds neither.
- Layer names and indices live in `GameLayers` constants. The Editor menu creates them in TagManager.

---

## 6. Balance values

Every number lives in a `BalanceConfig` ScriptableObject at `Assets/_HalfSeen/Config/BalanceConfig.asset`. **No magic numbers in code.**

| Field | Default |
| --- | --- |
| traitorChance | 0.50 |
| winThreshold | 0.40 |
| cleanThreshold | 0.70 |
| partialShare | 0.50 |
| roundSeconds | 480 |
| demoRoundSeconds | 180 |
| demoMode | true (uses demoRoundSeconds) |
| briefingSeconds | 45 (demo: 20) |
| voteSeconds | 30 |
| alarmPenaltySeconds | 45 |
| vMin (m/s) | 1.8 |
| damagePerMs | 1200 |
| maxDamagePerHit | 8000 |
| lootStartValue ($) | 25000 |
| kP / kD / maxCarryForce | 120 / 18 / 900 |
| carryDistance (m) | 1.6 |
| laserKnockback | 4 |
| laserPenaltyValue ($) | 1500 |
| pingDuration / pingCooldown (s) | 3 / 10 |
| panelLogSeconds | 10 |
| replaySeconds / replayHz | 15 / 30 |
| forceTraitorForDemo | None / PRISM / CIPHER / NoTraitor (default None) |

`forceTraitorForDemo` lets me fix the traitor during the live demo so I can tell the story. It only works when `demoMode` is true.

---

## 7. Game rules you must implement exactly

### 7.1 Physics and carrying
- FixedUpdate at 60 Hz. Network tick 30 Hz. Interpolation of 3 ticks.
- Carry force: `F = kP * (target - pos) - kD * velocity`, clamped with `Vector3.ClampMagnitude(F, maxCarryForce)`, applied with `ForceMode.Force`. Target = ATLAS camera position + forward × carryDistance. Use `rb.linearVelocity` (Unity 6).
- When ATLAS picks up the loot, ownership of its `NetworkObject` goes to the ATLAS client (`GiveOwnership`). The owner simulates the physics. On drop, ownership returns to the Host.
- Only ATLAS can pick up the loot. Other roles get a HUD hint: "Only ATLAS can carry this."
- Damage uses **relative speed in m/s only**: `v = collision.relativeVelocity.magnitude; if (v > vMin) damage = (v - vMin) * fragility * damagePerMs`. The owner calculates it and sends it to the Host. The Host clamps it with `maxDamagePerHit`, subtracts it from the value and syncs the value to everyone.
- Crack stages: 100–70% clean · 69–35% cracked · 34–1% red glow · 0% shatters and the round ends with V = 0.

### 7.2 Lasers
- The Host raycasts every FixedUpdate. Mask = Environment + Player + Loot.
- If the first hit is Environment, the beam ends there and there is no penalty (walls block lasers).
- If the first hit is Player or Loot, apply the penalty: subtract `laserPenaltyValue` from the loot value (only when the loot or its carrier is hit), knock the player back, and play a spark + sound visible to **everyone** (ObserversRpc). Add a short cooldown per laser so one touch is not counted 60 times a second.
- Lasers may be static or move between two points (simple ping-pong). Movement is driven by the Host and synced.

### 7.3 Laser Ping (PRISM ability, key Q)
- Shows the outline of all lasers to **everyone** for `pingDuration` seconds, with a cooldown of `pingCooldown`.
- The ping visual is a separate object visible to all. It is **not** on the LaserVisuals layer.
- This is how the team can check whether PRISM is lying.

### 7.4 Cipher wall and code panel
- The Host generates a random 4-digit code at round start and sends it only to CIPHER (`TargetRpc`). CIPHER sees it on the UV wall.
- A code panel near the vault door accepts input from **any** player. Correct code: door opens. Wrong code: alarm, `alarmPenaltySeconds` removed from the timer, red light, siren.
- **Trace:** for `panelLogSeconds` the panel shows to everyone the last code entered, who entered it and when.

### 7.5 Double Agent
- At round start the Host decides with `traitorChance` whether there is a traitor (or uses `forceTraitorForDemo`).
- The traitor is chosen only from PRISM or CIPHER. **ATLAS is never the traitor.**
- The traitor receives a secret briefing only through `TargetRpc`. No other client may know who the traitor is. Never store the traitor's identity in a SyncVar.
- The traitor's goal: make the loot arrive damaged or late without being voted out.

### 7.6 Trace system (every sabotage leaves a visible trace)
- Laser ping is visible to everyone.
- Every laser hit shows a spark and plays a sound for everyone.
- The code panel log is shown to everyone.
- Loot damage is visible: the HUD value drops and a crack mark appears at the impact point.

### 7.7 Round flow
`Title → Lobby → Briefing → Heist → Vote → Result → Replay → back to Lobby`
- **Heist** ends when the loot reaches the extraction lift and ATLAS presses E there, when the loot shatters, or when the timer hits 0.
- **V** = loot value at the lift ÷ lootStartValue (0–1). If the loot shattered or is not in the lift when time runs out, V = 0.
- **Vote:** each player votes for one of the other players or "There was no traitor". Players cannot vote for themselves. Majority wins. A tie counts as "not found".

### 7.8 Outcome table (the only rule — do not change)

| Traitor exists | V | Vote | Outcome | TeamPayout | AgentPayout |
| --- | --- | --- | --- | --- | --- |
| Yes | ≥ clean | Traitor found | CleanHeist | V × start | 0 |
| Yes | ≥ win, < clean | Traitor found | TeamWin | V × start | 0 |
| Yes | ≥ win | Not found | HiddenAgent | V × start × partialShare | V × start × (1 − partialShare) |
| Yes | < win | Traitor found | PyrrhicDraw | 0 | 0 |
| Yes | < win | Not found | AuditVictory | 0 | start × winThreshold |
| No | ≥ clean | "No traitor" | CleanHeist | V × start | — |
| No | ≥ win, < clean | "No traitor" | TeamWin | V × start | — |
| No | ≥ win | Innocent voted out | ParanoiaComedy | V × start × partialShare | — |
| No | < win | Any | FailedHeist | 0 | — |

"Not found" means the votes went to another player, to "No traitor", or ended in a tie.

`OutcomeResolver` and `VoteCounter` must be **plain C# classes** (no MonoBehaviour, no Unity API) so the EditMode tests can test every row of the table plus the edge cases (V exactly 0.40 and 0.70, ties, self-vote rejected).

---

## 8. Code rules

- Server decisions (roles, traitor, damage, timer, outcome) are made **only on the Host**. Clients only send requests.
- No hard-coded UI strings outside `UIText`.
- `Debug.Log` messages start with `[HALF-SEEN]`.
- Do not hand-edit `.unity` or `.prefab` files as text. Create scenes, prefabs and objects with **Editor scripts** under `Tools > HALF-SEEN`, so I only click one menu item.
- Do not touch `Library/`, `Temp/`, `Logs/` (except reading your own log files) or `Assets/FishNet/`.
- Do not add features that are not in the current phase.
- Ask before deleting any existing code or asset.
- Keep every script short and readable. The judges may look at the code.

---

## 9. After every phase (mandatory)

1. **Compile check.** Find the Unity executable (on Windows usually `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`, or the `UNITY_PATH` environment variable). Run:
   `"<UnityPath>" -batchmode -quit -projectPath . -logFile Logs/compile.log`
   Then search `Logs/compile.log` for `error CS`. Fix every error before reporting.
   From Phase 8 on, also run the EditMode tests:
   `"<UnityPath>" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/tests.xml`
   **Batchmode does not work while the Unity Editor has this project open.** If it fails for that reason, ask me to close Unity, or ask me to paste the errors from the Unity Console.
2. **Append to `Docs/SETUP_LOG.md`**: what you created, the exact numbered steps I must do in the Editor (which menu item, which object, which field), and how to test it.
3. **Update `Docs/PROGRESS.md`**: tick the phase.
4. **Report to me in Azerbaijani**, 5–10 lines: what you did, what you verified, what I must click or test, and any risk you see.
5. **Suggest a git commit** (`git add` + a clear message). Commit only after I say yes.
6. **Stop and wait for `davam`.**

If I paste an error, fix only that error first, explain the cause in one or two sentences in Azerbaijani, and then continue the phase.

---

## 10. Time budget and cut rules (35 hours total)

| Phase | Hours (cumulative) | Hard deadline |
| --- | --- | --- |
| 1 Structure | 0–2 | |
| 2 LAN + player | 2–6 | |
| 3 Greybox room | 6–8 | |
| 4 Roles + vision | 8–12 | Test a build on 2–3 laptops right after this phase |
| 5 Fragile loot | 12–18 | |
| 6 Lasers + ping | 18–21 | |
| 7 Cipher + panel | 21–23 | |
| 8 Round + vote + outcome | 23–27 | **Feature check at hour 27** |
| 9 Replay | 27–32 | Timebox 5 h |
| 10 Stats + polish + build | 32–33.5 | |
| 11 Demo checklist | 33.5–35 | Only testing, no new features |

I will tell you how many hours I have used. Apply these rules yourself and say so in your report:
- If one bug blocks us for more than **2 hours**, propose the simplest fallback and use it.
- If Phase 5 is not working by **hour 20**, simplify: drop the PD spring and use a kinematic "hold point" that follows the camera with `MovePosition`. Damage then comes only from laser hits and from dropping the loot from height.
- If Phase 8 is not done by **hour 27**, **skip Phase 9** and spend the time on stability.
- If Phase 9 is not working by **hour 32**, remove it from the round flow (`replayEnabled = false` in BalanceConfig). We will show a recorded OBS video instead.
- Never leave the project in a non-compiling state at the end of a phase.

---

## 11. The phases

### Phase 1 — Structure, BalanceConfig, Editor menu
- Folders, asmdefs, namespaces as in Section 4.
- `BalanceConfig` ScriptableObject with every field from Section 6, plus `replayEnabled` (default true).
- `GameLayers`, `RoleType` (PRISM, CIPHER, ATLAS), `Outcome` enum, `UIText`.
- Menu `Tools > HALF-SEEN`:
  - `Setup Layers` (creates layers 8–14 in TagManager)
  - `Create BalanceConfig` (creates the asset if missing)
  - `Validate Project` (checks URP, layers, FishNet, BalanceConfig, scenes in Build Settings, and prints a checklist to the Console)
- **Done when:** it compiles, the 3 menu items work, and `Validate Project` shows green for everything except the scenes that do not exist yet.

### Phase 2 — LAN lobby and first-person player
- `Title` scene: game name "HALF-SEEN", the pitch sentence, buttons **Host**, **Join (IP field)**, **Quit**. Show the host's local IPv4 address on screen so the other laptops can type it.
- FishNet NetworkManager with Tugboat. Max 3 clients. If a 4th tries to join, show "Room is full".
- Lobby panel: list of connected players (Player 1/2/3) and a **Start** button for the Host only (enabled at 3 players; in demoMode also allowed with 1–2 players for testing).
- Networked first-person player: WASD, mouse look, Shift sprint, Ctrl crouch, E interact, Q ability, Esc releases the cursor. Owner-only camera and input. Capsule body with a simple coloured head so players can see each other.
- Menu item `Tools > HALF-SEEN > Create Network Scenes` builds the Title and Game scenes, the NetworkManager and the player prefab, and adds them to Build Settings.
- **Done when:** I can open a build plus the Editor on one PC, host and join through `127.0.0.1`, and both players see each other move.
- Also write in `SETUP_LOG.md` how to allow the build through Windows Firewall and how to join from another laptop on the same Wi-Fi or phone hotspot.

### Phase 3 — Greybox "Vault 01"
- Menu item `Tools > HALF-SEEN > Build Vault 01` generates the level from primitives on the Environment layer:
  - **Spawn room** → **laser corridor** (room for 3–4 lasers) → **vault door with code panel** → **vault** (loot pedestal) → **return path** → **extraction lift** (trigger zone with a lit floor).
  - Put the **Cipher UV wall** where ATLAS and PRISM cannot easily see CIPHER, so they must talk.
  - Total walking time from spawn to vault to lift: about 60–90 seconds, so a 180-second demo round is tight but possible.
- Simple materials: grey walls, a slightly different floor, a coloured lift. Basic URP lighting, baked or a few realtime lights. No imported assets.
- Spawn points for 3 players. Empty marker objects named `LaserSlot_01…`, `CipherWallSlot`, `CodePanelSlot`, `LootPedestal`, `LiftZone` for the next phases.
- **Done when:** one click builds the room, I can walk through it, and nothing is placed on the wrong layer.

### Phase 4 — Roles and per-role vision (the heart of the game)
- `RoleAssigner` on the Host: at heist start, give each of the 3 players a different role at random and sync each player's own role to them. (Who has which role is public; who is the traitor is secret.)
- `RoleVision`: sets the owner's camera Culling Mask from Section 5 and applies a small role tint or HUD badge (PRISM red, CIPHER blue, ATLAS yellow).
- Debug objects: one test object on layer 8 and one on layer 9, so I can check that only the right role sees each.
- Briefing screen (`briefingSeconds`): role name, one-line role goal, controls for that role.
- **Done when:** in a 3-instance test each player sees only their own layer, and the role badge is correct.
- In your report, remind me to **test a real build on 2–3 laptops now**, before Phase 5.

### Phase 5 — Fragile loot and carrying
- `FragileLoot`: NetworkObject with Rigidbody, value as a synced float, `fragility`, crack stages from 7.1 (swap material colour and enable crack decals or child meshes), shatter effect at 0.
- `CarryInteractor` on the player: ATLAS presses E to pick up or drop. PD carry as in 7.1. Ownership transfer as in 7.1.
- Damage on collision as in 7.1, sent to the Host and clamped there.
- HUD for everyone: loot value in $ and %, with a short red flash when it drops. A crack mark at the impact point (Trace).
- **Done when:** ATLAS can carry the loot across the room on a second machine without jitter, hitting a wall at speed lowers the value, dropping it gently does not, and every player sees the same value.

### Phase 6 — Lasers and Laser Ping
- `LaserEmitter` per `LaserSlot`: static or ping-pong moving. LineRenderer on layer 8. Host raycast as in 7.2.
- `LaserHitFx`: spark particles + sound for everyone at the hit point.
- `LaserPing` (PRISM, Q) as in 7.3 with HUD cooldown.
- Place 3–4 lasers in the corridor through the Editor menu (`Tools > HALF-SEEN > Place Lasers`) so the route is hard for ATLAS without PRISM's help, but possible.
- **Done when:** only PRISM sees beams, walls block them, touching one gives a penalty and a spark visible to all, and Q shows the outlines to everyone.

### Phase 7 — Cipher wall, code panel, alarm
- `CipherWall`: glowing UV text on layer 9, value received through `TargetRpc` (7.4).
- `CodePanel`: world-space keypad UI or 0–9 key input while looking at it. Correct → vault door opens (synced). Wrong → alarm (red lights, siren, timer minus `alarmPenaltySeconds`).
- Panel log as in 7.4 (Trace).
- **Done when:** only CIPHER can read the code, any player can enter it, and wrong codes trigger the alarm and the log for everyone.

### Phase 8 — Round manager, lift, Double Agent, vote, outcome, tests
- `RoundManager` (Host): state machine from 7.7, synced timer, demoMode timing.
- Double Agent as in 7.5, including the secret briefing and `forceTraitorForDemo`.
- `ExtractionLift`: ATLAS stands in `LiftZone` with the loot and presses E → heist ends and V is calculated.
- `VoteManager` + `VoteUI`: 30-second vote, rules from 7.7, a live count of who has voted (without showing whom they voted for).
- `VoteCounter` and `OutcomeResolver` as plain C# (7.8).
- `ResultUI`: outcome name in big letters, one-line explanation, team payout, the traitor revealed (or "There was no traitor"), and **who voted for whom**.
- EditMode tests: **all 9 rows** of the outcome table, V exactly at 0.40 and 0.70, V = 0, ties, and the self-vote rule.
- **Done when:** a full round can be played from Lobby to Result, all tests pass in batchmode, and pressing **Play Again** returns to the Lobby without restarting the game.
- In the report, say clearly: **"Feature check: the core game is complete."** Remind me to commit and push to GitHub now.

### Phase 9 — Split-screen replay (timebox 5 hours)
- `ReplayBuffer`: plain C# **ring buffer of arrays** (no List growth), `replaySeconds × replayHz` = 450 frames. Each frame stores: time, each player's position + yaw/pitch, loot position + rotation + value, laser positions, and events (laser hit, panel entry, damage, alarm).
- `ReplayRecorder` on the Host records at `replayHz`. At round end the Host sends the buffer to all clients (compress it: positions as half floats or quantised shorts if the message is too large for FishNet; check the real size limit in the installed version).
- `ReplayPlayer`: rebuilds the last 15 seconds with ghost copies of players, loot and lasers, and renders **3 side-by-side cameras** (one per role, each using that role's Culling Mask), labelled PRISM / CIPHER / ATLAS. If there was a traitor, their panel gets a red "DOUBLE AGENT" label. Event markers appear on a timeline bar.
- Controls: Play/Pause, restart, Skip. Shown after the Result screen when `replayEnabled` is true.
- **Done when:** after a round, all 3 machines show the same replay, and the lie (for example a laser PRISM did not warn about) is visible.
- If it is not working by the deadline in Section 10, turn it off with `replayEnabled = false` and tell me.

### Phase 10 — Stats, polish, build
- `RoundLogger`: writes one JSON file per round to `Application.persistentDataPath/rounds/` (date, roles, traitor, V, outcome, laser hits per player, wrong codes, damage events, time used). Show 3–4 fun stats on the Result screen ("Most laser hits: Player 2").
- Polish that costs little: a short sound for pick-up, drop, door open, alarm, lift; a fade between states; crosshair; an interaction hint ("E – pick up").
- Build settings: Windows x64, Title scene first, windowed 1920×1080 with a fullscreen toggle on F11, company and product name "HALF-SEEN".
- Menu item `Tools > HALF-SEEN > Build Windows` that builds to `Builds/HALF-SEEN/`.
- **Done when:** the build runs on a laptop without Unity installed and a full round works across 3 laptops.

### Phase 11 — Demo checklist (no new features)
Write `Docs/DEMO_CHECKLIST.md` in **Azerbaijani**, containing:
- **The day before:** copy the build to all 3 laptops by USB, firewall allowed, test on the jam's Wi-Fi **and** on a phone hotspot, charge every laptop, bring a mouse for each laptop, and headphones or speakers.
- **30 minutes before:** start the host, write its IP on paper, join from the other two, play one test round with `demoMode = true`.
- **3-minute live demo script:** a judge plays ATLAS (the blind carrier); two team members play PRISM and CIPHER; `forceTraitorForDemo` is set so the story is clear; the replay at the end shows the lie.
- **Plan B:** if the network fails, play the OBS video. If a laptop fails, run 2 players in demoMode and explain the third role.
- **Plan C:** if nothing works, show screenshots and the pitch slides only.
- **Known bugs** and how to avoid them during the demo.
Also add a hidden debug key (F9, only when `demoMode` is true) that shows FPS, ping, the role list and the traitor on the **host only**, so I can control the demo.

---

## 12. Things you cannot do (I will do them — remind me when needed)

- Click inside the Unity Editor or Unity Hub, install packages through the Package Manager window, or import assets from the Asset Store.
- Test on 3 real laptops.
- Record the OBS backup video.
- Choose or record sounds (I will put `.wav` files in `Assets/_HalfSeen/Audio/` with the names you ask for; until then use silent placeholders and log a warning).
- Judge whether the game "feels" right. Ask me to playtest and give you numbers to change in BalanceConfig.

---

## 13. Start now

Do Section 1 (first actions), report in Azerbaijani, and wait for my `davam` before Phase 1.
