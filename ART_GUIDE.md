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
  - neutral daylight, so by day the colours in your textures are the colours on screen;
  - dim blue at night, about a fifth to a third of daylight, fading in and out over about a minute either side of dusk and dawn;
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
- **White clothing with an unarmoured sheet** (how The Wicked are made, and the way to go for real art):
  - `player_N.png` has the clothing in white or light grey, shaded.
  - `player_N_unarmoured.png` is the same sheet, cell for cell, with the clothing in its own colour (black for The Wicked).
  - With no armour, the game shows the unarmoured sheet. With armour, it shows the white sheet and multiplies the red-marked pixels by the armour's colour before lighting. The colour is the faction's colour turned by the tier's hue shift (about 9° to 41°, alternating direction from tier to tier and varying slightly by faction), at 75% saturation and 55% brightness.
  - Hats and the mask always come from `player_N`, so the two sheets must share their silhouettes and head positions.
- **Coloured clothing without an unarmoured sheet** (the placeholders): armour rotates the hue of the red-marked pixels by the same shifts. Greys, black and white have no hue to rotate, so this only works on coloured clothing.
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
- **Players:** `player_1` to `player_5`, one per faction, because each faction is its own race. Each has a clothing mask, `player_N_mask.png` (§3.7), all 7 rows and 4 directions, and optionally `player_N_unarmoured.png` (§3.7).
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
- **Collision:** collision is the game's, not the model's. Each blocking block has a square hitbox centred on its tile, used for both walking and shots. Walls, doors and buildings fill the whole tile; thin props have smaller boxes (Half in `Shared/World/Tiles.cs`, given as the box's width in tiles):

  | Block | Hitbox width |
  |---|---|
  | tree | 0.3 (the trunk) |
  | boulder, crate | 0.8 |
  | table, saw bench, bed | 0.9 |
  | pillar | 0.7 |
  | lamppost | 0.3 |

  A model should roughly fill its box at the ground. Wider leaves or canopy above it are fine. A walk-over block should look low and flat (§5.4). If a model's base is much wider or thinner than its box, tell the designer so the box can be changed.
- **Height:**
  - The placeholders are about 1-1.15 tiles tall for walls, 0.6 for hedges and about 1.7 for trees. West Wood's tree models are drawn at 1.3 times their size (Scale, §5.9), so their canopies spread over the tiles around them, as the designer asked; only the trunk (0.3 of a tile wide) blocks walkers and bullets.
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
- **Shadows under props:** don't paint a shadow under a model or into a ground texture. The game draws two:
  - a soft, round shadow on the ground around trees, boulders, bushes and other props;
  - a tight, dark contact shadow right at the base, shaped like the model's foot and turned with it. The foot is everything within 0.3 tiles of the model's lowest point, seen from above. So model the base where the prop really touches the ground: the wheels and sills of a car, the post of a mailbox, the legs of a chair. For bushes only the lowest quarter of the model's height counts, so twigs splayed out near the ground don't widen the shadow, and the game then widens it a little.
  - Chain-link and fences get only a faint line. Hedges built from joined pieces get no contact shadow yet.
- **Fog:** outdoors, black fog darkens everything with distance from the player: clear for 7 tiles, thickest (85%) at 17. Height counts as nearness, so tall things stand out of it a little, and glowing parts (green in the mask) shine through. Indoors there is none. `/fog off` in chat turns it off on your computer while checking art, and `/fog reset` puts it back.
- **Not implemented:** the PS1's wobbly vertices and warped textures. Ask if wanted.

### 5.4 Blocks
**Solid** means nothing can walk through it. **Stops shots** means bullets and spells hit it; shots pass over the others.

| File name | What it is | Solid | Stops shots | Notes and placement |
|---|---|---|---|---|
| `stonewall` | Rock wall: outcrops in the wild and the edge of the world | Yes | Yes | Shaped by the game (§5.5), so a model with this name is not used; `stonewall.png` covers it. 1.0 tall. |
| `lumberwall` | Wall built by players from lumber | Yes | Yes | Pieces. Owner's faction colour. 0.95. |
| `basewall` | Faction base wall (only when the server turns base walls on) | Yes | Yes | Pieces. Faction colour. 1.15. |
| `buildingwall` | Walls of a building that has no model of its own | Yes | Yes | Pieces. A roof is drawn over it. 1.1. |
| `interiorwall` | Walls of building interiors | Yes | Yes | Pieces. 1.0. |
| `ruinwall` | Stone walls of ruins and of the Hollow's ring | Yes | Yes | Pieces. 1.0. With no model, shaped by the game (§5.5). |
| `crackedwall`, `metalwall` | Cracked and metal ruin walls (cracked walls can be broken) | Yes | Yes | Pieces. 1.0. With no model, shaped by the game (§5.5). |
| `bush` | How a hedge is drawn: hedges only grow wild, mostly in clumps (West Wood and the Mirefolk's land) | No | No | Random turn. Tried before `hedge` models, so a hedge is a bush wherever one exists (`bush_1` is West Wood's). |
| `hedge` | Hedge with no bush model | No | No | Pieces. 0.6. With no model, the game shapes hedges itself (§5.5). |
| `door` | Door placed by players | Yes, except for its owner's faction | Yes | Made running east to west between walls; turned to fit its wall. Owner's colour. 0.95. |
| `buildingdoor` | Door tile of a building without a model; walking onto it goes inside | No | Yes | Made with the outside facing south. |
| `tree` | Tree (chopping it leaves a stump that regrows) | Yes | Yes | Random quarter turn. About 1.7; West Wood's are drawn at 1.3 times their size. |
| `stump` | Stump | No | No | Random turn. Low. |
| `boulder` | Boulder | Yes | Yes | Random turn. About 0.6. |
| `crate` | Crate | Yes | Yes | Random turn. 0.72. |
| `table`, `sawbench` | Furniture | Yes | No | As made |
| `pillar` | Pillar; also the brick posts scattered about The Wicked's village (`pillar_1`, `pillar_1_v2`) | Yes | Yes | 1.62. In villages: random turn, faction ending. |
| `bed` | Bed, in medic buildings | Yes | No | Made with the head to the north; turned so the head is against its wall. Faction colour (blanket). |
| `torch` | Torch placed by players | No | No | Lights 6 tiles. Make the flame glow (green in the mask). Owner's colour. |
| `lamppost` | Lamppost; The Wicked's (`lamppost_1` and variants) are open braziers | Yes | Yes | Lights 7 tiles; glow the lamp. Faction colour. 1.85. A model listed in the fire file (§5.10) gets animated flames and a soft halo instead of the plain glow, and flickers like fire. |
| `campfire` | Ritual fire at the edge of a village clearing | Yes (0.8 square) | No | Lights 4.5 tiles. Random turn. Flames from the fire file (§5.10). |
| `sedge` | Tufts of sedge by walls and in clumps | No | No | Random turn. Faction ending (`sedge_1`). |
| `binbag` | Refuse sacks against walls | No | No | Random turn. Faction ending (`binbag_1`). |
| `rubble` | What's left of a collapsed building | No | No | Random turn. Low. |
| `interiorexit` | Doormat marking the way out of an interior | No | No | Glows |

Add an ending for versions; the most specific that exists is used:
- `_<faction>` for one faction, such as `basewall_2`. For **trees, stumps, boulders, bushes and hedges**, it means that faction's biome, wherever in the biome they grow: `tree_1` and `stump_1` are West Wood's, on its grass and on its dirt patches alike. Use this for a biome's own props;
- `_<ground>` for blocks on one ground, such as `tree_snow` for trees growing on snow (ground names in §5.7);
- `_v2`, `_v3` and so on for variants, chosen at random per tile, such as `tree_v2`.

#### The Wicked's neighbourhood props
These blocks are drawn with the art agent's models under these exact names: no faction or variant endings, and a tile picks one of a row's names at random. Pivot at the middle of the base, front facing south. The game turns them as the neighbourhood generator says and sets them down a little askew: swung off square and moved a little off the tile's middle, the same way every time for a tile.

| File names | What it is | Solid | Stops shots | Notes |
|---|---|---|---|---|
| `wicked_curb_post`, `wicked_curb_flag`, `wicked_curb_sandbrick`, `wicked_curb_redbrick` | Mailboxes, one on the verge beside each house's walk | Yes (0.2 square) | No | Faces the street, swung up to about 7°, never moved |
| `wicked_curb_bin`, `wicked_curb_bin_ajar` | Wheelie bins, at a front corner of a garden or in the gap beside it | Yes (0.34 square, inside the model, so players fit between props a tile apart) | Yes | Faces the street, swung up to about 25° |
| `wicked_curb_drum`, `wicked_curb_drum_open` | Oil drums against a house front or by its fence | Yes (0.3 square) | Yes | Random quarter turn, swung up to about 25° |
| `wicked_curb_drum_fire` | Burn barrels, in front of the gaps between houses | Yes (0.3 square) | Yes | As drums. Lights 4.5 tiles and flickers. Flames from the fire file (§5.10). |
| `wicked_curb_chair` | Lawn chairs, by a walk or in a recess of a house | Yes (0.32 square) | No | Faces the street, swung up to about 35° |
| `wicked_curb_bag`, `wicked_curb_bag_squat` | Rubbish bags by the bins | No | No | Swung up to about 45° |

#### Scenery pieces (more than one tile)
These are placed by the village generator as one piece over several tiles and turned in quarter turns as a whole. Make them centred on their footprint (pivot at its middle, on the ground), with their front facing south. Faction endings work as for blocks (`well_1` is The Wicked's).

| File name | What it is | Footprint, x by z | Solid | Stops shots |
|---|---|---|---|---|
| `well` | The well in the middle of every village plaza | 3 × 3 | Yes | Yes |
| `fence` | An iron fence panel, running along x | 3 × 1 | Yes (a thin rail, 0.16 deep) | No |
| `barn` | A shuttered barn (no door, no interior) | 4 × 3 | Yes | Yes |
| `shack` | A boarded shack (no door, no interior) | 3 × 3 | Yes | Yes |
| `wicked_c1500_1995`, `wicked_camry_1999`, `wicked_cherokee_1996`, `wicked_mustang_1992` | A car in a garage apron or parked along a verge. The C1500 and Camry take turns; about half the cars (picked by where they stand) are the Cherokee in place of a C1500 or the Mustang in place of a Camry. More models do not mean more cars | 2 × 3 | Yes (the body: 1.24 wide, the full 3 long) | Yes |
| `wicked_chainlink`, `wicked_chainlink_sag`, `wicked_chainlink_torn` | A chain-link section along the front or side of a garden | 2 × 1, on the footprint's south edge | Yes (a strip 0.12 deep along the edge) | No |
| `wicked_chainlink_return` | A short chain-link return at the end of a front fence | 1 × 1, on its south edge | As above | No |

- **Chain-link** stands on the edge between tiles, not in their middle: make it along x, with the wire on the footprint's south edge and the pivot in the middle of that edge.
  - Each section brings the post at one end. Where a section's other end meets no other section, the game adds `wicked_chainlink_post` there.
  - The neighbourhood's pieces carry no faction ending.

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
- **Walls the game shapes:** `stonewall` is never built from models or pieces, and `crackedwall`, `metalwall`, `ruinwall` and `hedge` are shaped the same way wherever they have no model. The game shapes them so they look less like tiles:
  - neighbouring wall tiles join into one mass, with sides that lean in, a bevel around the top, outer corners cut back, inner corners filled out, and an outline that wanders a little in and out of the tile edges;
  - rock is rough: a ledge part way up its sides, kinks along its outline, a bumpy top shaded facet by facet, and humps inside big masses;
  - the masonry walls (cracked, ruin and metal) are bevelled blocks with their corners cut straight across, and cracked walls get dark cracks;
  - hedges are shaped the same way, low and rounded, in the leaf colour of their biome's trees;
  - walls still collide per whole tile.
- **Wall textures:** `<wall>.png` (`stonewall.png`, `crackedwall.png`, `metalwall.png`, `ruinwall.png`, `hedge.png`) covers the faces of the walls the game shapes:
  - 32 pixels per tile (Tiles Across on `Resources/HotW/WorldArt/Surfaces/<wall>.asset` changes that); it must tile seamlessly;
  - sides take it as seen from the side they face, upright on every side; tops take it as seen from above;
  - paint it without lighting: the sun shading, the darker foot and the facets come from the game;
  - the same file is the texture of that wall's models, if it has any;
  - without one, the faces are flat placeholder colours.

### 5.6 Buildings
A building model replaces the building's walls and roof. It chars as the building burns (below 50% health), with flames sitting on top of it, and is replaced by rubble tiles when destroyed. Interiors are separate rooms built from blocks (§5.4) and wood floor.

| Kind | Footprint, x by z (tiles) | Notes |
|---|---|---|
| `keep` | 10 × 7 | Door always south. Only the non-playable faction's lair (faction 7) has one for now: faction bases no longer have a keep, and a well will stand in the middle of their plazas instead. |
| `hall` | 8 × 6 | |
| `sawmill` | 7 × 5 | |
| `medic` | 7 × 5 | Where dead characters wake up; the placeholder has a red-cross sign |
| `workshop` | 6 × 5 | |
| `quartermaster` | 6 × 5 | |
| `house` | 5 × 4 | Abandoned houses in the wild (no faction) use West Wood's hideout instead, below |

- **`building_<kind>`:** made with its door in the middle of the south side; for even widths, the door is the tile just east of the middle. South doors use it as made; north doors use it mirrored front to back.
- **`building_<kind>_end`:** the same building with its door on a short side, made facing south, so the footprint is z by x. East doors use it turned; west doors use it turned and mirrored.
- **Facing-specific models (optional):** `building_<kind>_north`, `_east` and `_west` are made already facing that side and used as they are. Use them for lettering or any detail that mustn't be mirrored.
- **`_<faction>` endings** work too, such as `building_house_3` or `building_house_end_3`.
- **Footprint:** the model must fill exactly its footprint: walls on the footprint's edges, with a roof allowed to overhang a little.
- **The Wicked's houses** use three models of their own, each with its own footprint shape. The game turns them in quarter turns to face their street, never mirrored, with the middle of the model's bounds on the middle of the footprint. Make them with the door facing south.

  Only the wall tiles block walkers. The open corners are lawn, so a T or an L must fill its own shape, not the whole rectangle. In the shapes below, north is at the top, `#` is wall, `D` the door and `.` open lawn.

  | Model | Shape | Footprint, x by z | Rows, north to south |
  |---|---|---|---|
  | `building_house_1` | Box | 5 × 4 | `#####` `#####` `#####` `##D##` |
  | `wicked_house_606` | T | 7 × 5 | `#######` `#######` `#######` `..###..` `..#D#..` |
  | `wicked_house_707` | L | 6 × 4 | `######` `######` `####..` `###D..` |

  The L's open corner is its garage apron: the front fence leaves it open, and sometimes a car stands in it.

  The neighbourhood has two houses of each model, give or take one (`HomesPerModel` in `WorldGenerator.Suburb.cs`), so it grows only as house models are added. A new model also needs its shape added to `HouseStyle` in `Structures.cs` before the game builds it.
- **Stand-ins:** a faction building with no model of its own, in a faction that has a house model, is drawn as that house scaled up to fill its footprint (The Wicked's workshop and quartermaster for now).
- **Lit windows:** green in a building's mask glows in the dark. House lights are off by day: the game turns the windows into dark glass, lights them one at a time around dusk and puts them out the same way at dawn. Porch lights and door glass count as windows.
  - Paint the windows lit, with green in the mask over the lit glass. The warm orange glow painted round it, up to 8 pixels from the green (through dark grille bars and frames), counts as window too and goes dark with it. Keep brick, boards and shutters off that orange. The reach is `WindowReach` in `WorldArt.cs`.
  - Patches of window light up to 6 pixels apart (in a 512 mask) are one window and light together, such as the panes either side of a pale rail. The gap is `WindowJoin`.
  - At night each lit window also gets a soft halo, tinted by the texture's colour there. A window on a wall seen edge-on, or facing away from the camera, has none. The game finds windows in the mask, so they can be painted onto a wall and need no triangles of their own.
  - **The full rules, for whoever paints the masks, are in [WINDOW_LIGHTS.md](WINDOW_LIGHTS.md):** which models switch, what counts as glow, what lights together, and how to check it. Paint the mask with the model; the game does the rest.
- **Abandoned houses:** every factionless house in the wild is drawn as `westwood_hideout` (5 × 4, pivot in the middle on the ground, never mirrored). A south door uses it as made and a north door turns it half round. A door on a short side uses `westwood_hideout_east` turned three quarters, or `westwood_hideout_west` turned a quarter (both made 4 × 5). Without that art, the generic `building_house` is used. Its rear windows are painted dark on purpose.
- **Attachments**, drawn apart from the building so they can move. Positions are in the building model's own frame, from the art notes:
  - `sawbench_<faction>`: the saw bench on The Wicked's open sawmill deck (the deck is the two west columns of the model, walkable). Players use it with the interact key.
  - `building_sawmill_canopy` and `building_sawmill_canopy_end` (`_1`): the low roof over the deck, in the building's frame. It fades out while the player stands under it.
  - `medic_sign_<faction>`: the medic's hanging sign, made about its hinge. It swings when the player walks through it.

### 5.10 Fire sprites
Flame sprite sheets go in `Assets/HotW/Resources/HotW/Effects/`, with the art's `wicked_fire.json` saved there as `wicked_fire.txt`. It lists the flames on each model by its full name (for example `lamppost_1_v3`): position in the model's own frame, width, height, frame offset and sheet. Sheets are 4 × 4 frames, read left to right and top to bottom at 12 frames a second, imported pixel for pixel. Flames face the camera, are never dimmed by night, and every tile gets its own phase. The neighbourhood's burn barrels (`wicked_curb_drum_fire`) burn this way too; their flames follow the barrel's swing.

### 5.7 Ground
- **Textures:** `ground_<name>.png` for `grass`, `dirt`, `sand`, `snow`, `ash`, `mud`, `blight`, `stone`, `woodfloor`, `water`, `road` and `lawn`.
  - Each covers 32 pixels per tile by default; a 64-pixel texture covers 2 × 2 tiles. **Tiles Across** on its asset changes that.
  - They must tile seamlessly.
- **Where each appears:**
  - each faction's land (§8): grass (faction 1; West Wood's grass is deep red), ash (2), snow (3), mud (4), sand (5), and blight for the non-playable faction (7);
  - dirt patches, and stone patches in the land of factions 2 and 3;
  - road for each faction's plaza and the paths that lead to it; stone for ruin floors, keep interiors and under buildings. Road, stone, dirt and water look the same in every biome;
  - wood floor inside buildings;
  - lawn for the front gardens in The Wicked's neighbourhood: from the house front out to the fence, across the house's width, and in the houses' open corners;
  - water, level with the land; the ground around it spills over its edge, so shores are ragged. The edge of the world is a black void.
- **No texture yet:** a ground without a texture gets a plain one the game makes in its placeholder colour, so every ground blends.
- **Edges:** where two grounds meet, the higher priority spills over the lower and fades out into it over most of a tile, in clumps. The middle of the fade wanders 0.25 to 0.65 of a tile into the lower ground.
  - The spilling ground's bright details last longest: the game compares each pixel with the pixels around it, so blades, pebbles and cobbles reach furthest and the dark gaps between them give way first. Textures with clear light details on darker gaps blend best; nothing extra needs to be painted.
  - `ground_blend.png`, a greyscale noise image, shapes where the fade wanders.
  - Natural grounds and stone blend.
  - Roads blend too, so the gravel frays into the grass beside it.
  - Road and lawn spill only about a third as far: the middle of their fade is 0.1 to 0.25 of a tile out. A one-tile path looks about one tile wide, and a garden's lawn stays inside its fence. The share is `RoadReach` and `LawnReach` in `WorldArt.cs`.
  - Gravel also darkens towards the edge of its spill, to 83% of its brightness: a subtle shade that gives paths depth, as in the street preview. It is `RoadRim` in `WorldArt.cs`, so the road texture needs no dark border painted in.
  - Wood floor keeps straight edges on every side: it doesn't spill, and nothing spills over it.
  - On water, which no one can walk on, the land keeps a short, crisp edge close to the real tile edge, so the shore is where it looks.
  - Water can be waded through at half speed. A walker starts wading where the drawn water starts, 0.35 of a tile into the water's tile from the land (`ShoreInset` in `TileMap.cs`). Wading, a character's sprite sinks by half its figure's height (to the head anchor, §3.8; most of the sprite for creatures without one), so the water hides its lower half, and its shadow becomes a faint ripple ring. Draw sprites whole; the game does the cutting.
  - A walkable tile with a higher ground at all four corners disappears under it, so no specks are left. Water always keeps some of its middle, so a one-tile pond still shows.
  - Default priority, lowest first: dirt, mud, sand, ash, grass, lawn, snow, blight, road, stone, wood floor.
  - Priority, Blend Edges and Tiles Across are settings on `Resources/HotW/WorldArt/Ground/<name>.asset`.
- **Shores:** a band of mud runs along every shore, between the land's edge and the water: the outline round every pond and stream. It is the dirt texture, darkened.
  - The band is about an eighth of a tile wide.
  - The water itself darkens by about a quarter towards its banks.
  - `ShoreBand` and `ShoreDarkness` at the top of `WorldArt.cs` change the band, and `ShoreShade` in `ChunkMeshBuilder.cs` changes the darkening.
- **Water animation:** the water plays an animation sheet: `Assets/HotW/Resources/HotW/Effects/westwood_water.png`, with the art's JSON saved beside it as `westwood_water.txt`.
  - Its `columns`, `rows`, `frameWidth` and `fps` are read from the JSON: 4 × 4 frames of 256 × 256 at 5 frames a second, read left to right and top to bottom.
  - All water shows the same frame at once, mapped as `ground_water.png` is (32 pixels a tile).
  - The sheet must have as many rows of frames as columns.
  - It is imported pixel for pixel, uncompressed and without mipmaps.
  - Without the sheet, the still `ground_water.png` is drawn.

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
| Scale, Offset | The model came in the wrong size or position, or should look bigger than its tile (West Wood's trees are at 1.3) |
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
| `/settime day`, `dusk`, `night`, `fullmoon` | Sets the time of day (`day` is full daylight at once) |
| `/tp x z` | Moves you to a spot |
| `/tpb medic` (or any building name) | Takes you to your faction's building of that name |
| `/spawn <type> [count]` | Spawns creatures; `/types` lists the types |
| `/give <item>`, `/equip <item>` | Gives you an item, or puts on armour and hats |
| `/unequip armour` | Takes your armour off (also `hat`, `weapon`, `chain`), to see a character without armour |
| `/chop` | Fells the nearest tree, leaving a stump that later regrows |
| `/place lumber 1 2` (or `door`, `torch`) | Builds next to you |
| `/buildinghp 30` | Sets the nearest building's health, so it burns |
| `/god` | Makes you invulnerable |
| `/fog off`, `/fog reset` | Turns the fog off on your computer, or back to its defaults (anyone can use these) |

Also: F3 shows a debug overlay with how many world models and ground textures loaded, Q and E turn the camera, and the mouse wheel zooms.

**Automated screenshots:**
```
HotW.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -hotw-host 127.0.0.1 -hotw-user <name> -hotw-pass <password> -hotw-autologin -hotw-autocreate -hotw-cmd "/settime day;/tpb medic" -hotw-yaw 0 -hotw-shot out.png -hotw-shot-at 7 -hotw-quit-after 9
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

There are 5 playable factions. Each is its own race, so each has its own player character (`player_1` to `player_5`), and each has its own land around its base. There is also a non-playable faction (7) with land of its own; number 6 is the wild creatures. Faction 1 is the designer's; the other names are placeholders.

| Faction | Land (ground) |
|---|---|
| 1, The Wicked | West Wood: deep red grass, black pines living and dead. Colour red (#C8191F). |
| 2 | ash |
| 3 | snow |
| 4 | mud |
| 5 | sand |
| 7 (non-playable) | blight, with some ash |

Each faction and its land has a colour. It tints the faction-coloured parts of world models (red in masks, §5.3) and the regional versions of creatures that borrow art (§3.9). The designer chooses these colours, so ask for them rather than picking your own.

Faction numbers appear in file names, for example `player_3`, `basewall_2` or `building_house_5`.
