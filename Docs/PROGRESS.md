# HALF-SEEN progress

| Done | Phase | Time used (Kenan fills in) |
| --- | --- | --- |
| [x] | 1. Structure, BalanceConfig, Editor menu | |
| [x] | 2. LAN lobby and first-person player | |
| [x] | 3. Greybox Vault 01 | |
| [x] | 4. Roles and per-role vision | |
| [x] | 5. Fragile loot and carrying | |
| [x] | 6. Lasers and Laser Ping | |
| [x] | 7. Cipher wall, code panel, alarm | |
| [x] | 8. Round manager, lift, Double Agent, vote, outcome, tests | |
| [x] | 9. Split-screen replay | |
| [x] | 10. Stats, polish, build | |
| [x] | 11. Demo checklist | |

## Visual design pass (Docs/DESIGN_PROMPT.md)

Order: D0 → D1 → D2 → D3 → D4 → D5 → D8 → D7 → D6 → D9.

| Done | Phase | Commit |
| --- | --- | --- |
| [x] | D0. Inspect | (report only) |
| [x] | D1. Render presets, post-processing, F10 | e34a905 |
| [x] | D2. Material library, metric-UV mesh builder | 42c165f |
| [x] | D3. Zone D security corridor, laser path validator | 85019bb |
| [x] | D4. Zone C vault, antechamber, Cipher room | f9fab8f |
| [x] | D5. Zone A bank hall | f6b806d |
| [x] | D8. UI theme, fonts, title fly-through | a15a18a |
| [x] | D7. Atmosphere, reflection probes, alarm beacons, light bake | (this commit) |
| [ ] | D6. Lift | |
| [ ] | D9. Screenshot tool, FPS, final check | |

Still missing from the human side: the 9 texture folders and the Cinzel/Inter fonts (see `Docs/ASSETS_DOWNLOAD.md`).
After adding them, run `Tools > HALF-SEEN > Art > Build Materials` and `Build Fonts` (or Create Network Scenes, then Bake Lighting).
