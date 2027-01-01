# Harvest of the Wicked

A top-down roguelike MMO RPG built to the design in `Brief.txt` and the follow-ups `Brief2.txt` and `Brief3.txt`. See [long-term world plans](Designs/Long-term.md) for the Memphis Pyramid endgame concept.

The current build is **Build 179**. The game shows the build at the top left of the screen. `CHANGELOG.md` lists what changed in each build and the choices to review. `ART_GUIDE.md` is the brief for whoever makes the art, and `CODING_GUIDE.md` is the guide for whoever works on the code.

Double-click **Open Designer.bat** to design NPCs, items and loot tables in your browser. The NPCs tab includes civilians, service characters and enemies. Fields marked A–B take one value or a range like 2-5. The server rolls level first. Higher levels usually roll higher values for other ranged NPC stats. The designer previews preferred HP and XP by level. Untick **Only show retail content** to see the prototype catalogue. Use **Save draft**, then **Apply to game**. With Unity, the game and the server closed, run **Build Designs.bat** and restart both. See the [designer guide](Designs/README.md) for testing, drops and spawning.

| Folder | What it is |
|---|---|
| `HotW-Client/` | Unity 5.4.1f1 project: the game client and editor tools. |
| `HotW-Client/Assets/HotW/Shared/` | Game rules, protocol and data shared by client and server (C# 4 / .NET 3.5). |
| `HotW-Server/src/HotW.Server/` | Authoritative dedicated server (.NET 8). It compiles the Shared folder in directly. |
| `HotW-Server/tools/HotW.Bot/` | Headless bot client for load and regression tests. |

Gun aim moves the camera immediately. Release aim to return to the view you chose with Tab.

Dollars are currency and stack to 200. Larger stacks from older saves split automatically. If your bags are full, the balance stays with your character and returns as space opens. Light Ammo still stacks to 300.

**Build 179 uses protocol 53.** Restart both sides with the new build. NPCs can have individual sizes. Keep clients and servers on the same applied design catalogue. Both sides need to know new item and enemy IDs. The previous WebGL export still uses protocol 26. Existing worlds and characters carry over. Generator 15 keeps the outdoor map and saved changes from 14 with matching world settings. Players saved indoors under 14 return to their faction spawn.

## Play Cube Fall

In West Wood, find the house with a console in front of the CRT and press **F** beside it. Select a cartridge from your bag to insert it or swap it for the one in the deck. Choose **Play** to start or **Eject** to take the game back. Use the mouse, arrow keys and Enter, or the controller bumpers and A. Hover over a cartridge for its full item details. Listen for the cartridge latch or eject spring after an exchange. A dull double click means the deck could not complete the action. Rats and Maggots can drop either cartridge. Each game has its own 0.05% chance per kill. For admin testing, leave a free inventory slot, open **F3**, press **Ctrl + F2** for Cube Fall and **Home** to visit the console, then close F3.

- **A / D** or **Left / Right** browse the menu. **Space** selects. Hold a direction to roll. Release as the cube’s centre reaches a ledge and gravity tips it through the gap. Both edges wrap around.
- Drop through gaps and fall off the bottom to reach the next zone. New platforms stop appearing when the cube touches the bottom edge. Each zone increases the score per floor. Getting pushed off the top ends the run.
- Collect spinning coins and open **Cubes**. Each purchase has a 1-in-50 chance of a rainbow finish. Press **Enter** or **Space** on your equipped cube to return to the title.
- **Admin practice** Hold **F3** and tap **3** while Cube Fall is open to preview the 3D transition. Repeat to jump straight into zone 101. Practice does not award permanent progress. After a 3D death, Space starts a normal 2D run at zone 1.
- **Developer test run** As an admin, hold **F3** and tap **6** with Cube Fall open. Play Zone 1 (normal), 2 (Inverted), 3 (Hell) and 4 (3D). One platform per zone from Zone 5 onward carries a recessed violet shutter. Land on that platform and steer into the shutter before dropping through the gap. Space after Game Over retries this mode from Zone 1. Backspace from Game Over or the pause menu returns to the regular title. Press Esc to leave the CRT, including while outside. Test runs do not save cartridge progress.
- **Secret route practice** Hold **F3** and tap **4** to preview the hatch on the first platform in zone 121. The cube waits for the first directional input. Hold toward the faint violet panel at the edge of the platform using WASD or the arrows. In the practice maze, **F3 + 5** advances one floor. On the last floor or outside the maze it previews the ending. As an admin, press **F3 + 7** on any facility floor to teleport south of its exit hole. Press **F3 + 8** from the Cube Fall title screen or during a run to jump straight to the final hole on floor 5. Move up to drop through. Either teleport turns the rest of the run into practice. If the outdoor cube dies during practice it drops the temporary Negative One trophy.
- **West Wood ending** The outdoor scene and score stay on the CRT. Move with WASD or arrows. The cube has 250 HP and can leave the village on dry ground. After it dies, leave the console and walk outside to collect its owner-reserved sack. Full runs also award 12 heavy rounds. Leaving before death removes the cube without a drop.
- **Maze map** Tap **F3** in the facility to show or hide the current floor. The solid white square is your room and the red outline is the exit. The chase continues while the map is open.
- **Records** shows scores and trophies. Reach zone 10 for Rainbow, 20 for Inverted and 60 for Hell. **Enter** or **Space** returns to the title. Your progress stays on this computer.
- **P** pauses, **M** toggles sound, **Backspace** goes back and **Esc** leaves the CRT. **F1** hides the display labels and controls.

[Watch a rainbow cube tip off a ledge](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/RainbowCube.gif)

## Play Jumpy Coupe

The console is inside a West Wood house. Its interaction prompt appears when you approach the CRT. Cartridges can be assigned to an NPC or a shared loot table. For a quick admin test, leave a bag slot free, open F3, press F2 for Jumpy Coupe and Home to visit the console, then close F3.

Stand beside the CRT and press **F**. Choose **Insert Jumpy Coupe**, then **Play**. The title screen is live as soon as the camera starts moving. You can select Drive, Garage or Locations during the pan. Each character has a private slot in the same machine. Leave the cartridge there between sessions, eject it to your bag, or swap it for another cartridge. West Wood keeps running while you play. Taking damage interrupts the game.

- Use **A / D** to browse Drive, Garage and Locations. **Space** selects. **Backspace** goes back. At the garage, select a car and confirm its price to buy it, then select it to drive. Highlight any of the 21 cars in the garage and press **C** to cycle through its factory finish and unlocked colours. The original Coupe's factory colour is green. Green is available from the start, and red, blue and gold unlock at 10, 30 and 60 coins earned. Each car remembers its own choice, even when you preview paint before buying it.
- Your best score unlocks Desert at 1,000, Arctic at 2,000, Coast at 3,000 and Retrowave at 5,000. Choose a location to stay there until you change it.
- Jump over mines to avoid a double explosion. **Space** jumps, **A / D** switch lanes and **S** drops the car faster. Mouse buttons jump (left) and switch lanes (right).
- Watch for the flashing lane marker. A left-pointing chevron warns of oncoming traffic. A right-pointing chevron warns of a black van overtaking from behind. The van can appear from 800 points in the current run. Admins can hold **F3** and press **V** during a run to try it early.
- **P** pauses the cartridge, **M** toggles sound and **Esc** returns to the console. High scores, coins, owned cars, paint and location choices stay on this computer.

[Watch the 3D cartridge in West Wood](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/Coupe3D.gif)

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

## Starter gear

New characters receive a Frayed Canvas Bag (#70) and the Tier 0 equipment assigned to their faction in the designer. Unassigned slots stay empty. The Wicked start with the Razor-edged Box Cutter (#1000) and Tattered Black Robe (#1006). See [West Wood gear and loot](Designs/Balance.md) for damage, robe and chain progression, and drop rates. Other factions start with a bag only until gear is assigned. A starter item dropped by a player is reserved for its owner. An empty Wicked revival reuses the current starter kit. Other factions retain the previous revival fallback.

## Ability and chain testing

Use `/equip 1011` for T5 Lined Black Vestments and `/equip 1023` for the T2 CZ-Set Curb Chain of Finesse. Equip an ability with its item ID and press Shift or controller Y. For example, `/equip 522` equips Blind II.

| Ability | T1 / T2 ID | Effect | T2 improvement |
|---|---|---|---|
| Vanish | 501 / 502 | Invisible for 4 seconds. Close enemies still sense you. Damage reveals you. | 5 seconds and a smaller detection radius |
| Fear | 511 / 512 | Nearby enemies flee erratically for 5 seconds. Direct hits break fear. | Radius grows from 4 to 5 yards |
| Blind | 521 / 522 | Throw a volley to the cursor. Enemies in the splash wander and attack at random for 5 seconds. | Radius grows from 2.2 to 2.8 yards |

The old passive chains are prototypes. Try `/equip 403` for Last Stand, `/equip 423` for Executioner or `/equip 413` for Reap. The chain works automatically alongside the active item.

## Controls
| Action | Keyboard / mouse | Controller |
|---|---|---|
| Move | WASD | Left stick |
| Face / aim | Mouse | Right stick |
| Attack (hold to alternate melee swings) | Left click | RT |
| Melee dash / aim a gun / cast | Right click | LT |
| Pistol whip | V, or left click when empty | X |
| Reload equipped gun | R or drag matching ammo onto the gun | Click left stick |
| Activate ability gear | Either Shift | Y |
| Rotate camera | Q / E | LB / RB |
| Snap to the default camera angle | X | Right stick click |
| Toggle centred view and look-ahead | Tab | - |
| Zoom | Mouse wheel (not over the chat) | 2.5 to 14 tiles, starting at 8.5 |
| Interact (doors, vendors, bags, remains) | F | |
| Use inventory slot (Planks build; click to place) | 1-9 | |
| Extra bag and belt slots | B | Back |
| Move, equip or drop items | Drag; right click to use or equip | |
| Chat / commands | Enter or keypad Enter to write or send, / to start a command, Esc to cancel, wheel over chat for history | Realm by default, `/f message` for faction, `/w Name message` to whisper, `/help` for commands |
| Hide or restore UI, help, debug overlay, menu | F1, H, F3, Esc | F1 also hides the CRT controls and racing HUD. H shows keyboard and controller bindings. Choose Settings from Esc to adjust UI scale, master volume, effects and ambience. The pixelated appearance stays on. |
| Arcade admin tests with F3 open | F2 for Jumpy Coupe, Home to visit the console | Leave a free slot in your bag |
| Temporary admin tests with F3 open | F4 remains, F5 blade, F6 axe, F7 revolver, F8 Uzi, F9 AK-47, F10 orb, F11 bag | |
| Browse all player items with F3 open | Page Up / Page Down, then Insert to add one | |

Players can type `/help` in chat. Admins also get `/give`, `/equip`, `/spawn`, `/settime day|night|fullmoon`, `/level`, `/tp`, `/god`, `/reset` and others. For testing there are also:
- `/die`: die on the spot;
- `/tpb medic`: go to one of your faction's buildings;
- `/buildinghp 40`: set the nearest building's health;
- `/place <item> <dx> <dz>`: put a wall, door or torch beside you;
- `/unequip armour` (or `weapon`, `ability`, `chain`): take it off, for example to see a character without armour;
- `/chop`: fell the nearest tree, leaving a stump that regrows.

`/settime` moves the server clock forward, so timers such as building repair can finish early.

Anyone can type `/fog` to see the fog settings, `/fog off`, `/fog on` or `/fog reset` to change them, or `/fog <start> <end> [strength]` to try their own (start and end in tiles from you, strength 0 to 1). They are kept on that computer, never sent to the server.

## Art

For a complete brief for whoever makes the art, see `ART_GUIDE.md`. It covers the art direction, how the game shows art, the exact file formats and naming rules, and how to check art in the game.

Faction 1, The Wicked, has its own player art. Its home, West Wood, has its own pines, dead pines, stumps and bushes on deep red grass, and animated water with a mud outline along its shores. Its neighbourhood has the art agent's three houses with lawned front gardens and chain-link fencing, mailboxes, bins, drums, chairs, bags, six kinds of parked car and burn barrels with animated fire. Each Hillbilly Hut in the woods has a scarecrow, hanging deer or mannequin beside its door. The houses' windows are dark by day and light up one by one at dusk, and fires and lit windows glow with a soft halo. Other characters and world objects keep their placeholders until their art is added.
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
| Enemy remains | `hush_remains` | A 58-triangle carcass with exposed ribs and a blood pool. The `corpse` sheet is a fallback. |
| Dropped items and hut caches | `carry_satchel` | A small 60-triangle leather tool bag on the ground. |
| Rat | `rat` | Six poses each for breathing, scampering and swiping. Mirrored for left. |
| Washed Larvae | `washed_larvae` | Articulated body with five breakable sections, two pairs of legs and moving pincers. |
| Carrion Crow | `ditch_heron` | 24 poses for stalking, takeoff, pecking and wrenching free. Mirrored for left. |
| Maggot | `maggot` | Six poses each for breathing, crawling, biting and spitting. Mirrored for left. |
| Stray Dog | `stray_dog` | Level 1. Six frames each of Stand, Walk and Melee, mirrored for left. |
| Pests | `rat`, `ghoul`, `bat`, `wisp`, `werewolf`, `moonwitch` | Every biome's pests use these, tinted with the biome's colour. `rat_b3` gives biome 3's rat-type pest its own art. |
| Loot bags | `lootbag` for player drops and hut caches | Only the Stand row is ever shown. |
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

   Both armour colour treatments remain paused. The following describes the retained dye pipeline when enabled.
   - **White clothing (The Wicked):** paint the clothing white or grey in `player_1.png` and add `player_1_unarmoured.png`, the same sheet with the clothing in its own colour. Without armour the game shows the unarmoured sheet (The Wicked look black). With armour it shows the white sheet with the clothing multiplied by the armour's colour: the faction's colour turned by the tier's hue shift, at 75% saturation and 55% brightness (`Balance.ArmourDye`). Hats and the mask come from the main sheet.
   - **Coloured clothing (no unarmoured sheet, as the placeholders):** armour shifts the clothing's hue a little per tier (`Balance.ArmourHue`).
5. **Hats are disabled.** Archived layout for future use. `hat_<melee|firearm|orb>_<tier>.png`, for example `hat_orb_3.png` (the item's art key). Each is one row of 4 square cells, Down, Up, Left and Right, each as big as a character cell. The point that rests on the head is the middle of the cell's width, a quarter of the way up from its bottom. Keep the head anchors for possible future use.
6. **[Item icons](Designs/ItemIcons.md)** are 32×32 PNGs. The inventory and designer use the same art and show a red question mark for items without icons.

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
  - Natural grounds, stone and roads blend. Wood floors keep straight edges on every side. Water is level with the land, and the land around it keeps a short, crisp edge over it, close to the real tile edge. Anyone can wade into water, at half speed (`WadeSpeedMultiplier` in `Balance.cs`), from where the drawn water starts (0.35 of a tile into the water's tile). Wading players have the bottom quarter of the figure submerged, with a ripple ring in place of their shadow. Nothing can be built on water. Lakes have meandering shores and die away towards The Wicked's neighbourhood instead of being cut off by its square.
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
  - **Melee** includes a right-to-left swipe. The visible edge reaches 80% of the weapon range. A swing can hit anywhere within its full range. Tier 1 and higher weapons also dash, except the Lumber Axe. Each dash needs its own right click (holding does not repeat it) and spends Finesse. For 3 seconds after a dash, Finesse refills at a fifth of its usual speed.
  - **Firearms** show loaded rounds, capacity and reserve ammo. Press **R** or click the left stick to top up. Using a matching ammo stack or dragging it onto the equipped gun starts the same reload. Switching weapons or being stunned cancels it. Only missing rounds are taken when you finish.
    - Reloading leaves 40% movement speed plus one percentage point per Precision, up to full speed. Each point of Haste shortens the reload by 1%. The scope shifts the camera and shows an aim arc and ricochet line. At minimum Precision, full stationary focus takes 1.4 seconds with light rounds, 2 with medium and 3 with heavy.
    - Base magazine sizes and reload times are listed below. On loading older characters, excess rounds move into the bags. Check the ground at your feet if your bags were full.
    - Shots spread within an arc that narrows as you aim. Precision and the gun class set how fast and how far. Walking caps focus at 78% from the first moving step. Stand still to tighten the arc the rest of the way.
    - Damage grows with the distance a bullet flies.
    - Ricochets lose 10% each and restart the distance bonus.
    - An empty gun pistol-whips: little damage, but a short stun.
  - **Orbs** fire slowing bolts at 5% of base damage before Lethality. Tier 1 and higher also support a held cast that moving cancels. Both spend Invocation (mana). Orbs do not ricochet.
  - The required stat is max(0, (tier−1)×10).
  - Dash cooldown: √(cooldown×10).
- **Combat movement** keeps your swipe centred on you while you move. Weapon hits push mobile targets back and slow their walk by 24% for roughly a quarter second.
  - Watch for a notched orange edge and a closing glint under an enemy’s target. Special attacks use deep red edges with a bright highlight and markings specific to each attack. Bite marks show teeth, a rake is a short strip and swings and scratches show fans. Get your feet clear before contact. A small orange ring shows when your feet overlap the melee attack.
  - An enemy can step towards the marked strike. Dodge across it and attack during recovery. Steady retreats can draw a spit, throw or charge ahead of you. Change course once the marker appears.
  - Sidestep a marked pounce. Strays still only retaliate. They crouch longer and lunge a shorter distance than other melee attackers.
  - Move away from a marked throw or between the landing sites of a spread. The marks stay where they started. The expanding dots show how much time remains.
  - Back away from a close shove to avoid a push and stun. The slowing pulse leaves a safe pocket inside the inner ring. A stun interrupts a wind-up.
  - Gun users pause to reload. Use the gap to close the distance or get into cover.

| Firearm | Rounds | Base reload |
|---|---:|---:|
| Old Revolver | 6 | 1.65 s |
| Scrap SMG | 25 | 1.85 s |
| Hunting Rifle | 5 | 2.4 s |
| Service Pistol | 8 | 1.25 s |
| Grave Carbine | 15 | 2.1 s |
| Ricochet Repeater | 32 | 2 s |
| Cinder Hand-Cannon | 4 | 2.25 s |
| Sovereign's Longshot | 4 | 2.75 s |

- **West Wood vehicles** have a one-in-four chance per parking space to appear as a wrecked Ram or Monte Carlo. The same space keeps its appearance across visits.
- **Character stats** appear beside the minimap. Hover over a stat to see what it does and how many points come from equipment.
  - Lifeblood adds 1 maximum HP per point to a base of 50.
  - Quickness adds 1% movement speed per point up to 75% and reduces the strength of hit and projectile slows by 1% per point up to 80%. Hardiness reduces damage and knockback by 1% per point up to 80%, with a minimum hit of 1. Hits slow movement by 56% for 0.68 seconds. Follow-ups in that window refresh the slow and push 25% harder. The bonus cannot stack.
  - Lethality adds 1 damage per point to weapon hits. The flat bonus comes after the weapon's own damage scaling and before chain effects and defences.
  - Haste reduces left-click melee and orb bolt cooldowns as well as orb cast and reload times by 1% of the base duration per point. Gunfire, dashes, pistol whips and Shift cooldowns are unchanged.
  - Revitalization adds 0.1 HP per second per point to a base of 1 HP per second. Recovery resumes five seconds after the last attack or damage dealt or received.
  - Invocation, Finesse and Precision train by dealing damage with orbs, melee weapons and firearms: each point takes 20 + 10 × the current stat in damage.
- **Cooldown bars:** small bars under your character show the weapon (cooldowns of 0.3 s or more), dash and active ability cooldowns.
- **Levels:** 100 XP for level 2, doubling each level, with +1 to all stats per level.
- **Equipment and bags** have four gear slots. After Tier 0, weapons and armour progress from T1 to T10. Ability items and chains progress more slowly, up to T5.
  - **Weapon and armour** keep their current equipment rules. The Wicked wear black at every tier.
  - **Ability** uses Shift or controller Y. Swapping items preserves the cooldown. The three current lines have T1 and T2 with no stat bonuses. Existing higher test ranks resolve to T2 when loaded.
  - **Chains** in the retail set give +1 at T1 and reach +6 or +7 at T5, with larger jumps at different tiers. From T2, weapon proficiency chains also add one utility point. Prototype chains can have Last Stand, Executioner or Reap.
  - **Older characters** keep their inventory layout. Hats become ability gear in the same slot, including stored hats. Chains above T5 become the same variant at T5.
  - Items live in up to 2 bags and 2 pouch belts of 4 slots each. The first bag is permanent. Drag new containers from your inventory into the matching sockets in the B window. Red locks mark pockets without a container. Press B to see the extra rows.
  - Press F near a drop. The skull marks remains, the sack marks dropped loot and the chest marks a cache or reward. Hover for details, click a row to take it or use Take all. Scroll longer lists. Up and Down select a row, Enter confirms and Esc closes. On a controller A takes all and B closes.
- **World:**
  - Tile world split into 5 biomes, each with a faction base. Faction bases have no boss for now; some factions will get one later. Each base is a small village in a clearing in the woods, with no walls unless `BaseWalls` is set in `server.json`. No roads link the bases.
    - The Wicked's village is a neighbourhood laid out like an American suburb, after the art agent's street preview. It is small, two houses for each house model (5 to 7 for now), so it grows only as house models are added. One-tile gravel streets with a shaded edge: a short main street and often one side street, ending in a turning circle or a dead end. Houses stand 2 tiles apart in runs of at most 3, seldom straight across the street from one another, with woods between the runs and close behind the houses, and now and then one alone in the trees down a track. Each house faces the street over a small front garden: lawn behind a chain-link fence with gaps, a 1-tile walk to the door and a mailbox on the verge. Bins, drums, chairs and bushes stand about, with 2 or 3 parked cars (a C1500, Cherokee or Dodge D150 alternating with a Camry, Mustang or Monte Carlo), and burn barrels stand in front of the gaps between houses. House lights are off by day and come on one window at a time around dusk. One house doubles as the sawmill. Look for stacked boards and a saw-blade sign. Dead Wicked wake up on the main street.
    - Other factions' villages have a narrow, ragged plaza round a well, buildings facing it with short roads to their doors, and dirt trails out into the trees.
  - **Only West Wood for now,** until the other biomes have their own art: the whole map is West Wood, with The Wicked's neighbourhood in the middle. There are no other faction bases, and no Hollow blight, lair or Hollow creatures. Hillbilly Huts still stand in the woods, with a few rare ruins (about three a map, kept for future dungeon entrances; `TilesPerRuin` in `WorldGenerator.cs`), and every faction's characters start in the neighbourhood. Set `OtherBiomes` to `true` in the `Gameplay` section of `server.json` to bring the other biomes back (worlds are then regenerated).
  - **West Wood residents** are enabled by default. Three red-eyed neighbours guard their streets against pests and hated factions. They carry a pistol, AK-47 and Uzi. Neighbours visit their homes and two smaller Peons make rounds between houses, entering for short stops. These are visual errands with no inventory transfers. A third Peon tends the pawn shop displays. Listen for the clock, rattling stock and the occasional close call with a glass jar. The parcel carrier flees immediately. The other Peon fights unarmed and flees at half health. A replacement after 90 seconds costs one population. Set `Gameplay.WestWoodResidents` to `false` in `server.json` to turn off their natural spawns.
  - **Guards, riflemen, mystics, bosses and vendors** remain disabled. Set `Gameplay.FactionNpcs` to `true` to bring them back and enable trading.
  - **Creature melee** uses a 96-degree scratch for ghouls and werewolves, a narrow downward rake for Hollow Husks and a short bite for stray dogs and bats. Step sideways before the jaws close or the claws land. The dog keeps its separate pounce.
  - **Stray Dogs** are the first beginner encounter. Four spawn around the neighbourhood and woodland trail. Each can return up to three tiles from its usual spot. They stay level 1 by day and night, including full moons. Only hurting a dog provokes it. Each has 20 HP, bites for 6–11 before armour every 1.1 seconds and returns 60 seconds after death. `Gameplay.Creatures` defaults to `["Stray Dog", "Maggot", "Rat", "Carrion Crow"]`. A list in `server.json` replaces the default. Use `[]` to disable natural creature spawns. Admins can still use `/spawn`.
  - **Rats** hunt alone or in pairs outside West Wood by day and night. They dart in, swipe across the orange fan and sidestep during recovery. They have 21–30 HP at levels 2–3 and swipe for 18–22 base damage. Admins can use `/spawn Rat`.
  - **Washed Larvae** hunt outside West Wood on full-moon nights. These level 4 to 5 pests can swallow a Maggot in one bite. Dodge the three marked spit impacts. A cut near the head takes more work, while trimming the tip makes it easier to push the creature back. Sidestep the orange counterbite mark after a cut. The front can still bite. One health bar covers the whole creature. If your server has a custom `Gameplay.Creatures` list, add `Washed Larvae` to enable natural spawns.
  - **Carrion Crows** hunt alone on the banks and in the scrub outside West Wood, day and night. Levels 2–3, 24–32 HP. Each stab deals 28–33 base damage. It is untouchable during takeoff. Step sideways across the orange strip. A hit can lead to a fast second strike along the knockback line. Close in when a miss buries its bill. Admins can use `/spawn Carrion Crow`.
  - **Maggots** hunt in the Wicked wilderness outside West Wood, day and night. Levels 2–3, 26–35 HP. Their bite deals 24–29 base damage and Toxic Spit deals 36–40. When its mouth fills with ooze, step outside the marked circle before the glob lands. A hit slows you for 1.6 seconds, giving the Maggot time to close for a bite. Admins can use `/spawn Maggot` outside the base.
  - Each biome has its own pests. Choose a shared loot table and individual drops on an NPC’s Rewards tab. Stray Dogs, Rats, Carrion Crows, Washed Larvae and Maggots have early-game drops. Rats and Maggots independently roll each cartridge at 0.05%. Caches remain empty. Enemies leave their loot in their remains; players' drops make a bag.
  - Day, night and full moon cycle; pests (those switched on in `Creatures`) spawn more at night and most under a full moon.
  - Pests spawn at least 12 tiles from a faction base and full-moon creatures at least 36. Pests never hunt anyone inside a base, so standing in your own base is safe from them.
  - A faction's population refills the people it loses: 1 every 2 minutes, or 1 every 30 seconds once no player of another faction has attacked it for 2 minutes. It stops refilling while all of the faction's buildings are in ruins.
  - **Wiping out a faction:** destroy all of its buildings and its population: an empty population pool and none of its people alive. Buildings are rebuilt 20 minutes after they fall, so they must all be down at once. Admins can test this with `/ruin <faction> [people]`.
  - Reputation runs from −1000 to 1000.
  - Look for a fenced garden with a desk fan, an old television and cartons by the steps. Press F to speak to The Hoarder inside. Rent four permanent slots for $2. Each additional four costs twice as much. Click for quick storage or drag a stack between the shelf and any open pocket. Drag between shelf slots to arrange possessions. Use the arrows or wheel to change shelf. Unequip worn gear first. Stored possessions and rented space survive death and are shared across all factions and realms on this server. Prices above your carrying capacity allow explicit partial payments. Only the deliberate account wipe clears the whole ledger. Follow the buzz to the scrunched can in the corner and press F.
  - Footsteps respond to the ground underfoot. Night brings low wind, insects and distant movement. Listen for a distinct warning from an enemy that has just spotted you. A Stray Dog still waits for provocation.
  - Find the Jaw Collector by the little jaw shelf in a West Wood home. Press F to accept Jaw Collection, then return with five Intact Dog Jawbones for $5 and 30 XP. The quest window shows only the cash. The Sawyer sells a Lumber Axe for $3. Look outside the mill or at the bench inside.
  - While speaking, click the text or press **Space** or **Enter** to finish the current page. Use the up and down arrows to pick a response, then Enter to confirm. You can also click a response directly. Hover over an offer for its item details. **Esc** ends the conversation.
  - **Admin reset for testing.** In the world, open **F3** and press **Ctrl + Delete**. Read the warning and press **Ctrl + Delete** again within seven seconds to permanently clear your own characters across all realms, their gear and progress, pending rewards and victories. A confirmed reset also clears your storage and both cartridge saves on this computer. The games share those local records across logins. Your login and admin status stay intact. The roster follows the realm's normal faction availability.
  - Hover over a creature to check its level and health. Red negative numbers show incoming damage. Your hits appear in ivory or amber and green numbers show healing. On level-up, a flash pushes nearby hostile creatures away within 3.5 tiles if the path is clear.
  - Plank previews show the boards that will connect. Shots, movement and swings clear the empty part of a wall tile.
  - Tree strikes always go from right to left. Other Lumber Axe attacks alternate as usual. Aim at the moving amber X for double chopping damage. Collect 3–5 Wood from the felled pile. Press F near the saw bench inside the woodworking house to turn two Wood into one Plank. Select Planks in your inventory and place them on open wilderness tiles. Adjacent sections join into walls. Trees regrow.
  - Inside an enclosed space, everything outside it is blanked.
- **Buildings:** Zelda-style separate interiors.
  - Other factions can damage and destroy a building. A damaged building shows a health bar, its guards come for the attacker, and its faction's players are warned.
  - Below 50% HP a building burns. Inside a burning building the room is on fire, you take damage, and the area outside the room shows flames.
  - At 0 it collapses into rubble, and it is rebuilt after 20 minutes. Damage starts to repair 3 minutes after the last hit.
  - Each base has a medic building with beds, where dead characters wake up when they return. The Wicked have none for now and wake up on their main street.
- The Wicked have six pre-rendered poses per direction for movement and each action. The Old Revolver uses pistol poses, the Scrap SMG and Ricochet Repeater use a short two-handed burst, and the Hunting Rifle, Grave Carbine and Sovereign’s Longshot use a shouldered rifle. The Lumber Axe cuts sideways. Actions follow the normal walk's small hem swing without added bounce. A resting Wicked occasionally lifts a cuff, looks around and relaxes. Other sets and fallback sheets use the original two-frame layout.
- West Wood homes follow their footprints. The 808 and Hillbilly Hut have 20 floor tiles, the T-shaped 606 has 27 and the L-shaped 707 has 20. A plain wooden sill marks the exit and the walls meet the black background. Watch for white-eyed crows on lawns and roofs and a leak in one 606. The worn rooms have warm pools of light under the blinds and a soft flicker beside the CRT. Grounded enemy remains stay in place as the camera turns.
- **Status panel** — The Wicked's portrait sits between the health and weapon bars on the left and equipment on the right. A hit jolts the hood. One eye flickers below 80% health and goes dark below 50%. The skull appears on death. Hover over the centred bar under your equipped weapon to see training progress. Damage dealt with that weapon type fills it and earns a point in its related stat. Hover over the resource bar for costs. Hover over a stat for its effect and the bonus from gear.
- The map turns with the camera. The white dot marks you. The clock below counts down to dusk or dawn.
- Equip a second bag in **B** to put keys **5–8** below **1–4**. Opening **B** moves every pocket to the four-row window. The panel shows used and free space and the money you carry. The first bag is permanent. The broker can show your pockets directly in his conversation.
- **Instance Climate** shows your current realm, day, light, time to dawn or dusk and faction. Forestry progression remains paused.
- **Pawn shop** — Look for PAWN over a West Wood door. Speak to the broker and click a pocket to see an offer. Choose one or the whole stack. Browse the shelves to buy goods other players have sold in this shop. The broker holds each lot for one or two full in-game days. Four listings rotate daily. Asking prices are five times the current bid, at least 9¢ per piece. Currency exchange is unavailable. A stack holds 999 cents. A dollar and 100 cents each burn for 1 XP. Smaller amounts carry forward.
- **The Cinder Maw** — Follow the worn dirt trail off the block. Speak to the Ash Tender or approach the fire. While the burn prompt is up, dragging a stack from a pocket onto the ground consumes the entire stack for character XP. Get clear of the furnace for an ordinary drop.
- **Power lines** — Fallen poles near the map edges are live. Contact with a broken crossarm kills instantly, even during a dash.
- **Admin respawn** Open F3 and press **End** during play, on the death screen or at the roster. Return to The Wicked on this realm with full health. Living characters keep their gear and progress. Fallen characters follow the usual revival rules. Other factions and banked items are safe.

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
- **WebGL** has been tested in Chrome with a local WebSocket server. Use **HotW > Build > WebGL** for the 768 MiB browser heap. Serve the exported folder over HTTP for local testing. Public hosting is untested.
- Android, Mac and Linux builds are untested.
- **Passwords:** sent unencrypted over plain TCP. For a public server, put WebSocket behind a TLS reverse proxy (wss) and set `TrustedProxies`.
- **Art:** Faction 1 has custom player sprites, and West Wood has its trees and stumps. See **Art** above for the remaining placeholders and how to replace them. The game still draws effects and bullets in code.
- **Settings format:** project settings are still in Unity's default binary/mixed format. Running **HotW > Setup Project** from the editor menu switches them to text, which can't be done in batch mode.
