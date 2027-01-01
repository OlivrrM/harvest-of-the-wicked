# Harvest of the Wicked: guide for the coding agent

This is for the AI agent taking over the code of Harvest of the Wicked. It covers:
- what the game is and where it stands;
- the designer's standing rules;
- how the code fits together;
- how to build, run and test it;
- how art arrives from the art agent;
- what is likely to come next.

It was last brought up to date at **Build 179** (1 January 2027). When something here goes out of date, fix it in the same change.

Read this first. Then read:
- `README.md`: the overview the designer reads;
- the newest entries of `CHANGELOG.md`;
- `ART_GUIDE.md`, whenever you touch art.

## Contents

1. [The project at a glance](#1-the-project-at-a-glance)
2. [The designer's rules](#2-the-designers-rules)
3. [Repository map](#3-repository-map)
4. [Language and platform limits](#4-language-and-platform-limits)
5. [How the code fits together](#5-how-the-code-fits-together)
6. [What is switched off, and how it comes back](#6-what-is-switched-off-and-how-it-comes-back)
7. [Art and the art agent](#7-art-and-the-art-agent)
8. [Building, running and testing](#8-building-running-and-testing)
9. [Delivering a change](#9-delivering-a-change)
10. [Gotchas](#10-gotchas)
11. [History so far](#11-history-so-far)
12. [What is likely next](#12-what-is-likely-next)

## 1. The project at a glance

| | |
|---|---|
| Game | Harvest of the Wicked (HotW): a free-to-play, top-down roguelike MMO RPG. It is meant for desktop, the browser (WebGL), Android and Xbox 360, all playing together. |
| Design | `Brief.txt` is the original design. `Brief2.txt` and `Brief3.txt` are the designer's feedback on Builds 0 and 1. Later requests came in conversation, and what came of them is in `CHANGELOG.md`. |
| Client | A Unity 5.4.1f1 project in `HotW-Client/`. That Unity version was chosen because it can still build for Xbox 360, which must keep working. |
| Server | A dedicated, authoritative .NET 8 server in `HotW-Server/src/HotW.Server/`. |
| Shared code | `HotW-Client/Assets/HotW/Shared/` holds the rules, simulation, protocol and data. Unity compiles it, and the server and the bot link it in. |
| Version numbers | Build 179 (`BuildInfo.Build`), protocol 53 (`Protocol.Version`), world generator 15 (`WorldGenerator.Version`). |
| Repository | `github.com/OlivrrM/harvest-of-the-wicked`. It is public, on branch `main`, with no licence file. |
| Who does what | **The designer** owns the project, decides everything and plays every build. **An AI art agent** makes the art in a local workspace that isn't tracked by git. **You** write the code, bring the art into the game and keep up the specs the art agent works to. |

### Where the game stands

The designer is in an **art-first phase**. They are getting the art right for faction 1, The Wicked, and its biome, West Wood, and they bring gameplay back only once it has finished art. So today:

- The whole map is West Wood, with The Wicked's neighbourhood in the middle. The neighbourhood is an American-suburb street of the art agent's houses, fenced front gardens, cars, bins and burn barrels.
- Switched off, but not deleted:
  - the other four biomes and their faction bases;
  - all faction people (guards, riflemen, mystics, vendors and bosses);
  - the Hollow (its blight, lair and creatures);
  - all wild pests.
- Three neutral level 1 Stray Dogs live along The Wicked's street and on a trail. The game uses NPC spawn points so they remain day and night and stay level 1. Their Pests faction allows player damage without a reputation penalty. Only direct attackers enter each dog's aggro list.
- Hillbilly Huts in the woods each get one warning beside the door. About three ruins per map are kept on purpose as future dungeon entrances.
- Water is waded at half speed, with characters drawn half under the water, as in Realm of the Mad God (RotMG).
- The rest of the game still runs and can be tested with admin commands such as `/spawn`:
  - combat, loot, stats and levels;
  - inventory and equipment;
  - buildings and their interiors;
  - faction rotation and realms;
  - day, night and the full moon.

## 2. The designer's rules

These rules came from the designer over 30 builds. Follow them unless the designer says otherwise.

### Process

- **Raise the build number with every delivery.** Every set of changes you hand over raises `BuildInfo.Build` in `HotW-Client/Assets/HotW/Shared/Core/BuildInfo.cs` by exactly one, with a matching `CHANGELOG.md` entry.
  - Raise it once per delivery, not once per compile.
  - The game shows the build at the top left, and the server logs it at start-up. The designer reports problems against it, for example "Build 29: …".
- **Commit and push only when the designer asks.** They say "commit" or "push" in so many words.
  - So far all work has gone straight onto `main`.
  - Pull before you push. The art agent and other machines have pushed before.
  - Never force-push.
- **The repository is public.** Anything pushed can be seen by anyone, so never commit:
  - third-party images (the art workspace's `Inspiration/` folder and its reference screenshots);
  - personal details;
  - absolute paths from this computer.

  The repository's own git config already sets a GitHub noreply address as the author email. Leave it.
- **Leave the art agent's workspace alone.** `HotW_ArtDirection/` is the art agent's. Read it freely, but don't change anything there unless the designer asks.
- **Leave other programs running.** Stop only the processes you started yourself. The designer may have their own server or the Unity editor running.

### Art first

- **No finished art, no feature.** A feature that is waiting for art is switched off through a setting or a constant, never deleted, so it can come back. Don't add or re-enable content that lacks finished art unless the designer asks. §6 lists the switches.
- **Enemies come back one at a time.** When the designer says a creature's art is done, add that creature to `GameplayConfig.Creatures` (see §6). Never switch all enemies back on.
- **Art references are only about looks.** Don't change gameplay, the camera, the field of view or the controls unless asked. In particular, keep:
  - 4 sprite directions, 90° apart;
  - paired base sprites plus the six-pose Wicked clips in `WickedMotion`.
  - the sprites' 50% alpha cut-out (the designer turned down smooth blending);
  - the camera's angles.
- **You support the art; you don't make it.** The designer accepts only art that matches their vision, and the art agent makes it. Your part is the pipelines, the specs and fitting the art into the game.
  - Don't build a sprite baker unless asked.
  - The placeholders the code already generates are fine as they are.

### Decisions already made (don't undo them)

| Topic | What was decided |
|---|---|
| Wading | The player sinks by a quarter of the figure height and other creatures by half the moment they start wading and snaps back the moment they leave, with no easing (Build 30). Easing made them look sunk into the ground after stepping onto land. |
| Bloom | The halos round flames and lit windows are a plain, smooth bloom (`Bloom.shader`). A grainy version and a colour-banded version were both rejected (Builds 19 to 21). |
| Contact shadows | Every prop stands in a tight, dark shadow at its base: clearly there, but not black. They are about a quarter lighter than in the art agent's street preview: ground beside cars about 65% darker, under bins and barrels about 50%, under fences about 25%. Keep new props in that range. Bush shadows were tuned in Builds 24 and 25. |
| Neighbourhood layout | The designer likes Build 20's spacing, positions and number of houses, so leave the layout alone unless asked. Its rules:<ul><li>the number of houses is tied to the number of house models (`HomesPerModel` = 2);</li><li>houses stand 2 tiles apart, in runs of at most 3, and seldom straight across the street from each other;</li><li>each has a small fenced front garden;</li><li>paths are 1 tile wide;</li><li>2 or 3 parked cars.</li></ul> |
| Woods and lakes round the neighbourhood | The thick woods thin out gradually past the neighbourhood's square (Build 27). Lakes and rock outcrops die away before it with natural shores (Build 28). The designer likes how dense the trees are near the houses. |
| Fog and daylight | Fog is black, because the theme is red and black. Each player can adjust it on their own computer with `/fog`. Daylight is neutral, so art looks as it was drawn. A gloomier day look exists in `LightField.cs` but is off. |
| House windows | Windows are dark by day and light up one at a time around dusk (`WINDOW_LIGHTS.md`). |
| Ground and rock | Where two grounds meet, the edge wanders and fades. The rock the game shapes itself is rough but moderate: the designer found RotMG's rocks too exaggerated. |

### How deliveries have gone so far

- After each delivery the designer got a short summary:
  - what changed, described as what they will see;
  - what was checked, and how;
  - anything decided on their behalf.

  They then play the build themselves and send feedback, often with screenshots.
- When a request was unclear, the designer got a recommendation rather than a list of options. Choices that affect gameplay were asked about first.
- When the designer says "like RotMG", match Realm of the Mad God's behaviour as closely as makes sense.
- Ideas in the art agent's notes are suggestions, not requests. Bring them up with the designer before acting on them.

## 3. Repository map

| Path | What it is |
|---|---|
| `Brief.txt`, `Brief2.txt`, `Brief3.txt` | The design (text files with CRLF line endings) |
| `README.md` | Overview, controls, commands, how the design was carried out, current status. The designer reads it. |
| `CHANGELOG.md` | Every build, newest first (CRLF line endings) |
| `ART_GUIDE.md` | The full art spec the art agent works to. You keep it up to date. |
| `WINDOW_LIGHTS.md` | For the art agent: how lit windows and their masks work |
| `CODING_GUIDE.md` | This guide |
| `HotW-Client/Assets/HotW/Shared/` | Code shared by client and server: `Core` (BuildInfo, maths types), `Data` (Balance, items, entity types, factions, stats, inventory, day and night), `Net` (protocol, messages, packets), `Sim` (player, projectile and melee simulation, collision) and `World` (tile map, ground and block definitions, structures, enclosure) |
| `HotW-Client/Assets/HotW/Client/` | The client: `GameClient.cs`, `Core/ClientSettings.cs`, `Net/`, `World/`, `Render/`, `UI/` and `AutoPilot.cs` |
| `HotW-Client/Assets/HotW/Editor/` | Unity menu items: builds, project setup, art importers and template exporters |
| `HotW-Client/Assets/HotW/Art/` | The art itself: `Sheets/` (sprite sheets) and `World/` (models, textures and masks, in subfolders such as `WestWood/House` and `WestWood/Street`). `Templates/` and `WorldTemplates/` hold exported templates. |
| `HotW-Client/Assets/HotW/Resources/HotW/` | What the game loads at runtime: `SpriteSets/` and `WorldArt/Models`, `Ground` and `Surfaces` (all baked by the importers, and committed), `Shaders/`, and `Effects/` (flame sheets, the water animation and their placement data) |
| `HotW-Client/Assets/Standard Assets/`, `HotW-Client/Assets/Editor/CrossPlatformInput/` | Unity's sample assets from the project template. Nothing in HotW uses them. |
| `HotW-Client/tools/` | `unity-batch.sh` runs Unity in batch mode. `Open Unity.bat` opens the editor with the crash workaround (§10). |
| `HotW-Server/run-server.bat` | The designer's launcher: builds the server, then runs it from `src/HotW.Server/bin/Debug/net8.0` |
| `HotW-Server/src/HotW.Server/` | The server (§5.3) |
| `HotW-Server/tools/HotW.Bot/` | A headless bot client for load and regression tests |
| `HotW_ArtDirection/` | The art agent's workspace. It is git-ignored, and you only read it. |
| `Start Server.lnk`, `Start Client.lnk` | The designer's shortcuts. They are git-ignored because they hold absolute paths. |

## 4. Language and platform limits

### C# version

The Shared, Client and Editor folders compile with Unity 5.4's Mono compiler: C# 4 on the .NET 3.5 profile. The server compiles Shared too, with modern C#, so Shared code must satisfy both.

Unity's own compiler was tested against each item below. It rejects them all:

- **Language features:**
  - string interpolation (`$"..."`);
  - `?.`;
  - `nameof`;
  - expression-bodied members (`=>`);
  - auto-property initialisers (`{ get; } = x`);
  - pattern matching (`o is string s`);
  - tuple syntax (`(a, b)`);
  - local functions.

  `out var` comes from the same later version of C# (7) as pattern matching, so treat it as unavailable too.
- **.NET 4 and later APIs:**
  - `System.Tuple`;
  - `string.IsNullOrWhiteSpace`;
  - `string.Join` over an `IEnumerable` (pass an array);
  - `Enum.HasFlag`;
  - `Math.Clamp`.

`HashSet<T>` and LINQ do compile, but Shared and Client don't use LINQ, which keeps per-frame code free of allocations. Write in the plain C# 4 style already in those folders. Server-only code (`HotW-Server/`) may use modern C#, and does.

### Xbox 360

The Xbox 360 build must keep working. The designer's machine has Unity's Xbox 360 module and the SDK, and **HotW > Build > Xbox 360** makes an `.xex`. It has never been run on a console. The limits that matter:

- **Shaders:** Shader Model 3.0 at most (`#pragma target 3.0`), so no compute or geometry shaders.
- **Byte order:** the console is big-endian. The protocol writes every multi-byte value one byte at a time (`Shared/Net/Packets.cs`). Never use `BitConverter` on byte arrays, or unsafe pointer casts, in Shared.
- **Mesh size:** a mesh holds at most 65,535 vertices. `GeometryBuffer` splits meshes to stay under it.
- **Draw calls and memory:** all world art shares one texture atlas of at most 4096 × 4096. Each 16 × 16-tile chunk is usually a single mesh; only a chunk crowded with detailed models is split, and its contact shadows are one more mesh.
- **WebGL memory** is fixed at launch. `ProjectSetup.ConfigureWebGLMemory` sets 768 MiB at setup and before each HotW browser build. The browser keeps tiles and discards meshes beyond the existing three-chunk render radius. Test by crossing several chunk boundaries and walking back. A successful login alone missed a 512 MiB heap failure during exploration.

### Other limits

- **Client and server must simulate alike.** The client predicts its own movement with the same `PlayerSim` and `Collision` code the server runs. Any change to movement, speed or hitboxes therefore changes prediction, and needs a protocol bump (§9).
- **The UI uses IMGUI** (`OnGUI`). The Wicked status panel sets the visual style for this faction. Keep other faction themes on the same layout.
- **Unity assets are binary.** The project uses Unity's "Mixed" serialisation, so `.asset`, `.unity`, `.prefab` and similar files are binary, as `.gitattributes` says.
- **Every asset has a `.meta` file.** Commit it alongside the asset.

## 5. How the code fits together

### 5.1 Networking

- The game uses its own length-prefixed binary protocol over TCP (port 7777), plus WebSocket (port 7778) for WebGL. It uses no networking library, because the brief rules them out for the sake of the consoles.
- The pieces of the protocol:
  - message ids: `Shared/Net/Protocol.cs` (`C2S` for client to server, `S2C` for server to client);
  - message classes: `MessagesC2S.cs` and `MessagesS2C.cs`;
  - the id-to-class table: `MessageFactory.cs`;
  - the binary reader and writer: `Packets.cs`.
- The client's `Hello` message carries `Protocol.Version`, and the server refuses any other version. When the protocol changes, the designer has to use a client and server from the same build.
- The server is authoritative and runs at 30 ticks a second (`Protocol.TickRate`).
  - The client sends its input every tick and predicts its own movement and shots. Whenever the server's state arrives, the client replays the inputs the server hasn't processed yet (`Client/World/LocalPlayer.cs`).
  - Other entities are interpolated (`Client/World/ClientWorld.cs`).
  - The local player's shots appear at once and are matched to the server's projectiles by shot number (`Client/Render/ProjectileManager.cs`).
- The world streams in 16 × 16-tile chunks. `Instance.Interest.cs` decides what each player is sent.

### 5.2 Shared simulation and world data

- **`TileMap`:** the grid. Each tile has a ground byte, a block byte and a data byte, and covers [x, x+1) × [z, z+1). Gameplay happens only on the X/Z plane; height is only for looks.
- **`Tiles.cs`:**
  - `GroundType` and `BlockType`, with their definitions: walkable or solid, blocks shots or not, hitbox half-size, HP and light.
  - Water is a walkable ground with `Liquid = true` and `Speed` set from `Balance.WadeSpeedMultiplier` (0.5).
  - `Scenery` holds the bit layout for pieces bigger than one tile, such as cars, fences and wells.
- **`Collision.cs`:** collision is box against tile, one axis at a time. Entities never collide with each other.
- **Wading:** `TileMap.Wading`, `SpeedAt` and `ShoreInset` (0.35). Wading starts 0.35 of a tile into a water tile from the land, where the drawn water starts. `PlayerSim` applies the speed to walking and dashing alike.
- **Simulation:** `PlayerSim` (movement and dash), `ProjectileSim` (ricochets, firearms only) and `MeleeSim` (the sweep of a melee swing).
- **`Structures.cs`:**
  - the kinds of building, their footprints and `BuildingInfo`;
  - `HouseStyle`: the modelled houses, their footprints and model names;
  - placement rules (for example, nothing can be built on water).
- **`Shared/Data/`:**
  - `Balance.cs`: most gameplay numbers;
  - `Items.cs`;
  - `EntityTypes.cs`: every creature and NPC, including the biome pests, `BiomePest(biome, slot)`;
  - `Factions.cs`: 1 The Wicked, 2 Ashborn, 3 Frostbound, 4 Mirefolk, 5 Dunewalkers, 6 pests, 7 the Hollow;
  - `Stats.cs`;
  - `Inventory.cs`: the slot layout;
  - `DayNight.cs`: the shared clock; whether a night has a full moon follows from the seed.

### Plank collision and level feedback

TileMap.TimberMask reads the four neighbours live. A single plank spans the X axis. TimberShape uses one flush box per connected axis, extending to the post edge at end caps. A separate protruding post box would catch players at every joint. Movement, projectiles, ricochets, sight lines, placement and melee use these shapes. Keep the surface widths in sync with the OBJ bounds. Placement checks the newly extended part of adjacent tiles too. Enclosure and navigation still use the grid.

Instance.AddXp pushes hostile mobile NPCs in sight once per XP grant that raises a level. Use a separate query buffer because kills can award XP while iterating a combat query. The existing LevelUp action starts the client pulse, particles and short-lived light. F1 can hide the HUD. The death sequence holds the last world for HudUI.DeathDuration before MenuUI renders the faction rotation and Continue action. Esc can cut the sequence short.

### 5.3 Server (`HotW-Server/src/HotW.Server/`)

- **`Program.cs`:** start-up.
  - Flags: `--config`, `--headless`, `--debug`, `--stop-after <seconds>`, and `--render-map <png> [--seed N]`.
  - It loads `server.json` from the working folder, writing one with default settings on the first run.
  - It starts the network and runs `GameServer` on one game thread. Console input is passed to that thread.
- **`Game/GameServer.cs`:** connections, login and registration (`Data/AccountService.cs`, with PBKDF2 password hashes and login throttling per IP address), the list of realms, passing messages to the right instance, console commands and autosave.
- **`Game/Instance*.cs`:** one instance per realm in `server.json`'s `Instances`. Each holds the tile map, entities, buildings, factions and clock, and ticks everything. Its parts:

  | File | What it handles |
  |---|---|
  | `Instance.cs` | Start-up, the world, the tick, resetting the realm |
  | `.Players` | Players: input, death and the faction rotation |
  | `.Combat` | Fighting |
  | `.Npcs` | Spawning, AI, population, and the `Creatures` list |
  | `.Abilities` | Active gear casts, healing and stuns |
  | `.Dialogs` | Vendors and talking to NPCs |
  | `.Interest` | What each player is sent |
  | `.Admin` | Admin actions |

  When only one faction is left, the realm logs the result, rewards the winners and resets with a new world.
- **Other game files:**
  - `Commands.cs`: chat commands for players and admins, and console commands;
  - `CharacterService.cs`: rosters, the faction rotation and transfers between realms;
  - `Loot.cs`, `Pathfinder.cs`, `SpatialGrid.cs` and `Entities.cs`.
- **Saved data:** JSON files under `data/`.
  - `accounts/<name>.json` holds each account. `instances/instance-<id>.json` holds each realm.
  - Files are written atomically on a background thread, every 60 seconds by default.
  - A realm saves its seed plus only the tiles that differ from the generated world, stamped with `WorldGenerator.Signature`. When the signature changes, those saved tile edits are dropped, and saved character positions from the old world are ignored.
- **`Core/ServerConfig.cs`:** every server setting, including `GameplayConfig` (§6).

### 5.4 World generation (`HotW-Server/src/HotW.Server/World/`)

- **`WorldGenerator.Generate(seed, size, out map, baseWalls, otherBiomes)`** always gives the same world for the same seed.
  - The playable world is 512 tiles square by default.
  - The map is 128 tiles wider than that: the strip at x ≥ 512 holds the interiors of buildings you can enter. Interiors are separate rooms, as in Zelda.
- **Order of work:**
  1. bases;
  2. biomes;
  3. terrain: forest, rock and lakes from value noise (the water's noise is domain-warped, which makes shores meander);
  4. ruins;
  5. the map's border;
  6. faction bases: `WorldGenerator.Village.cs`, or `WorldGenerator.Suburb.cs` for The Wicked;
  7. the Hollow's lair (only when the other biomes are on);
  8. the Hillbilly Huts (wild houses).
- **`Version`** (now 14) keeps a history in its doc comment. Bump it whenever the same seed would give a different world. `Signature(baseWalls, otherBiomes)` combines it with the two options.
- **Main settings:**
  - in `WorldGenerator.cs`:
    - `TilesPerRuin` (80,000, which gives 3 ruins on a 512 map);
    - `BaseDryness`, `ShoreMargin` and `ShoreRise` (lakes and rock dying away towards the neighbourhood);
    - `WetWarp` and `WetWarpScale` (meandering shores);
  - in `WorldGenerator.Suburb.cs`: `HomesPerModel`, `FringeWidth` (how far the woods thin out) and the street layout.
- **`--render-map out.png --seed N`** draws a world to an image (`MapRenderer.cs`).
  - It always uses the default options, whatever `server.json` says.
  - One pixel is one tile, with north at the top, so pixel row r is z = 511 − r.
  - The image is 640 × 512, including the interiors strip.
  - Green dots mark player start points, and white dots spawn points.

### 5.5 Client (`HotW-Client/Assets/HotW/Client/`)

- **`GameClient.cs`:** a single MonoBehaviour that creates itself when a scene loads. It owns the connection, the menu screens, message handling and the IMGUI interface, so the scene itself is almost empty.
- **`Core/ClientSettings.cs`:** settings come from PlayerPrefs, then from the command line (§8.5).
- **`World/`:**
  - `ClientWorld.cs`: the state the server sends (map, entities, buildings, clock);
  - `LocalPlayer.cs`: prediction;
  - `InputMapper.cs`: keyboard, mouse and controller;
  - `WorldView.cs`: everything on screen each frame: chunks, entity views, shadows or ripple rings, effects and floating text.
- **`Render/`:**

  | Files | What they do |
  |---|---|
  | `ChunkRenderer`, `ChunkMeshBuilder`, `ChunkMeshBuilder.Walls` | Build each chunk's meshes: ground textures with blended edges, props, the shapes of walls that have no model (`WallStyle`), soft prop shadows (`PropShadow`) and contact shadows (`ContactShadow`, drawn by `ContactShadow.shader`). |
  | `WorldArt` | Loads the baked models and ground textures and packs them into one atlas. Decides which model draws each block or building (§7.3), animates water, and finds lit windows in masks. |
  | `BuildingRenderer`, `BuildingAttachments` | Building exteriors (models, or a generated roof over walls), charring and flames; moving parts such as the sawmill canopy. |
  | `LightField` | A lighting and visibility texture shared by every shader, one texel per tile in a 96-tile window round the player. Also the day colour grade, lights at night and the timing of window lights. |
  | `Fog` | The black fog |
  | `FireSprites` | Flame sprites on braziers, campfires and burn barrels, placed by `Resources/HotW/Effects/wicked_fire.txt` |
  | `EffectsManager`, `EffectBatch` | Every short-lived effect, drawn in batches: shadows, ripples, swings, particles, aim lines |
  | `ProjectileManager` | Bullets and orb shots |
  | `EntityViews`, `CharacterAnimator` | Billboards, dormant hat rendering, wading and the fallback pose. `WickedMotion` samples the action by elapsed time and travel by distance. `CreatureMotion` in StrayMotion.cs handles the dog, Rat, Maggot and Carrion Crow. Armour dye is paused. |
  | `SpriteLibrary`, `SpriteSet`, `PlaceholderArt` | Finding a sprite set, and generating placeholders |
  | `CameraRig` | Orthographic camera looking down at 45°, rotated with Q and E. Don't change it unless asked. |

- **Shaders** (`Resources/HotW/Shaders/`):
  - `WorldArt`: all textured world geometry;
  - `World`: the fallback without textures;
  - `Sprite`;
  - `Effect`, `EffectAdd`, `EffectFire`;
  - `FlameSprite`, `ContactShadow`, `Bloom`.
- **`UI/`** includes `HudUI`, its partial class in `StatusPanel.cs`, `MenuUI` and the `UI` helpers. Use UI.MenuButton and UI.MenuToggle for interactive menus. The reduced UI tracks the pointer in render target pixels through nested groups and scroll views. Clicks stay in native IMGUI coordinates. Keep the 140-unit viewport reservation in sync with pointer handling. `PanelSkin` owns the theme textures. Supply optional backdrop, trim, portrait frame with inset and expanded inventory textures per faction. The Wicked use ThornFrame and ForestBags. Keep the neutral Bezel and Iron as fallbacks. The trim overlaps the top rail, so leave space for the open chat field. The visible training gauge reads the equipped weapon even when its requirements block use. The resource gauge reads the usable weapon. Other factions use the neutral frame with their name until their portraits exist. Hovering the training gauge shows ProfXp / ProfNext in the bar alongside the current and required stat if the equipped weapon has a requirement. `UI.PixelLabel` draws at the current raster size, so pass in a top-level UI rectangle outside any IMGUI group. The rotating map samples loaded tiles in the current play space and refreshes at roughly 8 Hz. Hidden players should stay off the map.
- The HUD uses 87.5% raster resolution on supported hardware. Esc changes layout scale only. Only repaint uses the smaller render target. Keep point filtering when enlarging that target so type stays sharp and the health and weapon bars retain their palette. Use UI.ScreenScale for input and world projection, UI.Scale for raster pixels. Keep the camera strip cleared before compositing. The CRT keeps its own rendering path.
- For hit reactions, use the local entity's LastHitTime from WorldView.OnDamage. Healing and stat recalculation must leave the portrait alone. Read ClientEntity.GlanceProgress from WickedMotion.Sample for the cuff gesture so the portrait follows the world model. On death, GameClient retains the faction before releasing the world view. Both the HUD and MenuUI.Dead draw the same static skull on the first dead frame. Keep the F1 and CRT paths separate. See the art guide for render commands.
- **`AutoPilot.cs`:** `-hotw-autoplay` wanders and fights, for automated runs.

#### West Wood video console

`Shared/World/Arcade.cs` picks the lowest building ID among West Wood box and T houses and rotates the TV anchor with the room. Both ends use this rule. Houses have no floating name or console marker outside. Keep the console interaction prompt inside. It consumes no generator randomness. `Game/Instance.Arcade.cs` on the server checks the active conversation, distance and inventory before changing `CharacterRecord.ConsoleCartridge`. Keep the slot and inventory in the same save. The inventory initialises the visible cartridge on login and the dialogue reports subsequent changes and permission to play.

`Client/Arcade/VideoConsole.cs` owns the temporary camera move to the CRT, input and screen. Keep the normal camera controls and restore the player's view on exit. An interruption must also release the game's audio and return control to the world.

For a new title, register a single-item stack in `Items.cs` with category `Cartridge`, add an item icon and configure any intended drops in the designer, then add its ID to the switch in `VideoConsole.Dialog`. Implement `ICartridge` using the 320 × 224 `PixelScreen`, `Pad` input and a unique key prefix for local scores. Dispose of title-specific resources on exit. Test insertion, full-bag swap, ejection, interruption and reconnection. Use `/testitem <id>` for a new cartridge.

Cube Fall (73) uses a fully opaque framebuffer and a 160 × 224 play area. Keep held steering on `Pad.Axis` separate from the press events on `Pad.Side`. Run collision and platform motion together at 120 Hz. Only spawn a shelf when its top is visible and below the lowest rotated corner after movement. Queuing hidden shelves can catch the player during an exit. `CubeFallArt.cs` reads top-down masks from `Pixels.bytes`. Rebuild them with the interior art tools. The `hotw.cf.` preferences are local and independent of Jumpy Coupe. Cartridge ownership and the console slot persist on the server. The secret route also uses a temporary ArcadeSession.

The service hatch starts at 4% in displayed zone 121 and gains three percentage points per zone up to 65%. ServiceMaze.Door uses the session seed without consuming the normal level random stream. CubeFallService chooses one deck with clear footing opposite the gap. Draw the shutter in that platform's render pass. It can only admit a grounded cube on that deck. Keep it recessed into the violet wall with the pilot light dim until approached. F3 + 4 pins the practice hatch to the first slab. F3 + 5 skips a practice floor or previews the street. F3 + 7 moves the cube to the current exit room. F3 + 8 opens the final exit room directly from the title screen or during a run. The existing Practice message ends the server replay before the local jump. Do not send replay steps again until the next run. Practice does not save cartridge progress. The provisional outdoor trophy also drops in admin practice for pickup tests.

Tap F3 in the facility to toggle CubeFallMap. The toggle commits on key release and cancels when a practice shortcut fires. Read the live room graph without advancing it. The map never pauses the chase or changes the server run.

Admin F3 + 6 starts a developer run from zone 1. The cartridge adjusts the Invert, Hell and Depth thresholds for that run and keeps the real transitions. Zone 4 is the first 3D zone. Every subsequent zone has a hatch. Practice with starting zone 1 advances the shared seed and expects ordered zone messages. Space after Game Over retries the developer run. Returning to the title restores the usual thresholds. Keep saved trophy goals independent of the active mode.

ServiceMaze simulates five connected floors (5 × 5, 7 × 7, 9 × 9, 11 × 11 and 13 × 13) at 30 Hz on client and server. Each room has at least two exits and the first has three or more. CubeFallDoors projects the frame and angled fire door using the same opening width, threshold, hinge and swing as ServiceMaze. Keep these dimensions in sync. Send up to six movement samples per CartridgeMsg. Keep generation, movement, pursuit and room transitions deterministic. CubeFallRooms caches two 320 × 224 room images for the pan. Retain clear paths along both axes and use depth, sound and age of materials to signal the descent. The hole is the only score cue. Keep the menu and normal 2D area free of background music, including after retries. Music begins at Inverted. Reserve ambience0 for the first floor. The deeper edits are shutters, vacant, undertow and terminal.

CubeFallFixtures projects each ServiceMaze obstacle from the same centre and dimensions used by movement. Use world Z for each projected face in PixelScreen's cached depth buffer. Mask the cube, the hunter and the ripples against that buffer. Keep both centre aisles clear. Leave the walls unnumbered. Distinguish floors by the condition and purpose of their fixtures. Use subdued environmental cues during the secret route, including the hole and record events.

Only the 3D platform carrying the facility door gets three times the normal landing time. Use Grace for both the countdown bar and the transition into ServiceApproach. The extra time to reach the door once committed stays separate.

CartridgeMsg.Entrance packs the zone and the actual side of the shaft door after slab placement. The client and server both start ServiceMaze with that direction. The opposite passage is open and the first pan uses the same movement delay as every room crossing. Keep the angled leaf in CubeFallDoors aligned with ServiceMaze.Blocked. Cube faces and doorway faces share a projection and a per-pixel depth test. PlaceClues uses a flood from the hole to distribute 2, 10, 13, 24 and 40 original clues across the five floors. A final pass uses the same distances to add 6, 10, 24, 40 and 60 scenery clues respectively, skipping every occupied slot and the hole. CubeFallScenery selects a variation using the room style, available fixtures and route. Limit wall details to horizontal routes. Require both fixtures for a pair. Check all four views, especially the south door where only the fallen glass shows. Keep sight, movement, lighting that signals visits and hunter warnings independent of route selection. Prefer junctions. Keep the clue direction one step nearer the hole and consume no simulation randomness. CubeFallRooms.ChooseClue selects one environmental detail per marked room. Floor two has five clocks and two reverse leaks. A second pass reserves three separate rooms where the figure can indicate a left or right door on a shortest route. Keep both windows lit in those rooms. The figure disappears on approach and during pursuit. The thick hour hand indicates a door on the shortest route. The longer minute hand uses the direct bearing from the current room to the hole on the F3 map, even when a wall blocks that direction. For the fifth-floor bloodstain, keep the dark centre and sparse wet highlights on the dry tiles beside the indicated door. Bake the stain before drawing the doorframe. Scale the map using the current maze.Size and iterate only maze.Count cells. The visitor changes form on floors three and five. ServiceMaze.Hunt checks centre distance before each hunter move. A distance under 13 simulation units is lethal on floors one through four. Floor five allows closer dodges with a threshold of 11. Keep this check identical in client prediction and server replay. PassageCube clips the cube against each moving room during the pan. Reset PixelScreen.Clip after each actor. DrawHunter uses ServiceMaze.ArrivalLeft for the entry pose. ReadLunge uses the simulated LungePhase and locked StrideX and StrideZ for all three forms. The last four moving ticks ease into anticipation because the recovery alone lasts only 100 ms. Phase zero is the last pose before aiming. Keep the head and shoulders committed through the burst while the feet stay at the simulated contact point. Test the same inputs against the same seed before and after visual changes.

Instance.Escape checks ordered zone milestones and minimum elapsed time for the original local game. This does not verify every pre-hatch move. The server replays the maze inputs before spawning LostCube and owns its position, combat and reward. The player's character remains at the machine. Move network interest to the cube while watching and restore the camera yaw afterward. VideoConsole.ShowStreet sends the world camera to a point-filtered 320 × 224 render texture and the tube shader composites the pixel HUD. A second camera sees only the glass on layer 29. Restore the original mask and target when leaving. LostCube uses the shared 250 HP definition. It can travel any distance from the console on walkable outdoor land. Keep network interest centred on the cube even beyond the village. On death the cube drops an owner-reserved sack for at least 15 minutes with item 74 (Negative One, provisional). Full runs also include 12 heavy rounds. The cube can survive indefinitely outdoors. Only damage should kill it. Leaving early removes the projection without loot. Before attaching high economic value, strengthen validation of the original cartridge run.

Cube Fall levels start at -1. The visible zone is always level + 1. Keep the colour changes, audio, records and trophies tied to the same thresholds. The persisted trophy count preserves Build 47 awards. The high bit of the low byte in each `hotw.cf.skinN` marks a rainbow purchase. The remaining seven bits identify the shape. The packed trophy masks are ordered Rainbow, Hell, Inverted. Use the same remapping in the records and gameplay views.

CubeFallDepth.cs handles the change to 3D at level 100 (zone 101). The title always has three choices. Draw the fourth trophy only in Records when the saved deepest level qualifies. Keep the three existing trophy masks and their migration independent. The 3D section uses the same run and scoring. Pad.DepthAxis supplies held W/S or up/down. The falling axis is Y and the steering plane is X/Z. Use the rotated cube bounds for both the reticle and contact. The rasterizer projects the same world coordinates into the cartridge framebuffer.

Jumpy Coupe renders real meshes into a 320 × 224 colour and depth target via `CoupeScene`. Submit meshes only to its camera on layer 30. `Tube.shader` composites the pixel HUD by alpha before distorting the glass. Keep progression local to the cartridge. When automating tests, use an in-memory save store or separate preference keys. Changing the copied player's app.info does not isolate Unity 5.4 PlayerPrefs. Test with a separate server data directory as well.

### 5.6 Editor tools (the HotW menu in Unity)

- **Setup Project** applies the player settings, adds the controller axes and creates the scene.
- **Build** makes Windows, Linux, Mac, Android, WebGL or Xbox 360 builds.
- **Art** has three items: Export Placeholder Sprite Sheets, Export World Model Templates and Reimport World Art.
- **Importers run automatically:**
  - `SpriteSheetTools.cs` handles PNGs in `Art/Sheets`, making `Resources/HotW/SpriteSets/<name>.asset`.
  - `WorldArtTools.cs` handles models and textures in `Art/World`, making `Resources/HotW/WorldArt/...` assets.

  Tuning settings live on those assets (scale, turns, sun shading, animation timings) and survive re-importing.

### Combat since Build 85

### Content designer maintenance

For future item and enemy batches, assign balance values unless the designer supplies them. Use [Designs/Balance.md](Designs/Balance.md) for current retail benchmarks, the chain colour scheme and West Wood drop limits. Preserve chosen names unless a rename is requested. Keep the reference current alongside the workshop. The existing prototype gear tables are separate from these retail designs.

Keep HotW-Server/tools/HotW.Designer in sync with gameplay changes. See Designs/README.md and AGENTS.md. The designer includes the current Shared sources except DesignedContent.cs. Keep the default retail list in Catalog.Add in sync with approved releases. Workshop retail choices take precedence and stay out of generated code. The catalogue shows resolved game values. Stock edits are field overrides. New records have their own stable IDs. Workshop.json holds drafts and published designs. Applying writes C# 4 registration methods for Items, EntityTypes and any LootTables. Keep runtime data access free of editor dependencies.

Catalog.BlankGear supplies unregistered Armour, Chain and Ability templates, independent of the retail list. The browser assigns an item ID only on creation. Keep new gear at Tier 1 with zero stats and no effects. GearAbility.None on ability gear is a deliberate placeholder that can drop and be equipped. It does not cast or start a cooldown. Add bespoke mechanics outside DesignedContent.cs and retain the item ID.

NPC special damage is rolled per target in Instance.RollSpecial. Each EnemySpecial other than None and Automatic has a matching Damage and DamageTo pair on EntityTypeDef. Both zero means the original weapon formula. A positive lower bound with zero upper bound means fixed damage. Custom ranges bypass the special multiplier and still go through Damage. Keep these fields out of RollSpawn. Keep ranges.js aligned with TrySpecial and RollSpecial, including automatic choices, direction-independent preview values and rounding. Store the chosen attack before reducing a volley to a single mark. Only the NPC lunge path in DashHitTest uses the override. Maggot defaults to 36–40 Toxic Spit damage.

Use generic role names for new named NPCs until the owner assigns a personal name. The speaker type identifies the resident. NpcRole selects the voice and face. For stock menus, align Offers with option indexes, using empty stacks for actions without items. Jaw Collection uses the two offers for its objective and payout. The client must advance speech only on Repaint because pointer events can run at a different scale. Keep the actor available while the conversation is open. Test walking away, closing, advancing text, using four and five jaws, and buying the axe. A paragraph enclosed in <i> and </i> is an aside. The portrait holds through that single fade and a sound plays in place of the syllables. Select PT Serif Italic for both measuring and rendering the aside.

Admin testing uses F3 then Ctrl + Delete twice. The server accepts /resetmyprogress without arguments from the current in-world admin only, with a second press between 450 ms and 7 seconds. Use an isolated disposable account for automated tests. Reset clears all its realm rosters, pending rewards and victories, and saves before showing the fresh roster.

The Hoarder (26) and future Banker roles use Instance.Bank. AccountRecord.Bank is shared across every realm and faction on that server. Never reset it when rotating the roster. Deposit from open pockets only. Keep the current ItemRecord including firearm ammo, recheck the server's snapshot and revision, and store the character with the account on every transaction. A dialog page sends just 16 storage slots. Your bags read InventoryMsg directly. SendInventory refreshes the bank choice revision on external inventory changes so moves and purchases always use the latest contents. Four new slots cost 2 raised to the next purchase number. Compute in BigInteger. Paid holds decimal credit so even a price larger than a full pack can be paid over many visits.

HousePlan.HoardHouse chooses a separate West Wood house after the console, mill and jaw shelf. FurnishHoard runs after terrain restoration. Interior placement and obstacle cells use HoardPile. Garden salvage uses a solid Hoard block with the pile variant in the high nibble and quarter turns in the bottom two bits. Keep the path to the door clear. No change to terrain generation or saved coordinates. HousePlan.CanTile and CanInReach locate the scrunched can. Validate the interaction against the can and the living keeper in the same room. The response uses his speaker ID but its range check stays with the can.

PendingDollars holds excess from pre-157 cash stacks on the player. StoreCharacter saves this balance alongside the slots. SendInventory fills open pockets before sending and the normal inventory death drop includes any balance. Keep this migration separate from normal loot collection.

Build 179 uses protocol 53. Instance.Residents assigns a PeonRunner to the pawn shop on load. EntityActionType.Arrange carries the display coordinates and gesture index. Only the server chooses the errand. The Peon samples one right-profile row per gesture and mirrors it on screen like the other residents. BuildingRenderer.PawnLamp supplies the shared centre for the shop light and halo. Instance.ShopYard attaches a cash machine to the pawn shop and checks the approach from its door. Reserve that route before decorating the yard. HousePlan.ShopFence follows the front and side returns of the lot in WorldGenerator.Suburb, including the two-tile setback to the fence. CashOnHand sums loose change and bills for display only. Only the ATM exchanges denominations. Cashpoint is a cosmetic action for street visitors. Real transactions use versioned dialogue choices, the shared HousePlan.AtMachine check and BankRecord.CashCents in the same account save as the inventory. Do not move pawn inventory during the animation. The Cinder Maw trail and power supports use saved terrain and are laid out before play. Keep WorldGenerator.Version at 15 for these overlays.

InventoryMsg carries CharacterRecord.JawCollection. Both dialogs use Exchange in Instance.Dialogs and recheck inventory on the server. GroundDrop acknowledges a successful manual world drop. The action angle carries the item ID for its material sound. ReserveMillStock runs after saved tiles are loaded. Keep its rotated cells aligned with the building art. NightMist.cginc adds moonlit weather independently of the black distance fog setting. For loot dialogs, DialogMsg.Contents indexes the server choice handlers, followed by Take all and Close. On each change, refresh viewers with BagChanged. Echo the revision so clicks from an older list cannot take another stack. Mark a bespoke reward bag as Reward and keep it separate from ordinary drops. Console dialogs use the same revision check as NPCs. Arcade.Target carries one Offers entry per option. Insert and swap entries include a real cartridge stack. Keep Play and Eject first when a cartridge is loaded and Leave last. Route received dialogs through WorldView.ConsoleResponse. Hardware sounds follow confirmed revisions, including failure, and can play during the CRT pan. Suppress the generic inventory sound for a returned console cartridge only. Each NPC conversation carries a revision, a speaker type and optional item stacks. NPC option 255 closes the current conversation. Only the server can apply the transaction. HudUI samples UI.MouseGui once per panel pass for both hit testing and drag drawing.

PlayerSimState.BackhandWeapon stores the weapon due a return cut. Advance it only on a successful player Swing, including replay steps with no event list. Releasing primary, changing weapons, stunning or dashing resets the sequence. Keep the Backhand action, server sweep and client blade trail in phase. A dash uses its own animation and trail over Balance.DashDuration and keeps its existing damage test.

Rat (10) and Rat Swipe (100) are stock originals. Skitter closes diagonally and can step sideways once contact ends. Its recovery movement preserves the normal cooldown and telegraph. Rat, Maggot and Carrion Crow share the enabled wilderness pool with eligible designer pests. Respect the biome on pack members too.

Carrion Crow (23) uses Carrion Peck (118). Keep the legacy DitchHeron and HeronBill constants, ditch_heron sprite and sound keys and the "Ditch Heron" config alias. TryHeronStep locks the warning strip. InFlight protects the bird during melee windup. On contact a second peck can follow the first heading with a 0.29 s warning. DoublePeck prevents a chain. Missing plants the bill for 0.92 s. FindHeronBank favours dry cells adjacent to water.

MeleeSim.TreeTarget picks one trunk. The primary input carries pointer distance in 1/64 tiles (zero for directional aim). Keep Mark and OnMark on the 0.5 tile aim plane. Tree HP drives the next mark on both ends. The server validates contact, rolls Wood and sends Harvest. Keep the Timber source distinct from player drops. HousePlan.Workshop selects a single existing house. HousePlan.Mill resolves its bench in local orientation. Check proximity and space before milling. TimberWall joins across chunk boundaries. The generator stays at 15.

Maggot (22) and Maggot Bite (117) are editable stock definitions. Resize base sprites in the source renderer at 64 pixels per tile with SpriteScale left at 1. Keep the Maggot motion loader in sync with the 96 × 64 frame size and measure mouth anchors from the bottom centre. Keep the Wicked biome restriction in PickPest, and keep explicit Gameplay.Creatures lists authoritative. Spit is a one-mark volley. ToX and ToZ lock the target at wind-up and Param covers both Balance.SpitWindup and Balance.SpitFlight. DrawWarning and ResolveSpecial use the same centre and Balance.SpitRadius. Use this radius for the impact spray too. Ordinary volleys retain their own radius. The glob follows a low visual arc with distance-dependent lift. Its core and wake reuse EffectBatch.EnergyShot. Resolve damage and slow once on landing, independently of ProjectileManager. Keep the Toxic Spit preview and help in sync with Balance.

Build 103 used protocol 31. MeleeSim.SwipeVisualFraction sets the visible outer radius of a normal swing in EffectsManager and the designer preview. Keep the hit test at full range. The soft trail stretches with reach while the bright rim uses a narrow band of the combat texture. Keep the live DPS estimate in preview.js aligned with the inclusive damage roll, bolt rounding and attack intervals. Keep removed stock IDs 80–85 vacant. The designer stages custom item deletions in PendingItemDeletes. Apply excludes those definitions and records their IDs in RetiredItemIds. Keep the reference checks, undo and ID protections intact. Leave unassigned starter slots empty. Use ItemDef.StarterOnly for Tier 0 equipment. Supplies can also store zero. StarterFactions uses 1 << faction, matching Factions.AliveMaskAll. Author the initial loadout per slot through the designer. Empty Wicked revivals use GiveStarterKit. Keep the legacy fallback for other factions. Check ItemDef.CanDash and CanChargeOrb for simulation, tooltips and HUD. The Lumber Axe exception uses the item ID so other axes still follow their tier.

For an NPC stat that supports a range, the normal field holds the low end and the corresponding To field holds the high end. Zero in the To field means a fixed value. Keep Catalog.SpawnRanges, layout.json and EntityTypeDef.RollSpawn aligned. Roll once on the server, preserve the shared definition, and keep the rolled copy on the NPC for its lifetime. NPCs with size variation send radius and sprite scale under SpawnFlags.CustomSize. The client copies those two values onto its per-entity definition. Use the rolled definition for bespoke combat and XP logic.

A uniform level roll selects a slice of each ranged stat’s percentile interval. EntityTypeDef.LevelBandChance controls the probability of sampling that slice per stat. Remaining rolls use the full interval. This keeps the overall distribution uniform before world modifiers. Keep the preferred HP and XP preview in ranges.js aligned with the integer sampler and read the probability from the catalogue. Fixed levels and fixed stats retain the previous behaviour.

Build 97 replaces the old server tables with independent LootEntry rows in shared definitions. Loot.Roll evaluates the referenced base table followed by the NPC’s own rows. Chance is a percentage, quantity is inclusive, and each success produces at most one stack. The cache table is optional. There are no implicit cartridge or boss rolls. Catalog.Upgrade converts legacy single bonus items and retires table IDs 1–8.

Keep one-off NPC and item behaviour outside generated data. Implement conditional rewards with Instance.AddUniqueDrops in a separate server partial file when needed. It runs after the two standard lists even if both are empty. Scope custom rules to stable IDs. Keep scripted event rewards and their conditions in their own systems.

Run dotnet run --project HotW-Server/tools/HotW.Designer -c Release --no-launch-profile -- --check before delivery. The check verifies field coverage, the catalogue, draft links and the generated source. If a type, special, stat, loot rule, animation, spawn setting or an ID range changes, check the designer UI, validation, preview, generator and independent test steps in the same change. Update templates and migrate existing designs without overwriting drafts. Never use the live library for test content. The Windows build refreshes the standing sprite previews. The designer keeps the internal enemy key for all NPCs to preserve existing IDs. ResidentVariant refers to one of the five original resident IDs and controls animation and behaviour for copies. Keep the resident sheet exporter in sync with ResidentMotion.

### West Wood trades and pocket layout

HudUI.Menus.cs lays out Help and Escape in logical HUD coordinates. Use GameClient.TogglePanel for the Help return path. Keep bindings in step with InputMap.

Forestry is paused. Keep stored ranks intact. Trees grant wood without training. The HUD uses the former Professions action for Instance Climate. The P binding is inactive and tools have no Forestry gate.
Slot 4 (Bag1) is fixed. Preserve its wire index and skip its item when generating death loot. The second bag and two belts are equipped manually inside the B window. When B is closed the HUD shows slots 1–4, joined by 5–8 when Bag2 is worn. Opening B moves the pockets into four rows with their containers. The broker also presents selectable pockets in conversation when B is closed. Show the capacity and money summary in place of the HUD pockets in either case.

DialogChoiceMsg.Target uses zero for a normal option and one plus the requested slot otherwise. The bank combines shelf and pocket indices. A pawn quote uses the absolute inventory slot. Recheck the dialog revision, proximity, ownership, stock, current offer and bag capacity on the server before completing a trade. Keep loaded weapons separate. PawnStock belongs to the instance and is keyed by the physical shop ID. Resetting an account leaves the market intact. Keep PawnReady in saved realm seconds per lot. Recompute the four eligible listings for every purchase, including confirmations. A future exchange service must be separate from this shop.

BuildGrid installs the furnace and poles after terrain restoration. Grid entry zero is the Cinder Maw. The Feed action carries total fuel in Param. Block data 1 marks the light source, 2 the scrap pile and 3 the tools. Only Support.Meter poles emit proximity sounds. Each pole references its parent. Send the list in WorldInitMsg so even long spans are drawn from the same anchors. CheckWire sweeps player movement against fallen crossarms. Only the dedicated Burn destination can consume a stack at the furnace. Reject out-of-range requests to avoid burning an ordinary drop in transit.

EnterWorldMsg.DebugWicked is an admin-only re-entry on the selected realm. Use End with F3 open. Never clear the roster or bank for this shortcut.

### Recent combat changes

Washed Larvae (27) is one NPC. Instance.Larvae owns its spawn pose, collision-constrained trailing joints and severing. Index 0 is the head. A blow hits one section per target, including on a dash. Only a head kill ends the encounter. Balance.LarvaCutPercent drives severing and the designer preview. The original LarvaSectionPercent values only budget health loss when a region is shed. LinkDamage includes health already lost to previous cuts. Only a sever arms the short counterbite window. Reuse PrepareMelee to freeze the warning in place. Keep ordinary hit resistance proportional to remaining joints. Melee and ranged attacks must use the same HitCircle centres as the pose sent to LarvaView. Protocol 48 appends sparse LarvaPose records to updates, identifies the hit part on Damage and indicates a triple volley on Spit. Keep the impact spacing shared with the client. Never add a separate entity, loot roll or HP bar for a detached section.

Build 111 uses EntityActionType.MeleeWindup with the existing warning payload. From is the starting point, To the locked origin of the strike, Angle its heading and Param the preparation duration. Keep the interest resend and stun interrupt paths. NPC swings use the committed origin for entities and tiles. Player attacks stay anchored to the moving player. MeleeSim supplies contact times and reach geometry. DrawMeleeWarning keeps a separate mark through delayed bite and rake contact. Check normal and advancing attacks, interrupted steps and a player sidestepping after commitment.

CombatMovement is a designer field on EntityTypeDef. Keep the movement descriptions, defaults for older designs, preview and validation together. CombatFootwork runs only around clear routes. Observe samples recent positions in the world. TrySpecial predicts an aim point once before broadcasting. TryAdvance is a non-damaging step into a normal melee attack. Neither the step nor the prediction applies to the beginner dog. Keep the timing rules in preview.js aligned with MeleeSim.NpcWindup and NpcInterval.

Build 93 uses splatter.png for the Surface layer. EffectsManager.NextSplatter samples the first 12 cells without replacement and avoids immediate repeats at cycle boundaries. Debris landing marks draw independently from the last four cells. Each client picks its own cosmetic variations.

Build 92 batches orb.png separately with the additive effect shader. EffectBatch.OrbWake projects travel onto the camera plane. ChargedCore advances from shot age at 15 frames per second. Keep collision and light radii in their existing units when changing the artwork.

Build 91 draws rake trails from above the forward strip down to the ground at MeleeSim.RakeContact. Particle sprites use point filtering without mipmaps. Keep their import settings separate from the combat and wild_melee sheets. Pass the final extents of a ground stain to EffectBatch.Stamp from the first frame.

Build 90 keeps wounds and deaths client-side. WorldView routes nonfatal damage to EntityHit and a confirmed death to BeginDeath once. Keep the local death presentation free of gameplay input and network commands. EffectsManager holds independent circular buffers for 48 pools and 160 splashes so ordinary hits cannot displace a pool. Draw ground stains before the combat halos and use the world visibility mask. Loot still comes from the server.

Build 89 uses ItemDef.Style to select normal melee contact shapes. Set it in Items.Melee so both ends can derive it from the weapon. MeleeSim.Active checks the time interval crossed this tick. Scratch sweeps through 96 degrees. Rake and Bite resolve once at their contact frame, against a forward strip and muzzle disc respectively. Keep the StrayMotion jaw frame aligned with MeleeSim.BiteContact and preserve the independent DashHitTest for lunges.

Build 87 caps focus with `Balance.WalkingFocusLimit` in `PlayerSim.Step` before firing, even on the tick the player releases aim. Keep the HUD, trajectory preview and server shots on that shared value. `HotW-Client/tools/combat.cjs` bakes the effects atlas. If the pulse radii change, update the inner cutout in the atlas to match `EntityActionMsg.SafeRadius / Radius` and check the safe centre and outer boundary in play.

`Instance.Specials.cs` chooses an attack from a mob's existing hostile target, weapon and range. `EntityActionMsg` carries the start time and locked endpoints. Keep the landing positions and radii shared with `EffectsManager.DrawWarning`. `Instance.Interest.cs` resends a wind-up on first sight. Lunges use tile collision and one hit per target. Shoves use the existing diminishing stun duration.

`InventoryLayout.Reload` is an inventory move destination for the equipped weapon. Dragging ammo takes the same route. `TickReload` counts server time once per tick and rechecks the reserve before spending.

Build 161 adds Detected (28), a standard EntityAction with no extra payload. Protocol 46 retains the same packet layout. Think queues the player's ID after all the AI decisions, including any choice to flee. SyncPlayer checks that the target still matches and sends the sound to that session after spawning the source. Keep five seconds between alerts on each NPC. Do not infer aggression from proximity. CombatAudio.Footfalls uses sprite travel, TileMap.Wading and HousePlan.Kitchen. Keep source and listener in the same space and silence the beds for cartridges. StreetLife times sound to the roof leak and bird takeoff.

GameClient.Route plays loot sounds on the first DialogMsg for a loot source. Compare NpcId and LootSource, since the revision changes after a pickup. The scrunched can uses a separate panned source in CombatAudio.Flies while inside the keeper's home. The outburst uses the opening line of the can response. Keep Outburst in HudUI.Conversation in sync if editing that line. A skipped shout must stop its own audio. See [remaining sound opportunities](Designs/Sound-audit.md).

HudUI.Chat keeps plain text in the 200-message session history. Short messages fold back into the bottom left, with duplicate notices retained only in expanded history. Command routing still lives on the server. Preserve pointer capture and scroll history. Paint decorative labels with GUIStyle.Draw and use BeginClip for clipped text. Repaint-only GUI.Label and BeginGroup calls allocate control IDs ahead of the chat field and break keyboard focus. Test Enter and the / shortcut with a populated chat history.

CombatAudio uses 11,025 Hz mono PCM WAVs in Resources/HotW/Combat. Play local attack cues from predicted events only and remote attacks from EntityAction. For new enemy specials, pair their warning cue and resolution with the DrawWarning timeline and add the cue to the designer preview. Keep the cartridge audio independent. ItemDef.Handling overrides SoundMaterial. Pair each material with lowercase -lift and -place clips and keep handlingMaterial in the designer preview in sync. Play lift on drag and resolve slot changes and pickups against the confirmed inventory snapshot, skipping the first sync.

Reload time, knockback and hit slow travel with `PlayerSimState`. Apply Hardiness to the impulse once in Instance.Push. Both simulation contexts use total Quickness for immediate and projectile slows. During the 0.68 second hit slow, follow-ups refresh it and apply one 25% push bonus. Stun and shove keep their own rules. NPC magazines have unlimited spare rounds. The reload atlas and two wrecks use the original art sources as inputs to the scripts in `HotW-Client/tools`.

### Character stats since Build 84

`StatId` has nine entries. Precision keeps firearm index 3. Keep the order stable because `StatsMsg` sends totals and equipment bonuses in that order. Every level adds one to each stat. The equipment catalogue still uses the existing bonuses.

Use `Balance.AttackCooldown` and `Balance.CastDuration` in simulation and tooltips. `MeleeSwing` sends the effective cooldown so remote views can derive the same swing length. Haste reduces a duration linearly with a minimum of one tick for attacks and 0.05 seconds for casts. The same reduction applies to timed reloads.

Apply Lethality once per weapon hit after scaling for the attack type, including the small bolt. Swings and projectiles store their bonus at launch. Player recovery uses `Balance.HealthRegen` after five quiet seconds and carries fractional HP between ticks.

### Equipment since Build 83

Inventory slot 2 holds ability gear. Slot 3 holds a passive chain. Keep gear IDs distinct from retired hats (301–330). Only `ItemRecord.ToStack` translates retired IDs through `Items.SavedItemId`. A previous melee hat becomes Blind, a firearm hat becomes Fear and an orb hat becomes Vanish. Build 119 test abilities keep the same ID family. Saved T3–5 copies resolve to T2. These higher IDs remain reserved. Old chains retain their variant and cap at T5. The next save writes current IDs. Leave the hat art hooks dormant.

`Items.AccessoryTier` halves the ordinary tier roll, rounding up. `Balance` holds ability and passive thresholds. `Instance.Abilities` validates casts against equipment and cooldown. `Instance.Combat` checks the equipped passive at damage time. `PlayerStateMsg.LastAbility` keeps the cooldown bars tied to the last cast after swapping gear. Keep GearAbility IDs stable. Items.AbilityDescription drives both the in-game tooltip and the designer preview. Balance.ActiveAbilityTiers limits active effects to T1–2. Empty placeholders still support T0–5. Protocol 38 adds positioned BlindVolley actions and status timers. Interest management hides vanished players and restores active control timers on spawn. Keep detection separate from collision. DamageFlags.Periodic preserves Fear, while any damage breaks Vanish. DisorientedInput uses PlayerSim with independent movement and attack directions. The Shift binding moves the Cube Fall admin shortcut to Ctrl + F2.

## 6. What is switched off, and how it comes back

### Settings

These settings are in `GameplayConfig`, in `HotW-Server/src/HotW.Server/Core/ServerConfig.cs`:

| Setting | Default | While it is off | To bring it back |
|---|---|---|---|
| `OtherBiomes` | `false` | The whole map is West Wood. There are no other bases and no Hollow blight or lair, and every faction starts in the neighbourhood. | Set it to `true`. Worlds are regenerated, so saved tile edits are dropped. |
| `FactionNpcs` | `false` | No guards, riflemen, mystics, vendors or bosses, so there is no trading. | Set it to `true`. |
| `WestWoodResidents` | `true` | Street residents, shop staff and other West Wood services. Resident replacements cost one population each after 90 seconds. | Set it to `false` to disable their spawns. |
| `Creatures` | `["Stray Dog", "Maggot", "Rat", "Carrion Crow", "Washed Larvae"]` | An empty list disables natural creature spawns. An admin's `/spawn` still works. | List names or sprite keys, such as `"Thicket Rat"` or `"rat_b1"`. Names that match nothing are logged at start-up. |
| `BaseWalls` | `false` | Bases have no walls. | Set it to `true`. Worlds are regenerated. |

West Wood's creatures are:

| Creature | Sprite key |
|---|---|
| Stray Dog | `stray_dog` |
| Rat | `rat` |
| Carrion Crow | `ditch_heron` |
| Washed Larvae | `washed_larvae` |
| Maggot | `maggot` |
| Thicket Rat | `rat_b1` |
| Bramble Ghoul | `ghoul_b1` |
| Moss Bat | `bat_b1` |
| Gloom Wisp | `wisp_b1` |
| Thornwolf | `werewolf_b1` |

The Hollow's spawn points count as creatures too, so they also have to be listed.

### `server.json` and code defaults

A key that is present in a `server.json` overrides the code's default. A key that is absent takes the default.

The designer's own server uses `HotW-Server/src/HotW.Server/bin/Debug/net8.0/server.json`. An early build wrote that file, so it has none of the four keys above, and the code defaults decide.

So to switch something on for the designer, change its default in `GameplayConfig`, which also switches it on for every new server, and say so in the CHANGELOG. For example, when the designer says the Thicket Rat's art is done, add `"Thicket Rat"` to the default `Creatures` list. If you are unsure, ask.

### Off in code, with no setting

- **The neighbourhood reuses one house as a sawmill.** Its table is still solid. The existing door, floor plan and save format stay intact. Dead Wicked wake up on the main street.
- **The number of houses** is (`HouseStyle.Count` − 1) × `HomesPerModel`, give or take one. It grows by itself when a house model is registered (§7.4).
- **Faction bases** have had no keep or boss since Build 14.
- **The gloomy daylight look** is off: `DaySaturation` and `DayHaze` in `LightField.cs`.

## 7. Art and the art agent

### 7.1 How art arrives

The art agent works in `HotW_ArtDirection/HotW/`. Each delivery ("pack") is a folder there, often with a zip of the same name beside it. A pack usually contains:
- a `README.md` with notes for the client: file names, placement, sizes and triangle counts;
- files under `Assets/HotW/Art/...` that mirror the client's own folders;
- `Review/` preview images, sometimes an offline HTML viewer, and GLB source models.

The workspace also holds the art agent's own `ART_GUIDE.md` and design notes. `Inspiration/` holds reference images, some of them third-party: never copy those into the repository.

When the designer asks for a pack to go into the game:

1. **Read the pack's README**, and the designer's request. They often add conditions, such as "don't make cars more common".
2. **Copy only the runtime files** into the client:
   - models (`.obj` or `.fbx`, with their `.mtl`), textures (`.png`) and masks (`_mask.png`) go to `HotW-Client/Assets/HotW/Art/World/<Area>/...`;
   - sprite sheets go to `Art/Sheets/`;
   - effect sheets go to `Resources/HotW/Effects/`.

   Previews, GLBs, HTML viewers and references stay in the workspace. File names under `Art/World` must be unique across all subfolders.
3. **Connect the new names in code** if they are new (§7.3).
4. **Run the Unity build** (§8.3). It imports the files and bakes `Resources/HotW/WorldArt/Models/<name>.asset`. The log reports each model's size in tiles.
5. **Check it in the game** by day and at night, from a few angles (§8.5).
6. **Commit everything together:** the art, its `.meta` files and the baked assets.

### 7.2 The specs you keep up for the art agent

- **`ART_GUIDE.md`** is the complete spec: art direction, how the game shows art, formats, names, sizes, hitboxes, budgets, checking art in the game, and project conventions.
- **`WINDOW_LIGHTS.md`** explains how building windows switch between day and night, so the art agent can paint the light masks itself.

When code changes what art has to be (names, sizes, hitboxes, masks, shadows), update `ART_GUIDE.md` in the same build. The designer hands these documents to the art agent, which can also read the repository.

### 7.3 How names become models in the game

**Blocks** (`WorldArt.BlockModels`): each block has a key, such as `tree`, `boulder`, `mailbox` or `car`, set in `WorldArt.BuildBlockKeys`. The game tries the most specific name first:

- **Aliases first:** `WorldArt.Aliases` gives a block extra model names. These are the art agent's own names, such as `wicked_curb_bin` and `wicked_c1500_1995`, and every model of every alias is one of the block's variants.
- **Then the other name:** `AltKey`, for example a wild hedge is drawn as a `bush`.
- **Wall pieces:** these add `_post`, `_end`, `_straight`, `_corner`, `_tee` or `_cross`.
- **Then the plain key,** with endings tried in turn:
  1. `_<faction>`, which means the biome for natural props, so `tree_1` is West Wood's tree;
  2. `_<ground>`;
  3. no ending.
- **Variants:** names ending `_v2`, `_v3` and so on are variants, picked per tile by a hash of its position.

**Cars** (`WorldArt.PickScenery`): the generator alternates trucks and SUVs with passenger cars (`Scenery.SecondModel`). A position hash selects the D150 or Monte Carlo for about a third of spaces. The rest keep the original C1500/Camry or Cherokee/Mustang choice. Keep the six aliases in pair order. The new art source is in `MemphisCars/` and `Models/West Wood/MemphisCars/` in the local art workspace.

**Buildings** (`WorldArt.ResolveBuilding`):
- **Modelled houses** use their `HouseStyle` model, turned to face their door, never mirrored.
- **Hillbilly Huts** (no faction, kind House) use `westwood_hideout`, with `_east` and `_west` versions for doors on those sides (`WorldArt.Hideout`). If that art is missing, the generic house is used. `HollowWarning.Emit` places one prop facing out beside the approach. It uses the seed and building identity and checks for obstructions and water.
- **Other buildings** use `building_<kind>`, plus optional versions:
  - `_end` for a door on a short side;
  - `_north`, `_east` or `_west` for a model made facing that way;
  - `_<faction>` for one faction.

**Lit windows:** `WorldArt.WindowLit(key)` lists the models whose masks are searched for windows: `building_*`, the house styles and the hideout. A new building with lit windows must be added there.

**Ground and walls:** `ground_<name>.png` becomes an asset in `Resources/HotW/WorldArt/Ground`. Wall textures for the walls the game shapes (`stonewall.png` and similar) become assets in `.../Surfaces`.

**Shadows:** set per block in the `PropShadow` and `ContactShadow` tables in `ChunkMeshBuilder.cs`.

**Hitboxes:** set by `BlockDef`'s half-size in `Tiles.cs`, plus the `Scenery` rules for pieces bigger than a tile, such as cars.

### 7.4 Common jobs

**A new house model for the neighbourhood**
1. Copy the model, its texture, its mask and its `.mtl` into `Art/World/WestWood/House/`. In the mask, green marks lit windows (see `WINDOW_LIGHTS.md`) and red marks faction colour.
2. In `HouseStyle` (`Shared/World/Structures.cs`):
   1. add a constant;
   2. add the model name to `Keys`;
   3. add its footprint to `Rows`, as made with the door facing south: `#` is house, `D` the door and `.` open ground;
   4. raise `Count` by one.

   The neighbourhood then gains two houses by itself.
3. Bump `WorldGenerator.Version`, because the same seed now gives a different neighbourhood.
4. Bump `Protocol.Version`, because older clients can't draw the new style. The project's rule, since protocol 5, is to bump when older clients can't draw something.
5. Check the map, and check the house in the game by day and at night.

**Another variant of an existing prop**
1. Copy the files into the right `Art/World/...` folder.
2. Name it `<name>_v2`, or add its name to that block's list in `WorldArt.Aliases`.
3. If its foot differs from the existing models, check its contact shadow.
4. If its hitbox must change, edit `Tiles.cs`. A hitbox change needs a protocol bump.

**A creature's art is done**
1. Put its sheet in `Art/Sheets/`:
   - `rat_b1.png` gives West Wood's Thicket Rat its own art;
   - `rat.png` covers the rat-type pest of every biome.

   The importer makes the `SpriteSets` asset. Check its timings in the game.
2. Add the creature to the default `Creatures` list (§6).
3. Add a CHANGELOG entry.

A creature with no entity type yet needs a new `EntityTypes` entry. That is gameplay design (its stats, level and where it spawns), so ask the designer first.

**A new kind of prop (a new block)**
1. In `Tiles.cs`:
   1. add a `BlockType` constant and raise `BlockType.Count`;
   2. add its `BlockDef` (flags, hitbox).
2. In `WorldArt.BuildBlockKeys`, add its key (and aliases if needed).
3. In the generator, place it, and bump `WorldGenerator.Version`.
4. Go through every `switch` on block type in `ChunkMeshBuilder.cs`: these cover its placeholder shape, its soft shadow and its contact shadow.
5. Give it a template in `Editor/WorldTemplates.cs` and a colour on the rendered map in `MapRenderer.cs`.
6. Bump the protocol.
7. Add a row to the block tables in `ART_GUIDE.md`.

### 7.5 Packs in the workspace that aren't in the game yet

Build 32 includes the Stray Dog and Hillbilly Hut warnings. The blood packs still await a design decision.

| Pack | What it is |
|---|---|
| `BloodOverlays/`, `BloodTerrain/` | Blood marks on the ground: a splatter and a pool. For painting terrain, `BloodTerrain` replaces `BloodOverlays`. Its README describes the overlay system it would need. |

The `Backroads/` README also suggests a gameplay idea for the hideouts: a single much higher-level hostile resident inside. That is a suggestion only. The hideout models and the two cars from that pack are already in the game (Build 28).

## 8. Building, running and testing

The commands below are for Git Bash, run from the repository root. Unity is at `C:/Program Files/Unity/Editor/`.

### 8.1 Quick compile check (seconds, and Unity can stay open)

This uses Unity's own compiler, so it catches C# 4 mistakes long before a full build:

```bash
cd HotW-Client/Assets/HotW
MONO="/c/Program Files/Unity/Editor/Data/Mono"
MANAGED="C:/Program Files/Unity/Editor/Data/Managed"
SMCS=("$MONO/bin/mono.exe" "$MONO/lib/mono/unity/smcs.exe" -nologo -target:library)
mkdir -p ../../Temp
# Shared only
"${SMCS[@]}" -out:../../Temp/check-shared.dll -recurse:'Shared\*.cs'
# Shared + Client
"${SMCS[@]}" -out:../../Temp/check-client.dll -r:"$MANAGED/UnityEngine.dll" -recurse:'Shared\*.cs' -recurse:'Client\*.cs'
# Shared + Client + Editor
"${SMCS[@]}" -out:../../Temp/check-editor.dll -r:"$MANAGED/UnityEngine.dll" -r:"$MANAGED/UnityEditor.dll" \
  -recurse:'Shared\*.cs' -recurse:'Client\*.cs' -recurse:'Editor\*.cs'
```

Exit code 0 means it compiled. `HotW-Client/Temp/` is git-ignored. The server build (§8.2) checks the .NET 8 side of Shared.

### 8.2 Server build

```bash
cd HotW-Server/src
dotnet build HotW.Server/HotW.Server.csproj -nologo -v q -o /tmp/hotw-srv
```

Always build into an output folder of your own. The designer's server runs from `bin/Debug/net8.0`, and that folder also holds their `server.json`, accounts and worlds:
- if their server is running, building into that folder fails because the files are locked;
- never clean or delete that folder.

### 8.3 Unity build (about 5 minutes)

```bash
cd HotW-Client
bash tools/unity-batch.sh HotW.EditorTools.BuildTools.BuildWindows /tmp/hotw-unity-build.log
grep -c "error CS" /tmp/hotw-unity-build.log; grep "HotW: build" /tmp/hotw-unity-build.log
```

- Unity must be closed, because batch mode can't open a project the editor already has open. If the designer has it open, ask them to close it.
- Run it in the background.
- It succeeded if the log has `HotW: build finished` and no `error CS`.
- It writes `HotW-Client/Builds/Windows/HotW.exe`, which is the build the designer plays.
- The same run imports any new art. Commit the `.asset` and `.meta` files it creates.

### 8.4 A test server of your own

Use its own folder and port, so it never touches the designer's server (port 7777) or their data:

```bash
mkdir -p /tmp/hotw-test && cd /tmp/hotw-test
cat > server.json <<'EOF'
{
  "TcpPort": 7787,
  "WebSocketPort": 7788,
  "Instances": [ { "Id": 1, "Name": "Test", "Seed": 12345 } ]
}
EOF
dotnet /tmp/hotw-srv/HotW.Server.dll --headless --debug --stop-after 1500 > server.log 2>&1   # run in the background
```

- **Settings:** keys left out of `server.json` take the code's defaults.
- **Stopping:** `--stop-after` shuts the server down cleanly by itself. To stop it sooner, stop the process you started, and only that one.
- **Admin:** on a fresh data folder, the first account registered becomes an admin (`FirstAccountIsAdmin`).
- **Start-up summary:** the line `Instance 1 'Test' ready: ...` sums up the world, the switches and the creature list.
- **Starting over:** delete `data/` to get a fresh world.

### 8.5 Screenshots from the real client

```bash
cd HotW-Client/Builds/Windows
OUT="$(cygpath -m /tmp)"
MSYS_NO_PATHCONV=1 timeout 120 ./HotW.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 \
  -logFile "$OUT/shot.log" -hotw-host 127.0.0.1 -hotw-port 7787 -hotw-user tester -hotw-pass testpass123 \
  -hotw-autologin -hotw-autocreate -hotw-cmd "/settime day;/tp 266 318" \
  -hotw-shot "$OUT/shot.png" -hotw-shot-at 12 -hotw-quit-after 15
```

- **Why `MSYS_NO_PATHCONV=1`:** it stops Git Bash turning `/settime` into a Windows path. Because it switches path conversion off, give real Windows paths (`cygpath -m`) for files.
- **Logging in:** `-hotw-autologin` registers the account, or logs in if it already exists. `-hotw-autocreate` makes a character and enters the realm.
- **Commands:** `-hotw-cmd` runs chat commands, separated by `;`, once the character is in the world.
- **Timing:** `-hotw-shot-at` is how many seconds after entering to take the screenshot. Leave time for the teleport and for chunks to stream in.
- **More options:**
  - `-hotw-shots N -hotw-shot-every S` takes a series of shots;
  - `-hotw-yaw DEG` sets the camera angle;
  - `-hotw-debug` shows the F3 overlay;
  - `-hotw-autoplay` hands control to the autopilot.
- **Places to look on seed 12345 with generator 15.** These move whenever the generator changes; find new ones on a rendered map (§8.6).
  - the neighbourhood, round (256, 256);
  - hideouts at (314, 232) and (370, 280);
  - a lake shore at (266, 305);
  - wading in the lake north of the neighbourhood, at (266, 318).
- **Lighting:** use `/settime day`, `dusk`, `night` or `fullmoon`. Lit windows show from dusk.
- **Tools:** Python with numpy is installed and Pillow wasn't. A minimal PNG reader can be written with `zlib`.

### 8.6 Map render

```bash
dotnet /tmp/hotw-srv/HotW.Server.dll --render-map /tmp/map.png --seed 12345
```

Render before and after any change to the generator, and compare the two images.

### 8.7 Checking rules against the server's own code

For movement, collision and similar rules, a tiny .NET 8 console project that references the built `HotW.Server.dll` gives exact numbers. That DLL contains the Shared code. This is how the Build 29 wading check worked:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup>
  <!-- A Windows path: Git Bash converts /tmp only in command arguments, never inside files. Get it from `cygpath -m /tmp/hotw-srv`. -->
  <ItemGroup><Reference Include="HotW.Server"><HintPath>C:/Users/you/AppData/Local/Temp/hotw-srv/HotW.Server.dll</HintPath></Reference></ItemGroup>
</Project>
```

```csharp
using System;
using HotW.Shared;
class P {
  static void Main() {
    var m = new TileMap(32, 16);
    for (int z = 0; z < 16; z++) for (int x = 0; x < 32; x++) m.Set(x, z, GroundType.Grass, 0, 0);
    for (int z = 0; z < 16; z++) for (int x = 8; x < 20; x++) m.SetGround(x, z, GroundType.Water);
    m.MarkAllLoaded();
    float px = 5.5f, pz = 5.5f;
    for (int t = 0; t < 2000 && px < 24f; t++)
      Collision.Move(m, ref px, ref pz, Balance.PlayerSpeed * m.SpeedAt(px, pz) / 30f, 0f, Balance.PlayerRadius, 1);
    Console.WriteLine($"reached x = {px:F2}");
  }
}
```

Keep throwaway checks like this outside the repository, or ask before adding a test project.

### 8.8 The bot

```bash
dotnet run --project HotW-Server/tools/HotW.Bot -- --port 7787 --user bot1 --seconds 30 --count 10
```

- It logs in (registering if needed), wanders and checks that the client's prediction agrees with the server. Use `--count` for load testing.
- `--hunt` can target strays when they are enabled.
- `Program.cs` lists every option.

### 8.9 Admin commands that help with testing

| Command | What it does |
|---|---|
| `/tp <x> <z>` | Teleport |
| `/settime <day\|dusk\|night\|fullmoon\|seconds>` | Move the clock forward |
| `/spawn <type name or id> [count]` | Spawn a creature (`/types` lists them) |
| `/arcade`, `/testitem 72` | Visit the West Wood console and give yourself Jumpy Coupe respectively. Home and F2 with F3 open. |
| `/corpse`, `/testitem <id>` | Temporary admin animation tests. See F3 for keys. The server checks admin access. Full bags reject test items. |
| `/give`, `/equip`, `/unequip` | Items (`/items` lists them) |
| `/god`, `/level`, `/heal`, `/die` | Your character |
| `/chop`, `/buildinghp`, `/place`, `/ruin`, `/reset` | The world |
| `/pos` | Show where you are |

`/fog` works for anyone and only affects that computer. Type `help` in the server console for the console commands. The README lists the rest.

## 9. Delivering a change

### Checklist

1. **Make the change.** Keep features switched off rather than deleted.
2. **Compile check** (§8.1) for every part you touched.
3. **Server build** (§8.2). If the generator changed, render the map before and after (§8.6).
4. **Unity build** (§8.3).
5. **Test** on your own test server (§8.4), with screenshots (§8.5) or a small check program (§8.7), and look at the results yourself.
6. **Bump the version numbers:**
   - `BuildInfo.Build`: always, by one.
   - `Protocol.Version`, when any of these change:
     - the wire format;
     - movement, speed, hitboxes or collision (which change prediction);
     - something older clients can't draw.

     Add a line to its doc comment.
   - `WorldGenerator.Version`, when the same seed gives a different world. Add a line to its doc comment.
7. **Add a `CHANGELOG.md` entry.** The file has CRLF line endings; keep them.
8. **Update the docs:**
   - `README.md`, when behaviour or the current build changes. It names the current build in its first lines.
   - `ART_GUIDE.md`, when art requirements change.
   - this guide, when the way of working changes.
9. **Summarise for the designer:** what changed, what was checked, and what you chose for them. Commit or push only if asked.

### A CHANGELOG entry

The CHANGELOG is written for the designer: plain words about what they will see, in British spelling, as in all the docs. Each entry looks like this:

```markdown
## Build 31

- **Short headline:** what changed, as the player sees it, and why if it isn't obvious. Name the setting and file
  in backticks when one controls it (`HomesPerModel` in `WorldGenerator.Suburb.cs`).
  - Details, if needed.
- **World generator 15:** worlds are regenerated, and terrain edits and building damage are reset.
  (or) **Protocol 15:** Build 30 and older clients are refused, since ...
  (or) No world or protocol change: worlds are kept, and Build 30 clients and servers still connect.

**Checked:**
- **Server build and Unity build:** no errors.
- **The generated map, seed 12345:** ...
- **In game, on a test server:** ...
```

Report what was actually checked. If something wasn't tested, say so.

## 10. Gotchas

- **The Unity editor crashes on this machine.** Unity 5.4.1's web services crash the editor about 7 seconds after it starts. `tools/unity-batch.sh` and `tools/Open Unity.bat` avoid this by pointing `HTTP_PROXY` and `HTTPS_PROXY` at a dead address. Use them.
- **Line endings are mixed in the working tree.** Keep each file's own ending, and never mix endings inside one file (Unity warns about it).
  - **CRLF:** `CHANGELOG.md`, the `Brief*.txt` files, and these code files:
    - `Client/Render/BuildingRenderer.cs`, `CharacterAnimator.cs` and `EffectBatch.cs`;
    - `Client/UI/HudUI.cs`, `MenuUI.cs` and `UI.cs`;
    - `Client/World/LocalPlayer.cs`;
    - `Shared/Net/MessageFactory.cs` and `MessagesC2S.cs`;
    - the shaders `Sprite.shader` and `World.shader`;
    - the server's `GameServer.cs`, `Instance.Abilities.cs` and `Instance.Interest.cs`;
    - the `.bat` files.
  - **LF:** nearly everything else.
  - **The repository stores LF** (`.gitattributes`). Git's "LF will be replaced by CRLF" warnings are harmless.
  - **CRs can hide.** Git Bash's `sed` and `grep` hide CR characters, so check with a byte count if unsure. An editor that rewrites a whole file may change its endings.
- **Git Bash mangles arguments that start with `/`.** It turns them into Windows paths when passing them to Windows programs (`/settime` becomes a path). Set `MSYS_NO_PATHCONV=1` for those commands.
- **Water counts as walkable.** Code that means "dry land" must also check `!Liquid`. That includes building placement, the shore overlays in `ChunkMeshBuilder` and `TileMap.Land`, and any new "can stand or build here" check.
- **Hitbox changes need a protocol bump.** Build 28 forgot one, and Build 29 made up for it.
- **Generator changes reset saved worlds.** Bumping `WorldGenerator.Version` drops every server's saved terrain edits and building damage the next time it starts, the designer's included. That is by design, and the CHANGELOG says so each time.
- **Protocol bumps lock out older clients.** The designer has to play the new client build.
- **Baked art only updates when Unity imports.** After copying art, run the Unity build (or open the editor) before committing, or the baked assets will be missing or stale.
- **Positions in test notes are for seed 12345.** The designer's realms ("Ashfall Vale" and "Gravemoor") have random seeds, so their worlds look different.
- **The README's build number has gone stale before.** It said Build 7 until Build 30. Update it with each build.
- **The GitHub CLI (`gh`) isn't installed.** Plain `git push` works through Git Credential Manager.

## 11. History so far

`CHANGELOG.md` has the details of every build. In short:

| Builds | What happened |
|---|---|
| 0 | First playable version, built to `Brief.txt`: networking, accounts, realms, five factions, combat with three weapon types, stats, loot, world generation, buildings with interiors, and the Doom-style interface |
| 1–2 | Fixes and features from `Brief2.txt` and `Brief3.txt`: the build number, camera reset, corpses instead of bags for enemy loot, waking up in the medic building, factions refilling their population, buildings that can be destroyed |
| 3 | The world art pipeline: block and building models, textured ground with blended edges, template exporters |
| 4–7 | The Wicked's player art and armour dye on white clothing. Faction 1 becomes The Wicked of West Wood, with red grass and pines. Blended ground textures. |
| 8–10 | Bigger trees, rough rock and textured walls, ruin wall pieces, black fog with the `/fog` command, gravel roads that blend into the ground around them |
| 11–14 | Smaller hitboxes for thin props, thinner tree trunks, undergrowth bushes, boulder packs. Keeps and bosses removed from bases, and a new rule for wiping out a faction. |
| 15–17 | Villages built from the art agent's models, animated flames and glow. A gloomy daylight look was tried, then switched off. |
| 18–20 | The Wicked's neighbourhood, laid out after the art agent's street preview. Water outlines and animation. Faction people switched off (Build 19). Two houses per house model, cars, path-edge shading, and windows lit by night. |
| 21–25 | Plain bloom, then contact shadows under props and their tuning |
| 26 | Only West Wood: the other biomes and the Hollow switched off |
| 27 | The woods round the neighbourhood thin out gradually |
| 28 | Natural shores near the neighbourhood, smaller prop hitboxes, two more cars, the hideout in place of abandoned houses, rare ruins, and `WINDOW_LIGHTS.md` |
| 29 | Wading at half speed. All enemies switched off behind the `Creatures` list. Protocol 14. |
| 30 | The wading sink snaps instead of easing |
| 31 | Two more parked vehicles, a Dodge D150 and a Chevrolet Monte Carlo |
| 32 | Reversed player swipe, neutral level 1 Stray Dogs, Wicked v08 firearm and spell poses, Hillbilly Hut warnings. Protocol 15. |
| 33 | Wicked v09 pistol tilt, right-handed quick bolt and distinct spell charge and release effects |
| 34 | Footprint-matched furnished houses, crows, a leak, enemy remains, black Wicked v10 animations and equipped weapons in protocol 16. Generator 15. |
| 35 | Textured 3D remains and articulated crows, worn interiors, no planters, Wicked v11 north-facing charged release. |
| 36 | House walls meet the void, plain exit sills, butchered remains and white-eyed crows. |
| 37 | Moving actions, pistol aim, dog motion, shallow player wading, CRT static, corner joins, crow flight and F3 admin test keys. |
| 38 | Grounded satchel, dark dog with soft edge, shared walking phase, lateral axe swing and occasional Wicked idle. |
| 39 | West Wood neighbours and Peons, sustained casting, six standing poses, horizontal axe effect, closer zoom and original stray without an outline. Protocol 17. |
| 40 | Original Build 38 axe frames, larger cloth loot sack, West Wood house visits and civilian firearms. F12 in F3 compares mirrored and directional civilian sprites. Protocol 18. |
| 41 | West Wood CRT console, personal cartridge slot and Jumpy Coupe. Protocol 19. |
| 42 | 3D Jumpy Coupe with the original garage cars, selectable locations and music. F1 hides the HUD and H opens help. |
| 43 | CRT character fade, Jumpy Coupe traffic, black van, driving motion, menu sounds, control strip and scenery range. |
| 44 | Suburbia uses the original JumpyCoupe.mp3. The exporter copies it into the existing Suburb resource slot. |
| 45 | All 21 garage cars use the original paint masks. Keep garage IDs stable for saved colours and ownership. |
| 46 | Mine impacts detonate the car and the struck mine. VideoConsole.Running drives input and simulation from Play. OnScreen only controls the help strip at the end of the pan. |
| 47 | Cube Fall adds cartridge 73, held steering, local records and skins. Protocol 20, generator 15. |
| 48 | Cube Fall square contacts, tipping at the lip, Cubes menu, rare rainbow finishes and zone 10 / 20 / 60 trophies. |
| 49 | Cube Fall spawns platforms at the visible edge and leaves the exit clear once the cube reaches it. |
| 50 | Original Cube Fall Hell sprites, pulsing floor colours and rising particles. Select decorations once per platform with a separate random generator. |
| 51 | Cube Fall renders the original coin prefab’s 52 cubes on the CRT. Pixels.bytes ends with the 8 × 8 coin material grid. |
| 81 | The Cube Fall ending leaves the outdoor reward for players to discover. Protocol 26, generator 15. |
| 82 | WebGL releases distant terrain meshes and has a larger heap. Protocol 26, generator 15. |
| 83 | Active ability gear, passive chains and retired hats. Protocol 27, generator 15. |
| 84 | Nine character stats, revised health, damage, timing and recovery. Protocol 28, generator 15. |
| 85 | Moving swipes, hit reactions, enemy attacks, timed reloads and two car wrecks. Protocol 29, generator 15. |
| 86 | Keep attack wind-up crouches local to each sprite. Protocol 29, generator 15. |
| 87 | Walking aim cap, textured attack areas, blade trails and tracers. Protocol 29, generator 15. |
| 88 | West reload poses, pointed lunge and close melee trails. Protocol 29, generator 15. |
| 89 | Creature scratch, downward rake and bite effects with distinct server hit areas. Protocol 29, generator 15. |
| 90 | Attacker-relative rake, textured particles and wound and death effects. Protocol 29, generator 15. |
| 91 | Overhead rake, point-filtered world particles and instant blood pools. Protocol 29, generator 15. |
| 92 | Animated charged orbs and tapered trails. Protocol 29, generator 15. |
| 93 | Twelve death splatters and four smaller impact marks. Protocol 29, generator 15. |
| 138 | Painted highlights and shadows over the three loot renders. Protocol 39, generator 15. |
| 137 | Re-rendered loot emblems with directional lighting and full colour. Protocol 39, generator 15. |
| 136 | Muted loot emblems with softer highlights. Protocol 39, generator 15. |
| 135 | Shaded empty sockets and 64px loot seals in separate HUD textures. Protocol 39, generator 15. |
| 134 | Loot sources, revision-checked choices, inventory artwork, retail storage and Wicked revival kits. Interior daylight gives way to a central lamp. Protocol 39, generator 15. |
| 133 | Both illustrated cartridge icons are part of the offline icon renderer. Protocol 38, generator 15. |
| 132 | Retail item artwork complete. Designer reports published icon coverage. See [illustrated production notes](Designs/ItemIcons.md). Protocol 38, generator 15. |
| 131 | Minor wear on the Threadbare Charcoal Robe icon. Protocol 38, generator 15. |
| 130 | T3–T5 retail melee icons and simpler T0–T2 robes. Protocol 38, generator 15. |
| 129 | Five new icons, dark retail robes and outlined equipment tiers. Protocol 38, generator 15. |
| 128 | Three 32×32 inventory icons. Designer catalogue and previews read the same numbered PNGs as the client. Protocol 38, generator 15. |
| 127 | Six-colour health and weapon bars, sharper reduced-resolution type, raised portrait frame and integrated skull shading. Protocol 38, generator 15. |
| 126 | Synchronised portrait glance, static screaming skull and a continuous lower rail. Protocol 38, generator 15. |
| 125 | Optional 87.5% UI resolution, divided stat tooltips, training progress on hover and quieter portrait motion with distinct health colours. Protocol 38, generator 15. |
| 124 | Stepped portrait reactions, death skull, thorn frame, inventory popup and type lighting. Protocol 38, generator 15. |
| 123 | West Wood HUD, revised portrait and visible weapon training. Protocol 38, generator 15. |
| 122 | Wicked status panel, portrait and typography. Protocol 38, generator 15. |
| 121 | Robe names and house labels. Protocol 38, generator 15. |
| 120 | Vanish, Fear and Blind I–II. Protocol 38, generator 15. |
| 119 | Tiered Shift abilities, gem-set chain bonuses and robe progression. Protocol 37, generator 15. |
| 118 | West Wood loot, melee damage, robes, stat chains and grouped drop odds. Protocol 37, generator 15. |
| 117 | Enlarged Rat render and separate sinister appearance pass. Protocol 37, generator 15. |
| 116 | Re-proportioned the Rat at native resolution. Protocol 37, generator 15. |
| 115 | Alternating melee cuts, full dash animation and a wild Rat with Skitter. Protocol 37, generator 15. |
| 114 | Deeper red special warnings with a dark outline and bright seam. Protocol 36, generator 15. |
| 113 | Orange melee, bright red special warnings and individual edge details. Protocol 36, generator 15. |
| 112 | Blood-red ordinary melee warnings. Special attacks retain red-orange. Protocol 36, generator 15. |
| 111 | Melee warnings, anticipated movement, advancing strikes and seven combat movement patterns. Protocol 36, generator 15. |
| 110 | Independent damage ranges per NPC special. Maggot Toxic Spit deals 36–40. Protocol 35, generator 15. |
| 109 | Blank gear templates, name-only ability drops and a new Maggot appearance. Protocol 35, generator 15. |
| 108 | Re-rendered Maggot at native pixel density and realigned its effects. Protocol 35, generator 15. |
| 107 | Faster Toxic Spit cast, matching mouth and projectile glow, and revised impact. Protocol 35, generator 15. |
| 106 | Lower Maggot silhouette and Toxic Spit trail, particles and smaller hit radius. Protocol 34, generator 15. |
| 105 | Single landing circle for Toxic Spit, smaller shaded Maggot and contact shadow. Protocol 33, generator 15. |
| 104 | Maggot, toxic spit and retail designer support. Protocol 32, generator 15. |
| 103 | Tapered melee swipes at 80% reach and a visible range readout in the designer. Protocol 31, generator 15. |
| 102 | Live weapon and NPC DPS estimates in the designer. Protocol 31, generator 15. |
| 101 | Removed temporary starter items and added custom item deletion with undo and retired IDs. Protocol 31, generator 15. |
| 100 | Creation-only Tier 0 gear, faction assignments, melee dashes and charged casts at T1. Protocol 31, generator 15. |
| 99 | Level-correlated NPC ranges and preferred HP and XP preview. Protocol 30, generator 15. |
| 98 | NPC stat ranges and individual sizes on spawn. Protocol 30, generator 15. |
| 97 | Empty loot catalogue, shared base tables and individual drops. Protocol 29, generator 15. |
| 96 | All NPCs in the designer, resident variants and service roles. Protocol 29, generator 15. |
| 95 | Retail filter and per-design labels in the local editor. Protocol 29, generator 15. |
| 94 | Local enemy and item designer, editable specials and bonus drops. Protocol 29, generator 15. |
| 80 | More forgiving close dodges on the final Cube Fall facility floor. Protocol 26, generator 15. |
| 79 | Hunter poses follow the actual lunge cycle in Cube Fall. Protocol 25, generator 15. |
| 78 | More directional details in the facility on all five floors. Protocol 25, generator 15. |
| 77 | Darkened the fifth-floor bloodstain and softened its highlights. Protocol 25, generator 15. |
| 76 | Fifth-floor bloodstains replace the footprints. Protocol 25, generator 15. |
| 75 | Extra waiting hall clock and directional window figures. Protocol 25, generator 15. |
| 74 | Extended Cube Fall hatch landing time and direct exit bearing on the waiting hall clocks. Protocol 25, generator 15. |
| 73 | Progressive Cube Fall mazes, environmental clues and a rescaled F3 map. Protocol 25, generator 15. |
| 72 | Outdoor cube can leave the village and has 250 HP. Protocol 24, generator 15. |
| 71 | West Wood through the CRT, 300 HP cube and provisional trophy in practice. Protocol 24, generator 15. |
| 70 | Cube Fall F3 + 8 final hole preview. Protocol 24, generator 15. |
| 69 | Cube Fall shoreline reflections and F3 + 7 exit-room practice. Protocol 24, generator 15. |
| 68 | Cube Fall side entrances and F3 floor map. Protocol 24, generator 15. |
| 67 | Cube Fall passage occlusion and pursuer entrances. Protocol 24, generator 15. |
| 66 | Cube Fall doorway collision, entry pan, three pursuer forms and subtle route clues. Protocol 24, generator 15. |
| 65 | Cube Fall menu and normal 2D area play sound effects only. |
| 64 | Cube Fall depth occlusion, five sets of obstacles and hidden route sound edits. Protocol 23, generator 15. |
| 63 | Cube Fall platform shutter, physical doors, looping concourses and ambient edits. Protocol 22, generator 15. |
| 62 | Cube Fall F3 + 6 developer run and unlimited outdoor survival. Protocol 21, generator 15. |
| 61 | Cube Fall service hatch, procedural facility, pursuit and shared West Wood ending. Protocol 21, generator 15. |
| 60 | Jumpy Coupe uses the Arrow colour overlay for both trim and alpha when repainted. Its stock texture is offset. |
| 59 | Harder 3D descent from zone 103. Test diagonal travel at zone 115 when changing slot size, recovery, or speed. |
| 58 | Dimension 3 keeps its two introductory decks, then ramps speed and shortens recovery through zone 117. |
| 57 | 3D retries exit practice and start a fresh scored 2D run at level 0 (visible zone 1). |
| 56 | Admin F3 + 3 opens Cube Fall 3D practice without crediting progress. |
| 55 | Cube Fall switches to 3D at zone 101. Only Records reveals the fourth trophy. |
| 54 | Cube Fall blends major palettes and unlocks a hidden broadcast after zone 100. |
| 53 | Cube Fall pickups are now 13 pixels across. |
| 52 | Cube Fall level pickups render at 14 pixels across. Menu and HUD coins stay at 16. |

## 12. What is likely next

Everything here waits on the designer's word.

- **Enemies one at a time,** as their art is finished (§6).
- **More house models.** The neighbourhood grows by itself once each is registered (§7.4).
- **Working buildings back in the neighbourhood:** the medic, hall, workshop and quartermaster, when the designer asks. Their Build 15 models exist.
- **The other biomes, factions, faction people and the Hollow,** as their art is made.
- **Ruins becoming dungeon entrances.** That is why they are rare.
- **The art packs not yet in the game** (§7.5), if the designer wants them.
- **Quests.** Jaw Collection grants 30 XP via AddXp after the five-for-five exchange succeeds. Keep XP off the quest card. The quest is one per character.
- **Item stats.** `Brief2.txt` says the designer will give a full rundown of every item's stats.
- **Release work for Xbox 360**, listed in the README's "Status and caveats".


### Wilderness music (shelved)

Build 164 removed wilderness music. The previous player and Unity assets are stored outside Assets in HotW-Client/tools/DeferredMusic. Keep the biome byte for protocol compatibility. The notes below describe the parked implementation.

Protocol 47 adds a biome byte after TeleportSeq in PlayerState. Send WorldLayout.BiomeAt for the player's position. The client checks the local room, zone, life state and console before counting eligible travel time. Never infer the biome from a player's faction or a road tile.

Add clip paths relative to Resources/HotW/Music in WildernessMusic.Tracks for the matching biome. Use the existing WestWood list as an example. Keep village and cartridge music separate. The first track starts after 50 to 140 seconds outdoors. Leave 210 to 450 seconds between tracks and avoid immediate repeats when there is a choice. The mix falls away over the last seven tiles before a zone and stops on entry.
