# Harvest of the Wicked

A top-down roguelike MMO RPG built to the design in `Brief.txt` and the follow-ups `Brief2.txt` and `Brief3.txt`.

The current build is **Build 30**. The game shows the build at the top left of the screen. `CHANGELOG.md` lists what changed in each build and the choices to review. `ART_GUIDE.md` is the brief for whoever makes the art, and `CODING_GUIDE.md` is the guide for whoever works on the code.

| Folder | What it is |
|---|---|
| `HotW-Client/` | Unity 5.4.1f1 project: the game client and editor tools. |
| `HotW-Client/Assets/HotW/Shared/` | Game rules, protocol and data shared by client and server (C# 4 / .NET 3.5). |
| `HotW-Server/src/HotW.Server/` | Authoritative dedicated server (.NET 8). It compiles the Shared folder in directly. |
| `HotW-Server/tools/HotW.Bot/` | Headless bot client for load and regression tests. |

## Running it

**Quick start on Windows:** double-click `HotW-Server/run-server.bat`. It builds the server from the latest code, then runs it from `src/HotW.Server/bin/Debug/net8.0`, where it keeps `server.json` and `data/`. Close any server that is already running first, or the build fails. Then run the client build in `HotW-Client/Builds/Windows/HotW.exe`. On the developer's machine, `Start Server` and `Start Client` shortcuts in the root folder point to these; shortcuts hold absolute paths, so they are not in the repository.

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
- `/place <item> <dx> <dz>`: put a wall, door or torch beside you;
- `/unequip armour` (or `weapon`, `hat`, `chain`): take it off, for example to see a character without armour;
- `/chop`: fell the nearest tree, leaving a stump that regrows.

`/settime` moves the server clock forward, so timers such as building repair can finish early.

Anyone can type `/fog` to see the fog settings, `/fog off`, `/fog on` or `/fog reset` to change them, or `/fog <start> <end> [strength]` to try their own (start and end in tiles from you, strength 0 to 1). They are kept on that computer, never sent to the server.

## Art

For a complete brief for whoever makes the art, see `ART_GUIDE.md`. It covers the art direction, how the game shows art, the exact file formats and naming rules, and how to check art in the game.

Faction 1, The Wicked, has its own player art. Its home, West Wood, has its own pines, dead pines, stumps and bushes on deep red grass, and animated water with a mud outline along its shores. Its neighbourhood has the art agent's three houses with lawned front gardens and chain-link fencing, mailboxes, bins, drums, chairs, bags, four kinds of parked car and burn barrels with animated fire. Abandoned houses in the woods are the art agent's boarded-up hillbilly hideout. The houses' windows are dark by day and light up one by one at dusk, and fires and lit windows glow with a soft halo. Other characters and world objects keep their placeholders until their art is added.
- **Sprites:** characters, creatures, loot, hats and item icons. These are pre-rendered or painted PNG sheets (see below).
- **World:** blocks (walls, trees, doors, beds and so on) and buildings as low-poly models, and the ground as tiling textures (see **World art** below). Fire, sparks and bullets are still drawn by code.

### Every sprite and its file name
Faction numbers: 1 The Wicked (biome West Wood), 2 Ashborn, 3 Frostbound, 4 Mirefolk, 5 Dunewalkers. Each faction's biome has the same number. Only faction 1 is the designer's so far; the other names are placeholders.

| What | File names | Notes |
|---|---|---|
| Players | `player_1` to `player_5` | Directional (8 columns). Add an optional clothing mask, `player_1_mask`, for the armour colour, and optionally `player_1_unarmoured` (see step 4). |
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
   - red pixels mark the clothing, which the worn armour colours;
   - in every cell, one or two green pixels sit just above the top centre of the head, where the hat goes;
   - everything else is black.
   The export writes a mask template for every player sheet. A player sheet without a mask shows no armour colour, and hats sit at a default height.

   Armour colours clothing in one of two ways:
   - **White clothing (The Wicked):** paint the clothing white or grey in `player_1.png` and add `player_1_unarmoured.png`, the same sheet with the clothing in its own colour. Without armour the game shows the unarmoured sheet (The Wicked look black). With armour it shows the white sheet with the clothing multiplied by the armour's colour: the faction's colour turned by the tier's hue shift, at 75% saturation and 55% brightness (`Balance.ArmourDye`). Hats and the mask come from the main sheet.
   - **Coloured clothing (no unarmoured sheet, as the placeholders):** armour shifts the clothing's hue a little per tier (`Balance.ArmourHue`).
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
| `bush` | A hedge: undergrowth that only grows wild, mostly in clumps, and that walkers and shots pass through | Like a prop. Tried before `hedge` models, so a hedge is a bush wherever one exists (`bush_1` in West Wood) |
| `lumberwall`, `basewall`, `buildingwall`, `interiorwall`, `crackedwall`, `metalwall`, `ruinwall`, `hedge` | Walls | The plain name fits every case. Optional pieces are turned to fit their neighbours: `_post` (alone), `_end` (joins north), `_straight` (north to south), `_corner` (north and east), `_tee` (north, east and south) and `_cross`. Cracked, metal and ruin walls and hedges with no model are shaped by the game, as below. |
| `door` | A placed door | Made running east to west between walls; turned to fit its wall |
| `bed` | A bed | Head to the north; turned so the head is against its wall |
| `buildingdoor` | The door tile of a building that has no model | Outside facing south |
| `torch`, `lamppost`, `table`, `sawbench`, `pillar`, `interiorexit` | Other blocks | As made |

**Walls the game shapes:** rock walls (`stonewall`, the outcrops and the edge of the world) take no models, and cracked, metal and ruin walls and hedges are shaped the same way wherever they have none. Neighbouring wall tiles join into one mass with leaning sides, a bevelled top, cut outer corners and an outline that wanders a little off the tile edges. Rock is rough, with ledges, kinks, bumps, faceted tops and humps; the masonry walls are bevelled blocks. Walls collide per whole tile. The shapes are set by `WallStyle` in `Client/Render/ChunkMeshBuilder.Walls.cs`.
- **Wall textures:** `stonewall.png` (and likewise `crackedwall.png`, `metalwall.png`, `ruinwall.png`, `hedge.png`) covers the faces of the walls the game shapes, at 32 pixels per tile: sides as seen from the side they face, tops from above. It should tile seamlessly. Without one, the faces are plain placeholder colours. Tiles Across is on `Assets/HotW/Resources/HotW/WorldArt/Surfaces/<name>.asset`. The same file is also the texture of that wall's models, if it has any.

Add an ending for versions; the most specific one that exists is used:
- `_<faction>` for one faction, such as `basewall_2` (faction numbers above; the Hollow is 7). For trees, stumps, boulders, bushes and hedges it means that faction's biome: `tree_1` and `stump_1` are West Wood's, wherever they grow in it (on grass or on dirt patches);
- `_<ground>` for one ground, such as `tree_snow` for trees growing on snow;
- `_v2`, `_v3` and so on for variants, picked at random per tile, such as `tree_v2`.

**Buildings**

A building model replaces the building's walls and roof. It chars as the building burns, and flames sit on its top. When the building is destroyed, its rubble tiles show instead.

| Kind | Footprint (x by z tiles) |
|---|---|
| `keep` (door always south; only the Hollow's lair uses it for now) | 10 × 7 |
| `hall` | 8 × 6 |
| `sawmill`, `medic` | 7 × 5 |
| `workshop`, `quartermaster` | 6 × 5 |
| `house` | 5 × 4 |

- **`building_<kind>`:** made with its door in the middle of the south side; for even widths, the door is the tile just east of the middle. South doors use it as made; north doors use it mirrored front to back.
- **`building_<kind>_end`:** the same building with its door on a short side, made facing south, so its footprint is z by x. East doors use it turned; west doors use it turned and mirrored.
- **`_north`, `_east`, `_west` (optional):** models made already facing that side, used as they are instead of a mirrored or turned copy. Use them for lettering or other details that mustn't mirror.
- **`_<faction>` endings** work here too, such as `building_house_3` or `building_house_end_3`. Abandoned houses have no faction.

**Ground**
- **Textures:** `ground_<name>.png` for `grass`, `dirt`, `sand`, `snow`, `ash`, `mud`, `blight`, `stone`, `woodfloor`, `water` and `road`. Each covers 32 pixels per tile by default and should tile seamlessly. `grass` is West Wood's deep red grass; it grows nowhere else. Every other ground looks the same in every biome: `road` paves faction plazas and the paths to them, and `stone` covers ruin floors, keep interiors and the rocky ground of factions 2 and 3. A ground without a texture gets a plain one the game makes in its placeholder colour.
- **Edges:** where two grounds meet, the higher priority spills over the lower one and fades out into it over most of a tile, in clumps. Its bright details (blades, pebbles, cobbles) last longest; the game finds them by comparing each pixel with those around it, so no extra image is needed.
  - `ground_blend.png`, a greyscale image, shapes where the edge wanders; without one, the game uses its own noise.
  - Natural grounds, stone and roads blend. Wood floors keep straight edges on every side. Water is level with the land, and the land around it keeps a short, crisp edge over it, close to the real tile edge. Anyone can wade into water, at half speed (`WadeSpeedMultiplier` in `Balance.cs`), from where the drawn water starts (0.35 of a tile into the water's tile). Wading characters are drawn half under the water, with a ripple ring in place of their shadow. Nothing can be built on water. Lakes have meandering shores and die away towards The Wicked's neighbourhood instead of being cut off by its square.
  - Default priority, lowest first: dirt, mud, sand, ash, grass, snow, blight, road, stone, wood floor.
  - How far the fade reaches is `BlendSoftness`, and how much bright details count is `BlendRelief`, both in `Client/Render/WorldArt.cs`.
- **Shadows:** trees, boulders, bushes and other props darken the ground around them with a soft, round shadow, set per block in `PropShadow` in `Client/Render/ChunkMeshBuilder.cs`. Each also stands in a tight, dark contact shadow shaped like its foot, set per block in `ContactShadow` in the same file and drawn by `ContactShadow.shader`.
- **Settings:** Priority, Blend Edges and Tiles Across are on each `Assets/HotW/Resources/HotW/WorldArt/Ground/<name>.asset`.

**Settings on a model's asset** (kept when the model is re-imported)

| Setting | Use it when |
|---|---|
| Scale, Offset | The model came in the wrong size or position (the Console line gives its size in tiles), or should look bigger: West Wood's trees are at 1.3, so their canopies spread over the next tiles |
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
  - **Melee:** swipe and dash. Each dash needs its own right click (holding does not repeat it) and spends Finesse. For 3 seconds after a dash, Finesse refills at a fifth of its usual speed.
  - **Firearms:** drag-to-load ammo, scope camera shift and an aim arc and line shown only while aiming, with slower movement while aiming.
    - Shots spread within an arc that narrows as you aim; Deadeye and the gun class set how fast and how far.
    - Damage grows with the distance a bullet flies.
    - Ricochets lose 10% each and restart the distance bonus.
    - An empty gun pistol-whips: little damage, but a short stun.
  - **Orbs:** slowing bolts at 5% damage, or a held cast that moving cancels. Both spend Invocation (mana). Orbs do not ricochet.
  - Tier requirement: stat ≥ (tier−1)×10.
  - Dash cooldown: √(cooldown×10).
- **Stats:** Lifeblood (+2 HP each on a 50 HP base), Invocation, Finesse, Deadeye, Quickness (+0.5% speed each) and Hardiness (−0.5% damage taken each).
  - Invocation, Finesse and Deadeye train by dealing damage with orbs, melee weapons and firearms: each point takes 20 + 10 × the current stat in damage.
- **Cooldown bars:** small bars under your character show the weapon (cooldowns of 0.3 s or more), dash and chain ability cooldowns.
- **Levels:** 100 XP for level 2, doubling each level, with +1 to all stats per level.
- **Equipment and bags:** Weapon, Armour, Hat and Chain slots.
  - Armour colours your clothes by tier. The Wicked are black without armour.
  - Hats show on your head and boost one weapon type.
  - Tier 5+ chains have a Space ability.
  - Items live in up to 2 bags and 2 pouch belts of 4 slots each.
- **World:**
  - Tile world split into 5 biomes, each with a faction base. Faction bases have no boss for now; some factions will get one later. Each base is a small village in a clearing in the woods, with no walls unless `BaseWalls` is set in `server.json`. No roads link the bases.
    - The Wicked's village is a neighbourhood laid out like an American suburb, after the art agent's street preview. It is small, two houses for each house model (5 to 7 for now), so it grows only as house models are added. One-tile gravel streets with a shaded edge: a short main street and often one side street, ending in a turning circle or a dead end. Houses stand 2 tiles apart in runs of at most 3, seldom straight across the street from one another, with woods between the runs and close behind the houses, and now and then one alone in the trees down a track. Each house faces the street over a small front garden: lawn behind a chain-link fence with gaps, a 1-tile walk to the door and a mailbox on the verge. Bins, drums, chairs and bushes stand about, with 2 or 3 parked cars (the pickup and the sedan taking turns, and about half of them a Cherokee or a Mustang instead), and burn barrels stand in front of the gaps between houses. House lights are off by day and come on one window at a time around dusk. For now it has only houses: no medic, sawmill, workshop, quartermaster or hall, so dead Wicked wake up on the main street.
    - Other factions' villages have a narrow, ragged plaza round a well, buildings facing it with short roads to their doors, and dirt trails out into the trees.
  - **Only West Wood for now,** until the other biomes have their own art: the whole map is West Wood, with The Wicked's neighbourhood in the middle. There are no other faction bases, and no Hollow blight, lair or Hollow creatures. Abandoned houses still stand in the woods, with a few rare ruins (about three a map, kept for future dungeon entrances; `TilesPerRuin` in `WorldGenerator.cs`), and every faction's characters start in the neighbourhood. Set `OtherBiomes` to `true` in the `Gameplay` section of `server.json` to bring the other biomes back (worlds are then regenerated).
  - **Faction people are off for now,** until they have their own art: no guards, riflemen, mystics or vendors spawn in any village, so there is no trading. Set `FactionNpcs` to `true` in the `Gameplay` section of `server.json` to bring them back. While they are off, populations never drain, so no faction can be wiped out.
  - **No enemies for now,** until each has its own art: no pests spawn by day, by night or under the full moon, and neither do the Hollow's creatures. List each creature that should spawn, by name or sprite key, in `Creatures` in the `Gameplay` section of `server.json`, for example `"Creatures": ["Thicket Rat", "Moss Bat"]` (West Wood's are the Thicket Rat, Bramble Ghoul, Moss Bat, Gloom Wisp and Thornwolf). An admin's `/spawn` still spawns any creature.
  - Each biome has its own pests and its own drop affinities. Loot tier follows the enemy's level. Enemies leave their loot in their remains; players' drops make a bag.
  - Day, night and full moon cycle; pests (those switched on in `Creatures`) spawn more at night and most under a full moon.
  - Pests spawn at least 12 tiles from a faction base and full-moon creatures at least 36. Pests never hunt anyone inside a base, so standing in your own base is safe from them.
  - A faction's population refills the people it loses: 1 every 2 minutes, or 1 every 30 seconds once no player of another faction has attacked it for 2 minutes. It stops refilling while all of the faction's buildings are in ruins.
  - **Wiping out a faction:** destroy all of its buildings and its population: an empty population pool and none of its people alive. Buildings are rebuilt 20 minutes after they fall, so they must all be down at once. Admins can test this with `/ruin <faction> [people]`.
  - Reputation runs from −1000 to 1000.
  - Trees can be chopped and regrow. Lumber can be placed to build.
  - Inside an enclosed space, everything outside it is blanked.
- **Buildings:** Zelda-style separate interiors.
  - Other factions can damage and destroy a building. A damaged building shows a health bar, its guards come for the attacker, and its faction's players are warned.
  - Below 50% HP a building burns. Inside a burning building the room is on fire, you take damage, and the area outside the room shows flames.
  - At 0 it collapses into rubble, and it is rebuilt after 20 minutes. Damage starts to repair 3 minutes after the last hit.
  - Each base has a medic building with beds, where dead characters wake up when they return. The Wicked have none for now and wake up on their main street.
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
- **Art:** Faction 1 has custom player sprites, and West Wood has its trees and stumps. See **Art** above for the remaining placeholders and how to replace them. The game still draws effects and bullets in code.
- **Settings format:** project settings are still in Unity's default binary/mixed format. Running **HotW > Setup Project** from the editor menu switches them to text, which can't be done in batch mode.
