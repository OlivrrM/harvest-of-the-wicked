# Harvest of the Wicked: art guide

This guide is for whoever makes the game's art. It covers the look the designer wants, how the game shows art, the exact file formats and names it expects, and how to check work in the game. Paths are relative to the project folder (the one holding `HotW-Client`, `HotW-Server`, `README.md` and the design briefs).

Contents:
1. [The designer's direction](#1-the-designers-direction)
2. [How the game shows art](#2-how-the-game-shows-art)
3. [Sprites](#3-sprites): characters, creatures, loot and hats
4. [Item icons](#4-item-icons)
5. [World art](#5-world-art): block and building models, ground textures
6. [Checking art in the game](#6-checking-art-in-the-game)
7. [Project conventions](#7-project-conventions)
8. [Appendix: factions](#8-appendix-factions)

---

## 1. The designer's direction

The designer has a precise vision and has said they will only accept art that matches it exactly. Get their references and descriptions first, make a small sample, show it to them in the game, and only then produce art in bulk. When in doubt, ask rather than guess.

**The look**
- **Overall:** the presentation follows Realm of the Mad God, with an orthographic camera looking down at 45°, angled billboard sprites and basic animations, but with more 3D models (`Brief.txt`).
- **Characters, creatures, NPCs and loot:** 2D sprites made by pre-rendering 3D models, in the manner of Diablo I-II or Donkey Kong Country.
- **World** (terrain, walls, trees, props, buildings): very low-poly models in the style of PS1 games, laid out on the tile grid and seen at an angle like Warcraft III. Proportions are characterful and exaggerated, so they read well at this camera and suit the gameplay.
- **Clothing:** characters almost always wear cloth; armour is cloth, not metal (`Brief2.txt`).

**Fixed rules** (the designer's; do not change them):
- No gameplay changes of any kind.
- Player characters face 4 directions, 90° apart. Every other entity has a single view, mirrored to face left or right.
- Every action has exactly 2 sprites.
- The camera angle (45° down, orthographic) and field of view stay as they are.
- Sprites keep their hard cut-out: a pixel is either fully shown or not shown (50% alpha threshold). There are no soft or see-through edges.

The designer's own words on graphics are in `Brief.txt` (section "Graphics") and `Brief2.txt` (armour, hats and chains).

---

## 2. How the game shows art

**Camera**
- Orthographic, looking down at 45°.
- The player can turn it all the way round (Q and E keys, or LB and RB) and reset it (X). At the starting angle it looks north, so north (+z) is the top of the screen.
- Zoom changes how much is in view, from 4.5 to 14 tiles above and below the centre. The default is 8.5.
- The game is drawn in the top 80.6% of the screen; a status panel fills the rest.

**How big a tile is on screen** (one tile across, in pixels):

| Zoom | 1280×720 | 1920×1080 | 2560×1440 | 3840×2160 |
|---|---|---|---|---|
| 4.5 (closest) | 64 | 97 | 129 | 193 |
| 8.5 (default) | 34 | 51 | 68 | 102 |
| 14 (furthest) | 21 | 31 | 41 | 62 |

A ground tile looks 1 tile wide but only 0.71 tile deep, because it is seen at 45°. A sprite cell of height 1 appears exactly 1 tile tall on screen: the game stretches sprites upright to make up for the camera's tilt. Everything is drawn pixel-sharp (point filtering), so art shown at other than 1:1 is scaled without smoothing. Pick one resolution, in pixels per tile, for the whole game with the designer, and use it for sprites and textures alike. For example, about 48-64 pixels per tile looks 1:1 at 1080p and the default zoom.

**Lighting**
- Everything, sprites included, is multiplied by the world's light:
  - slightly cool daylight;
  - dim blue at night, about a fifth to a third of daylight;
  - somewhat brighter blue on full-moon nights;
  - warm and a little dim indoors.
- Torches (6-tile light radius) and lampposts (7 tiles) light their surroundings.
- At night, sprites never go below 35% brightness, so characters stay readable.
- Make art that reads both by day and by night. Parts meant to glow (flames, lamps, magic) are marked in world-texture masks (green, see §5). Sprites cannot glow.
- Inside an enclosed space (a building's interior, or a room players built), everything outside it is blacked out. Interiors are separate rooms, so a building's outside and its inside never show together.

**Not covered by any art pipeline yet** (drawn by code):
- fire, smoke, sparks, hit and swing effects;
- bullets and orb shots;
- the whole UI: status panel, bars, inventory boxes, chat, fonts;
- shadows: there are none, and sprites don't cast any.

Art for these needs code work first, so ask the designer.

---

## 3. Sprites

### 3.1 Where they go
- Save each sheet as a PNG in `HotW-Client/Assets/HotW/Art/Sheets/`, named after its sprite name (§3.9), for example `player_2.png`.
- Unity imports it automatically and makes or updates `HotW-Client/Assets/HotW/Resources/HotW/SpriteSets/<name>.asset`, which the game loads.
- Anything without a sheet keeps its generated placeholder, so sprites can be replaced one at a time.
- Templates are in `HotW-Client/Assets/HotW/Art/Templates/`, one for each sprite the game has now, with the right layout, 24-pixel cells and placeholder drawings. Unity's **HotW > Art > Export Placeholder Sprite Sheets** menu regenerates them. Use them for their layout only: the characters in them are placeholders (§3.9).

### 3.2 Sheet layout
- **Cells:** a grid of equal cells. Use square cells: the importer works out the number of rows from the cell width.
- **Rows**, top to bottom: **Stand, Walk, Firearm, Melee, Orb**, then optionally **Dash** and **Cast**. A sheet has 5 rows, or 7 with the optional ones.
  - Rows an entity never uses can be left fully transparent, and the game falls back to Stand.
  - An empty Dash row uses Melee instead, and an empty Cast row uses Orb.
- **Columns:**
  - **Players** have 8 columns: Down 1, Down 2, Up 1, Up 2, Left 1, Left 2, Right 1, Right 2. So do sheets whose name ends in `_dir`.
  - **Everything else** has 2 columns, frame 1 and frame 2. Draw it facing **right**; the game mirrors it when it faces left.
- **Edges:** the background is transparent, and alpha below 50% is cut. Avoid anti-aliased or semi-transparent edges and colour fringes.

### 3.3 What each frame shows

| Row | Frame 1 | Frame 2 | When (default timings) |
|---|---|---|---|
| Stand | Idle | Idle, second pose | Alternate every 0.55 s, twice as fast below 50% health (a racing heart). A stunned character holds frame 1. |
| Walk | Step | Other step | Switch every 0.5 tiles walked, so faster movement animates faster |
| Firearm | Aiming | The shot going off | Frame 1 while aiming with right click, and for 0.25 s after a shot. Frame 2 for 0.1 s on each shot. |
| Melee | Ready to swing | The full swing | Ready for 15% of the weapon's cooldown, then swing for 55%. Ready also shows while the button is held between swings, and for the pistol whip (an empty gun). |
| Orb | Ready to cast a bolt | Shooting the bolt | Ready 0.05 s, shooting 0.15 s |
| Dash (optional) | Start of the dash | The rest of the dash | First 0.06 s, then the rest |
| Cast (optional) | Charging a cast | Releasing it | Charging for the whole charge, releasing 0.3 s |

Weapons are not drawn separately. The Firearm, Melee and Orb rows show the character using a gun, a blade and an orb, the same whichever item they hold. Timings can be tuned per sheet (§3.10).

**Rows each kind of entity needs:**
- **Players:** all 7, since anyone can use any weapon.
- **Melee fighters:** Stand, Walk and Melee.
- **Gun users:** Stand, Walk and Firearm.
- **Orb users:** Stand, Walk, Orb, and Cast if wanted (NPCs do charged casts too).
- **Characters that never move**, such as shopkeepers: Stand, plus their weapon's row if they can fight back.
- **Loot bags and remains:** Stand only.

Which weapon type a character or creature uses is part of its design.

### 3.4 Directions (players only)
- **Down** faces the viewer, **Up** faces away, and **Left** and **Right** face the left and right of the screen.
- Which one shows depends on where the character faces relative to the camera, which can turn; each direction covers a 90° range.
- Every other entity always shows its one view, mirrored when it faces the left half of the screen.

### 3.5 Size, pivot and resolution
- **Size:** a cell is drawn 1 tile tall on screen, times the sheet's Scale (1 by default, §3.10), times a size multiplier set for each kind of character or creature in the game's data. That multiplier is how big and small creatures, or a towering boss, are made.
- **Pivot:** the bottom-centre of the cell, plus one pixel, is the entity's spot on the ground. Put the feet, or the lowest point, on the bottom row, centred.
- **Resolution:** any cell size works. Use the same number of pixels per tile for every sheet: a cell's pixel height divided by its on-screen height in tiles. Otherwise characters look mismatched next to each other.
- **Shadows:** don't paint ground shadows under sprites. The sprite stands upright, so a painted shadow would hang in the air.

### 3.6 Making sprites from 3D models (pre-rendering)
1. **Scale:** model at 1 unit = 1 tile, the same scale as the world models in §5, with the origin on the ground between the feet.
2. **Camera:** render with an orthographic camera tilted 45° down, matching the game.
   - Set its view so the cell's height covers exactly (Scale × size multiplier) tiles.
   - In Unity that is an orthographic size of half that height. In Blender, Orthographic Scale is the full height or width of the view, whichever is larger.
   - Then models look the same size in sprites as they would as world models.
3. **Facing:**
   - Players: render Down with the model facing the camera, Up facing away, and Left and Right facing the screen's left and right.
   - Everything else: one view, facing right.
4. **Framing:** line up the model's origin with the horizontal centre of the cell, and its lowest point with the bottom row.
5. **Light:** light it like the world's fixed sun. Brightest from above, then the side facing the camera, then the right, the left, and darkest from behind. The world uses these strengths: top 1.0, front 0.84, right 0.74, left 0.68, back 0.6. Keep it soft. The game adds day, night and torchlight on top.
6. **Output:** transparent background with no anti-aliasing, or with alpha cleaned to fully opaque or fully clear. Make two frames per action, as in §3.3.
7. **Masks:** for players, render the clothing mask with the same frames (§3.7).

### 3.7 Player clothing masks (armour colour)
- **File:** `player_N_mask.png` beside `player_N.png`, the same size and layout:
  - **Red** (255, 0, 0) marks clothing;
  - **one or two green pixels** (0, 255, 0) per cell sit just above the top centre of the head, where hats go;
  - everything else is black.
- **What armour does:** worn armour rotates the hue of the red-marked pixels. Each tier shifts it by about 9° to 41°, alternating direction from tier to tier and varying slightly by faction. The designer wants a minor shift, not a new colour.
- **Colour the clothing:** greys, black and white have no hue to rotate, so clothing must have some colour for armour to show.
- **Without a mask**, a player sheet shows no armour colour, and hats sit at a default height.
- **Templates:** `Art/Templates` has a mask template for every player sheet.

### 3.8 Hats
- **Files:** named after the hat item's art name, which is currently `hat_<melee|firearm|orb>_<tier>.png`, for example `hat_orb_3.png`.
- **Layout:** one row of 4 square cells, **Down, Up, Left, Right**, each as big as a character cell.
- **Anchor:** the point that rests on the head (the green mask pixel) is the middle of the cell's width, a quarter of the way up from its bottom.
- **Same on everyone:** hats look the same on every player character and have no animation, so keep head sizes and positions consistent across the 5 player sheets.
- **Drawing order:** hats are drawn in front of the character in all 4 directions.

### 3.9 Sprite names
The creatures, NPCs and items in the game now are placeholders. The designer is designing every enemy and item themselves, and will tell you what to make and what each sprite is called. Don't base any design on the placeholders in the project.

How sprite names work:
- **Players:** `player_1` to `player_5`, one per faction, because each faction is its own race. Each has a clothing mask, `player_N_mask.png` (§3.7), all 7 rows and 4 directions.
- **Every other character or creature:** each kind has a sprite name in the game's data, and its sheet is that name plus `.png`, with 2 columns.
- **Per faction:** a kind that belongs to the factions can have one sheet per faction, named `<name>_<faction number>.png`. A sheet without the number serves every faction.
- **Directional:** a name ending in `_dir` gives a sheet 8 columns and 4 directions, like a player's. The design gives directions to players only, so ask before using it.
- **Borrowed art:** a kind of creature can borrow another kind's sheet, tinted 65% towards its region's colour (the designer chooses each region's colour), until it has its own. The game uses this for regional versions of a creature, so a sheet that others borrow should be fairly neutral in colour.
- **Loot:**
  - `lootbag` is items dropped by a player, shown as a bag.
  - `corpse` is an enemy's remains holding its loot: in the designer's words, a pile of a few bones, flesh and blood.
  - Both use the Stand row only; frame 2 can add a glint.
- **Hats:** see §3.8.

### 3.10 Tuning a sheet
Each sheet's `Resources/HotW/SpriteSets/<name>.asset` holds these settings. Re-importing the PNG keeps them.

| Setting | Default | What it does |
|---|---|---|
| Scale | 1 | Cell height in tiles |
| Flip To Face | on | Mirrors single-view sprites when they face left |
| Stand Frame Time | 0.55 s | Seconds per stand frame |
| Low Health Speedup | ×2 | How much faster standing alternates below 50% health |
| Walk Stride | 0.5 tiles | Distance walked per walk frame |
| Shot Time | 0.1 s | How long the firing frame shows |
| Aim After Shot Time | 0.25 s | How long the aim frame shows after a shot |
| Ready Portion | 0.15 | Share of the weapon cooldown spent on the ready frame |
| Swing Portion | 0.55 | Share of the weapon cooldown spent on the swing frame |
| Dash Start Time | 0.06 s | How long the first dash frame shows |
| Bolt Ready Time | 0.05 s | How long the orb ready frame shows |
| Bolt Shoot Time | 0.15 s | How long the orb shooting frame shows |
| Release Time | 0.3 s | How long the cast release frame shows |

---

## 4. Item icons

- **Files:** `HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/<item number>.png`, square. Create the folder if it doesn't exist. Items without an icon show a coloured square with their initials.
- **Display size:**
  - An inventory slot is 48 UI units, and the icon is drawn up to 42 units, scaled to fit.
  - A UI unit is 1 pixel at 1280×720 and 1.5 pixels at 1920×1080.
- **Import settings:** these icons get Unity's default settings, which are smoothed and compressed. For pixel-sharp icons, select them in Unity and set Filter Mode **Point**, Format **Truecolor** and **Generate Mip Maps** off.
- **Which items:** the items in the game now are placeholders. The designer is designing every item and will give you the list. In the game, the admin command `/items` lists each item with its number. Weapons only creatures use, such as claws or bites, never appear in an inventory and need no icon.
- **Shown on characters:** of everything a player can equip, only hats appear on the character (§3.8) and armour tints its clothing (§3.7). Other items appear only as icons.

---

## 5. World art

### 5.1 Where it goes
- **Folder:** save models (FBX is best; OBJ works) and textures (PNG) in `HotW-Client/Assets/HotW/Art/World/`. Subfolders are fine, but every file name must be unique.
- **Import:** each file imports automatically into `Resources/HotW/WorldArt/`. The Console reports each model's size in tiles.
- **No art yet:** anything without art keeps its placeholder. With no world art at all, the world looks exactly as it does now.
- **Templates:** `HotW-Client/Assets/HotW/Art/WorldTemplates/` (regenerated by **HotW > Art > Export World Model Templates**) holds:
  - an OBJ of every block, wall piece and building, at the exact size, position and facing the game expects;
  - `world.png`, the palette they share, with `world_mask.png` and `world.mtl`;
  - a `ground_*.png` for every ground.
  Start from these. Files in the templates folder are never used by the game.

### 5.2 Rules for every model
- **Size and origin:** 1 unit is 1 tile. The origin is the centre of the tile on the ground; for a building, the centre of its footprint.
- **Facing:** north is +z (the top of the screen at the starting camera angle), so the side facing the camera is south.
- **Collision:** collision is per whole tile and is the game's, not the model's. A blocking block should look as if it fills its tile, and a walk-over block should look low and flat (§5.4).
- **Height:**
  - The placeholders are about 1-1.15 tiles tall for walls, 0.6 for hedges and about 1.7 for trees.
  - Much taller walls or props hide the characters behind them, since nothing in the world turns see-through.
  - Keep gameplay readability in mind when exaggerating sizes.
- **Static only:** world models have no animation and no skinned meshes.

### 5.3 Textures, masks and shading
- **Display:** textures are shown pixel-sharp, with no smoothing and no mipmaps, in the PS1 manner. Any size works; keep them small.
- **One atlas:** all world textures, model and ground, are packed at start-up into one atlas of at most 4096 × 4096. Over that, they get shrunk.
- **Cut-out:** pixels below 50% alpha are cut out, which suits leaves, fences and grates.
- **Which texture a model uses:**
  - `name.png` for `name.fbx`.
  - Failing that, the name is shortened one `_part` at a time: `basewall_corner_2` → `basewall_corner` → `basewall`.
  - Then `world.png`, a texture page shared by everything, as on the PS1.
- **Masks:** `<texture>_mask.png`, the same size as the texture:
  - **red** shows the owning faction's colour, multiplied in. This works on base walls, building walls and doors, buildings, placed walls, doors and torches, lampposts and beds;
  - **green** glows in the dark.
  - Templates mark only the glowing parts, so paint red wherever faction colour belongs.
- **Shading:** the game shades models with a fixed sun: sides darker than tops, and darker near the ground. Vertex colours are multiplied in.
  - So paint textures without built-in lighting.
  - Or paint the lighting in, as PS1 games often did, and turn Sun Shading off for that model (§5.9).
- **Not implemented:** the PS1's wobbly vertices and warped textures. Ask if wanted.

### 5.4 Blocks
**Solid** means nothing can walk through it. **Stops shots** means bullets and spells hit it; shots pass over the others.

| File name | What it is | Solid | Stops shots | Notes and placement |
|---|---|---|---|---|
| `stonewall` | Stone wall | Yes | Yes | Wall pieces (§5.5). Placeholder 1.0 tall. |
| `lumberwall` | Wall built by players from lumber | Yes | Yes | Pieces. Owner's faction colour. 0.95. |
| `basewall` | Faction base wall (only when the server turns base walls on) | Yes | Yes | Pieces. Faction colour. 1.15. |
| `buildingwall` | Walls of a building that has no model of its own | Yes | Yes | Pieces. A roof is drawn over it. 1.1. |
| `interiorwall` | Walls of building interiors | Yes | Yes | Pieces. 1.0. |
| `crackedwall`, `metalwall` | Other walls (cracked walls can be broken) | Yes | Yes | Pieces. 1.0. |
| `hedge` | Hedge | Yes | No | Pieces. 0.6. |
| `door` | Door placed by players | Yes, except for its owner's faction | Yes | Made running east to west between walls; turned to fit its wall. Owner's colour. 0.95. |
| `buildingdoor` | Door tile of a building without a model; walking onto it goes inside | No | Yes | Made with the outside facing south. |
| `tree` | Tree (chopping it leaves a stump that regrows) | Yes | Yes | Random quarter turn. About 1.7. |
| `stump` | Stump | No | No | Random turn. Low. |
| `boulder` | Boulder | Yes | Yes | Random turn. About 0.6. |
| `crate` | Crate | Yes | Yes | Random turn. 0.72. |
| `table`, `sawbench` | Furniture | Yes | No | As made |
| `pillar` | Pillar | Yes | Yes | 1.62 |
| `bed` | Bed, in medic buildings | Yes | No | Made with the head to the north; turned so the head is against its wall. Faction colour (blanket). |
| `torch` | Torch placed by players | No | No | Lights 6 tiles. Make the flame glow (green in the mask). Owner's colour. |
| `lamppost` | Lamppost | Yes | Yes | Lights 7 tiles; glow the lamp. Faction colour. 1.85. |
| `rubble` | What's left of a collapsed building | No | No | Random turn. Low. |
| `interiorexit` | Doormat marking the way out of an interior | No | No | Glows |

Add an ending for versions; the most specific that exists is used:
- `_<faction>` for one faction, such as `basewall_2`;
- `_<ground>` for blocks on one ground, such as `tree_snow` for trees growing on snow (ground names in §5.7);
- `_v2`, `_v3` and so on for variants, chosen at random per tile, such as `tree_v2`.

### 5.5 Wall pieces
- **Plain model:** a wall can be one plain model, used everywhere.
- **Pieces:** or it can have pieces, which the game turns to fit the walls next to them:
  - `_post`: on its own;
  - `_end`: joins only to the north;
  - `_straight`: runs north to south;
  - `_corner`: joins north and east;
  - `_tee`: joins north, east and south;
  - `_cross`: joins all four sides.
  For example: `stonewall_corner.fbx`.
- **What joins:** walls join any wall, building wall or placed door next to them.
- **Missing pieces:** a piece that has no model uses the plain one.
- **Thickness:** walls fill whole tiles, so a straight wall section is as thick as a tile.

### 5.6 Buildings
A building model replaces the building's walls and roof. It chars as the building burns (below 50% health), with flames sitting on top of it, and is replaced by rubble tiles when destroyed. Interiors are separate rooms built from blocks (§5.4) and wood floor.

| Kind | Footprint, x by z (tiles) | Notes |
|---|---|---|
| `keep` | 10 × 7 | Each base's main building; door always south. The non-playable faction's lair has one too (faction 7). |
| `hall` | 8 × 6 | |
| `sawmill` | 7 × 5 | |
| `medic` | 7 × 5 | Where dead characters wake up; the placeholder has a red-cross sign |
| `workshop` | 6 × 5 | |
| `quartermaster` | 6 × 5 | |
| `house` | 5 × 4 | Also abandoned houses in the wild, which belong to no faction |

- **`building_<kind>`:** made with its door in the middle of the south side; for even widths, the door is the tile just east of the middle. South doors use it as made; north doors use it mirrored front to back.
- **`building_<kind>_end`:** the same building with its door on a short side, made facing south, so the footprint is z by x. East doors use it turned; west doors use it turned and mirrored.
- **Facing-specific models (optional):** `building_<kind>_north`, `_east` and `_west` are made already facing that side and used as they are. Use them for lettering or any detail that mustn't be mirrored.
- **`_<faction>` endings** work too, such as `building_house_3` or `building_house_end_3`.
- **Footprint:** the model must fill exactly its footprint: walls on the footprint's edges, with a roof allowed to overhang a little.

### 5.7 Ground
- **Textures:** `ground_<name>.png` for `grass`, `dirt`, `sand`, `snow`, `ash`, `mud`, `blight`, `stone`, `woodfloor`, `water` and `road`.
  - Each covers 32 pixels per tile by default; a 64-pixel texture covers 2 × 2 tiles. **Tiles Across** on its asset changes that.
  - They must tile seamlessly.
- **Where each appears:**
  - each faction's land (§8): grass (faction 1), ash (2), snow (3), mud (4), sand (5), and blight for the non-playable faction (7);
  - dirt patches;
  - stone for plazas and under buildings, and road for paths;
  - wood floor inside buildings;
  - water, which is drawn a little lower with banks (the banks use the neighbouring ground's texture). The edge of the world is a black void.
- **Edges:** where two grounds meet, the higher priority spills over the lower with a ragged edge, about half a tile into the lower ground.
  - `ground_blend.png`, a greyscale noise image, shapes that edge.
  - Natural grounds blend; road, stone, floors and water keep straight edges.
  - Default priority, lowest first: dirt, mud, sand, ash, grass, snow, blight, road, stone, wood floor.
  - Priority, Blend Edges and Tiles Across are settings on `Resources/HotW/WorldArt/Ground/<name>.asset`.

### 5.8 Budgets
The game must stay Xbox 360 compatible (Unity 5.4, 512 MB of memory shared with everything else), and a 16 × 16-tile chunk of world is drawn in one go:
- **Small props and wall pieces:** tens to about 150 triangles.
- **Trees:** about 150-300 triangles. A forest chunk can hold a hundred.
- **Buildings:** up to about 1,500 triangles.
- **Hard limit:** 30,000 vertices per model.
- **Textures:** keep the total under one 4096 × 4096 atlas, ideally well under. For example, 60 textures at 256 × 256 fit in 2048 × 2048.

### 5.9 Settings on a model's asset
These are on `Resources/HotW/WorldArt/Models/<name>.asset` and survive re-importing.

| Setting | Use it when |
|---|---|
| Scale, Offset | The model came in the wrong size or position |
| Quarter Turns | It faces the wrong way |
| Mirror X | It came in back to front |
| Flip Faces | It came in inside out: you see far walls through near ones |
| Turn | Random quarter turns: Auto (props only), Random (always) or Fixed (never) |
| Sun Shading | Its lighting is painted in |

**HotW > Art > Reimport World Art** re-bakes everything. FBX export from Blender has not been tested in this project. After importing a model, check its size in the Console and fix any mismatch with these settings.

---

## 6. Checking art in the game

**Opening Unity**
- The project needs Unity **5.4.1f1** (`C:\Program Files\Unity\Editor\Unity.exe`).
- It crashes about 7 seconds after starting unless its web services are blocked, so start it with these settings:
  ```
  set HTTP_PROXY=http://127.0.0.1:9
  set HTTPS_PROXY=http://127.0.0.1:9
  "C:\Program Files\Unity\Editor\Unity.exe" -projectPath <project folder>\HotW-Client
  ```
- From a shell, `HotW-Client/tools/unity-batch.sh HotW.EditorTools.BuildTools.BuildWindows` imports new art and builds `HotW-Client/Builds/Windows/HotW.exe`.

**Import messages** in the Console or log confirm what was picked up:
- `HotW: sprite set '...' updated`
- `HotW: world model '...' baked ...` (with its size in tiles)
- `HotW: ground '...'`

**Running the game**
1. Build and start the server: `dotnet build HotW-Server/src/HotW.Server`, then `dotnet HotW-Server/src/HotW.Server/bin/Debug/net8.0/HotW.Server.dll`. The first account created becomes an admin.
2. Start the client, either Play in Unity or `Builds/Windows/HotW.exe`, and connect to `127.0.0.1`.

**Useful admin chat commands**

| Command | What it does |
|---|---|
| `/settime day`, `dusk`, `night`, `fullmoon` | Sets the time of day |
| `/tp x z` | Moves you to a spot |
| `/tpb medic` (or any building name) | Takes you to your faction's building of that name |
| `/spawn <type> [count]` | Spawns creatures; `/types` lists the types |
| `/give <item>`, `/equip <item>` | Gives you an item, or puts on armour and hats |
| `/place lumber 1 2` (or `door`, `torch`) | Builds next to you |
| `/buildinghp 30` | Sets the nearest building's health, so it burns |
| `/god` | Makes you invulnerable |

Also: F3 shows a debug overlay with how many world models and ground textures loaded, Q and E turn the camera, and the mouse wheel zooms.

**Automated screenshots:**
```
HotW.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -hotw-host 127.0.0.1 -hotw-user <name> -hotw-pass <password> -hotw-autologin -hotw-autocreate -hotw-cmd "/settime day;/tpb keep" -hotw-yaw 0 -hotw-shot out.png -hotw-shot-at 7 -hotw-quit-after 9
```
The `-hotw-cmd` commands need an admin account, and `-hotw-yaw 180` looks south.

---

## 7. Project conventions

- **Art only:** add art through the pipelines above. Don't change gameplay, the camera, the animation rules or other code unless the designer asks.
- **Build number:** after each delivered batch of changes, raise `Build` in `HotW-Client/Assets/HotW/Shared/Core/BuildInfo.cs` by one and add an entry to `CHANGELOG.md`. The game shows the build number at the top left.
- **Names:** use names exactly as given, in lower case: the world-art names in this guide, and the names the designer gives for characters, creatures and items.
- **Generated assets:** don't edit the generated `.asset` files except for their settings. Delete a source file and its generated asset goes too.
- **Placeholders:** every creature, NPC and item in the project is a placeholder the designer will replace with their own designs. That includes the sprite templates, the game data and the lists in the README. Make what the designer specifies.
- **Design documents:** `Brief.txt`, `Brief2.txt` and `Brief3.txt` are the designer's.

---

## 8. Appendix: factions

There are 5 playable factions. Each is its own race, so each has its own player character (`player_1` to `player_5`), and each has its own land around its base. There is also a non-playable faction (7) with land of its own; number 6 is the wild creatures. The current names of the factions are placeholders.

| Faction | Land (ground) |
|---|---|
| 1 | grass |
| 2 | ash |
| 3 | snow |
| 4 | mud |
| 5 | sand |
| 7 (non-playable) | blight, with some ash |

Each faction and its land has a colour. It tints the faction-coloured parts of world models (red in masks, §5.3) and the regional versions of creatures that borrow art (§3.9). The designer chooses these colours, so ask for them rather than picking your own.

Faction numbers appear in file names, for example `player_3`, `basewall_2` or `building_house_5`.
