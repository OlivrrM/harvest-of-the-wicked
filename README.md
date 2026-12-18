# Harvest of the Wicked

A top-down roguelike MMO RPG built to the design in `Brief.txt` and the follow-ups `Brief2.txt` and `Brief3.txt`.

The current build is **Build 3**. The game shows the build at the top left of the screen. `CHANGELOG.md` lists what changed in each build and the choices to review.

| Folder | What it is |
|---|---|
| `HotW-Client/` | Unity 5.4.1f1 project: the game client and editor tools. |
| `HotW-Client/Assets/HotW/Shared/` | Game rules, protocol and data shared by client and server (C# 4 / .NET 3.5). |
| `HotW-Server/src/HotW.Server/` | Authoritative dedicated server (.NET 8). It compiles the Shared folder in directly. |
| `HotW-Server/tools/HotW.Bot/` | Headless bot client for load and regression tests. |

## Running it

### 1. Server
```
cd HotW-Server
dotnet build src/HotW.Server
dotnet src/HotW.Server/bin/Debug/net8.0/HotW.Server.dll [--config server.json] [--headless] [--debug] [--stop-after <seconds>]
```
- The first run writes `server.json` into the working directory. It sets ports, realms ("instances"), admins and every gameplay timer.
- Game data is saved under `data/`.
- Players connect on TCP port 7777; WebGL (browser) clients use WebSocket port 7778.
- The first account created becomes admin. You can also list admins in `AdminUsernames`.
- Type `help` in the server console for its commands (status, kick, ban, reset a realm, and so on).
- `--render-map out.png --seed N` renders a generated world to an image.

### 2. Client
1. Open `HotW-Client` in Unity 5.4.1f1.
2. Run **HotW > Setup Project** once. It applies the player settings, adds the controller axes and creates `Scenes/Main.unity`.
3. Press Play, or use **HotW > Build > Windows / Linux / Mac / Android / WebGL / Xbox 360**. Builds go to `HotW-Client/Builds/<platform>`.

The client builds itself at runtime, so the scene stays nearly empty. Connect to `127.0.0.1`, create an account, pick a realm, create a character and enter.

To build from the command line, run `HotW-Client/tools/unity-batch.sh HotW.EditorTools.BuildTools.BuildWindows`.

> **Unity 5.4.1 crash on this machine:** the editor crashes about 7 seconds after it starts in batch mode. The cause is its built-in web services, which use an old TLS stack. The script avoids this by pointing `HTTP_PROXY` and `HTTPS_PROXY` at a dead address. If the editor GUI also crashes shortly after opening, launch it the same way.

### Client command-line options (for testing)
`-hotw-host H -hotw-port P -hotw-ws -hotw-user U -hotw-pass P -hotw-autologin -hotw-instance N -hotw-autocreate -hotw-autoplay -hotw-cmd "/settime day;/give Iron Longsword" -hotw-shot out.png -hotw-shots N -hotw-shot-every S -hotw-quit-after S -hotw-yaw DEG -hotw-debug`

`-hotw-autocreate` creates the character if needed and enters the world. `-hotw-autoplay` hands control to a simple AI pilot that wanders and fights pests.

## Controls
| Action | Keyboard / mouse | Controller |
|---|---|---|
| Move | WASD | Left stick |
| Face / aim | Mouse | Right stick |
| Attack (swipe / shoot / bolt) | Left click | RT |
| Melee dash / aim a gun / cast | Right click | LT |
| Pistol whip (empty gun) | V, or left click | X |
| Chain ability (tier 5+ chains) | Space | Y |
| Rotate camera | Q / E | LB / RB |
| Reset camera angle | X | Right stick click |
| Zoom | Mouse wheel (not over the chat) | |
| Interact (doors, vendors, bags, remains) | F | |
| Use inventory slot (lumber builds; click to place) | 1-9 | |
| Show all bags | B | Back |
| Move, equip or drop items | Drag; right click to use or equip | |
| Chat / commands | Enter or `/`; mouse wheel over the chat scrolls back | |
| Help, debug overlay, menu | H or F1, F3, Esc | |

Players can type `/help` in chat. Admins also get `/give`, `/equip`, `/spawn`, `/settime day|night|fullmoon`, `/level`, `/tp`, `/god`, `/reset` and others. For testing there are also:
- `/die`: die on the spot;
- `/tpb medic`: go to one of your faction's buildings;
- `/buildinghp 40`: set the nearest building's health;
- `/place <item> <dx> <dz>`: put a wall, door or torch beside you.

`/settime` moves the server clock forward, so timers such as building repair can finish early.

## Art

For a complete brief for whoever makes the art, see `ART_GUIDE.md`. It covers the art direction, how the game shows art, the exact file formats and naming rules, and how to check art in the game.

All art is still generated placeholder, and it comes in two kinds. Both can be replaced one piece at a time by saving files into a folder; anything you haven't made keeps its placeholder.
- **Sprites:** characters, creatures, loot, hats and item icons. These are pre-rendered or painted PNG sheets (see below).
- **World:** blocks (walls, trees, doors, beds and so on) and buildings as low-poly models, and the ground as tiling textures (see **World art** below). Fire, sparks and bullets are still drawn by code.

### Every sprite and its file name
Faction numbers: 1 Verdant Kin, 2 Ashborn, 3 Frostbound, 4 Mirefolk, 5 Dunewalkers. Each faction's biome has the same number.

| What | File names | Notes |
|---|---|---|
| Players | `player_1` to `player_5` | Directional (8 columns). Add an optional clothing mask, `player_1_mask`, for the armour colour. |
| Faction people | `guard_N`, `rifleman_N`, `mystic_N`, `sawyer_N`, `carpenter_N`, `quartermaster_N`, `elder_N` | N is the faction. Without `_N`, for example `guard`, one sheet serves all five factions. |
| Faction leaders | `boss_1` to `boss_5` | |
| The Hollow | `husk`, `hollowgunner`, `hollowseer`, `hollowking` | |
| Pests | `rat`, `ghoul`, `bat`, `wisp`, `werewolf`, `moonwitch` | Every biome's pests use these, tinted with the biome's colour. `rat_b3` gives biome 3's rat-type pest its own art. |
| Loot | `lootbag` for player drops, `corpse` for enemy remains | Only the Stand row is ever shown. |
| Hats | `hat_melee_1` to `hat_orb_10`, i.e. `hat_<melee/firearm/orb>_<tier>` | Different layout; see below. |
| Item icons | `Assets/HotW/Resources/HotW/ItemIcons/<item number>.png` | Optional. The admin command `/items` lists item numbers. |

### Replacing a sprite
1. Run **HotW > Art > Export Placeholder Sprite Sheets**. It writes one PNG template for every sprite in the game to `Assets/HotW/Art/Templates`.
2. Paint over a template, at any cell size, and save it into `Assets/HotW/Art/Sheets` with the same name. It imports automatically:
   - **Rows, top to bottom:** Stand, Walk, Firearm, Melee, Orb, then the optional Dash and Cast rows. A sheet has 5 or 7 rows. An empty Dash row falls back to Melee, and an empty Cast row falls back to Orb.
   - **Columns:** each action has 2 frames. Player sheets are directional: file names that start with `player` or end in `_dir` have 8 columns (Down 0/1, Up 0/1, Left 0/1, Right 0/1). All other sheets have 2.
   - **Naming:** `guard_3.png` is the faction-3 variant of the guard; `guard.png` applies to every faction. Anything without a sheet keeps its generated placeholder.
   - **Scale:** one cell equals one tile in height. Pivot is bottom-centre, with point filtering.
3. The importer creates or updates `Assets/HotW/Resources/HotW/SpriteSets/<name>.asset`. Select it to adjust animation timing and scale:
   - stand frame time and the low-HP speed-up;
   - walk stride;
   - shot and aim-hold times;
   - melee ready and swing portions of the cooldown;
   - dash start time;
   - bolt and cast-release times.
   Re-importing the PNG keeps these values.
4. **Clothing masks (armour colour):** add `player_1_mask.png` next to `player_1.png`. It must be the same size and layout as the sheet:
   - red pixels mark the clothing, whose hue the worn armour shifts;
   - in every cell, one or two green pixels sit just above the top centre of the head, where the hat goes;
   - everything else is black.
   The export writes a mask template for every player sheet. A player sheet without a mask shows no armour colour, and hats sit at a default height.
5. **Hats:** `hat_<melee|firearm|orb>_<tier>.png`, for example `hat_orb_3.png` (the item's art key). Each is one row of 4 square cells, Down, Up, Left and Right, each as big as a character cell. The point that rests on the head is the middle of the cell's width, a quarter of the way up from its bottom. The export writes all 30 hat templates.
6. **Item icons** are plain square images; the inventory scales them to fit its slots.

`Art/Sheets/rat.png` is a copy of the placeholder, there as a worked example of this pipeline. You can delete it.

### World art
World art goes in `Assets/HotW/Art/World`. Subfolders are fine, but every file name must be unique. With no world art at all, the world looks exactly as it does now.

**Getting started**
1. Run **HotW > Art > Export World Model Templates**. It writes these into `Assets/HotW/Art/WorldTemplates`:
   - an OBJ model of every block, wall piece and building, at the size, position and facing the game expects;
   - `world.png`, the colour palette they all use, plus `world_mask.png` and `world.mtl`;
   - a `ground_*.png` for every ground.
2. Model over a template and save the model and its texture into `Assets/HotW/Art/World`, named as below. FBX is best; OBJ works too. It imports automatically, and the Console reports its size in tiles.
3. If needed, adjust it on its asset in `Assets/HotW/Resources/HotW/WorldArt/Models/<name>.asset` (see **Settings** below).
4. F3 in the game shows how many world models and ground textures loaded.

**Rules for every model**
- **Size and origin:** 1 unit is 1 tile. The origin is the centre of the tile on the ground; for a building, the centre of its footprint.
- **Facing:** north (+z) is the top of the screen at the starting camera angle, so the side facing the camera is south.
- **Textures:**
  - Pixels are shown sharp: no smoothing and no mipmaps, at any size.
  - All world textures are packed into one atlas of at most 4096 × 4096.
  - Pixels below 50% alpha are cut out, which suits leaves and fences.
- **Which texture:** `name.png` is used for `name.fbx`. Without one, the name is shortened one `_part` at a time (`basewall_corner_2` → `basewall_corner` → `basewall`), and then `world.png` is used: one texture page shared by everything, as on the PS1.
- **Masks:** `<texture>_mask.png`, the same size as the texture:
  - red shows the owner's faction colour, on base walls, buildings, placed walls, doors and torches, lampposts and beds;
  - green glows in the dark.
  The exported templates use flat palette colours and mark only glowing parts, so paint red yourself where faction colour belongs.
- **Shading:** the game shades models with a fixed sun: sides darker than tops, and darker near the ground. Vertex colours are multiplied in. Turn **Sun Shading** off on a model if its lighting is painted in.
- **Size budget:**
  - Keep blocks to PS1 scale, from tens to a few hundred triangles; a 16 × 16-tile chunk is drawn in one go.
  - The most any one model may have is 30,000 vertices.

**Block models**

| File name | What it is | How it is placed |
|---|---|---|
| `tree`, `boulder`, `stump`, `crate`, `rubble` | Props | A random quarter turn for variety |
| `stonewall`, `lumberwall`, `basewall`, `buildingwall`, `interiorwall`, `crackedwall`, `metalwall`, `hedge` | Walls | The plain name fits every case. Optional pieces are turned to fit their neighbours: `_post` (alone), `_end` (joins north), `_straight` (north to south), `_corner` (north and east), `_tee` (north, east and south) and `_cross`. |
| `door` | A placed door | Made running east to west between walls; turned to fit its wall |
| `bed` | A bed | Head to the north; turned so the head is against its wall |
| `buildingdoor` | The door tile of a building that has no model | Outside facing south |
| `torch`, `lamppost`, `table`, `sawbench`, `pillar`, `interiorexit` | Other blocks | As made |

Add an ending for versions; the most specific one that exists is used:
- `_<faction>` for one faction, such as `basewall_2` (faction numbers above; the Hollow is 7);
- `_<ground>` for one ground, such as `tree_snow` for trees growing on snow;
- `_v2`, `_v3` and so on for variants, picked at random per tile, such as `tree_v2`.

**Buildings**

A building model replaces the building's walls and roof. It chars as the building burns, and flames sit on its top. When the building is destroyed, its rubble tiles show instead.

| Kind | Footprint (x by z tiles) |
|---|---|
| `keep` (door always south) | 10 × 7 |
| `hall` | 8 × 6 |
| `sawmill`, `medic` | 7 × 5 |
| `workshop`, `quartermaster` | 6 × 5 |
| `house` | 5 × 4 |

- **`building_<kind>`:** made with its door in the middle of the south side; for even widths, the door is the tile just east of the middle. South doors use it as made; north doors use it mirrored front to back.
- **`building_<kind>_end`:** the same building with its door on a short side, made facing south, so its footprint is z by x. East doors use it turned; west doors use it turned and mirrored.
- **`_north`, `_east`, `_west` (optional):** models made already facing that side, used as they are instead of a mirrored or turned copy. Use them for lettering or other details that mustn't mirror.
- **`_<faction>` endings** work here too, such as `building_house_3` or `building_house_end_3`. Abandoned houses have no faction.

**Ground**
- **Textures:** `ground_<name>.png` for `grass`, `dirt`, `sand`, `snow`, `ash`, `mud`, `blight`, `stone`, `woodfloor`, `water` and `road`. Each covers 32 pixels per tile by default and should tile seamlessly.
- **Edges:** where two grounds meet, the higher priority spills over the lower one with a ragged edge.
  - `ground_blend.png`, a greyscale image, shapes that edge; without one, the game uses its own noise.
  - Natural grounds blend. Roads, paving, floors and water keep straight edges.
  - Default priority, lowest first: dirt, mud, sand, ash, grass, snow, blight, road, stone, wood floor.
- **Settings:** Priority, Blend Edges and Tiles Across are on each `Assets/HotW/Resources/HotW/WorldArt/Ground/<name>.asset`.

**Settings on a model's asset** (kept when the model is re-imported)

| Setting | Use it when |
|---|---|
| Scale, Offset | The model came in the wrong size or position (the Console line gives its size in tiles) |
| Quarter Turns | It faces the wrong way |
| Mirror X | It came in back to front |
| Flip Faces | It came in inside out: you see the far walls through the near ones |
| Turn | Random quarter turns: Auto (props only), Random (always) or Fixed (never) |
| Sun Shading | Its lighting is painted in |

**Reimport World Art** in the HotW > Art menu re-bakes everything.

Fire, sparks and other effects are still drawn by code in `HotW-Client/Assets/HotW/Client/Render/EffectsManager.cs`, and bullets and orb shots in `ProjectileManager.cs`.

## How the design was implemented
- **Networking:** custom length-prefixed binary protocol over TCP, plus WebSocket for WebGL. No networking library is used.
  - The server is authoritative and runs at 30 Hz.
  - The client predicts its own movement and shots, then reconciles with the server.
  - Other entities are interpolated.
- **Accounts:** per server, with hashed passwords (PBKDF2) and per-IP login throttling.
- **Realms:** an instance list to pick from. When only one faction remains, it wins: the realm logs the result, rewards the winners and resets the realm with a new world. Characters can be transferred between realms from the roster.
- **Faction rotation:** each account's 5 characters follow the fixed faction order. Death locks the character and moves you to the next faction; eliminated factions are skipped. You cannot damage your own faction. When the rotation comes back to a character that died, it wakes up beside a bed in its faction's medic building.
- **Civilians:** hurting another faction makes you hostile; after 5 minutes without doing so you are a civilian again. Most guards ignore civilians.
- **Weapons:** each weapon type spends its own resource, shown in the bar under HP (maximum 10 + the stat).
  - **Melee:** swipe and dash. Each dash spends Finesse.
  - **Firearms:** drag-to-load ammo, scope camera shift and an aim arc and line shown only while aiming, with slower movement while aiming.
    - Shots spread within an arc that narrows as you aim; Deadeye and the gun class set how fast and how far.
    - Damage grows with the distance a bullet flies.
    - Ricochets lose 10% each and restart the distance bonus.
    - An empty gun pistol-whips: little damage, but a short stun.
  - **Orbs:** slowing bolts at 5% damage, or a held cast that moving cancels. Both spend Invocation (mana). Orbs do not ricochet.
  - Tier requirement: stat ≥ (tier−1)×10.
  - Dash cooldown: √(cooldown×10).
- **Stats:** Lifeblood (+2 HP each on a 50 HP base), Invocation, Finesse, Deadeye, Quickness (+0.5% speed each) and Hardiness (−0.5% damage taken each).
- **Levels:** 100 XP for level 2, doubling each level, with +1 to all stats per level.
- **Equipment and bags:** Weapon, Armour, Hat and Chain slots.
  - Armour tints your clothes by tier.
  - Hats show on your head and boost one weapon type.
  - Tier 5+ chains have a Space ability.
  - Items live in up to 2 bags and 2 pouch belts of 4 slots each.
- **World:**
  - Tile world split into 5 biomes, each with a faction base and a boss. Bases have a central plaza with small roads to every door, and no walls unless `BaseWalls` is set in `server.json`. No roads link the bases.
  - Each biome has its own pests and its own drop affinities. Loot tier follows the enemy's level. Enemies leave their loot in their remains; players' drops make a bag.
  - Day, night and full moon cycle; pests spawn more at night and most under a full moon.
  - Pests spawn at least 12 tiles from a faction base and full-moon creatures at least 36. Pests never hunt anyone inside a base, so standing in your own base is safe from them.
  - A faction's population refills the people it loses: 1 every 2 minutes, or 1 every 30 seconds once no player of another faction has attacked it for 2 minutes.
  - Reputation runs from −1000 to 1000.
  - Trees can be chopped and regrow. Lumber can be placed to build.
  - Inside an enclosed space, everything outside it is blanked.
- **Buildings:** Zelda-style separate interiors.
  - Other factions can damage and destroy a building. A damaged building shows a health bar, its guards come for the attacker, and its faction's players are warned.
  - Below 50% HP a building burns. Inside a burning building the room is on fire, you take damage, and the area outside the room shows flames.
  - At 0 it collapses into rubble, and it is rebuilt after 20 minutes. Damage starts to repair 3 minutes after the last hit.
  - Each base has a medic building with beds, where dead characters wake up when they return.
- **Animation:** two frames per action, following every timing rule in the brief. Only players have directional sprites.
- **UI:** Doom-style status panel with the game rendered above it. It shows:
  - HP bar, the weapon's resource bar under it and a thin proficiency bar;
  - equipment, bag and belt slots (B shows every bag);
  - time of day;
  - each faction's population, leader status (`*`) and how it regards you;
  - stats.

**Interpretations to review** (for the choices made in each build, see `CHANGELOG.md`):
- Realm-win reward: every account with a character of the winning faction in that realm gets a Victor's Banner and a random tier-3 weapon. These are delivered to whichever character it plays next, online or not.
- Character transfer moves the living active character, with its level and items, to another realm. It is refused if you already have a character of that faction there, or if that faction has been eliminated there.

## Status and caveats
- **Tested:** end to end on Windows. Server and bots ran 50 concurrent clients with ticks under 1 ms; I also played via automated clients with screenshots. Builds 1 to 3 were tested the same way (see `CHANGELOG.md`).
- **Xbox 360:** this machine has Unity's Xbox 360 module and the Xbox 360 SDK, and the client builds an `.xex` for it (`Builds/Xbox360`). It has not been run on a console. A release would still need:
  - a title ID;
  - Xbox Live secure networking instead of plain TCP;
  - controller-only login, chat and inventory;
  - HUD margins for the TV safe area.
- **Untested:** WebGL (build support is not installed here), Android, Mac and Linux. Build menus exist for all of them.
- **Passwords:** sent unencrypted over plain TCP. For a public server, put WebSocket behind a TLS reverse proxy (wss) and set `TrustedProxies`.
- **Art:** all art is still generated placeholder. Sprites, world models and ground textures can all be replaced; see **Art** above. Effects and bullets are still drawn by code.
- **Settings format:** project settings are still in Unity's default binary/mixed format. Running **HotW > Setup Project** from the editor menu switches them to text, which can't be done in batch mode.
