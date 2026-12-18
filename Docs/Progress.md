# PAC-MAN: NEXUS — Progress

Source of truth: `Docs/GDD.md` and `Docs/ConceptArt.png`. Every new chat reads these first.

## State (3 November 2026)
- Level 1 Neon District plays in Unity: maze from `Assets/Levels/Level1_NeonDistrict.txt`, Energy Orbs, 10 Nexus Cores, Generator, Bugs (chaser, patroller, blocker), BYTE, HUD, minimap with fog of war, Energy Blast, Game Over / Level Complete.
- Changes on 3 Nov (Claude):
  - Maze walls are low blocks with neon lines (`CityVisuals.cs`), closer camera (`CameraFollow.cs`), simple yellow Pac-Man (`PacManSolid.cs`, used in `LevelBuilder.cs`), Bugs wait for the first key press (`PlayerMovement.cs`, `BugAI.cs`).
  - The user does NOT like the result: it lost the city feel and looks like an old arcade game.
- A browser demo (claude.ai artifact "Pac-Man Nexus: Neon District") was also rejected for the same reason: too simple, Pac-Man wrong, BYTE not visible, no intro.

## Problems to solve
1. The look must match `Docs/ConceptArt.png`: a dense neon city, not a classic board. Procedural shapes are not enough; it needs real 3D assets (Asset Store cyberpunk city pack or Blender models).
2. Pac-Man design: decide between the GDD/concept art (glossy yellow Pac-Man with eyes and big mouth) and `Docs/PacManRobot_Design.md` (glass robot, no face).
3. BYTE must be clearly visible next to Pac-Man (GDD 3.2: rounded rectangular hologram, one big digital eye).
4. Intro: Pac-Man wakes in an abandoned lab, BYTE appears (GDD 2.2, 2.3).
5. Only one Claude edits the project at a time (not VS Code and the Claude app together).

## Next step
Decide the Pac-Man design and the asset approach for the city, then rebuild the look of Level 1 on top of the working gameplay.

## Decision (3 Nov)
- Pac-Man = the **robot** from `Docs/PacManRobot_Design.md` (glass shell, wedge mouth, no face). `LevelBuilder` uses `PacManModel` again; glass made less transparent and glow lowered so he reads as yellow, not a white blob. `PacManSolid.cs` is no longer used.

## Week 1 started (3 Nov, afternoon)
Done (compiles without errors):
- City is back (tall buildings, windows, neon, signs) with lower heights near streets and less window noise (`CityVisuals.cs`).
- Buildings in front of Pac-Man / Bugs fade again (`BuildingFader` re-enabled); their neon rims and signs now hide while faded, so they no longer float in the air.
- X-ray outline: Pac-Man (yellow) and every Bug (own color) show through buildings (`World/Silhouette.cs` + `Resources/Shaders/Silhouette.shader`).
- BYTE rebuilt per GDD 3.2: bigger rounded-rectangle hologram, one big blinking eye, always turned to the camera (`ByteCompanion.cs`).
- Camera steeper and a bit further (66 degrees, 9.5) so the streets around Pac-Man are readable.
- Pac-Man robot: glass more opaque yellow, weaker ground ring, scene bloom lowered (it turned yellow into white).
Not yet verified in play: the last tweak batch (yellow Pac-Man, bloom). Keyboard input from Claude's remote control did not reach the Game view, so movement was not tested by Claude.
Test tool: menu Nexus > Capture Game Screenshot (in Play) saves `Docs/Screenshots/game_*.png`, which Claude can read.

Next: verify the batch above, then week 1 remaining items (automatic play test, Unity MCP fix), then install packages/asset pack for week 2.

## Unity MCP connected (3 Nov, evening)
- MCP for Unity now uses **Stdio** transport (the Claude desktop app does not support HTTP). Unity window: Window > MCP for Unity > Session Active must be green. Claude Desktop config: uvx --from mcpforunityserver==10.3.0 mcp-for-unity --transport stdio. The package was pre-downloaded once in PowerShell (first start timed out).
- Claude can now: read the Console, play/stop, run C# in the editor (execute_code), and take game screenshots (manage_camera screenshot, saved in Assets/Screenshots).
- `PlayerSettings.runInBackground = true` so the game keeps running while Unity is not focused (needed for remote testing).
- Movement test without keyboard: set PlayerMovement's private `queued` field + `HasStarted` via reflection.
- Scene `Level1_NeonDistrict` saved with CameraFollow viewPitch 66, viewDistance 9.5 (scene values override script defaults!).
- Buildings in front of Pac-Man fade almost completely (fadedAlpha 0.08); Pac-Man glass is now clearly yellow.
- Verified in play: Pac-Man moves, collects orbs, BYTE follows and is visible, minimap fills in, a Bug took one life.

## Automatic play test (3 Nov, evening)
- `Assets/Scripts/Debug/Autopilot.cs`: plays Level 1 by itself (shortest route to the nearest remaining Core, then the Generator) and logs PASS/FAIL to the Console. Bugs are switched off during the test, so it checks the level itself.
- How to run (Claude via Unity MCP): Play, then `new GameObject("Autopilot").AddComponent<Nexus.Autopilot>()`, then read the Console for "Autopilot:".
- Result: **PASS** - all 10 Nexus Cores reachable, Generator completes the level, "REGION RESTORED" shows, 60.6 s, score 6930.
- New in PlayerMovement: `SetQueuedDirection()` and `TargetCell` (used by the test).
- File-writing note: device commits sometimes land with the previous version. Always compare sizes with `device_list_dir` and recommit (with force) if they differ. This happened twice today.

Week 1 remaining: visibility check from all parts of the maze; then week 2 (asset pack).

## Visibility check (3 Nov, evening)
- Checked with camera screenshots at the bottom edge (5,27), corner (1,27), right edge (27,3), Generator area (14,17) and the middle (9,11).
- Problem found: buildings on the camera side of a street were 1.6-2.2 high and hid the street itself (Pac-Man visible, the way forward not).
- Fix (`CityVisuals.cs`): buildings directly south of a street (camera side) are now 0.85-1.15 high; buildings deeper in a block 2.2-3.4 (city skyline); low skyline band south of the maze 0.4-0.9.
- After the fix: streets around Pac-Man readable in all checked spots, Bugs visible with their color ring.
- How to check a spot: in Play, move PlayerMovement's private `cell`/`target` + transform to the cell, snap the camera (`target + Offset`), `BuildingFader.Refresh(10)`, then manage_camera screenshot.

Week 1 done except: play with Bugs on for difficulty (manual). Next: week 2, asset pack.

## Decision (3 Nov, late): Level 1 = real city map, not a maze
- The user does not like maze dead ends (you get cornered). Level 1 Neon District is now a city grid modelled on Barcelona's Eixample: 6x6 octagonal blocks (4x4 with cut corners), streets every 5 cells, two wide avenues (Gran Via row 12, Passeig de Gracia column 22), a Diagonal staircase avenue across the city, a central plaza with the Generator (18,18). Map 33x33. **Zero dead ends**, fully connected.
- Start P (16,31), Hunter (16,1), 2 Blockers next to the two farthest cores, 2 Patrollers (Gran Via end to end, Passeig de Gracia).
- This changes GDD 8 (Level 1 maze with dead ends). Other levels still to be decided.
- Files: `Assets/Levels/Level1_NeonDistrict.txt` (new), old maze in `Docs/LevelBackups/Level1_NeonDistrict_OldMaze.txt`, generator script `Docs/LevelBackups/Level1_CityGenerator.py` (python3, prints the layout).
- NOT yet tested in Unity: the MCP connection dropped right after saving the layout.

## Unity MCP permanent fix (10 Nov)
- Problem: unityMCP showed "Failed / Server disconnected" at almost every start. Cause: `uvx --from mcpforunityserver==10.3.0` resolves the package online on every start and Claude Desktop times out.
- Fix (done once): `uv tool install mcpforunityserver==10.3.0`, and in `claude_desktop_config.json` the server now runs directly:
  `"command": "C:\\Users\\PULSE Electronics\\.local\\bin\\mcp-for-unity.exe", "args": ["--transport", "stdio"]`
- Rule: open Unity first, then Claude. Do not toggle Session in MCP for Unity while Unity reloads (port 6400 gets stuck and it moves to 6401; that is harmless, clients follow the status file).
- Verified 10 Nov: MCP connected, active scene Level1_NeonDistrict, Console readable.


## Level 1 city layout tested (10 Nov)
- The layout file on disk was the WRONG version (no patrollers, Generator at 16,16): the 3 Nov commit had landed badly. Regenerated from `Docs/LevelBackups/Level1_CityGenerator.py` (Generator 18,18, start 16,31, Hunter 16,1, patrollers 1 = Gran Via row 12, 2 = column 22, 2 Blockers next to the corner cores). Wrong version kept in `Docs/LevelBackups/Level1_NeonDistrict_WrongVersion.txt`.
- Verified the content inside Unity (same byte size, so the size check alone cannot catch this; read lines back with execute_code).
- Autopilot with **Bugs ON**: **PASS**, 10/10 cores, level complete in 53.7 s, score 6750, 3 lives kept, 4 Energy Blasts. 5 Bugs spawned.
- Screenshot: `Assets/Screenshots/level1_city_complete.png`.
- Seen in the screenshot: the plaza around the Generator is very bright (bloom washes out), buildings are still procedural blocks; the Diagonal leaves some single-cell building fragments.

Next: week 2, Level 1 look (cyberpunk city asset pack from the Asset Store, lighting, fog), and a manual play by the user to judge difficulty.

## Minimap + turn buffer (10 Nov, user feedback)
- User: too hard because you cannot see where the cores are at the start. Decision: **whole minimap visible from the start** (changes GDD "progressive exploration"). `Minimap.revealAll = true` (default): all streets, all 10 cores, all Bugs, Generator. Cores are now big pulsing yellow diamonds with a dark outline, drawn above the Bugs (corner cores were hidden under Blocker icons). Set revealAll false to get fog of war back.
- User: turns should be "predicted" - press the key a few seconds before the corner. Cause found: with an arrow held, the old if/else order ignored a new arrow (Up always won). `PlayerMovement` now: the most recently pressed key wins (wasPressedThisFrame), a held key keeps the turn waiting, and a pressed turn is remembered for `turnBufferSeconds = 2.5` and taken at the next opening; after that it is forgotten so Pac-Man does not turn unexpectedly much later. Autopilot uses SetQueuedDirection (never expires).
- Tests: compiles without errors; minimap checked with screenshot (all 10 cores visible); Autopilot with Bugs ON: PASS, 65.4 s, 10/10, lives 2.
- NOT tested by Claude: the turn buffer with the real keyboard (remote key presses do not reach the Game view). The user should try it.
- Commit note: 3 of 4 commits today first landed with the old file; always check the size.

Next: user plays Level 1 to judge the turn buffer and difficulty, then week 2 (Level 1 look, city asset pack).

## Turn fix + Blocker fix (10 Nov, evening, user feedback)
- User: pre-pressed turns still did not work (top right too); one core (top right) could not be taken because its Bug never left.
- Cause of the turn problem: the octagonal blocks had 1-cell "chamfer" nooks at every block corner. A pre-pressed turn was taken at the first opening, which was usually a nook: Pac-Man went 1 cell in and stopped at a wall.
- Layout v2 (`Docs/LevelBackups/Level1_CityGenerator.py`, regenerated `Level1_NeonDistrict.txt`): no chamfers, square 4x4 blocks; Gran Via, Passeig de Gracia, Diagonal and the central plaza kept; zero dead ends; all cores on real streets. Blockers now stand 5 cells from the two farthest cores (corners top left / top right) on the route towards the Generator, so the other side of the core stays open. (The octagonal look can come back later in the building art only, not in the walkable grid.)
- `PlayerMovement.ShouldTakeTurn()` (smart turn): while Pac-Man can go straight, a pre-pressed turn is only taken into a real street (2 open cells in the new direction); with a wall ahead any opening is taken.
- `BugAI` Blocker defaults: alertRange 4 -> 3, guardRadius 3 -> 2, territoryRadius 7 -> 5.
- Tests: compiles; turn-buffer test in play (Pac-Man moving left on row 31, Up queued 3 cells before column 11 with real expiry): turned up at column 11 and kept going. Autopilot with Bugs ON: PASS 53.6 s, 10/10, 3 lives, 1 blast.
- Still to be confirmed by the user with the real keyboard.

## Intro cinematic + title screen (10 Nov, for the professor demo)
- Asset decision: Kenney City Kit (Commercial), free CC0, neon added by code. Not imported yet (user downloads the zip from kenney.nl into Downloads).
- New `Assets/Scripts/Core/IntroSequence.cs` (GDD 2.2 + 2.3), starts by itself once per Play (RuntimeInitializeOnLoadMethod), not again after a restart:
  1. black screen with 3 story lines; 2. abandoned lab (built in code at (-70,0,60)): lights flicker on, terminal "PAC-MAN ONLINE", pod with Pac-Man;
  3. glass lifts, flash, Pac-Man floats out; 4. BYTE appears and says 5 lines (dialogue box, typewriter);
  5. title over the orbiting city: PAC-MAN / NEXUS / THE LOST CITY / LEVEL 1 - NEON DISTRICT / PRESS ENTER TO START;
  6. camera swoops down to Pac-Man, HUD appears, BYTE: "Arrow keys to move. Find the 10 Nexus Cores!".
  ENTER/click = next line, ESC = skip to the title.
- While `IntroSequence.Active`: GameManager.IsPlaying is false, GameHUD / Minimap / ByteCompanion OnGUI hidden, CameraFollow disabled.
- Tested in Play with screenshots of every phase (Assets/Screenshots/intro_*.png): no errors, ends in normal gameplay.

Next: Kenney city import (week 2), sound/music for the intro, pause menu.

## Kenney City Kit imported (10 Nov, 17:45)
- `Assets/ThirdParty/KenneyCityCommercial/`: 41 FBX (14 buildings a-n, 5 skyscrapers a-e, 16 low-detail buildings, 6 details: awnings, overhangs, parasols) + `Textures/colormap.png` + License.txt (CC0). Imported with URP/Lit materials.
- Sizes: building-a 0.88 x 1.29 x 0.94, skyscraper-a 1.36 x 2.88 x 1.36, low-detail 0.5 x 2.0 x 0.5 (units = 1 grid cell), pivot at the bottom centre.
- NOT used in the level yet (kept the working demo unchanged before the professor presentation).
- Next: `CityVisuals.BuildBuilding` places Kenney models per city block (low buildings on the camera side, skyscrapers inside the blocks), darker night tint on colormap, neon trims/signs/window glow added by code, BuildingFader must handle the new renderers.

## Level 2 - Skyline Zone, first playable (10 Nov, evening)
- Layout `Assets/Levels/Level2_SkylineZone.txt` (31x31) from `Docs/LevelBackups/Level2_SkylineGenerator.py`: narrow 1-cell walkways every 4 cells between 3x3 skyscraper blocks, 26 walkways closed + a few dead ends (3 dead-end pockets with a core), 1 hidden route through a block, Generator platform 5x5 in the centre (15,15), start (15,29).
- Enemies: 7 = Hunter (H), 2 Patrollers (1 = row 9, 2 = column 21), 4 Sentinels (S).
- New `BugType.Sentinel` ('S', GDD 4.2, purple): like the Blocker, but its post is the nearest Nexus Core; circles it (guardRadius 2), attacks within 3 cells, speed 3.0 / chase 3.8. Patroller colour changed to blue so purple = Sentinel only.
- `LevelBuilder`: levelName, levelNumber, theme (`LevelTheme` NeonDistrict / SkylineZone), nextScenePath. Level 2+ starts a title card (`IntroSequence.StartLevelCard`).
- `CityVisuals` Skyline theme: blue glass towers (narrower, 0.8) that go 9 units down to a deep "city lights" ground, walkways are bridge decks, taller interior/border towers, blue fog and colour grading.
- Level card: orbiting city, "PAC-MAN: NEXUS / SKYLINE ZONE / LEVEL 2", 5 BYTE memory lines (GDD story events: transport+communication, regions cut on purpose, central system confusion, Sentinels warning), then PRESS ENTER and the swoop. Restart after game over skips the card.
- Progression: after the Generator, HUD shows "Press ENTER for the next region" -> loads Level 2. Last level shows "More regions coming soon". Build Settings: Level 1, Level 2.
- Editor menu: Nexus > Create Level 2 Scene (also links Level 1 -> Level 2), Nexus > Link Level 1 -> Level 2.
- Tests: compiles; Level 2 Autopilot PASS 61.7 s, 10/10, 3 lives, 4 blasts (harder than Level 1: 1 blast). Full flow Level 1 complete -> ENTER -> Level 2 card: OK, no errors. Screenshots: level2_card*.png, level2_play.png, level1_complete_next.png.
- Not done yet for Level 2: Sentinel model is the normal Bug model in purple (GDD: angular + small shield), Skyline music, moving lights / billboards, Kenney models.

## Level 2 v2 after user feedback (10 Nov, 21:30)
- User: too hard; top-right and bottom-left cores unreachable (Sentinels never left them); dislikes dead ends; walkways too narrow.
- Layout v2 (`Level2_SkylineGenerator.py`, 34x34): **2-cell wide sky bridges** (street pairs at 1,7,13,19,25,31) between 4x4 tower blocks, 16 bridge segments closed but every intersection keeps >= 2 exits (generator asserts **no dead-end cells**), 2 narrow 1-cell shortcuts through blocks, central 4x4 Generator platform (G 16,16), start (16,32), Hunter (16,1).
- Enemies v2.1: 5 = Hunter, 1 Patroller (row 7), 3 Sentinels (guarding the 3 cores farthest from the start). Second Patroller removed after test (too hard).
- Sentinel AI v2 (`BugAI.SentinelStep`): never camps on the core; walks back and forth between two cells 4 steps from the core on opposite sides (path goes through the core), attacks within alertRange 3, gives up beyond territoryRadius 5, speed 2.9 / chase 3.5.
- Test: Autopilot PASS 109.9 s, 10/10, 3 lives (no life lost), 6 blasts.
- Note: Unity's Console has "Error Pause" on, so the Unity AI panel's "NoSubscription" errors pause Play mode. Turn off Error Pause in the Console toolbar (or remove the AI Assistant package) to avoid random pauses.

## Level identities - phases A and B done (10 Nov, 22:00-23:00)
- Living plan doc (Claude Docs): "PAC-MAN: NEXUS - Plani dhe gjendja e projektit" https://claude.ai/artifact/N7PCp2Urs1m9jQ7i9iEZJu (how to continue in a new chat, status, 5-level vision, phases A-H, decisions, technical rules). Keep it updated together with this file.
- Decision: every level has its own palette, architecture, ground and signature effect; HUD/minimap/title accent follow the level (`GameHUD.Accent`, `CityVisuals.AccentFor`). BYTE stays cyan. Level 2 changed from GDD "dark blue + cyan" to "sunset above the clouds".
- **Phase A - Level 2 sunset** (`CityVisuals` Sky theme): low orange sun (directional, 2.0, soft shadows, Euler 34/-62), coral haze fog #F09A78, purple ambient, pale teal glass texture with warm glints (`EnsureSkyGlassTextures`), warm stone roofs, cream bridge deck with amber curbs, slim pillars under the bridges, drifting sunset cloud sea at y -6 (`UvScroll`), silver hover cars over the skyline band (`FlyingTraffic`), no vertical neon signs, warm post FX, amber HUD. Autopilot PASS.
- **Phase B - Level 1 rainy night market**: Kenney models moved to `Assets/ThirdParty/Resources/KenneyCity` (loaded with Resources). Night textures `Textures/colormap_night.png` + `colormap_night_emission.png` (dark violet walls, warm/cyan lit windows, neon awnings). `CityVisuals.PlaceKenney`: one model per wall cell, scaled to the footprint, random 90 degree turn: low models on the camera side, mid inside blocks, skyscrapers on the top border and the band (916 instances). Neon rims/signs kept on top. `NeonDistrictFX`: slanted rain following Pac-Man (hidden in the intro), puddles on ~11% of street cells, 7 steam grates. Street asphalt darker violet. Autopilot PASS 63.8 s, 3 lives, 0 blasts.
- Performance note: ~34 fps in the unfocused editor with 916 Kenney buildings; if it is low on the user's PC, static-batch the Walls root or merge meshes per block.
- Next: phase C (music + sounds per level), then D (Sentinel/Hunter models), E (Level 3).

## User feedback round (10 Nov, 22:45) - written, compile + test pending
- Level 1 "a bit overwhelming": rain is now a light drizzle (800/s, alpha 0.28, thinner), roof neon glow 2.2 -> 1.6, bloom 1.4 -> 0.95, saturation 20 -> 6 (Level 1 only). User likes Level 2's clarity: use it as the reference.
- Level 2 lane change: on 2-wide streets the sideways press was ignored (smart-turn rule needed 2 open cells). `PlayerMovement.IsLaneChange()` now allows stepping into the parallel lane and then re-queues the previous direction, so Pac-Man keeps going.
- Bug colours per level (`BugAI.ColorFor` uses `CityVisuals.CurrentTheme`): Neon District Hunter #FF2A2A, Patroller lime #9DFF3A, Blocker orange #FF7A1A; Skyline Zone Hunter crimson #E8004F, Patroller cyan #1EF2FF, Blocker magenta #FF2BD6, Sentinel violet #7B2CFF. New levels get colours that contrast with their palette.
- Compiled and tested (23:00): lane change test on Level 2 (moving left in row 32, Up -> crossed to row 31 and kept going left). Autopilot Level 1 PASS 53.5 s, 3 lives, 1 blast; Level 2 PASS 84.4 s, 3 lives, 5 blasts. Screenshots l1_calm.png, l2_lifecores.png.
- Lives HUD redesigned as "LIFE CORES" (`GameHUD.DrawLifeCores`): hexagonal energy cells with Pac-Man's silhouette, yellow glow + pulse, frame in the level accent; a lost cell flashes red, cracks and fades, the status panel border flashes red; the last cell blinks red. (User: the classic Pac-Man icons did not fit the levels.)
- Next: phase C (music + sounds per level).

## FPS fix + power-ups + Level 1 look (12 Nov)
User: Level 2 smooth, Level 1 low FPS; make Level 1 more interesting; add power-ups like the real Pac-Man.
- **FPS (Level 1)**. Measured: ~3500 renderers, the skyline band (`City`, ~1300 renderers of Kenney models) cost the most CPU, 67 point lights.
  - `CityVisuals.Optimize` (called at the end of `LevelBuilder.Build`, Play mode only): skyline buildings merged into one mesh per material per 10x10-cell chunk (181 meshes instead of ~1300 renderers); maze buildings (`Walls`) static-batched (BuildingFader still fades each building).
  - Kenney FBX models now imported with Read/Write ON (needed for merging/static batching). Keep it on if they are re-imported.
  - `MaxNeonLights` 80 -> 36. Energy Orbs bob only within 11 units of Pac-Man (`Collectible`).
  - Result in the editor: Level 1 main thread ~18-33 ms -> ~9-10 ms (now lighter than Level 2, which measured ~20 ms in the same test).
- **Power-ups** (GDD 3.1 / 5.5). New `World/PowerUp.cs`, `Player/PlayerPowers.cs`.
  - Devour Mode (magenta blinking pellet, the classic power pellet): 8 s, all Bugs turn blue with a glowing blue shell, turn around, flee at 55% speed; eaten Bug = 200/400/800/1600, burst effect, back at its spawn after 5 s. Blink white in the last 2 s. Screen edge glows magenta.
  - Speed Burst (green chevrons): 6 s, speed x1.45, light trail. Energy Shield (blue hexagon): bubble absorbs one hit (Bug pushed away + stunned). Magnetic Field (violet magnet): 10 s, orbs within 3 cells fly to Pac-Man.
  - Layout chars: `*` Devour, `>` Speed, `+` Shield, `%` Magnet. Levels without them get a default set (4 Devour near corners, 2 Speed, 2 Shield, 1 Magnet on street crossings, never on start/Generator/cores/Bug spawns). Both levels use the default set now.
  - HUD: active power rows with timers under the status panel, floating score/name popups, BYTE comments each pickup; minimap shows power-ups. Losing a life ends Devour/Speed/Magnet (shield stays).
- **Level 1 look** (`NeonDistrictFX`): night hover traffic with pink/cyan/violet light trails over the skyline band, billboards scroll and flicker, glowing zebra crossings at street crossings, 3 holographic rings turning above the Generator plaza + glowing plaza circle.
- Tests: compiles clean; Devour eat test OK (score +200, Bug respawns); Autopilot Bugs ON: Level 1 PASS 40.4 s, 3 lives; Level 2 PASS 76.4 s, 3 lives. Screenshots: l1_after_perf, l1_plaza_devour, l1_autopilot_mid, l2_powerups.
- NOT tested by Claude: playing with the real keyboard (feel of Devour duration, Speed Burst turning at high speed). The user should try it.

Next: user plays both levels (FPS on their PC, power-up balance); then phase C (music + sounds: power-up pickup, eat Bug, Devour loop), D (Sentinel/Hunter models), E (Level 3).

## Review + fixes before the midterm evaluation (15 Nov)
- Full review in Play: intro (story, lab, BYTE), title, Level 1 Autopilot Bugs ON PASS 48.0 s (10/10, 3 lives, 1 blast), Level 2 card + play. No game errors in the Console. Level 1 ~34 fps in the editor (~2400 renderers).
- **Pause menu** (new `UI/PauseMenu.cs`, created automatically in every scene): ESC pauses (Time.timeScale 0), Resume / Restart region / Quit game, keyboard (arrows + ENTER, ESC = resume) or mouse, shows the controls. `GameManager.IsPlaying` now also checks `!PauseMenu.Paused`. Tested: Pac-Man does not move while paused; after resume the Autopilot still PASSES (53.3 s).
- Level 2 title card: dark band behind "PRESS ENTER TO START" so it is readable on the orange sky (`IntroSequence`). Checked with a screenshot.
- Build Settings: Level1_NeonDistrict + Level2_SkylineZone (SampleScene removed). Needed for a Windows build.
- Console "Error Pause" switched off (Unity AI "NoSubscription" errors could pause the game during a demo).
- Review screenshots `Assets/Screenshots/review_*.png` can be deleted.
- Git: last commit is from 3 Nov; everything after (intro, Level 2, power-ups, pause) is NOT committed yet. The user commits + pushes.
- Still missing: main menu (Start / Controls / Quit), sound and music, save of progress / high score (Java 10 Memory & I/O), own models for Sentinel/Hunter, levels 3-5, PBT 7 documents (architecture diagram, interface notes, code review record).

## Minimap Pac-Man, bigger fruits, lane change (17 Nov, user feedback)
- Note: several scripts were changed on 16 Nov (PlayerMovement, CityVisuals, BuildingFader, GameHUD, IntroSequence, PlayerPowers, PowerUp = "power fruits" Apple/Lime/Plum/Grapes, HUD "POWER FRUITS" legend) without an entry here.
- User: on the minimap Pac-Man looked like the dots to collect; fruits could be bigger; on Level 2 lane change still did not work.
- `Minimap.cs`: Pac-Man is now a real Pac-Man shape (wedge mouth, chomps, turns to his direction), 3.4 cells big, white outline and a pulsing white ring. Cores (yellow diamonds) and fruits (dots) unchanged.
- `PowerUp.cs`: fruits 1.5x bigger (`VisualScale`), a bit higher (0.6), ground ring scaled too.
- `PlayerMovement.cs`: on 16 Nov lane change had been switched off (`allowLaneChange = false`) because the hop made Pac-Man forget the turn. Now always on and the turn is kept: a sideways press on a 2-wide street steps into the other lane (`laneReturn` = old direction, continued after the one-cell step) and the turn stays queued for the next real junction (2.5 s buffer, longer while held). The `allowLaneChange` inspector field was removed.
- Tests in Unity (Level 2, Bugs off): moving left in row 32, Up pressed -> stepped to row 31, kept going left, turned up at column 10. At column 20 (real street up) it turned at once. Compiles, no Nexus errors. Screenshots `Assets/Screenshots/minimap_fruit_17nov.png`, `fruit_close2_17nov.png`.
- Not tested by Claude: the real keyboard feel. The user should try lane change on Level 2.
- Note: recompiling during Play breaks the running game (NullReference in BugAI). Stop Play before scripts change.
- Minimap fruits (17 Nov, later): power-ups are now small fruit pictures instead of dots (`Minimap.FruitIcon`, public, so the HUD legend can use it too): Apple magenta with leaf/stem (still blinks = Devour), Lime green oval, Plum blue tall oval with leaf, Grapes violet berries. Dark outline + white shine, 2.8 cells. Checked with screenshot on Level 1 (`Assets/Screenshots/minimap_fruits2_17nov.png`).
- Note for testing: skipping the intro with reflection (IntroSequence.Finish) leaves Pac-Man in the lab at (-70,0,60); call PlayerMovement.Respawn() after it. Normal play is not affected.

Next: user tries Level 2 lane change and the new minimap; then main menu, sound/music, high score, Sentinel/Hunter models, Level 3.

## Realistic look for Level 1 - first version (21 Nov)
- User: the city "looks like Lego"; wants it more realistic, **free only**. Keep Pac-Man and the Bugs as they are.
- Causes found: one small Kenney toy model per maze cell (rows of identical cubes), flat colormap colours, everything glowing, flat ground, steep top-down camera.
- New `Assets/Scripts/World/RealisticCity.cs`, switched on with the new checkbox **LevelBuilder > Look > realisticLook** (Level 1 scene saved with it ON; untick = the previous neon look, CityVisuals unchanged). Backup of the old LevelBuilder: `Docs/LevelBackups/LevelBuilder_before_realistic_21nov.cs.txt`.
  - One building per city block (greedy rectangles up to 4x4 cells): low podium with lit shopfronts + sign bands, tower on the camera (south) side of the block, height limited so the street behind stays visible at the 66 degree camera (h * 0.445 <= podium depth). Tall towers on the far border/skyline, low buildings near the camera.
  - Procedural PBR textures generated at load (no downloads, no assets): concrete office, glass curtain wall, brick flats, shopfront podium, roof gravel/tar, wet asphalt, sidewalk slabs - each with normal map + metallic/smoothness map, world-space UVs.
  - Rooftop clutter (AC units, fan grilles, water tanks, antennas with red lights, parapets, glowing skylights), sidewalks with curbs, ~120 street lamps (sodium + some LED, Forward+ point lights), a few neon signs as accents.
  - Lighting: moonlight 1.1 with soft shadows, Trilight ambient, fog 0.018, URP SSAO turned on (`RealisticCity.SetSSAO`, off again for non-realistic levels), calmer bloom, filmic grading, film grain, slight chromatic aberration.
- Tested in Play: compiles, no game errors, 89 maze buildings, ~2200 renderers, ~30 ms/frame in the unfocused editor (about the same as before). Screenshots: `Assets/Screenshots/real_before_start.png` (before), `real_v3_mid.png` (after), `real_v2_pitch54.png` (lower camera test).
- Not tested yet: Autopilot full run with the new look, BuildingFader on the bigger block buildings in all spots, Level 2 (unchanged, still CityVisuals), a Windows build (runtime materials use _NORMALMAP / _METALLICSPECGLOSSMAP keywords; for a build these shader variants may need to be kept, e.g. save the materials as assets or add a shader variant collection).
- Ideas next: lower camera (about 56-58 degrees) for a more cinematic look (towers would need to be a bit lower), parked/moving cars, road markings, steam and puddle reflections, apply the same approach to Level 2.

## Roads, calmer colours, cinematic HUD (21 Nov, user feedback)
- User: roads must be clearer; the neon colours (cyan HUD boxes, big coloured arrows, pink/cyan rings) did not match the realistic city; the HUD "board" too big; wants a clean racing-game style HUD.
- Roads (`RealisticCity.BuildStreets`): white painted edge line along every curb, dashed yellow centre line on straight stretches, lighter asphalt and sidewalks, darker roofs (streets now read lighter than roofs). Puddle discs are skipped in the realistic look (they looked like black holes; the asphalt has wet patches).
- World colours (only when `RealisticCity.Active`): no holo rings over the plaza, zebra crossings are white paint, hover-car trails are red tail lights, Energy Orbs smaller and warm pale (#FFE2B0, glow 1.5 instead of cyan 2.8), skylights dimmer. HUD accent = Pac-Man yellow #FFC93C.
- Clean HUD (`GameHUD.DrawCleanHud`, used only with the realistic look; Level 2 keeps the old HUD): no boxes, Bahnschrift font (Windows OS font, fallback Segoe UI/Arial), scales with screen height (designed for 1080p): level line "01  N E O N  D I S T R I C T", big core count + 10 pips, score, small Pac-Man lives, power-fruit legend only for the first 14 s then only active powers, thin energy bar + ring blast button at the bottom, small soft Bug arrows, new Game Over / Region Restored screens. `DrawPanel` (BYTE, intro, messages) = translucent strip with hairline and accent bar. Minimap smaller (22% of height), thin white frame, grey streets. BYTE box scaled the same way.
- Backups: `Docs/LevelBackups/GameHUD_before_hud_21nov.cs.txt`, `Minimap_before_hud_21nov.cs.txt`.
- Tests: compiles, no game errors; Autopilot Bugs ON **PASS** 44.0 s, 10/10, 3 lives, 1 blast. Screenshots `real_v5_hud.png`, `real_v5_complete.png`.
- Next: user feedback on the look; then the intro/title in the same style, sound + game feel, Level 2 realistic pass.

## Power cards, minimap legend, cool street lights, BYTE voice-only (21 Nov, user feedback)
- User: street lights looked like Nexus Cores; fruit shapes/effects unreadable; wants cinematic power display with countdown and what it does; on the minimap can't tell me / cores / powers apart; BYTE following during play is confusing.
- Street lamps (`RealisticCity`): cool white LED lights and flat dim LED heads (yellow now only means collectibles). Each Nexus Core has a thin yellow beam rising above it (`LevelBuilder`, realistic look only).
- Fruits (`PowerUp.BuildIcon`): in the realistic look the 3D fruit is replaced by the clear fruit picture (same as minimap), floating and always facing the camera.
- Power cards (`GameHUD.DrawPowerCards` / `DrawPowerAnnounce`, realistic look): on pickup a big announcement for 1.8 s (fruit picture, spaced name, "APPLE · Bugs turn blue and flee - eat them!"); then one card per active power bottom-left: fruit inside a 40-tick countdown ring, name in the power colour, effect text, seconds left, thin bar, blinks in the last 2 s, slides in. Shield shows "1 HIT". The old floating text + BYTE line on pickup are skipped in the realistic look. Old fruit legend removed (cards replace it). `HookPowers()` runs in Update.
- Minimap (clean mode): YOU = white round badge with Pac-Man, CORE = yellow diamond, POWER = fruit picture (bigger), BUG = red danger halo, GENERATOR = square; small legend under the map.
- BYTE (`ByteCompanion`): model + light hidden during play in the realistic look; still talks in the dialogue box; still visible in the intro.
- Tests: compiles, no errors; pickup announcement + cards checked with screenshots (`real_v6_powers.png`, `real_v6_announce2.png`); Autopilot Bugs ON PASS 41.5 s, 10/10, 3 lives.
- Note: a recompile happened while Level 2 was playing (user) and broke that session (BugAI NullReference) - normal Unity behaviour, not a bug in the code.

## cinematic intro (21 Nov, user: "make the intro cinematic like a racing game, story stays, city cards, show the Bugs and their powers")
- New `Assets/Scripts/Core/IntroSequence.Cinematic.cs` (IntroSequence is now `partial`) + `Core/IntroAudio.cs`. Used only with the realistic look; the old intro is untouched for other looks (backup `Docs/LevelBackups/IntroSequence_before_intro_21nov.cs.txt`).
- Flow (~70 s, ENTER = next/skip ahead, ESC = jump to district select):
  1. Cold open in the real Neon District: aerial drift, Gran Via street dolly, crane up col 16, blackout from above (`RealisticCity.SetCityPower` flickers windows/lamps/signs off), Hunter close-up, tilted run down col 21, "SYSTEM FAILURE" glitch, story line on black. Letterbox, cinematic lower-left captions (tag + line), glitch strips.
  2. Lab: macro slide past the pod while the terminal reboots (heartbeat thumps), ONLINE close-up hit, pod opens with low hero angle, BYTE's 3 lines (shortened), Pac-Man launches up.
  3. Title slam: city lights switch on in a wave from Pac-Man's start (riser), impact + flash, "PAC-MAN" letters track in, "NEXUS" yellow, line, "THE LOST CITY".
  4. Know Your Enemy: Bug showroom at (-70,0,170) with live BugModels, rival cards (name, class chip, first seen, description, Speed/Aggression/Detection segment bars, 2 powers, weakness Apple + Energy Blast, auto-advance bar, tip "every Bug is slower than you"); then 3 CLASSIFIED cards (districts 03/04/05 boss).
  5. Select District: 5 cards (01 Neon District AVAILABLE with picture, 02 Skyline Zone LOCKED greyed, 03-05 SIGNAL LOST static), arrows browse (tick), ENTER on a locked card = shake + deny buzz, ENTER on 01 = impact + camera swoop into play. Shows "0 / 5 generators online". `DistrictState()` already supports later levels (restored / current).
- Card pictures: `Assets/Resources/IntroCards/district1.png`, `district2.png` (rendered with a temp camera, no HUD). Level 2 picture is the old look; re-render when Level 2 gets the realistic pass.
- Sound: synthesised at start (drone loop, whoosh, impact, riser, thump, glitch, tick, deny) - the first sound in the game.
- Intro UI is scaled from 1080p without the HUD clamp so it fits any window.
- Tests: compiles, no errors; screenshots of every phase (`intro_new_*.png` in Assets/Screenshots); hand-off checked: lab + showroom removed, fog on, camera follow on, game playing.
- Ideas next: Level 2 realistic pass + district card intro for Level 2 (reuse the card screen with 01 RESTORED), gameplay sounds (pickups, cores, eat Bug), music.

## Level 2 Skyline Zone - realistic look + cinematic level intro (21 Nov)
- Level 2 scene saved with `realisticLook = true` (untick to get the old sunset look back; backup of the city script before this: `RealisticCity_before_sky.bak` in the session outputs only).
- `RealisticCity` Skyline theme (`Sky` = CityVisuals.CurrentTheme == SkylineZone):
  - same block buildings, but walls start 9 units below the bridges (`BaseY`), bigger gaps between towers (0.14), taller skyline (4-8), no neon signs;
  - daylight PBR textures made in code: 3 glass curtain walls reflecting the sky, 2 light stone/concrete offices, warm sandstone, light roof gravel; roof clutter as in Level 1;
  - `BuildSkyBridges`: asphalt bridge decks (0.28 thick, no wet patches), concrete parapets + metal rail on every edge, white edge lines, dashed lane dividers between the two lanes, pillars every 4 cells down into the clouds, unlit lamp posts; cloud sea + silver hover cars still from CityVisuals.BuildGround;
  - `ApplySkyAtmosphere`: low warm sun (26/-58, 1.9, soft shadows), procedural sky with sun disk, warm haze fog, filmic grade, light grain. SSAO on (shared with Level 1).
- Level 2+ start (`IntroSequence.CinematicLevelCard`): ~20 s cinematic with BYTE's Level 2 story lines as captions (aerial approach over the clouds, low dolly on a sky bridge, the offline Generator, the new Sentinel), district name slam (SKYLINE ZONE / DISTRICT 02 / RESTORE THE GENERATOR), then the district cards (01 RESTORED + GENERATOR ONLINE, 02 AVAILABLE, 03-05 signal lost), ENTER swoops into play. ENTER now also skips the current shot in every intro shot.
- Card picture `Resources/IntroCards/district2.png` re-rendered with the new look.
- Tests: compiles, no errors; screenshots `l2_real_intro_a/b/c.png`; the user played Level 2 right away (score 1840, 2 cores, ~25 ms/frame, no errors). NOT checked by Claude yet: the Level 2 district card screen, Autopilot on the new Level 2, the Level 1 -> Level 2 flow.
- Possible polish: the low buildings on the camera side of the bottom street show big brown roofs - could be lowered / given more varied roofs.

## Skyline Zone buildings v2 + city to the horizon (21 Nov, user: "I don't like the buildings; in the intro there is nothing outside the city")
- `RealisticCity.SkyBlock`: no podiums in the sky. Slim towers (glass 65% / white or grey concrete 35%), more setbacks; camera-side blocks and ~30% of inner blocks are "deep" (tops 0.8-4 units BELOW the bridges) so you look down into the city and see the clouds; inner blocks get a slim tower on the camera side + a deep tower behind it. Far border/band towers 4-9 tall.
- Day palette cooler (blue-grey glass, white/grey concrete, no orange sandstone), light clean roofs with 1-4 white roof units, no water tanks/skylights in the sky. Sun less orange (#FFD8B4, 1.75), white balance +2.
- `BuildFarCity` (both levels): towers on a jittered 3-cell grid out to 46 cells beyond the skyline band, merged into one mesh per material, no shadows; night = lit office/glass/brick towers (ground plane extended to band+52), sky = glass/white towers rising out of the clouds. Fog hides the edge. Level 1 blackout in the intro also darkens them (shared materials).
- Intro street dollies raised (camera 0.95-1.0 instead of 0.3) - the orbs were huge white blobs in front of the lens.
- Tests: compiles, no errors; screenshots `l2_v2_outside.png`, `l2_v2_aerial.png`, `l2_v2_menu.png` (Level 2 district cards: 01 RESTORED, 02 AVAILABLE, 1/5 online - checked), `l2_v2_play.png`, `l1_v2_outside.png`. Autopilot Level 2 PASS 66.5 s, 10/10, 2 lives, 3 blasts.

## Performance fix for the user's laptop (24 Nov, user: "the game stutters, is it the network?")
- Not the network: the game has no network code; the "NoSubscription generators.ai.unity.com" console lines are Unity's AI panel.
- User's PC: Intel Core i7-7600U + **Intel HD Graphics 620** (integrated GPU), Game view 1920x1080. Measured in Play (Level 2): ~64 ms/frame (~15 fps); main thread ~10 ms, ~41 ms waiting for the GPU -> GPU-bound.
- Changed in `Assets/Settings/PC_RPAsset.asset` (saved, permanent): Render Scale 1.0 -> **0.7**, main light shadowmap 2048 -> **1024**, shadow cascades 2 -> **1**; SSAO renderer feature on PC_Renderer **turned off**. Result: ~30-35 ms/frame (~30 fps) in the editor.
- Tested only for the running Play session: Film Grain + Chromatic Aberration off (runtime only, reverts on Stop). Small gain; could be turned off in the volume profiles for good.
- To restore the full look on a strong PC: Render Scale 1, SSAO on, shadows 2048 / 2 cascades.
- Next ideas if still not smooth: build the game (faster than the editor), a Quality option in the pause menu (Low/High), close the Scene view while playing.
- Same day, user: "buildings turn blue when I pass them". This is the BuildingFader fade (buildings between camera and Pac-Man go to alpha 0.08). Cause of the blue: the URP Lit "Preserve Specular Lighting" option (on by default) keeps reflections of the night sky at full strength even when the building is almost invisible. Fix in `BuildingFader.TransparentCopy`: `_BlendModePreserveSpecular` 0, environment reflections off, specular highlights off on the faded copies only. Compiles, no errors. NOT fully checked with a close screenshot (skipping the intro via reflection left the camera in the wide intro shot) - user to confirm in play.
- 10:37, user asked to restore the graphics: PC_RPAsset back to Render Scale 1, shadows 2048 / 2 cascades, SSAO on (saved). The BuildingFader blue-reflection fix stays.

## Level 3 Underground Transit - step 1: playable maze (24 Nov)
User brief (24 Nov): Level 3 = huge underground railway/metro labyrinth; tracks crossing the map, platforms, abandoned trains and carriages, concrete tunnels, curved tracks at crossings, maintenance rooms, hidden passages, neon/warning/industrial lights, wet reflective floors; same gameplay (10 cores, orbs, Bugs, power-ups, no timer, exploration, minimap); moving trains as fair hazards; dark cinematic realistic look; keep top-down camera and robotic Pac-Man; preserve existing systems. Agreed plan (6 steps): 1 maze, 2 tunnel look, 3 stations/platforms/parked trains/rooms, 4 moving trains with warnings, 5 Glitch Bug, 6 level intro/BYTE/sounds + L2->L3 flow. Open questions to the user: does a train cost a life or only push back? Is another Claude editing at the same time?
- Layout `Assets/Levels/Level3_UndergroundTransit.txt`, 45x37 (L1/L2 are 33x33), 695 walkable cells, all reachable, ~19 dead ends. Generator script: session only (`/home/claude/l3/gen.py`).
- New layout chars in `LevelBuilder` (all walkable with an orb unless noted): `=` east-west track, `|` north-south track, `_` platform, `T` parked train (WALL), `W` wrap tunnel cell (wrap not implemented yet), `X` Glitch spawn (spawns a Hunter until Glitch exists). New sets for step 2+: `TrackCells`, `TrackVertical`, `PlatformCells`, `ParkedTrainCells`, `WrapCells`. Note: `+` stays Shield and `>` Speed Burst (crossings use `=`).
- Map content: 2 east-west train lines (rows 10, 26, full width, ending in the border) + 1 north-south line (column 22), crossing twice; platforms beside the lines; 4 parked trains (17 cells) making dead ends; 2 maintenance rooms with one door, each with a core; Generator in a central energy station; Bugs: 1 Hunter, 2 Sentinels, X (Glitch slot); power-ups * x3, >, +, %.
- `LevelTheme.UndergroundTransit` added (CityVisuals enum). Visuals are STILL the Level 1 realistic night city (realisticLook = true) - placeholder until step 2.
- Menu `Nexus > Create Level 3 Scene` (+ `Link Level 2 -> Level 3`): scene `Assets/Scenes/Level3_UndergroundTransit.unity`, Level 2 now continues to Level 3, Build Settings = L1, L2, L3.
- Intro: `CardLinesFor(3)` BYTE lines (old tunnels, part of the original energy grid, trains still run - red lights, glitching Bugs); district card 03 UNDERGROUND TRANSIT / "A railway labyrinth beneath the city." / threats HUNTER · SENTINEL · GLITCH · TRAINS; level card shot 2 = "TRAIN LINES" dolly along row 10. No district3.png card picture yet. Shot 4 still shows the Sentinel (switch to Glitch in step 5).
- Tests: compiles, no errors; level card runs; Autopilot Bugs ON **PASS 95.0 s**, 10/10, 3 lives, 1 blast. Screenshots `l3_step1_card_a/b.png`, `l3_step1_play.png`.
- NEXT: step 2 tunnel look (RealisticCity/CityVisuals underground theme: concrete tunnel walls, open ceiling with beams/pipes that fade, rails + sleepers on TrackCells, curved rails at crossings, wet floor, industrial/neon/warning lights, dark fog, no sky/far city). Keep it light for the user's Intel HD 620.

## Level 3 - step 2: underground tunnel look (24 Nov)
User: trains should NOT play a big role (plan: 1-2 trains now and then, clear warning, only push Pac-Man back, mostly decoration). Nobody else edits the project.
- New file `World/RealisticCity.Underground.cs` (`RealisticCity` is now `partial`); used when theme == UndergroundTransit and realisticLook is on. Hooks (one line each) in RealisticCity: BuildMazeBuildings -> BuildUndergroundWalls, BuildStreets -> BuildUndergroundFloor, BuildSkyline -> BuildUndergroundBand, ApplyAtmosphere -> ApplyUndergroundAtmosphere. Levels 1/2 untouched.
- Walls: greedy blocks (up to 4x4) of tunnel wall, procedural PBR textures: grimy white metro tiles to 0.5, coloured tile band, concrete with water stains above (`MakeTunnelWall`; station variant next to platforms with a teal band); dark concrete tops with grates/rust (`MakeTunnelTop`, tinted darker so corridors read); light concrete coping along every corridor edge (YELLOW next to tracks); pipes, cable trays, fluorescent lamp bars every 3rd cell (+ up to 46 real cool point lights, 3.4 apart), red warning lamps along tracks (+ red point lights 6 apart), station boards (line colour orange top half / teal bottom half), rare neon accents, roof vents. Heights: 1.12-1.34, top border 1.55, bottom border 0.5.
- Parked trains ('T' runs) = metro carriages (brushed steel texture with window band, red stripe, door seams, a few dim lit windows; roof + AC unit, bogies, couplers, cab glass, red tail lamps). In the Walls root, so they fade like buildings.
- Floor: wet concrete slabs (`MakeTunnelFloor`), tracks = ballast + 4 sleepers per cell + 2 steel rails (crossings both ways), tracks continue 5 cells into dark tunnel mouths beyond the border; platforms raised 0.11 with terrazzo tiles + yellow safety edge on the track side; steel ceiling beams across some straight corridors at y 1.06. Band around the maze = solid tunnel blocks (merged), open where tracks/wrap tunnels leave the map.
- Atmosphere: fog #07090D exp2 0.018, trilight ambient (#7A88A8 / #454B58 / #1E2026), cold work light 1.25 WITHOUT shadows, post FX: bloom 0.6, exposure 1.15, contrast 18, teal shadows / warm highlights split toning, vignette 0.38, light grain.
- Performance (user laptop, Intel HD 620, 1920x1080, Render Scale 1): first version ~70 ms/frame; SSAO costs ~20 ms and sun shadows ~17 ms here, so Level 3 has NO sun shadows and LevelBuilder turns SSAO OFF for UndergroundTransit (`SetSSAO(realisticLook && theme != UndergroundTransit)`; Levels 1/2 still switch it on when they load). Now ~35-45 ms/frame in the editor.
- District card name shortened to "UNDERGROUND" (was cut off).
- Tests: compiles, no errors; Autopilot Bugs ON **PASS 77.1 s**, 10/10, 3 lives, 2 blasts. Screenshots `l3_look_card.png`, `l3_look_v2_a/b.png`, `l3_look_v2_train.png`.
- Honest state: reads as a dark tiled tunnel maze, wet floors and rails look good; walls are still fairly boxy/repetitive from close up. Real metro trains/stations would need 3D models (Asset Store) for the concept-art level.
- NEXT (step 3): more variety (pillars on platforms, benches, arches/tunnel portals at the mouths, hazard stripes, steam vents, cables hanging from beams, graffiti/ads), lower/vary wall tops, better parked-train detail, district3.png card picture. Then step 4 (1-2 occasional trains, push back only), step 5 Glitch, step 6 sounds/BYTE + wrap tunnel.

## Level 3 - v3: wide railway map + brighter (24 Nov, user: "too dark, can't tell it's a railway; make the map a rectangle, not square")
- NEW layout 53x27 (wide rectangle, ~2:1; generator script session only `/home/claude/l3/gen2.py`): 4 east-west metro lines through the whole map (rows 4, 10, 16, 22) + 1 north-south line (column 26) crossing all of them = most corridors are tracks; walkways on rows 1, 7, 13, 19, 25 (broken into pieces); staggered vertical passages between them (5-6 per gap); 6 stations (platform strips beside the lines, one or both sides); 4 abandoned trains ON the tracks (6 cells each) that block a stretch -> go round; 4 short sidings (dead ends); central station hall with the Generator (13,23); wrap cells at both ends of row 13 (wrap itself not implemented yet). 658 walkable cells, all reachable, 24 dead ends. Bugs: Hunter (1,22), Sentinels (7,44) + (19,8), Patroller route '1' (19,33)-(19,50); 'X' Glitch slot (13,40) is now ONLY an orb (a 2nd Hunter made the Autopilot lose all lives); power-ups * x2, >, +, %.
- LevelBuilder: Track/Platform/Wrap sets are now filled in pass 1 (BUG FIX: before, the walls were built before these sets existed, so red track lamps / station boards never appeared); items standing between two platform cells (a Core on a platform) get a platform tile too.
- Look: rails bigger + brighter (slightly emissive steel), brown wood sleepers, light ballast full cell width, yellow-covered third rail on one side of every straight track, blue-white track LEDs on both sides every other cell; wall tops lighter (#9A9CA2); floor texture lighter; ambient (#9AA6C4/#5A606E/#2A2D34), work light 1.6, exposure 1.35, fog 0.012; up to 70 tunnel lights (3 apart, 3.6 range, 3.2 intensity). Intro "TRAIN LINES" dolly now along row 16.
- Tests: compiles, no errors; ~34 ms/frame on the user's laptop; Autopilot Bugs ON **PASS 117.2 s**, 10/10, 2 lives, 2 blasts (harder than L2 - intended). Screenshots `l3_v3_a.png`, `l3_v3_b.png`.
- The user can play Level 3 directly: open `Assets/Scenes/Level3_UndergroundTransit.unity`, Play (ENTER skips intro shots, ESC -> district menu, ENTER starts).

## Level 3 - v4: "Rusty industrial" look (24 Nov, user: "I don't like how it looks like the first level")
User picked the direction "Rusty industrial" (over "Clean modern metro" and "Toxic red emergency").
- Wall tops are no longer roofs: `RockTop` = per-block height field (5 verts/unit, world-space Perlin, flat near the edges) with a procedural rock texture (`MakeRock`: grey-brown strata, thin subtle cracks, mineral stains, damp spots). Roof vents removed. Band blocks get rock tops too.
- Corridor edges: rusty steel angle (yellow next to tracks) + black cable bundles lying on the rock behind it.
- Concrete tunnel ribs over every straight track cell where (x or y) % 3 == 0: lintel at y 1.17 + a leg on each side.
- Palette: sodium orange lamps (#FF9038-#FFB060, 3.8 range, 3.6 intensity) and emissive lamp bars, amber track LEDs, rusty pipes/beams, warm ochre metro tiles with rust-coloured bands and rust streaks on the concrete, warm dusty concrete floor, beige terrazzo platforms, rusty trains (rust patches, warm lit windows), station boards orange/red, neon accents orange/amber. Fog #160E08, ambient #A49484/#62564A/#2C2118, warm work light #FFC890 1.6, exposure 1.1, WB +7, split toning brown shadows / sodium highlights.
- Tests: compiles, no errors; ~41-45 ms/frame (a bit more than v3 because of the rock meshes + more lights); Autopilot Bugs ON **PASS 115.6 s**, 10/10, 3 lives, 1 blast. Screenshots `l3_rust_a.png` (too orange, strong cracks - fixed), `l3_rust_b.png`.
- Possible next polish: rock still a bit "marbled" from above; maybe less orange overall; steam, hanging cables, tunnel portals, district3.png card.

## Stutter fix without changing the game (24 Nov, 16:30, user: "the game lags a lot; 2 days ago for the trailer it was perfect")
- Why the trailer looked perfect: it was recorded with Unity Recorder at a CONSTANT 30 fps (`NexusVideo`), which slows game time to match rendering, so the video is always smooth even when the laptop renders only ~15 fps. The real-time game was already GPU-bound then.
- Cause now: at 10:37 the full graphics were restored (Render Scale 1, shadows 2048 / 2 cascades, SSAO on); the Intel HD 620 renders the 1920x1080 Game view at ~64 ms/frame with that. Charging does not help - the GPU is the limit.
- Fix: new `Core/PerformanceGuard.cs` (RuntimeInitializeOnLoadMethod). Only on a weak GPU (Intel integrated, not Arc, or <1.5 GB VRAM), only while playing: Render Scale 0.75, main light shadows 1024 / 1 cascade, SSAO off. Original URP asset values come back on Stop (Application.quitting) - project settings stay full quality, strong PCs get the full look. `RealisticCity.SetSSAO` now keeps SSAO off while the guard is active (one line). Gameplay, levels, content untouched.
- Tested: compiles, no errors; Level 1 in Play ~30-34 ms/frame (~30 fps, was ~64 ms); after Stop: scale 1, 2048/2, SSAO on, asset not dirty.
- If still not smooth enough: make a Windows build (faster than the editor), or Render Scale 0.65.


## PBT9 testing and debugging (1 Dec)
- Tested in Editor (main@3742600, v0.1.0) following the book chapter 3.6 (5 steps). Evidence filled in PBT9_Evidenca_Praktike_Testim_Debugging_ xlsx; screenshots in Docs/Screenshots/PBT9/.
- Fixed (NOT committed yet, need a teammate retest -> VERIFIED):
  - BUG-01 Generator activated when Pac-Man reversed just before it (instant reverse swaps cell/target). New PlayerMovement.LastReachedCell; Generator uses it.
  - BUG-02 Stuck after the last region (L3): ESC was blocked at LevelComplete. PauseMenu.CanPause allows ESC when there is no next region; HUD text says PRESS ESC FOR THE MENU.
  - BUG-03 Energy Blast before the first move did not slide/unfreeze the Bug (BugAI returned before knockback). New BugAI.SlideKnockback, runs before the HasStarted gate.
  - BUG-04 (regression of BUG-02) REGION RESTORED banner drew over the pause menu. GameHUD skips it while paused.
  - NexusPlayTests now reads lives.invulnerableTime (was fixed 2 s).
- Open: NexusPlayTests waits in editor real time while the game uses game time -> 2 timing checks fail (OBS-06); L3 minimap small; intro orbs as big blobs; pause menu lacks Settings/Main Menu; score resets per region (design decision).
- Regression: Autopilot Bugs ON L1 PASS 49.2 s, L3 PASS 82.4 s; ESC/ENTER flows checked with the real keyboard.
- Files changed: Player/PlayerMovement.cs, World/Generator.cs, Enemies/BugAI.cs, UI/PauseMenu.cs, UI/GameHUD.cs, Editor/NexusPlayTests.cs.

## One-city redesign - step 1: City Map (3 Dec)
Plan agreed with the user (deadline ~3 weeks, working daily): the whole game is ONE city - 4 districts around the central Nexus, joined by glass transit tubes and a city-wide railway. Order of work:
1. City Map (DONE) 2. Level 1 = 3 sections (A 3 / B 5 / C 7 cores, Generator in C), linked by surface railway or tubes (user to pick: train rides vs tubes) 3. Level 2 = 2 extra floors under the elevated road (lowest floor = metro station) 4. Level 3 tunnel signs to the other districts 5. Level 4 Data Core (power gates + Interceptor) and Level 5 The Nexus (Eraser boss, city power-on ending on the map) 6. moving trains in Level 3 if time allows.
Not doing: one continuous world without loading (too heavy for the Intel HD 620).
- Git: restore point tag `pre-city-redesign` (= 3a8241e, the PBT9 fixes); all redesign work on branch `city-redesign` (pushed to GitHub). Push is done from the user's PC with Git GUI (Claude's shell cannot reach github.com).
- New `Core/IntroSequence.CityMap.cs`: map drawn in code into 3 textures (ground, buildings tinted per district state, network). Districts: 0 Neon Outskirts (W, sections A/B/C as ellipses), 1 Skyline District (N), 2 Underground Transit (S, metro hub), 3 Data Core (E), 4 The Nexus (centre ring). Surface rail in the Outskirts, dashed metro tunnels, ring line around the Nexus, freight line Data Core -> hub, cyan glass tubes from every district to the Nexus. Dark flickering = no signal, accent = available, bright = restored. Arrow keys / WASD pick the nearest district in that direction; ENTER zooms the map into the district (MapZoomIn) and the existing swoop takes over.
- `IntroSequence.Cinematic.cs`: Districts() builds the map, uses MapNeighbour, runs MapZoomIn after ENTER; DrawDistricts() now calls DrawCityMap (old DrawCard kept, unused).
- District 01 is called "NEON OUTSKIRTS" on the map (keeps the Neon look in its new Outskirts role) - user may rename.
- Tested: compiles, no errors; Level 1 Play -> map shows, ENTER -> zoom -> swoop -> gameplay. Screenshots `Assets/Screenshots/citymap_v1.png`, `citymap_zoom.png`, `citymap_after.png`.
- NEXT: step 2, Level 1 sections (LevelBuilder: list of layouts, cores per section, transit cell, transition shot, HUD x/N).

## Invisible Bug fix (6 Dec)
- User: "game over but nothing ate me". Found in Play: ChaserBug 0.5 units from Pac-Man with all renderers OFF, not eaten, not frozen.
- Cause: BugAI.Update counted eatenLeft down to <= 0 and then called PlaceAt(spawn); PlaceAt only calls SetVisible(true) when eatenLeft > 0, so a Bug eaten in Devour Mode came back INVISIBLE but still deadly.
- Fix (BugAI.cs, one line): when the timer runs out -> eatenLeft = 0; SetVisible(true); PlaceAt(spawn). Compiles without errors. NOT yet tested in Play (Unity was closed by mistake during the test) - test: eat a Bug with Devour Mode, wait 5 s, it must reappear at its spawn. Not committed yet.
- Also: keys only work when the Game view has focus (click it after pressing Play).

## One-city redesign - step 2: Level 1 = sections A/B/C linked by glass transit tubes (6 Dec)
User decision: the three Level 1 sections sit AROUND the Nexus core (map: A south-west = start, B north-west, C north-east = Generator), linked by a glass tube ring - tubes, not trains.
- Layouts `Assets/Levels/Level1_SectionA/B/C.txt` (generator `Docs/LevelBackups/Level1_SectionGenerator.py`, checks: fully connected, no dead ends, core counts):
  A 23x18, 3 cores, 1 Patroller, tube station in a top-right plaza; B 28x23, 5 cores, Hunter + Patroller, arrival plaza bottom, station top-left; C 33x28, 7 cores, Hunter + 2 Patrollers + 2 Blockers, arrival plaza bottom, Generator in a central plaza. Old single layout `Level1_NeonDistrict.txt` kept (unused while `sections` is set).
- `LevelBuilder.sections` (TextAsset[]; Level 1 scene has A, B, C assigned and saved). Same scene reloaded per section; `Core/LevelSession.cs` (static) keeps section index, score, energy, lives across the reload; a different scene resets to section A.
- `World/TubeStation.cs`: glass shaft + elbow + run sideways above the roofs, torus light rings (one mesh, red = locked, cyan = open), steel pylons. On 'G' in A and B (instead of the Generator): opens when the section's cores are collected, reaching it completes the section. Arrival tube on 'P' in B and C (decorative, open).
- `World/TubeTransit.cs`: ENTER at the station -> Pac-Man rises up the shaft, camera chases him along the tube, fade with "SECTION B / n NEXUS CORES AHEAD", reload. Arrival: in along the tube, down the shaft, camera settles, BYTE line. `TubeTransit.Busy` stops play (GameManager.IsPlaying).
- GameManager: CoresBefore / CoresTotal / CoresShown (HUD shows x/15 with pip gaps 3|5|7), HasNextSection, ENTER -> tube ride, retry after Game Over restarts the same section with entry score/energy and full lives, levelName "Neon District  A/B/C". HUD: "SECTION A CLEAR / NEXT ... / PRESS ENTER TO BOARD THE TRANSIT TUBE". BYTE lines for station/sections; intro BYTE line uses the real core count. City Map marker + zoom follow the current section. Intro only in section A.
- Tested (Autopilot, Bugs ON): A PASS 3/3 (no lives lost) -> ride -> B PASS 5/5 23.9 s -> ride -> C PASS 7/7 32.1 s, 2 blasts -> REGION RESTORED 15/15, score 10,720, carried correctly. Screenshots `sectionA_start.png`, `sectionA_station_v2.png`, `sectionC_arrival.png` (B clear banner), `tube_ride_1/2.png`, `sectionC_arrive.png`, `sectionC_complete.png`.
- NOT tested yet: Game Over + retry inside section B/C; real keyboard play by the user; sounds for the ride (none yet). HUD stays visible during the ride (could hide it).
- NEXT: step 3, Level 2 Skyline: two smaller floors under the elevated road (reuse the section system + an elevator/tube), lowest floor = metro station.

## One-city redesign - step 3: Level 2 Skyline = three floors linked by a glass elevator (6 Dec)
- Same section system as Level 1 (`LevelBuilder.sections` + new `sectionNames`): UPPER ROAD (the existing Level 2 layout, cores cut from 10 to 4: the 3 the Sentinels guard + the farthest; central platform = elevator down), MIDDLE DECK (22x22, 3 cores, Hunter + Sentinel, arrival in the centre under the upper elevator, elevator down in a corner plaza), LOWER DECK (22x22, 3 cores, Hunter + Sentinel, Generator). 10 cores total as before. Layouts `Assets/Levels/Level2_FloorUpper/Middle/Lower.txt`, generator `Docs/LevelBackups/Level2_FloorGenerator.py` (checks: connected, no dead ends, core counts). Old `Level2_SkylineZone.txt` kept.
- `TubeStation.vertical` (Skyline theme): glass elevator shaft from 4.6 above to 9 below the deck, rings every 0.6, steel collar at deck level (no top cap: it showed as a black disc). `TubeTransit.ElevatorDown/ElevatorArrive`: side camera, Pac-Man sinks into the clouds / comes down from above, title = floor name, "ELEVATOR".
- Depth look (`RealisticCity.FloorDepth` = floor index, set by LevelBuilder): far/skyline towers +3 per floor, cloud sea +1.7 per floor (closer), sun -0.3 and fog +0.004 per floor. Materials, colours, buildings unchanged. No bridge pillar inside an elevator shaft.
- HUD/BYTE/level card texts per floor ("UPPER ROAD CLEAR", "PRESS ENTER TO TAKE THE ELEVATOR DOWN", "SKYLINE ZONE · MIDDLE DECK"); level card shot 3 says "GLASS ELEVATOR // TO THE LOWER DECKS"; the title card only plays on the upper road. City Map panel shows the district's total cores.
- Tested (Autopilot, Bugs ON): upper PASS 4/4 52.2 s (1 life lost, 3 blasts) -> elevator -> middle PASS 3/3 19.8 s -> elevator -> lower PASS 3/3 24.3 s -> REGION RESTORED 10/10, score 8,190. Screenshots `l2_map.png`, `l2_upper_elevator.png`, `l2_elevator_ride.png`, `l2_middle_arrive.png`, `l2_lower_start.png`, `l2_elevator_check.png`.
- Not done (cut list): metro station on the lower deck (kept a plain deck); the upper road is not drawn above the lower decks (it would block the top-down camera).
- NEXT: step 4, Level 3 tunnel signs to the other districts; then Level 4 Data Core.

## Level 2 fixes after user feedback (6 Dec, 18:30): bottom-up order + no 2-wide cul-de-sacs
- User: a Bug on the middle deck "doesn't let me go down, weird moving position". Cause: the bottom-right core sat in a 2-wide cul-de-sac; the Sentinel's two patrol posts (4 steps from the core) both fell in the one entrance corridor, so it shuffled over 2 cells and blocked the only way in. The old floor check only caught 1-wide dead ends.
- Fix: `Level2_FloorGenerator.py` now keeps every lane crossing at >= 2 open bridge segments (like the original Level 2 generator), asserts it, and middle/lower floors were regenerated (bottom-right core of the middle deck is now on a loop).
- User idea adopted: Level 2 is played BOTTOM-UP. Scene order LOWER DECK -> MIDDLE DECK -> UPPER ROAD (Generator back on the central platform of the original road, start of the road = elevator arrival). `RealisticCity.FloorDepth = SectionCount - 1 - SectionIndex`. Elevator now goes UP: Pac-Man rises out of the shaft, arrives from below. HUD "PRESS ENTER TO TAKE THE ELEVATOR UP", level card shot 3 "GLASS ELEVATOR // UP TO THE ELEVATED ROAD", BYTE lines updated. The level card's bridge dolly now follows the longest bridge of the floor (`LongestBridge`), so it works on every floor size.
- Note: recompiling while the user had Play running broke that session (domain reload -> NREs, HUD gone). Always check Play mode before a refresh.
- Tested (Autopilot, Bugs ON): lower PASS 3/3 23.7 s -> up -> middle PASS 3/3 17.6 s -> up -> upper PASS 4/4 40.6 s, 5 blasts, 3 lives -> 10/10. Screenshots `l2_card_shot-1.png`, `l2_middle_up_arrive.png`, `l2_elevator_up_ride.png`.
- Idea from the user still open: seeing the Skyline District from Level 1 (tall towers with sky bridges on Level 1's northern horizon).

## Level 3 v5: NEON METRO + new layout without dead ends (6 Dec, user: "not playable, dead ends, I don't like how it looks")
- The user left the look to Claude ("whichever looks best and is best achieved"): Neon metro (over "clean modern metro" and "dark abandoned metro").
- Layout `Assets/Levels/Level3_UndergroundTransit.txt` v5 (generator `Docs/LevelBackups/Level3_MetroGenerator.py`; old rusty layout kept as `Docs/LevelBackups/Level3_UndergroundTransit_v4_rusty.txt`, it had 34 dead ends): 48x23 metro grid, 1-cell corridors every 5 cells; LINE A row 6 + LINE B row 16 ('='), LINE C column 26 ('|'); 7 station platforms ('_') beside the tracks; 3 parked trains ('T') blocking track stretches; 9 closed walkway stretches; central station hall with the Generator (23,13); start (23,21); 10 cores; Hunter (23,1), 2 Sentinels on the far corner cores (corner loops, no pockets), Patroller on row 11. Checks: all reachable, no dead ends, EVERY crossing has >= 2 exits (no 2-wide pockets either). Tracks stop at the border (no tunnel-mouth stubs = no dead ends).
- Look (`RealisticCity.Underground.cs`, 34 edits; old file backed up only in Claude's session): flat dark panel tops instead of rock; glowing edge strip on every wall top along a corridor - metro line colour along tracks (A cyan #19E3FF, B magenta #FF2BD6, C yellow #FFD23A via `TrackLineColor`), white along platforms, dim blue along walkways; dark glossy wall tiles with a glowing line-colour stripe; white station tiles + white terrazzo platforms; glossy dark floor (evenly smooth: the old wet patches made white speckles); cool white lamps and lights; dark steel ribs/beams/pipes; grey ballast/sleepers, cyan track LEDs; silver trains with a glowing cyan stripe and lit windows; more magenta/cyan neon accents; fog #05070C, cool ambient, blue/white split toning, bloom 0.95, saturation +10.
- Level card "TRAIN LINES" dolly now follows the longest clear east-west track stretch (`LongestBridge(..., tracksOnly: true)`).
- Tested: compiles, no errors; Autopilot Bugs ON PASS 64.1 s, 10/10, 3 lives, 2 blasts; ~38 ms/frame on the user's laptop (same as before). Screenshots `l3_neon_v1.png`, `l3_neon_complete.png`, `l3_neon_hall.png`, `l3_neon_trainlines.png`.
- Possible next: moving trains as hazards, City Map metro lines in the same three colours, tunnel signs "-> SKYLINE / NEXUS", Glitch Bug ('X' not used in v5).

## Ring Line + bigger minimap (6 Dec, evening, user idea: "a train track going around the core and the big city")
- `World/RingLine.cs` (new): the city's Ring Line runs around EVERY level, 2 cells outside the maze, in a channel kept free of buildings (`RingLine.OnRing`, used by `RealisticCity.BuildSkyline` and `BuildUndergroundBand`). Deck with steel rails, ties and two glowing orange edge strips (#FF9A3C, same orange as the map's rail); Neon City: elevated 0.8 on pylons; Skyline: at deck level, pylons down into the clouds; Underground: on the floor. A 4-car silver train with orange stripes, lit windows and a headlight circles it (4.5 u/s). Purely visual. Built from `LevelBuilder` after the floor (`RingLine.Build`). Needs skylineBand >= 3 (all scenes have 3).
- Minimap (user: "make it bigger, you can't see where you are going"): diameter 0.22 -> 0.32 of the screen height (160-400 px); the map is now sized by its diagonal so wide maps (Level 3) use the full circle; the Ring Line is drawn around the maze (orange) with the train as a bright moving dot (`RingLine.TrainGrid`).
- City Map: the RING LINE around the whole city (ellipse 735 x 468 map px, surface rail with sleepers, crossing the bay), 3 animated trains on it (head + 3 cars) and 2 on the metro ring around the core. Legend: "RING LINE / SURFACE RAIL".
- Tested: compiles, no errors; screenshots `ring_l3_aerial.png`, `ring_l3_play.png`, `ring_l1_play.png`, `ring_l2_edge.png`, `citymap_ringline2.png`; Level 1 A Autopilot PASS 19.4 s; ~40 ms/frame on the laptop (was ~38).

## Level 3 = THE RING LINE (7 Dec, user: "the third level must be the train track going around the cities, not just visuals")
- User picked "one big ring maze". Level 3 is now the railway that circles the whole city (scene `Level3_UndergroundTransit.unity`, levelName "The Ring Line", theme still UndergroundTransit = neon metro look).
- Layout 56x34 (`Assets/Levels/Level3_UndergroundTransit.txt`, generator `Docs/LevelBackups/Level3_RingGenerator.py`, previous metro grid kept as `Level3_UndergroundTransit_v5_metro.txt`): 3 loops - outer walkway (x1..54, y1..32), MAIN TRACK (x6..48, y5..28; '=' / '|'), inner walkway along the city (x12..43, y9..24) - joined by connectors across the bands (10 closed for a maze), corner links, 9 station platforms beside the track, main station hall in the south with the Generator (28,30), start (28,32). Middle x13..42, y10..23 = 'V' cells = the city (not walkable). 553 walkable, no dead ends, 10 cores, Hunter, 2 Sentinels, Patroller on the west walkway.
- `LevelBuilder`: 'V' -> wall + `ViewCells`. `RealisticCity.RingView.cs` (new): the city inside the ring, a miniature of the City Map - west Neon Outskirts (low lit houses, magenta neon), north Skyline (glass towers + a sky bridge), east Data Core (dark halls, green power strips, chimneys), south the central station canopy (orange), centre the dead Nexus (dark spire, red core light, cyan tube ring + orange metro ring), dark city ground with blue street grid, flat TextMesh labels. All groups are "Building_" children of Walls (BuildingFader fades them). Outside the ring: the underground band + `BuildFarCity` night towers (the rest of the city).
- `World/RingTrain.cs` (new): 2 trains (3 cars, silver with orange stripes, headlight + light, red tail lights) run the main loop at 3.4 cells/s; touching one = `PlayerLives.TrainHit()` (like a Bug hit, Shield absorbs it, HUD "HIT BY A TRAIN"). Minimap shows them (orange dot + white centre); the city cells are purple on the minimap. Decorative RingLine is not built in Level 3 (`RingLine.OnRing`/`Build` skip UndergroundTransit).
- Texts: level card lines for level 3 rewritten (Ring Line story); City Map district 03 = "THE RING LINE", threats include TRAINS.
- Tested: compiles, no errors; Autopilot Bugs ON PASS 71.3 s, 10/10, 3 lives (it was never hit); forced test: Pac-Man walked onto the track in front of a train -> lives 3 -> 2, respawn at the station. Screenshots `ringlevel_aerial.png`, `ringlevel_play.png`.
- Not checked yet: the TextMesh district labels (not visible in the aerial shot - may need a fix), warning lights at crossings, sound for trains.

## PBT 10 - Fantazmat inteligjente: greedy chase by distance (8 Dec)
- Course task PBT10_04 (Pekmen): Bugs choose the allowed move closest to Pac-Man by Euclidean or Manhattan distance; compare both, test, document.
- New module `Assets/Scripts/Enemies/Chase/` (own asmdef `Nexus.ChaseLogic`, pure logic, no scene needed): `DistanceMetrics` (Euclidean uses dx²+dy², Manhattan |dx|+|dy|), `GreedyChase.ChooseMove` (only walkable neighbours, no U-turn unless dead end, ties Up-Left-Down-Right), `GridMap` (# and V = wall), `ChaseSimulator` (step simulation, Stuck = repeated (cell, dir), BFS reference).
- `BugAI`: the **Hunter** detects Pac-Man as before (route <= chaseRange) but now picks each step with `GreedyChase`. `BugAI.HunterRule` default **GreedyEuclidean**; key **M** in play cycles Euclidean -> Manhattan -> ShortestPath (old BFS) with a HUD message "HUNTER AI: ...". Console logs `[PBT10] Hunter (<rule>) back to spawn after N chase steps`. Blocker/Sentinel/Patroller unchanged (BFS).
- Tests `Assets/Tests/EditMode/GreedyChaseTests.cs` (asmdef `Nexus.ChaseLogic.Tests`): **16/16 pass** in Unity (free road, wall between, dead end, same position, ties, no reverse, blocked, Euclid-wins / Manhattan-wins / both-loop maps).
- Menu **Nexus > PBT10 > Compare Distance Metrics** -> `Docs/PBT10_Comparison.csv`. Level 1 A/B/C, 850 starts each: both catch 100%, 0 stuck (no dead ends); optimal route Euclidean 87.2% vs Manhattan 80.9%; Hunter in B: 27 vs 31 steps (BFS 25).
- Play test section B, Pac-Man still at P: Hunter caught him after 27 (Euclidean) / 31 (Manhattan) steps, same as the simulation; BFS also caught. Autopilot Bugs ON section A PASS 3/3, 3 lives.
- Design note = Claude Doc "PBT 10 · Fantazmat inteligjente — Mathematical Design Note" (https://claude.ai/artifact/YKne8eg7KpEtKoBaqsqVSo).
- Test trick: to skip the intro in a remote test, call IntroSequence.Finish via reflection; after a scene reload set `IntroSequence.Active` false via reflection. Section B: `LevelSession.Section = 1` + reload the scene.
- Next: demo video (M switch in section B), manual play to judge if the Euclidean Hunter is a bit too easy compared to BFS.

## Level 3 = AMUSEMENT PARK (9 Dec, user: "make the third level more like a park", reference image of a night fun park; keep Pac-Man and the Bugs as they are; bigger maze)
- New theme `LevelTheme.AmusementPark` (Underground/Ring Line code kept untouched, only switched off for the park). Scene stays `Assets/Scenes/Level3_UndergroundTransit.unity` (so the Level 2 -> 3 link still works); its LevelBuilder now uses layout `Assets/Levels/Level3_AmusementPark.txt`, levelName "Amusement Park", theme AmusementPark. To go back: set layout `Level3_UndergroundTransit.txt` + theme UndergroundTransit + name "The Ring Line".
- Layout 57x39 (old Ring Line 56x34 with a dead middle), 818 walkable cells, generator `Docs/LevelBackups/Level3_ParkGenerator.py`: hedge maze on a lattice every 3 cells, mirrored left/right, 163 of 450 paths closed but every node keeps >= 2 exits -> no dead ends, fully connected. Carousel 'K' (5x5) in the middle with a ring path, Generator on its south side (28,22), two fountains 'F' (5x5) left/right, straight entrance avenue from the gate (start P 28,37) up to the carousel. 10 cores in 5 mirrored pairs. Bugs: Hunter (28,1), 2 Sentinels near the top corners, 1 Blocker (west). No Patroller (lime would vanish on the green hedges; BugAI colours not changed).
- `LevelBuilder`: K/F cells = walls stored in `FeatureCells`; SSAO off in the park.
- `World/RealisticCity.Park.cs` (new): trimmed hedges 0.6 high with stone curbs (thick hedge areas become sunken lawns with flowers), warm stone paving, Victorian lamp posts with warm lights, string lights over the entrance avenue, turning carousel (red/white roof, bulbs, horses), two-tier fountains with lit water, iron fence + FUN PARK gate (south), 8 food stalls, ~600 trees (fairy lights on some), ferris wheel NE (turns, cabins stay upright), roller coaster NW with a running 4-car train, swing ride N, lit Nexus city far behind, night atmosphere (moon, purple-blue ambient, bloom 0.7). New components `World/ParkSpinner.cs`, `World/ParkCoaster.cs`. `RingLine` skips the park (it has its own fence).
- Level card texts (IntroSequence case 3) + district name "AMUSEMENT PARK", caption "HEDGE MAZE"; `NexusSceneSetup` Level 3 = park.
- Tested: compiles, no game errors; Autopilot Bugs ON **PASS 100.5 s, 10/10, 3 lives, 4 blasts, score 8480**. ~46 ms/frame in the unfocused editor (old Level 3 ~40). Screenshots `Assets/Screenshots/park_card_1.png`, `park_card_2.png` (whole park), `park_play_start.png`, `park_play_mid.png`, `park_gate_v2.png`.
- NOT done: City Map still draws the metro district for 03 (only the name changed); hedges are procedural (real assets would look richer); no park music/sounds; the user has not played it with the keyboard yet.

## Level 3 park v2: abandoned, children's games, flickering lights, carousel ending, a little snow (10 Dec, user feedback; Level 3 only)
- Layout: the carousel block is now walkable inside (3x3 floor + 4 doors) with the Generator in the centre (28,19); the east fountain became a children's playground ('Y'). Still no dead ends (generator asserts), 831 walkable.
- `World/ParkPower.cs` (new): emergency power before the Generator - lamps/bulbs registered as Steady (dim), Flicker or Dying; rides stand still (`ParkSpinner.needsPower`, `ParkCoaster` parked at its station). Glass tube rings red -> cyan when all cores are collected (+ HUD "THE CAROUSEL TUBE IS OPEN"). Level complete: power returns in a wave from the carousel, lights steady, rides start, Pac-Man rides up the tube (to y 13). Carousel roof fades while Pac-Man is under it (opaque otherwise).
- `RealisticCity.Park.cs` v2: overgrown hedges with dead brown patches; grimy paving with leaves, litter, cracks and weeds; lamps steady / flickering / dead and leaning; rusty fence with missing posts and a fallen rail; gate with a crooked flickering FUN PARK sign and a CLOSED board; boarded-up stalls with torn awnings and deflated balloons; torn carousel roof with a hole for the glass tube (tube rises 14 high, then runs north towards the Nexus); frozen broken fountain; playgrounds by the gate (swings with a broken one, slides, seesaw, roundabout, sandbox, spring riders) and inside the maze; teacups ride; kiddie bumper cars (one flipped); ferris wheel with missing cabins (one fallen); swing ride hanging still; teddy bears; pines and bare trees; colder, desaturated grading with film grain.
- Snow: lying only (user: no falling snow), sparse soft patches on hedges, trees, roofs, rides, patchy snowy ground outside; paths kept clear. Switch: `LevelBuilder.parkSnow` (Inspector).
- BYTE level-card lines rewritten for the abandoned park and the carousel ending.
- Tested: compiles; Autopilot Bugs ON PASS 88.1 s, 10/10, 2 lives, 4 blasts; finale checked by screenshot (cyan tube, Pac-Man inside it, park lit, REGION RESTORED). Screenshots `park2_card.png`, `park2_overview.png`, `park2_start.png`, `park2_finale.png`. Last small tweak (smaller snow on stalls/hedges) compiled but not re-screenshotted.
- Not done: no sounds for the flicker / power-on; the user has not played it with the keyboard yet.
- 10 Dec, 17:15: user did not like the snow patches -> snow switched OFF (`LevelBuilder.parkSnow` = false in the Level 3 scene and as the default). All snow code is still there; tick Park Snow in the Inspector to bring it back. Checked by screenshot `park3_nosnow.png`.
- 10 Dec, 17:30 (user: more light, the first version's greener grass looked better, chipped paint on games/toys, squeaking swings):
  - Greener and brighter again: first-version grass and hedge colours (no browning patches, fewer dead clumps), lighter paving with less grime, brighter ambient/moon, exposure 0.8, saturation +6 (was -12), less film grain; lamps brighter (range 3.1, intensity 1.9) and steady lamps at ~90% instead of ~75%.
  - Chipped paint (`MakeChipped`): toys, ride cars, cups, cabins, horses, swing-ride seats and coaster rails have faded paint with flaked patches showing rust or grey primer.
  - `World/ParkSwing.cs` (new): the swings by the gate sway in the wind (gusts) and squeak at the end of each swing; the squeak is synthesised in code, 3D sound from the swing set (heard near the playgrounds, max distance 19). The broken swing sways less and squeaks quieter.
  - City Map district 03 text: AMUSEMENT PARK, "abandoned since the blackout", threats HUNTER · SENTINEL · BLOCKER, connection CAROUSEL TUBE · TO THE NEXUS.
  - Screenshots `park4_card.png` (map), `park4_start.png`, `park4_playground.png`. The squeak was not heard by Claude (no audio here): the user should listen for it.
  - Autopilot Bugs ON after these changes: PASS 99.6 s, 10/10, 2 lives, 4 blasts.

## Level 4 = DATA CORE, the final level + the ending (9 Dec, evening; user: "we are doing only four levels"; reference image of the Data Core: catwalks over a glowing pit, server racks, red laser gates, blue ring portals, the reactor in the middle)
Decision: the game has **4 levels**. Level 4 Data Core is the last one; its reactor restores the light of the whole city, then the outro plays.
- Layout `Assets/Levels/Level4_DataCore.txt` 45x41 (generator `Docs/LevelBackups/Level4_DataCoreGenerator.py`, checks: connected, no dead ends with the gates open, 10 cores). New chars: `~` open pit (wall), `R` reactor (5x5 wall feature), `a b c d` laser gates of server rooms 1-4 (walls until opened).
  Hub = steel catwalks over the pit around the reactor (ring catwalk, Generator on its south side 22,23), start at the bottom (22,39). Four server rooms in the corners (15x13, loop mazes of server racks): room 1 SW 2 cores, room 2 NW 2 cores (Sentinel), room 3 NE 3 cores (Sentinel + Blocker), room 4 SE 3 cores (2 Sentinels). Hunter + Patroller in the hub. Fruits: Devour in rooms 2 and 4, Shield in room 3, Speed + Magnet in the hub.
- `LevelBuilder`: parses `~`, `R`, `a-d`; `FindRooms` (hub = reachable from the start with the gates closed; a room = what a gate leads to); `RoomOf`, `RoomGates`, `PitCells`, `OpenRoom(r)` (gate cells become walkable for Pac-Man, Bugs and the minimap), `IsClosedGate`, `WallsVersion`. Data Core Generator = a control pedestal. Adds `DataCorePower`.
- `World/DataCorePower.cs` (new): room 1 opens when play starts; when all cores of a room are collected the next gate opens (HUD "SECTOR 01 RESTORED - SECTOR 02 GATE OPEN", BYTE line, core counter per sector). Locked rooms: red emergency light (pulsing), red LEDs, red stripe, red gate ring + laser bars. Open: lasers flicker off, ring turns blue, cool light, racks blink green/cyan, sign "SECTOR 0X // ONLINE / ACCESS GRANTED". Reactor: dim red -> cyan pulse when all 10 cores are in ("ALL SECTORS ONLINE - START THE REACTOR"). Final Generator -> `DataCoreOutro.Begin()`.
- `World/RealisticCity.DataCore.cs` (new): steel grating catwalks with orange edge lights and yellow railings, glowing heat pit (cracks, pools) 5.5 below, pipes, girders, machinery and steam in the pit; bulkheads dropping into the pit with a stripe; diamond-plate room floors; server racks with LED texture; laser gate = steel ring portal + red bars + field + "SECTOR 0X // DATA CORE / SYSTEM LOCKDOWN" hologram; reactor (platform, glass sphere, glowing core, 3 cage rings, energy beam); hall ledge with racks, tanks, fans, hall walls with SECTOR signs; orange/teal grading. Also `BuildOutroCity` (the city for the ending).
- `Core/DataCoreOutro.cs` (new): 1 reactor starts (rings spin up, flash, beam to the sky) -> 2 camera follows the beam up -> 3 Nexus City at night, the light spreads out ring by ring from the Nexus spire ("NEXUS CITY // RESTORED") -> 4 BYTE thanks Pac-Man (4 lines) -> 5 INCOMING TRANSMISSION from the Galactic Grid (a thousand worlds went dark, next mission: restore the galaxy), BYTE: "I'm coming with you" -> 6 space: spiral galaxy with dark red worlds, "NEXUS CITY RESTORED", "NEXT MISSION: RESTORE THE GALAXY", "TO BE CONTINUED...", credits (team names, final score), ENTER = play again from Level 1 with the intro, ESC = quit. ENTER moves dialogue on, ESC skips to the end. HUD/minimap/pause/BYTE box hidden while `DataCoreOutro.Active`.
- Level card for Level 4 (IntroSequence case 4): catwalk dolly, reactor orbit "NEXUS REACTOR // OFFLINE", the locked gate of sector 02 "SECTOR GATES · LOCKDOWN". City Map district 03 texts updated.
- Editor: menu **Nexus > Create Level 4 Scene (Data Core, final)** creates `Assets/Scenes/Level4_DataCore.unity` (realistic look), links Level 3 -> Level 4 and adds it to the Build Settings.
- Minimap: closed gates red, pit dark ember; redraws when a gate opens.
- Tested 11 Dec in Unity: compiles (one fix: a method named `Space` clashed with UnityEngine.Space -> `SpaceEnding`). Scene `Assets/Scenes/Level4_DataCore.unity` created; Level 3 -> Level 4 linked; Build Settings = 4 levels. Gates open in order (script test). **Autopilot Bugs ON: PASS 84.7 s, 10/10, 2 lives, 5 blasts.** Whole outro played through with no errors (reactor, city, BYTE, transmission with a violet galaxy hologram, space + credits). Screenshots `Assets/Screenshots/dc_*.png`.
- Polish after the first look: pit glow calmer (emission 2.2 -> 0.9, thinner cracks), fewer/thinner support columns, open rooms brighter (lights 3.2, range 9), hall signs switch to "ALL SYSTEMS ONLINE" when the reactor starts, BYTE shot reframed, city windows brighter, dark band behind the credits.
- `Autopilot` now waits at a locked laser gate instead of failing.
- NOT tested by Claude: playing with the real keyboard, ENTER/ESC in the outro, "play again" back to Level 1, the final tweak to the transmission camera (compiled, not re-screenshotted). Credits list Vjola Gallapeni, Vlosa Stagova, Enita Halimi (`DataCoreOutro.Credits`) - change if needed.
- Not committed to git yet.

## Level 4 Data Core v2: reactor hall + 4 big sector maps (11 Dec, user: "unplayable, rooms all dark, you don't know where you are going; each room should be a way bigger map with its own 3 lives; inside a room you can't see the other rooms or corridors, the minimap shows only that room; the picture was way more realistic")
- Structure: `Assets/Levels/Level4_Hub.txt` (37x29 reactor hall: catwalks over the pit, machine platforms with racks, reactor, 4 ring portals a-d at the catwalk ends, start at the bottom, 1 Patroller) + `Level4_Room1..4.txt` (each its own map ~40x30: 1 SERVER HALL 43x30 2 cores, 2 COOLING PLANT 39x31 2 cores, 3 POWER GRID 43x30 3 cores + lava pits, 4 CORE VAULT 42x33 3 cores). Generator `Docs/LevelBackups/Level4_DataCoreRoomsGenerator.py` (no dead ends except the portal cells). The old single map `Level4_DataCore.txt` is unused.
- Same scene reloaded with another layout (`LevelBuilder.dataCoreRooms`, `Core/DataCoreSession.cs`: Room -1 = hall, Done[], score/energy carried, ArriveFrom). Every map = fresh 3 lives; Game Over restarts only that map (with the score from when it was entered). The level card plays only on the first hall visit.
- Flow (`DataCorePower` v2): hall portal of the next sector opens (red lasers -> blue swirl); walking in = portal ride (Pac-Man pulled in, blue flash "SECTOR 01 // SERVER HALL / 2 NEXUS CORES · 3 LIVES") -> the room map; Pac-Man arrives at the room's portal ('G', right behind the start). All room cores -> the portal turns blue ("RETURN TO THE REACTOR HALL") -> back to the hall at that portal, now green "RESTORED", next portal opens. All 4 done -> reactor cyan -> Generator -> outro (unchanged).
- Room look (bright and readable): light epoxy floor, glowing accent line along every corridor edge, ceiling lights every ~5 cells, a key light with soft shadows, own palette per sector (cyan / ice blue / amber / violet). Walls per sector: server racks with bright LEDs; steel coolant tanks (one per block) + chillers; transformers with fins + sunk glowing lava pits with railings; crystal pillars on black bases. Room surroundings: cabinets + tall walls (camera-side row low).
- Minimap: hall portals red (locked) / green (done); rooms show only the room.
- Tested in Unity with the Autopilot, Bugs ON: room 1 2/2 26 s, room 2 PASS, room 3 3/3 27 s, room 4 3/3 44 s - never lost a life; every room returned to the hall at the right portal; HUD x/10 carries over. Screenshots `Assets/Screenshots/dc2_*.png`.
- Fixes during the test: 'G' must be known before the walls are built (LevelBuilder pass 1), outer floor covered the lava pits (now 4 strips), tanks too big/white, vault crystals too bright, portal label over Pac-Man, thick yellow edge band in the hall.
- Not tested by Claude: real keyboard play of the whole flow in one go, Game Over + retry inside a room, the last lava colour tweak.
- Realism: everything is still procedural (code-made shapes and textures). Getting close to the reference image needs real 3D assets (e.g. a sci-fi industrial / server room pack from the Asset Store) - decision for the user.

## Session 15 Dec (status check)
- Unity compiles with no errors; Level 1 Play smoke test 25 s: no errors. Build Settings = 4 levels.
- VS Code work (12-13 Dec, not in this file before): `Editor/WebGLBuilder.cs` (menu Nexus > Build WebGL, Gzip + decompression fallback for GitHub Pages) + WebGL/URP settings; user says the WebGL build did not work. Committed as 6d71bb7 on `city-redesign` (only the 8 real changes; ~25 other files differ only by CRLF line endings and were left out). `.gitignore` now ignores `Assets/_Recovery/`, `Assets/Resources/PerformanceTestRun*`, `Claude outputs/`.
- Push must be done by the user from their own terminal: `git push origin city-redesign` (Claude's environment can't push).
- Explained Level 4 to the user with screenshots (hall, portal ride, 4 sectors, return, outro). Sector 02 COOLING PLANT reads poorly: the big domed tanks hide the corridors - candidate for a visual fix.
- NEXT: analyse the course book chapter by chapter vs the code + list the game's managers (waiting for the book file); WebGL build debugging; manual keyboard test of Level 4 flow.

## Level 4 = BIO-LAB (15 Dec, user: "I don't like the rooms at all, too many different colours; make all rooms one concept - a bio-lab whose leak is poisoning the generators, that is the big reveal; no lava under the reactor, cables and supports like the reference; green hue and weeds growing out instead of red")
- New `World/RealisticCity.BioLab.cs`: moss/hedge texture with glowing spore dots, toxic ooze texture (the leak), bio-vats (glass, glowing liquid, plant inside; broken ones in Containment), weeds, hanging vines, rusty tank rows, lab consoles, `BioWallCell` (steel plinth + overgrown moss wall + leaf clumps + hazard stripe). `Smooth01` helper.
- BUG FOUND: `Mathf.SmoothStep(a, b, t)` is NOT a GLSL smoothstep (it returns a value between a and b). The old lava texture used it, so the whole pit glowed orange. Fixed for the Bio-Lab textures. Still used the wrong way in `RealisticCity.Park.cs` (lines ~206, ~231) and the Data Core bulkhead grime - left alone because the user approved those looks.
- Reactor hall: lava -> dark pit with small glowing toxic puddles; support pylons every 3 cells with diagonal braces + hazard collars; 26 sagging power cables; vines hanging from catwalks and platforms; weeds; bio-vats on some machine platforms; reactor sick green while offline (cyan when started), vines + 3 big leaking pipes into the pit; green toxic mist; warm work lamps (up to 18) against the green; hall signs "BIO-LAB // DATA CORE / CONTAINMENT BREACH"; dark green fog/ambient; minimap pit colour dark green.
- Sector rooms (one look for all four, `DcThemes` now only small light differences): 01 GREENHOUSE (plants, some vats), 02 BIO-VAT LAB (mostly vats), 03 FILTER STATION (rusty tanks + sludge pools instead of lava), 04 CONTAINMENT (vats, some broken and leaking). Warm grey metal floor, toxic-green guide lines (dimmer), greenhouse glass wall with vines around the room, vats/tanks/consoles behind the walls. `RenderSettings.reflectionIntensity = 0` in rooms (the default sky reflected blue in the floor).
- Story texts: room names in `LevelBuilder.dataCoreRoomNames` (scene + default), BYTE room lines, `DataCorePower.LeakLine` after each sector (plants grew from sludge -> vats cracked -> sludge flows to the reactor), final reveal before the reactor ("a cracked containment vat leaked into the reactor's coolant lines - THAT is why the whole city went dark"), HUD "LEAK SEALED - START THE REACTOR", level card lines, City Map text, cinematic caption "NEXUS REACTOR // POISONED".
- Tested: compiles, no game errors. Autopilot Bugs ON: hall -> 01 2/2 -> 02 2/2 -> 03 needed 3 tries (2x Game Over, retry works: fresh 3 lives, entry score) -> 04 3/3 -> reactor -> outro: PASS, score 12,830. Screenshots in `Claude outputs/` (g_*, v_room*).
- Possible next: floor still slightly lavender in some light; sector 03 is noticeably harder than the others (Autopilot lost 2 games there) - consider fewer guards; real 3D assets would look closer to the reference.
- 16 Dec (user: "the hall is too dark, use the shade of green of the reference, add weeds or leaks on the floors, the floors take too much attention"):
  - Hall brighter and moss-green (not neon): lighter fog/ambient, key light 1.55, exposure 1.05, saturation -4, split toning #1A3A2C / #D6EBA0, softer edge lights #A6E070, 15 pit lights; pit grime mossy instead of black; catwalk grating lower contrast.
  - The green "triangles" in the pit were the pit texture's big noise puddles: puddles now smaller in the texture + 34 round leak puddles (`bioPuddle` discs) on the pit floor. Steam particles off (`DcSteam` commented out).
  - Floors: `BioFloorDecor` = moss creeping from the walls onto the floor with weeds + small glowing leak puddles, on the hall catwalks and in every room corridor. Room floors darker (#4A-#4E grey-green), matte, faint seams, guide lines dimmer/thinner; rooms got the same moss split toning, exposure lower.
  - Checked by screenshots (`Claude outputs/y_*`), no game errors. Not re-run with the Autopilot (only visuals changed, grid untouched).
- 15 Dec, 19:15 BUG (user: "I can't go down into the portal"): the smart-turn rule in `PlayerMovement.ShouldTakeTurn` skips a pressed turn into a 1-cell nook while the corridor goes on - and every Data Core room portal ('G' under the bottom corridor) is such a nook, so with the keyboard you could never enter it (the Autopilot uses no-expiry exact control, so tests passed). Fix: `IsGoalCell` (Generator cell or a hall portal gate) is always entered. Tested by calling PickNextTarget on the cell above the portal moving left and right with Down queued: enters the portal both ways. Lesson: Autopilot PASS does not prove keyboard play - test turns into goals with keyboard-style input.

## 3-day plan, Day 1 (16 Dec evening)
- Plan doc: "PC Man – Nexus: 3-day plan" (Claude Doc https://claude.ai/artifact/Y1RarCnpgqLmsqdBAxKCcK). Keeps all 4 levels; Level 4 = the brief's final underground level.
- Restore point: tag `before-3day-plan` (commit c3cdc6d). To go back: `git checkout before-3day-plan`.
- Frame pacing: `PerformanceGuard.Init` sets vSync 1 + targetFrameRate 60 (not in WebGL, the browser paces it). Compiles; not yet profiled per level.
- Rename: the game is **PC Man – Nexus**, the hero is **PC Man** (team decision). All on-screen text, BYTE lines, credits, comments/tooltips, README/GDD/CLAUDE.md/Plan, Player Settings (product "PC Man - Nexus", company "Team Nexus"). Class, file, folder and GameObject names unchanged (PacManModel, "PacMan" object, Pac-Man3D folder). .docx/.pdf/.pptx/trailer still say Pac-Man.
- Decision: the WebGL build waits until the game is finished (Day 3). Risk: the 13 Dec build was incomplete (only the .data file).
- Seen in a screenshot: the intro "KNOW YOUR ENEMY - HUNTER" page looked washed out (almost all light cyan) - maybe mid-fade, check by playing. That page already covers part of plan item 3.1.
- Next (Day 2): lives per map + core counter, turn buffer check, layout pass (cores >= 5, Sentinel range, Bug curve, power-ups), BYTE notifications, minimap, audio + BYTE voice, FPS profiling.
- Lives (team decision 16 Dec): every map starts full - Level 1 and 2 = 3 per section/floor, Amusement Park = 2, Data Core = 1 in the hall and in each room. `GameManager.startLives` per scene (also set by `NexusSceneSetup`); sections no longer carry lives over (score and energy still carry). Tested: L3 starts with 2; L1 section B entered with 1 carried life starts with 3 and keeps the score. Note for balancing: 1 life per Data Core room is harsh - room 3 cost the Autopilot 2 Game Overs - so the Day 2 layout pass should ease the rooms.
- Core counter (2.6): big number = this map (section/floor/sector), label "NEXUS CORES · SECTION B", small "LEVEL TOTAL x / y" line on split levels (`GameManager.MapCoresCollected`, `GameHUD.AreaName`). Checked by screenshot (`Claude outputs/hud_core_counter_sectionB.png`). HUD text is small - part of the readability task.
- Turn buffer (2.3): 2.5 s -> 1.5 s (`PlayerMovement.turnBufferSeconds`, same in every level).
- Sentinel (2.9): patrol loop of up to 4 waypoints within 14 route steps of its core (was 2 cells 4 steps out); each Sentinel claims a different core; guard zone = patrol + 2. In the park the corner cores sit in small pockets, so 7 and 10 steps gave only 2 close waypoints; 14 gives 4 spread over ~7x7. Autopilot Bugs ON park: PASS 10/10, 0 lives lost.
- Cores (2.8): at least 5 per map, placed by `Claude outputs/add_cores.py` (reachable street cells, farthest from other cores/P/G, >= 4 from Bugs). Totals now L1 17, L2 15, L3 10, L4 20. Story lines fixed (no more "10 cores" for L1/L2/L4, "ONE life in each" sector, "Four regions"); City Map header now x / 4 Generators, 25% each.
- Autopilot Bugs ON Level 4 with 1 life per sector + 5 cores per sector: PASS, all 4 sectors without a Game Over, 20/20, outro started (~300 s). The Autopilot dodges better than a person - judge the 1-life rooms by real play.
- Difficulty curve (2.10), via `Claude outputs/balance.py`: Bugs per map L1 A 1 / B 2 / C 3 (C was 5: removed a Blocker and patroller pair 2), L2 floors 3 / 4 / 5 (+Blocker lower; +Blocker +Sentinel middle), park 6 (was 4: +Blocker +Sentinel; a second Hunter was tried and removed - the Autopilot needed a Game Over with 2 lives), Data Core hall 1, rooms 3 / 4 / 5 / 5 (+Sentinel room 1, +Blocker room 2). `BugAI.Init`: speed x1.04 in Level 2, x1.08 in Levels 3-4 (all still slower than PC Man 4.5).
- Power-ups (3.1) are now in the layouts (the automatic 5-per-map placement only runs for a layout without power chars): L1 2-3 per section, L2 3 per floor, park 5 (2 Devour, Shield, Speed, Magnet), hall 1 Magnet, rooms 3 (rooms 3-4 get 2 Shields because of the single life). Devour near Bug clusters, Shield about halfway out, Speed on long straight streets.
- Autopilot Bugs ON after the curve: park (6 Bugs, 2 lives) PASS 10/10 with 0 lives lost; Skyline lower deck 5/5 (1 life lost), middle deck 5/5 (0 lost). Not re-run: L1 sections, L2 upper deck (powers only), Data Core rooms 1-2 (+1 Bug each).

## Day 2 (17 Dec)
- User play-tested the Day 1 changes: all good.
- BYTE / HUD (2.5): BYTE box at the top centre (26 px wrapped text, BYTE icon, slide-in, pulsing cyan frame, queue: a line shown < 1.8 s is not replaced, up to 3 wait). `ByteCompanion.Voice` event fires when a line starts (for the voice player). Centre messages bigger with a pulsing frame; HUD fonts one step larger, grey text brighter. Screenshot `Claude outputs/byte_box_top.png`.
- Minimap (2.11): square panel the map fills (circle only fitted the diagonal) -> streets/icons ~1.5x bigger; icons >= 7 px; legend 13 px; TAB = big map in the middle (M stays the PBT 10 Hunter-rule switch). Screenshots `minimap_square.png`, `minimap_big_tab.png`.
- FPS (2.2): editor numbers per map (unfocused editor, gameplay camera): L1 379 draw calls / 62 lights / 160k tris / 24 ms; L2 442 / 11 / 146k / 33 ms; park 358 / 140 / 523k / 42 ms; Data Core hall 281 / 47 / 302k / 50 ms (render only 8 ms). The editor's own IMGUI panels inflate the OnGUI counter, so editor frame times are not the game's. Lights outside the view are already culled by Unity; scripts toggle lights themselves (flicker, Bugs, Generator), so no light budget. Change: WebGL always uses the PerformanceGuard light settings. Real check = the WebGL build on Day 3 (watch the park: ~600 trees).
- Audio (2.4): `Core/AudioManager.cs` (creates itself, survives scene loads). Clips in `Assets/Resources/Audio` made by `Docs/Audio/make_audio.py` + `make_descent.py` (all synthesised; voice = espeak-ng MBROLA us2 + hologram filter). Music loop per level (0.3, fades in after the intro, ducks to 40% under BYTE, off in cinematics), SFX for orb/core/power/hit/blast/gate/complete/game over/rumble/fall, 17 BYTE voice lines matched to BYTE's text (`VoiceFor`), 20 s cooldown per line, never overlapping (story lines win). Music import: Vorbis 0.45, compressed in memory. Preview mp3 sent to the user.
- Descent (3.3): `ParkPower.Descent`: after the park's power wave, at +2.8 s the power drains (lights die/flicker, rumble, camera shake via `CameraFollow.Shake`, BYTE + voice), +4.0 s dark shaft + green glow opens at the carousel (Generator pedestal hidden), +4.8 s PC Man falls (camera stops following and creeps toward the shaft, Silhouette off so the floor hides him), green-black DESCENDING fade, +8 s Level 4 loads by itself. `ParkPower.Descending` hides REGION RESTORED. Level 4 card line 1 and City Map link text connect to the fall. Checked with slow-motion screenshots (`Claude outputs/descent_*`). City before/after already exists in the outro (dark city, light spreads ring by ring).
- Info hub (3.1): the intro's auto roster is now an interactive hub (tabs GAMEPLAY / BUGS / POWER-UPS / INSPIRATION, START or ENTER, keys 1-4 and arrows, mouse). Screenshots `Claude outputs/hub_*.png`. Sentinel text updated for the wider patrol.
- 3D world map (3.2): `Core/IntroSequence.CityMap3D.cs`. Model built in code at (0,-600,0) on layer 30 with its own camera + 2 lights (render texture 1600x1000, post FX on); main camera and level lights exclude layer 30. Layout: L1 sections A/B/C around the lab (ground, west), Skyline decks at heights 6/11/16 on pillars + glass elevator (north-east), park in the centre, Data Core under the park (reactor + 4 sectors, seen through the cut-away, shaft up to the carousel), Nexus spire (south-east), glass tubes to the park. Districts glow by state; labels/brackets/"PC MAN" projected from the model; arrow keys use projected positions; mouse: click = select, click again = start. ENTER zoom flies into the district; model destroyed after. 2D map kept as fallback. Screenshots `Claude outputs/map3d_3_restored.png`, `map3d_4.png`.
- NEXT (Day 3): WebGL build, full play-through, itch.io upload by the team (Claude cannot sign in), browser tests.

## 18 Dec - final changes before hosting
- BYTE's voice removed (user): AudioManager.VoiceEnabled = false; the 17 voice clips moved out of Resources to Docs/Audio/voice_removed (smaller build). Music and sound effects stay.
- Intro info hub: GAMEPLAY, BUGS and POWER-UPS are now Blur-style flip cards (front: picture + name, back: details, Bug stats and powers, power-up duration). Click or SPACE flips, < > picks a card, 1-4 switch pages. INSPIRATION page unchanged.
