# HALF-SEEN — VISUAL DESIGN PASS: "REAL BANK" LOOK

> Paste this whole file into Claude Code from the Unity project root.
> Reply to me in **Azerbaijani**. Code, comments, file and asset names in **English**.

---

## 0. Context

The gameplay of HALF-SEEN is finished and works (see `Docs/MASTER_PROMPT.md` and `Docs/PROGRESS.md`). The **visuals look bad**: grey boxes, flat light. The jam judges care about market potential, so the game must **look like a real bank heist** in screenshots, the trailer and the live demo.

Art direction (chosen):
1. **Zone A, Bank Hall** (spawn room): classic old bank. Marble, columns, dark wood teller counters, brass details, warm light.
2. **Zone D, Security Corridor** (laser corridor): underground concrete, cable trays, pipes, dim cold light, red emergency lights. Lasers must glow here.
3. **Zone C, Vault** (vault door, cipher wall, loot): round steel vault door, walls of safe-deposit boxes, steel floor, cold white light, a spotlight on the loot.
4. **Lift**: industrial freight lift with yellow and black hazard stripes.

Mood keywords: *Ocean's Eleven elegance upstairs, cold steel downstairs.* Do **not** copy any film, game or real bank's logo, name or layout. The bank's name is fictional: **"VALEMONT RESERVE BANK"** (sign above the counters, logo = a simple geometric "V" monogram you build from primitives or TextMeshPro).

---

## 1. Hard rules (gameplay must not break)

1. **Do not change gameplay code**: networking, roles, loot, lasers logic, code panel logic, round manager, vote, outcome, replay. You may change **only visuals**: meshes, materials, lights, post-processing, UI styling, decorative props, sound ambience hooks.
2. **Layers stay as defined in MASTER_PROMPT Section 5.**
   - Big structural pieces that should block lasers (walls, floor, ceiling, columns, counters, vault door frame) → layer **Environment (12)**.
   - Small decoration (lamps, signs, pipes, cameras, benches, stanchions) → layer **Default (0)** with colliders only where a player could otherwise walk through it.
   - First check `RoleVision`: every role camera must render **Default**. If it does not, add Default to all three masks (this is the only allowed change in RoleVision). Report it.
3. **No new object may intersect a laser path.** Write an Editor validator `Tools > HALF-SEEN > Validate Laser Paths` that raycasts every `LaserEmitter` path against everything and lists anything in the way. Run it after every zone.
4. **Keep the route, spawn points, trigger zones, `LaserSlot_*`, `CipherWallSlot`, `CodePanelSlot`, `LootPedestal`, `LiftZone` transforms and colliders exactly where they are.** If a visual must move one of them, ask me first.
5. **The vault door's existing open/close logic stays.** Replace only its visual child mesh, under the same transform.
6. **Cipher UV text must stay readable for CIPHER**: put a dark, low-reflection surface behind it.
7. Everything is built by **Editor scripts** under `Tools > HALF-SEEN > Art/...`, never by hand-editing `.unity` or `.prefab` text. Every builder must be **re-runnable** (delete its own previous output under a named parent object first, e.g. `ART_ZoneA`, then rebuild).
8. Performance target: **60 fps at 1080p on a mid-range laptop**. Use GPU instancing on shared materials, combine static meshes per zone, keep realtime shadow-casting lights ≤ 4 at once.
9. Work **phase by phase**. After each phase: compile check (batchmode, as in MASTER_PROMPT Section 9), take screenshots (see D9), append to `Docs/SETUP_LOG.md`, report in Azerbaijani, suggest a commit, then **stop and wait for `davam`**.

---

## 2. Phases

### D0 — Inspect (no changes)
- Read `Docs/MASTER_PROMPT.md`, `Docs/PROGRESS.md`, the Vault 01 builder script and the Game scene.
- Report: each zone's position and size, current materials, lights, the URP Asset and Renderer settings, Volume profiles, and `RoleVision` masks.
- List what is inside `Assets/_HalfSeen/Textures/` and `Assets/_HalfSeen/Fonts/` (I will download textures and fonts there; see Section 3).
- Propose any adjustment to the phase plan. Wait for `davam`.

### D1 — Render and post-processing foundation (biggest visual gain)
- URP Asset: HDR on, MSAA 2x, soft shadows, shadow distance ~40 m, 2 cascades, additional lights per-pixel with shadows.
- URP Renderer: add **Screen Space Ambient Occlusion** and **Decal** renderer features.
- Every player camera (and replay cameras, if they exist) has **Post Processing enabled**.
- Global Volume profile `PP_Global`: Tonemapping (Neutral or ACES, pick the one that looks better and tell me), Bloom (threshold ~1, moderate intensity), Color Adjustments, mild Vignette, no film grain.
- **Local Volumes per zone** (blend distance ~3 m): Zone A warm (white balance warmer, slight contrast), Zone D cold and darker (teal tint), Zone C neutral cold and crisp.
- Laser **visual** material: HDR emissive colour with intensity high enough for bloom, so beams glow. Change only the material.
- Quality toggle on **F10**: "High" and "Laptop" (Laptop = no SSAO, MSAA off, shadow distance 20, half-res bloom). Show the current preset in a corner for 2 seconds after switching.

### D2 — Material library from real textures
- Editor script `Tools > HALF-SEEN > Art > Build Materials`:
  - Scans `Assets/_HalfSeen/Textures/<MaterialName>/` and detects maps by common Poly Haven and ambientCG file-name patterns (`diff`/`Color`/`albedo`, `nor_gl`/`NormalGL`, `rough`/`Roughness`, `ao`/`AmbientOcclusion`, `metal`/`Metalness`). **Ignore DirectX normal maps** (`nor_dx`, `NormalDX`) if a GL version exists; if only DX exists, flip the green channel.
  - Sets the normal map importer type to Normal map.
  - URP Lit uses smoothness, not roughness: generate a packed texture (R = metallic or 0, G = AO, A = 1 − roughness) and save it as `<MaterialName>_MaskPacked.png`, then wire it as the Metallic map with smoothness source = Metallic Alpha, and use AO as the occlusion map.
  - Creates `Materials/Art/M_<MaterialName>.mat` with GPU instancing on.
- **Fallback:** if a texture folder is missing, create a good solid-colour material with a sensible smoothness and metallic value, so nothing turns pink. List the missing folders in your report.
- **UV scale problem:** stretched Unity cubes ruin textures. Write a small runtime-free mesh builder `ArtMeshBuilder` (Editor-only) that creates boxes, cylinders, arches and panels with **world-space metric UVs** (1 texture tile = `tileMeters`, set per material) and lightmap UVs (uv2). Use it for all new art geometry instead of scaled primitives.
- Extra materials without textures: `M_Brass` (metallic, gold colour, smooth), `M_Glass` (transparent, slightly blue, smooth), `M_BlackRubber`, `M_EmissiveWarm`, `M_EmissiveCold`, `M_EmissiveRed`, and `M_HazardStripes` (generate the yellow/black stripe texture procedurally).

### D3 — Zone D: Security Corridor (laser corridor) — do this first, it is the demo's core
- Concrete floor and walls (`M_ConcreteFloor`, `M_ConcreteWall`), lower ceiling.
- Ceiling: cable trays, 2–3 pipe runs, fluorescent strip fixtures (emissive cold, only some actually light up, one flickering slightly).
- Walls: painted floor markings, zone number "B2 — SECURE AREA" (TextMeshPro 3D), a few CCTV cameras pointing at the corridor, a fire extinguisher box, a door frame or two (closed, decorative).
- Red emergency lights near the vault end, low intensity, so lasers stay the brightest thing.
- Decals: concrete stains, worn paint on the floor near the path.
- Run `Validate Laser Paths`.

### D4 — Zone C: Vault
- **Round vault door** visual: thick circular disk with a ring of bolts, a 3-spoke or wheel handle, a heavy hinge arm, and a thick wall frame. Brushed steel (`M_SteelBrushed`) + darker painted steel.
- **Safe-deposit box walls**: generate a grid (e.g. 12 × 6 per wall) of small doors, each with a tiny handle, a keyhole and an engraved number. Use instancing or combine into one mesh per wall.
- Steel diamond-plate or polished concrete floor.
- Loot pedestal: dark stone base, a glass case (if it does not interfere with picking up the loot, otherwise no glass), a narrow spotlight from above.
- Cipher UV wall: a matte dark panel area so the UV glow reads clearly.
- Cold white lighting (~5500K look), a few light shafts faked with soft additive cones.
- Code panel: give it a metal housing, a small screen frame and a status LED (green or red, driven by the existing door state, reading only, no logic change).

### D5 — Zone A: Bank Hall (spawn)
- Marble floor with a border pattern (two marble materials or one marble + a dark inlay strip), marble or plaster walls with a dark wood wainscot.
- 4–8 **columns** (base + fluted-looking shaft from a 16–24 sided cylinder + capital), high ceiling with coffered panels.
- **Teller counter**: dark wood body, marble top, glass partitions with brass frames, small brass lamps, number plates "1, 2, 3".
- Queue stanchions with ropes, two waiting benches, a large wall clock, a brass-framed sign "VALEMONT RESERVE BANK" with the V monogram.
- A door or arch towards the corridor with the sign "VAULT — AUTHORISED PERSONNEL ONLY".
- Warm pendant lamps and wall sconces (emissive + a few real lights). Spawn points stay clear.

### D6 — Lift
- Freight lift: steel cage walls, hazard stripes on the floor edge, a folding gate visual (static), a yellow warning light that **turns on** when ATLAS stands in `LiftZone` with the loot (read existing state only), and an "EXIT" sign.

### D7 — Lighting bake and atmosphere
- Mark all art geometry as Static (Contribute GI, Batching, Reflection Probe).
- Global illumination: use **Adaptive Probe Volumes** if available in this Unity/URP version (check first), otherwise baked lightmaps + light probes. Moving lights (alarm, flicker) stay realtime.
- One **Reflection Probe** per zone (box projection on).
- Subtle fog, darker in Zone D.
- Alarm look: when the existing alarm event fires, switch Zone C and D to red rotating lights (listen to the event, do not change alarm logic).
- Menu `Tools > HALF-SEEN > Art > Bake Lighting` that sets the bake settings and starts the bake. Tell me how long it may take and that I must keep the Editor open.

### D8 — UI and title screen styling
- Palette: dark navy background `#0E1420`, brass gold accent `#C9A45C`, off-white text `#EDE8DF`, role colours PRISM red `#E5484D`, CIPHER blue `#3E8BFF`, ATLAS yellow `#F5C842`.
- Fonts (I will put the font files in `Assets/_HalfSeen/Fonts/`): **Cinzel** for titles and signs, **Inter** for UI and HUD. Create TextMeshPro font assets and use them everywhere.
- Restyle Title, Lobby, Briefing, HUD, Vote, Result and Replay screens: thin brass lines, subtle panel backgrounds, clear hierarchy, consistent spacing. Large, readable text from 3 metres away (the judges will stand behind the players).
- Title screen: a slow camera fly-through of the Bank Hall in the background, the logo "HALF-SEEN" and the line "Everyone sees half. Someone is lying."
- Do not change any UI logic or text keys; only styling and layout.

### D9 — Screenshots, performance and final check
- Menu `Tools > HALF-SEEN > Art > Capture Screenshots`: places a camera at 6 fixed, nice points (Bank Hall wide, teller counter, corridor with lasers visible as PRISM, cipher wall as CIPHER, vault door, safe-deposit wall) and saves 1920×1080 PNGs to `Docs/Screenshots/`. These go into our pitch slides.
- Measure FPS in a build with the "High" and "Laptop" presets and report both.
- Run `Validate Laser Paths` and `Validate Project` one last time.

---

## 3. Assets I (the human) will provide

Before D2 I will download these and drop each set into its own folder. Remind me if any are missing.

| Folder in `Assets/_HalfSeen/Textures/` | What to look for (Poly Haven or ambientCG, 2K, JPG) |
| --- | --- |
| `MarbleFloor` | polished white or beige marble |
| `MarbleDark` | dark/black marble (inlay strips, counter top) |
| `Plaster` | clean painted plaster wall |
| `WoodDark` | dark walnut or mahogany wood |
| `ConcreteFloor` | smooth industrial concrete floor |
| `ConcreteWall` | concrete wall, a bit worn |
| `SteelBrushed` | brushed metal / metal plate |
| `SteelPainted` | painted metal, slightly scratched |
| `DiamondPlate` | metal diamond plate floor |

Fonts in `Assets/_HalfSeen/Fonts/`: **Cinzel** and **Inter** from Google Fonts (both under the SIL Open Font License).

Sounds (optional, `Assets/_HalfSeen/Audio/Ambience/`): bank hall room tone, corridor hum, vault hum.

---

## 4. Priority if time runs short

Do the phases in this order and stop wherever time runs out — every completed phase must leave the game working:

**D0 → D1 → D2 → D3 (corridor) → D4 (vault) → D5 (bank hall) → D8 (UI) → D7 (bake) → D6 (lift) → D9.**

D9's screenshot tool can be built early if I ask for it, because the pitch needs screenshots.

---

## 5. Start now

Do **D0** only, report in Azerbaijani, and wait for `davam`.
