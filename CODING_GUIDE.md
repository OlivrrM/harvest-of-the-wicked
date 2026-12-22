# Harvest of the Wicked: guide for the coding agent

This is for the AI agent taking over the code of Harvest of the Wicked. It covers:
- what the game is and where it stands;
- the designer's standing rules;
- how the code fits together;
- how to build, run and test it;
- how art arrives from the art agent;
- what is likely to come next.

It was last brought up to date at **Build 30** (22 December 2026). When something here goes out of date, fix it in the same change.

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
| Version numbers | Build 30 (`BuildInfo.Build`), protocol 14 (`Protocol.Version`), world generator 14 (`WorldGenerator.Version`). |
| Repository | `github.com/OlivrrM/harvest-of-the-wicked`. It is public, on branch `main`, with no licence file. |
| Who does what | **The designer** owns the project, decides everything and plays every build. **An AI art agent** makes the art in a local workspace that isn't tracked by git. **You** write the code, bring the art into the game and keep up the specs the art agent works to. |

### Where the game stands

The designer is in an **art-first phase**. They are getting the art right for faction 1, The Wicked, and its biome, West Wood, and they bring gameplay back only once it has finished art. So today:

- The whole map is West Wood, with The Wicked's neighbourhood in the middle. The neighbourhood is an American-suburb street of the art agent's houses, fenced front gardens, cars, bins and burn barrels.
- Switched off, but not deleted:
  - the other four biomes and their faction bases;
  - all faction people (guards, riflemen, mystics, vendors and bosses);
  - the Hollow (its blight, lair and creatures);
  - every enemy creature.
- Abandoned houses in the woods use the art agent's boarded-up hillbilly hideout. About three ruins per map are kept on purpose as future dungeon entrances.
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
  - 2 frames per action;
  - the sprites' 50% alpha cut-out (the designer turned down smooth blending);
  - the camera's angles.
- **You support the art; you don't make it.** The designer accepts only art that matches their vision, and the art agent makes it. Your part is the pipelines, the specs and fitting the art into the game.
  - Don't build a sprite baker unless asked.
  - The placeholders the code already generates are fine as they are.

### Decisions already made (don't undo them)

| Topic | What was decided |
|---|---|
| Wading | A character snaps half under the water the moment they start wading and snaps back the moment they leave, with no easing (Build 30). Easing made them look sunk into the ground after stepping onto land. |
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

### Other limits

- **Client and server must simulate alike.** The client predicts its own movement with the same `PlayerSim` and `Collision` code the server runs. Any change to movement, speed or hitboxes therefore changes prediction, and needs a protocol bump (§9).
- **The UI is IMGUI** (`OnGUI`). It is plain on purpose: the brief says the UI isn't decided yet.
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
  | `.Abilities` | Chain abilities |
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
  8. the abandoned houses ("wild houses").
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
  | `EntityViews`, `CharacterAnimator` | Billboard sprites with armour dye, hats and the wading sink; which frame to show |
  | `SpriteLibrary`, `SpriteSet`, `PlaceholderArt` | Finding a sprite set, and generating placeholders |
  | `CameraRig` | Orthographic camera looking down at 45°, rotated with Q and E. Don't change it unless asked. |

- **Shaders** (`Resources/HotW/Shaders/`):
  - `WorldArt`: all textured world geometry;
  - `World`: the fallback without textures;
  - `Sprite`;
  - `Effect`, `EffectAdd`, `EffectFire`;
  - `FlameSprite`, `ContactShadow`, `Bloom`.
- **`UI/`:** `HudUI` (the Doom-style status panel), `MenuUI` and the `UI` helpers.
- **`AutoPilot.cs`:** `-hotw-autoplay` wanders and fights, for automated runs.

### 5.6 Editor tools (the HotW menu in Unity)

- **Setup Project** applies the player settings, adds the controller axes and creates the scene.
- **Build** makes Windows, Linux, Mac, Android, WebGL or Xbox 360 builds.
- **Art** has three items: Export Placeholder Sprite Sheets, Export World Model Templates and Reimport World Art.
- **Importers run automatically:**
  - `SpriteSheetTools.cs` handles PNGs in `Art/Sheets`, making `Resources/HotW/SpriteSets/<name>.asset`.
  - `WorldArtTools.cs` handles models and textures in `Art/World`, making `Resources/HotW/WorldArt/...` assets.

  Tuning settings live on those assets (scale, turns, sun shading, animation timings) and survive re-importing.

## 6. What is switched off, and how it comes back

### Settings

These settings are in `GameplayConfig`, in `HotW-Server/src/HotW.Server/Core/ServerConfig.cs`:

| Setting | Default | While it is off | To bring it back |
|---|---|---|---|
| `OtherBiomes` | `false` | The whole map is West Wood. There are no other bases and no Hollow blight or lair, and every faction starts in the neighbourhood. | Set it to `true`. Worlds are regenerated, so saved tile edits are dropped. |
| `FactionNpcs` | `false` | No guards, riflemen, mystics, vendors or bosses, so there is no trading. Populations never drain. | Set it to `true`. |
| `Creatures` | empty | No pests or Hollow creatures spawn. An admin's `/spawn` still works. | List names or sprite keys, such as `"Thicket Rat"` or `"rat_b1"`. Names that match nothing are logged at start-up. |
| `BaseWalls` | `false` | Bases have no walls. | Set it to `true`. Worlds are regenerated. |

West Wood's creatures are:

| Creature | Sprite key |
|---|---|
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

- **The neighbourhood has only houses.** There is no medic, sawmill, workshop, quartermaster or hall, so dead Wicked wake up on the main street. The art agent's models of these buildings have been in `Art/World/WestWood/` since Build 15. Bringing them back is work in `WorldGenerator.Suburb.cs`, and only when the designer asks.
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

**Cars** (`WorldArt.PickScenery`): the generator alternates the C1500 and the Camry (`Scenery.SecondModel`). About half the cars, chosen by where they stand, become the Cherokee or the Mustang instead.

**Buildings** (`WorldArt.ResolveBuilding`):
- **Modelled houses** use their `HouseStyle` model, turned to face their door, never mirrored.
- **Abandoned houses** (no faction, kind House) use `westwood_hideout`, with `_east` and `_west` versions for doors on those sides (`WorldArt.Hideout`). If that art is missing, the generic house is used.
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

As of Build 30 these packs exist, but the designer hasn't asked for any of them. Don't add them until asked.

| Pack | What it is |
|---|---|
| `Stray_Dog_v01.zip` | A stray dog sprite sheet (`stray_dog.png`) and its source. There is no stray dog creature in the code. |
| `HollowWarnings/` | Three warning props (scarecrow, carcass rack, mannequin) meant to stand beside the isolated hideouts, which the art agent calls "Black Hollow" houses. |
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
- **Places to look on seed 12345 with generator 14.** These move whenever the generator changes; find new ones on a rendered map (§8.6).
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
- `--hunt` has nothing to hunt while no creatures spawn, unless you `/spawn` some.
- `Program.cs` lists every option.

### 8.9 Admin commands that help with testing

| Command | What it does |
|---|---|
| `/tp <x> <z>` | Teleport |
| `/settime <day\|dusk\|night\|fullmoon\|seconds>` | Move the clock forward |
| `/spawn <type name or id> [count]` | Spawn a creature (`/types` lists them) |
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

## 12. What is likely next

Everything here waits on the designer's word.

- **Enemies one at a time,** as their art is finished (§6).
- **More house models.** The neighbourhood grows by itself once each is registered (§7.4).
- **Working buildings back in the neighbourhood:** the medic, sawmill, hall, workshop and quartermaster, when the designer asks. Their Build 15 models exist.
- **The other biomes, factions, faction people and the Hollow,** as their art is made.
- **Ruins becoming dungeon entrances.** That is why they are rare.
- **The art packs not yet in the game** (§7.5), if the designer wants them.
- **Quests.** `Brief3.txt` says they will be discussed later.
- **Item stats.** `Brief2.txt` says the designer will give a full rundown of every item's stats.
- **Release work for Xbox 360**, listed in the README's "Status and caveats".
