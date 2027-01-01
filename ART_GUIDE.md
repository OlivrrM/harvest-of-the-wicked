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
- The camera angle (45° down, orthographic) and field of view stay as they are. The one exception is playing a cartridge. The camera moves to face the West Wood CRT and returns to the player's view on exit. Keep the cabinet, glass and controls legible from the front as well as from above.
- Sprites keep their hard cut-out: a pixel is either fully shown or not shown (50% alpha threshold). There are no soft or see-through edges.

The designer's own words on graphics are in `Brief.txt` (section "Graphics") and `Brief2.txt` (armour, hats and chains).

---

## 2. How the game shows art

**Camera**
- Orthographic, looking down at 45°.
- The player can turn it all the way round (Q and E keys, or LB and RB) and reset it (X). At the starting angle it looks north, so north (+z) is the top of the screen.
- Zoom changes how much is in view, from 2.5 to 14 tiles above and below the centre. The default is 8.5.
- The game is drawn in the top 80.6% of the screen; a status panel fills the rest.

**How big a tile is on screen** (one tile across, in pixels):

| Zoom | 1280×720 | 1920×1080 | 2560×1440 | 3840×2160 |
|---|---|---|---|---|
| 2.5 (closest) | 116 | 174 | 232 | 348 |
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

**Combat effects** (Build 88)

The designer chose Cinder (A) after reviewing the five attack studies and approved the close, hand-height melee swipe. Use Build 88 as the visual reference for both.

Keep the ground visible through the attack area. A narrow hot seam marks the damage boundary, a darker lip keeps it readable against bright ground and a travelling highlight signals impact timing. Leave the centre of the pulse open. Use fine, fixed flecks and streaks in the texture so details stay still as the camera moves. Keep warning symbols off the ground.

Run node HotW-Client/tools/combat.cjs from the repository root to regenerate Resources/HotW/Effects/combat.png. The atlas includes the disc, pulse, lunge lane, travelling ring, bullet and blade trails. It uses bilinear filtering and mipmaps for distant views. The lunge strip reserves its last eighth for the point. Keep the width constant up to the last centre and size the tip from the attacker radius. The visible cut follows the weapon close to the sprite. MeleeSim controls the full hit distance separately.

Build 114 uses the designer’s preferred orange for melee, with a closing glint, notches, teeth on bites and a small orange ring at the player’s feet on overlap. The designer wants a deeper red for special warnings with the same visibility. Use a saturated crimson band and a narrow bright seam against a dark outer edge to keep the boundary distinct on red ground. Keep the centre translucent. The 1024 × 512 combat atlas has four columns. The top row contains Throw (cracks), Pulse (ripples around the safe and danger edges), Volley (triple marks) and Toxic Spit (droplets). The lower row contains the lunge with paired speed lines plus tracer and blade strips, the travelling ring, Shove (paired shock fronts) and a spare cell. Run node HotW-Client/tools/combat.cjs for melee_tell.png. Its top row unwraps over fans and strips, the lower left is the jaw and the lower right the moving glint. Keep the rim on the actual attack boundary and test over red ground at normal zoom.

Build 89 adds wild_melee.png alongside the Cinder sheet, generated by the same script. The top half supplies one tapered claw streak, reused three times for each scratch or rake. The bottom half supplies one jaw, mirrored for the lower teeth. Preserve the stray's six bite poses. The two halves close on its fourth pose. Clawed enemies use temporary raised and extended paw sprites until their final art is ready.

Build 93 uses a dedicated splatter.png sheet for ground blood. Run node HotW-Client/tools/particles.cjs to generate all three effects sheets. Keep the top three rows for 64 x 64 death splatters and the last row for four smaller landing marks. Give each spray a clear direction, a few wet beads and enough open ground between streaks to see the surface underneath. The centre marks the point of death. The full shape appears at once.

Build 92 adds orb.png to the output of HotW-Client/tools/particles.cjs. Its upper row contains four 64 x 64 frames for the charged projectile. The two 128 x 64 trails below blend as the shot travels. Keep point sampling on both rows. The quick bolt retains the smaller energy sprite in particles.png. The 22 percent desaturated blood comparison was a preview only.

Build 91 starts the rake above the raised paw and cuts down to the ground in front of the attacker. Keep three trails visible even in profile. Blood pools appear at full size on the first frame and darken as they dry. Match moving particles to the environment with small pixel grids and point filtering. The two-tile pool has 64 pixels across its texture. Small drops have eight. Keep the finer filtering on the attack indicators. Run node HotW-Client/tools/particles.cjs to regenerate Resources/HotW/Effects/particles.png. Its top two rows hold airborne blood, torn muscle, a coil of gut and mist. Build 93 moved ground stains to their own sheet and left the first three cells unused. The remaining rows supply soot, chips, sparks, wisps, flash, energy, ripples and fire. Let highlights break up along torn edges. A short burst of flesh leaves a dark stain, preserving the low-poly corpse silhouette as the cue for loot. Keep small droplets dim enough to read the telegraph over them.

For west reloads the near sleeve projects down towards the hem. Keep the elbow at chest height and draw the magazine a short distance into the supporting hand. The west pose in HotW-Client/tools/reloads.cjs applies to every stride without moving the other profiles.

**Other effects and interface elements drawn by code**
- fire, smoke, sparks and hit particles;
- orb shots;
- chat, tooltips and window layouts in the client UI code,
- shadows: there are none, and sprites don't cast any.

Art for these needs code work first, so ask the designer.

---

### The Wicked status panel

Keep the surrounding metalwork quiet. Most of the contrast belongs in the face, health and weapon gauges. Use the offline mesh and texture tools for this art. Run these from the repository root.

- `node HotW-Client/tools/portrait.cjs` renders `Resources/HotW/Hud/Wicked.png`. Use the south-facing player_1 hood rings for the close-up. Preserve the long bent peak, angular brow, two small red eyes and near-black brown cloth. The shoulders turn separately from the head. Convey damage through failing eyes, posture and colour draining from West Wood. Keep wounds off the fabric. Each 64 × 64 cell uses point filtering. Rows 0–2 show full (at least 80% HP), wounded (50% to below 80%) and critical health (alive below 50%). At full health keep the red forest and steady eyes. In the wounded row, lower the head a little and let one eye gutter against a burnt amber sky. At critical health use a cold slate sky, a further dip of the chin and a single red eye. Leave the failed eye dark even on the pulse. Use 32 columns per row. Cells 0–11 hold one small breath over 1.1 seconds, twice as fast when critical. Cells 12–26 follow the world character's 1.38-second idle. Follow the world character’s glance with a dip of the chin, a shoulder turn and a quick look away. Keep the entire sleeve out of the portrait crop. The roots of the shoulders stay still. Cells 27–28 flicker one eye. Cells 29–31 play once on a hit for 80 ms each. Row 3, cell 0 is the static skull from `portrait-skull.cjs`. Keep the whole cranium and open jaw in frame. Render into the same depth and colour buffers as the hood before downsampling. The crown and jaw fall under the hood and collar shadows. Show it immediately on death.
- `node HotW-Client/tools/hud.cjs` renders iron, posts, sockets, gauges and the square bezel. It also calls `west-wood-hud.cjs` for the layered forest and the transparent boughs. Keep new decoration on the rim, well clear of the slot interiors and small text. Use a faint warm edge light against the dark world. Leave the shared iron neutral for other factions. The Wicked's ThornFrame uses a 14-unit inset. Keep the portrait frame in front of the bottom rail. Pick up the warm light from the adjoining metal on the lower mitres while the outer keyline and corners remain intact. Keep its blackened iron rails worn with a thin brass lip and a few shallow cuts near the corners. Use raised branches and small oxblood-red enamel insets in worn iron on the shared bag and loot frame. Light the upper left bevel to match the rails and keep the red dark under the lip. To restore the original frame, remove just the frame and inset arguments from the Wicked PanelSkin to select Bezel with a 16-unit inset. Keep the 316 × 220 ForestBags panel and its border separate from that choice. Use bilinear filtering for the metalwork. The HUD textures use uncompressed colour without mipmaps or power-of-two resizing.
- Vitals.png has four point-filtered strips of six colours each, ordered by health, melee, firearm and orb. Crop the strip to the current value. Avoid scaling the dither pattern. Keep Gauge.png for XP and training.
- Use PT Serif across the bottom panel. Keep the narrow shadow, with just a little shade on the lower half of larger bold glyphs. Avoid painting the top strokes twice. Check small text at the fixed 87.5% render resolution and at several UI scales. Keep large Creepster titles in menus. Leave section headings off the panel. Keep both font notices in `Assets/StreamingAssets/FontLicenses`.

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

**Wicked reloads** use a separate `reload.bytes` atlas. From the repository root, `node HotW-Client/tools/reloads.cjs` renders the existing rig with pistol, Uzi and rifle hand positions. Each row has 24 cells of 84 by 96 pixels, six poses for each direction. Three stationary rows come first, then four matching groups for walking. The pivot is (42, 20) from the bottom left. Keep the magazine and supporting hand visible at game size.

**The Wicked v15** uses a black motion atlas. With Node 24 in the art workspace run `node "Models/The Wicked/Player/render.cjs" "Previews/The Wicked/Player" --motion`. Copy `wicked.bytes`, `anchors.bytes`, `palms.bytes`, `travel.bytes` and `travel-hats.bytes` together into `Resources/HotW/Motion/`. Each main row has four groups of six 84 × 84 cells in Down, Up, Left, Right order. The pivot is (42, 14) from bottom left. Keep 64 pixels per tile. Rows are walk, blade, axe, pistol, SMG, rifle, bolt, charge, release, dash, whip, occasional idle, stand and sustained cast. Armour colours remain paused.

Preserve the approved walk and idle glance. The hem and free sleeve suggest weight without bouncing the whole figure. The six breathing poses keep the old standing rhythm. During a cast, compress and lift over 0.40 s, then sway for 0.78 s per loop with both hands raised. Track the light to the palms. Keep the original Build 38 axe poses from `Axe_v13.png` and their hat positions from `Axe_v13.pins`. The horizontal swipe effect runs separately for local and remote attacks. The Uzi uses the pistol's 45° cant with a short receiver and a long grip magazine. Keep the AK-47 shouldered and the curve of its magazine clear.

**West Wood residents** use the same command with `--residents` in place of `--motion`. Copy `residents.bytes` alongside the player sheets. Each of the five figures has five rows for standing, walking, melee, work and firearms. Mirror the right profile for left-facing poses, including errands and carrying. Only the player uses four directions. Preserve a clear hooked hood tip on every view. The Peons have almost black green fabric. Vary the hoods, folded sleeves, posture and gait slightly. Preserve the black cloak and red eyes on the three larger figures. The two smaller Peons wear deep green with pale green eyes. Leave their silhouettes unoutlined.

Copy `travel.bytes` and `travel-hats.bytes` alongside the base atlas. Each quadrant is one stride phase with 84 × 96 cells and a (42, 20) pivot. The extra vertical room protects the axe tip and spell crest. The walk and dash keep their own clips. The six walk poses use travel quadrants 0, 1, 2, 3, 2, 1. Preserve the action's projection origin across all strides. Confine movement to fabric and the free arm so the head and sight line stay steady. The Lumber Axe sweeps sideways. Keep the unused downward chop as `overhead` in the renderer until a weapon is chosen for it. The pistol elbow stays tucked, the slide canted and the near eye clear in profile.

The table below describes the base sheets, which also supply idle poses and fallbacks.

| Row | Frame 1 | Frame 2 | When (default timings) |
|---|---|---|---|
| Stand | Idle | Idle, second pose | Alternate every 0.55 s, twice as fast below 50% health (a racing heart). A stunned character holds frame 1. |
| Walk | Step | Other step | Switch every 0.5 tiles walked, so faster movement animates faster |
| Firearm | Aiming | The shot going off | Frame 1 while aiming with right click, and for 0.25 s after a shot. Frame 2 for 0.1 s on each shot. |
| Melee | Ready to swing | The full swing | Ready for 15% of the weapon's cooldown, then swing for 55%. Ready also shows while the button is held between swings, and for the pistol whip (an empty gun). |
| Orb | Ready to cast a bolt | Shooting the bolt | Ready 0.05 s, shooting 0.15 s |
| Dash (optional) | Start of the dash | The rest of the dash | First 0.06 s, then the rest |
| Cast (optional) | Charging a cast | Releasing it | Charging for the whole charge, releasing 0.3 s |

Weapons are part of the rendered poses. The Wicked's pistol rolls 45 degrees inward. The Orb row uses only the right arm for the quick bolt. The Cast row raises both hands. In both rows red arcs gather around the active palms in the first frame and open into a directional flash in the second. Leave the physical orb out of the character frames. The released projectile is separate. The charged hand positions in `EntityViews.Palms` follow the Cast row. Timings can be tuned per sheet (§3.10).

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
6. **Output:** transparent background with no anti-aliasing, or with alpha cleaned to fully opaque or fully clear. Keep two frames per action on base sheets. See §3.3 for the extended Wicked clips.
7. **Masks:** for players, render the clothing mask with the same frames (§3.7).

### 3.7 Player clothing masks (armour colour)
- **File:** `player_N_mask.png` beside `player_N.png`, the same size and layout:
  - **Red** (255, 0, 0) marks clothing;
  - **one or two green pixels** (0, 255, 0) per cell sit just above the top centre of the head, where hats go;
  - everything else is black.
- **White clothing with an unarmoured sheet** (how The Wicked are made, and the way to go for real art):
  - `player_N.png` has the clothing in white or light grey, shaded.
  - `player_N_unarmoured.png` is the same sheet, cell for cell, with the clothing in its own colour (black for The Wicked).
  - The game currently shows the unarmoured sheet at every tier. When dye is re-enabled, equipping armour selects the white sheet and multiplies the red-marked pixels by the armour's colour before lighting. The colour is the faction's colour turned by the tier's hue shift (about 9° to 41°, alternating direction from tier to tier and varying slightly by faction), at 75% saturation and 55% brightness.
  - Hats and the mask always come from `player_N`, so the two sheets must share their silhouettes and head positions.
- **Coloured clothing without an unarmoured sheet** (the placeholders): armour rotates the hue of the red-marked pixels by the same shifts. Greys, black and white have no hue to rotate, so this only works on coloured clothing.
- **Without a mask**, a player sheet shows no armour colour, and hats sit at a default height.
- **Templates:** `Art/Templates` has a mask template for every player sheet.

### 3.8 Hats

Hats are disabled in Build 83. Preserve existing head anchors and files for future use. The following specifications are archived.

- **Files:** named after the hat item's art name, which is currently `hat_<melee|firearm|orb>_<tier>.png`, for example `hat_orb_3.png`.
- **Layout:** one row of 4 square cells, **Down, Up, Left, Right**, each as big as a character cell.
- **Anchor:** the point that rests on the head (the green mask pixel) is the middle of the cell's width, a quarter of the way up from its bottom.
- **Same on everyone:** hats look the same on every player character and have no animation, so keep head sizes and positions consistent across the 5 player sheets.
- **Drawing order:** hats are drawn in front of the character in all 4 directions.

### 3.9 Sprite names
Enemy loot uses the 58-triangle `hush_remains.obj` in `Art/World/WestWood/Interiors`. Keep `corpse.png` as the fallback. Dropped bags and hut caches are separate.

The 128 × 128 `hush.png` also serves the 44-triangle crow body, 52-triangle head and two instances of the 8-triangle wing. Keep the white eye on the cheek aligned with the small glint in `StreetLife`. Preserve local attachment pivots for head turns and flight. The furniture, walls, light patches, floors and AC share `den.png` at 256 × 256. Keep detail on the colour page and geometry on outlines, openings, changes of depth and moving parts. Use `den_rim` only to close outside corners. Let walls meet black directly, with a plain wooden `den_mat` sill at the door. Preserve the normal camera, warm light at the window and blue light by the CRT.

When asked to resize a creature, change its projected size in the source renderer before rasterization. Keep the bottom pivot, 64 pixels per tile and a default SpriteScale of 1. A smaller creature should occupy fewer painted pixels at the same pixel density. Trimming transparent padding alone does not change the figure. Regenerate every pose, the fallback sheet and the designer preview. Check the shadow, mouth or weapon anchors and edge clearance in motion.

Run `node HotW-Client/tools/swipes.cjs` from the repository root to render the extra Wicked poses from the player rig. The right hand keeps its grip throughout. The backhand starts across the chest, so the forward cut can hold its follow-through until the next attack. The swipes atlas has six poses in four directions for the blade and axe at rest and across four walk phases, then one row for the full dash cut.

Run `node HotW-Client/tools/rat.cjs` for the Rat motion atlas, base sheet and designer preview. Use `node HotW-Client/tools/rat.cjs --size-only` to retain the 10% larger render with the Build 116 face and coat. Run without the flag for the darker sockets, pale eye glint and patchy fur. Both versions use the same rig. Keep the Rat’s 144 × 64 cells at 64 pixels per tile. The extra width lets the tail extend behind the hips without shifting the foot pivot. The Maggot still uses 96 × 64 cells. One mirrored profile has six poses each for breathing, running and swiping. The black socket, small wet highlight and two pale incisors need to survive at gameplay size. Keep the high point of the spine over the haunches, the muzzle low and the ears small. The old high forehead and large round eyes made the Rat look too cute. Its standing silhouette is 28 pixels high. The tail tip lags the hips. Rat and Maggot use `creature-render.cjs` for the same projection and surface shading.

Washed Larvae follows the long pencil sketch. Keep the two glossy black sockets, hooked chitin jaws, shorter forelegs, high bent rear legs and a long taper. Keep the warm, bruised umber folds and pale spine beside the Maggot. Splay the short front claws. Paint ridges, scoring and wear along the legs in local coordinates so the horn texture moves with the gait. Leave pinpoint reflections in the recessed eye sockets under the sloping brow. GroundContact uses two layers of shadow per visible segment, tapering towards the tip. Check the contact under the body through bends and after a cut. Use sparse uneven bristles on the silhouette and fine streaks on the skin. The creature needs to read against red ground under moonlight. Keep the sickly green confined to its spit.

Run `node HotW-Client/tools/washed-larvae.cjs` from the root for the motion atlas, fallback sheet, Pincer Bite icon and designer art. Run `node HotW-Client/tools/larva-foley.cjs` for its 11,025 Hz sounds. Use uneven clusters of claw strikes, a thin rasp of sliding plates and a pinched breath. Four alternating scuttles play with distance travelled. Keep the Maggot spit separate. LarvaView assembles the pieces from `Motion/washed_larvae.bytes` (15 by 18 cells, 128 by 96 pixels each, nine mirrored views at 64 pixels per tile). Keep the rear feet on the matching abdominal segment. The bloody end appears only after a cut. Test a reversal, a middle cut and a head-only survivor at normal zoom.

Maggot uses a single mirrored, pre-rendered profile. Run `node HotW-Client/tools/maggot.cjs` from the repository root to generate the fallback sheet, designer preview, motion atlas and ooze texture. Rows in `Resources/HotW/Motion/maggot.bytes` are breath, crawl, bite and spit, each six 96 × 64 poses at 64 pixels per tile. Keep the grub low and broadest at mid-body. The user approved the Build 109 Maggot. Keep the pale ridges over bruised, wine-dark seams and a small recessed throat with short, uneven inward hooks. Keep the breathing slits in the texture and move them with the folds. The dark creases separate each segment against the woodland reds, and the small hooked mouth reads as unsettling even at gameplay distance without making this early enemy look oversized. Retain the low silhouette and native pixel density. The earlier Build 108 russet renderer and frames are saved locally under HotW-Client/Builds/Maggot109/old for comparison. Strong underside occlusion and a wide ground shadow attach the mirrored body to the terrain. The first four spit poses swell the throat over 0.35 seconds. CreatureMotion.SpitFrame aligns the lip highlight with those poses. EffectsManager.Bile shades both the mouth and the airborne shot with one dark green core and halo. The release poses begin at Balance.SpitWindup, synced to the visual arc in EffectsManager. The four rows of ooze.png hold the olive glob, droplets, tapered slime thread and ground splash. Use a 16 × 16 pixel grid for the flying shapes and 48 × 48 for the wider ground stain. Keep the atlas point-sampled. Use EffectBatch.EnergyShot for the shared orb core, halo and wake, with a softer yellow-green light on the ooze. The short thread follows the low arc while individual flecks fall away under gravity. Break the slick into uneven lobes with a few wet glints on the edges.

The level 1 Stray Dog uses `Resources/HotW/Motion/stray.bytes` for six poses each of breathing, trotting and biting. Keep `stray_dog.png` as the two-frame fallback. The 480 × 192 atlas keeps the original dark coat and muzzle without the soft outline. It faces right and flips for left. Most other creatures, NPCs and items still use placeholders. The designer is designing every enemy and item themselves, and will tell you what to make and what each sprite is called. Don't base any design on the placeholders in the project.

How sprite names work:
- **Players:** `player_1` to `player_5`, one per faction, because each faction is its own race. Each has a clothing mask, `player_N_mask.png` (§3.7), all 7 rows and 4 directions, and optionally `player_N_unarmoured.png` (§3.7).
- **Every other character or creature:** each kind has a sprite name in the game's data, and its sheet is that name plus `.png`, with 2 columns.
- **Per faction:** a kind that belongs to the factions can have one sheet per faction, named `<name>_<faction number>.png`. A sheet without the number serves every faction.
- **Directional:** a name ending in `_dir` gives a sheet 8 columns and 4 directions, like a player's. The design gives directions to players only, so ask before using it.
- **Borrowed art:** a kind of creature can borrow another kind's sheet, tinted 65% towards its region's colour (the designer chooses each region's colour), until it has its own. The game uses this for regional versions of a creature, so a sheet that others borrow should be fairly neutral in colour.
- **Loot:**
  - `lootbag` is items dropped by a player, shown as a bag.
  - `corpse` is an enemy's remains holding its loot: in the designer's words, a pile of a few bones, flesh and blood.
  - Player drops and hut caches use the 3D sack under the existing `carry_satchel` key. Keep the gathered mouth, painted cord and worn patch. Build with `sack.cjs`. Enemy remains use `hush_remains`. The Stand rows are fallbacks.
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

- **Approved examples and production notes** — [Item icon guide](Designs/ItemIcons.md) records the approved studies, revisions, silhouettes, colour and material choices, rendering process and review tests. Build 138 covers all 71 retail entries, including three creature attacks used in the designer. Run `node HotW-Client/tools/item-icons.cjs` from the repository root. Use icon-storage.cjs for carried supplies and icon-hud.cjs for the 32px recessed inventory art and loot-seals.cjs with loot-paint.cjs for the 64px loot emblems. Keep these illustrations independent of the item data. In houses the den_lit and den_oak boards share the same mesh and UV layout with a tile offset. Preserve that alignment for the nighttime swap. Both cartridge illustrations use the shared shell and painted game labels in `icon-cartridges.cjs`.
- **Quality and colour** — Early gear should look cheap even at 32×32. Use wear that tells the item's story, such as a split plastic casing, an oxidised axe cheek or a single safety pin holding a robe shut. Keep robes black to very dark charcoal until the very endgame. Reserve red and other strong fabric colours for that point. Keep the original open-neck robe cuts. Use the silhouette and one area of wear to distinguish tiers. Keep small fastenings subdued and avoid prominent ropes, belts or extra trim. At 32×32 these can overpower the folds. Use the top-left tier outline over highlights and keep highlights away from that corner where possible.
- **Files** — 32×32 PNGs in `HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/<item number>.png`. The designer and game share them. Hud/Unknown.png is reduced from the artist’s original Icons/questionMarkEditor.png. Keep the hook and point highlights intact. Run node HotW-Client/tools/item-icons.cjs --actions-only to regenerate it and the crossed tools, Forestry pine, handbook and cog. The bag button reuses item 70. Run node HotW-Client/tools/west-wood-hud.cjs for Forestry’s notched forest frame, the red Help and Escape forests and the iron menu plates. The Forestry window and crossed tools are currently dormant. Keep their sources.

- **New speaking NPCs** — Give every new interactable character a dedicated in-world appearance and a matching animated speaking portrait. Carry the same materials, silhouette and lighting into both views. Extend the role rows in speakers.cjs, the voice bank, the client and the designer preview together. Preserve the separate Hoarder shout row.
- **West Wood utilities** — Run `node HotW-Client/tools/works.cjs` from the project root to rebuild the joinery atlas, pole, broken crossarm, Cinder Maw, PAWN fascia and display shelves. Run HotW/Art/Reimport West Wood Works in Unity after packing to refresh all UVs. Run `node HotW-Client/tools/pawn-fronts.cjs` for the barred windows and lower roofs on the three house footprints. Keep signs anchored to the entrance. Use `node HotW-Client/tools/stock-runner.cjs` to render the six gestures and their matching carry loops from the existing Peon rig. Keep the order of the animation rows in sync with TendDisplays and ResidentMotion. The rugs, outside wall plaque, rails, yard debris, effigy and ATM share the works atlas. Use the same profile rings for every side of a bent model to avoid cracks. Grilles, fraying, trim and hardware belong in the texture. Run `node HotW-Client/tools/cash-machine.cjs` for the 448 by 344 teller panel. Use 56 texels per tile on the utility props to match the old furniture and street fixtures. Measure the mapped surface in world units. A larger atlas alone cannot add detail. Rasterise lettering, merchandise and symbols directly at each UV rectangle’s final dimensions. Use slab serifs on PAWN, squared terminal lettering on ATM and a slanted brush on CASH. Keep the pole enclosure free of round dials. The same script writes the sixteen 96 × 96 alpha masks in maw_soot.png for chimney smoke. Keep the post tapered and anchor its crown to the live cable. Paint vents, rust, merchandise and wire fittings on the surface. Inside the firebox, the HOTW_MAW variant samples the existing 4 × 4 campfire sheet at 56 pixels per tile. Its vertex colours carry the width and height for each flame. Preserve the original warm tint, frame silhouette, quad count and dimensions. Run `node HotW-Client/tools/workers.cjs HotW-Client/Builds/Workers broker` and repeat with `stoker` for their clothing variants. `works-audio.cjs` supplies mono utility and locker cues. `shop-icons.cjs` draws the cent stack and plank ends through the item icon tool. Use Point filtering, Truecolor and no mipmaps.
- **Painting** — Compose for the smallest view. Start with a distinct silhouette and dark ground. Give a blade space on the diagonal and let cloth fill the square. Block in deep shadows and broad midtones, then use just a few bright pixels for a cutting edge, torn seam or glass facet. Show wear appropriate to the tier. Keep tier text legible at upper left and leave the bottom corners quiet for counts and shortcuts. Check both equipment and bags at reduced HUD resolution. The local Classic pack is for study only.
- **Display size:**
  - Main inventory slots are 49 UI units across and expanded ones are 48. Icons fit inside a three-unit inset.
  - A UI unit is 1 pixel at 1280×720 and 1.5 pixels at 1920×1080.
- **Scope** — Use the retail filter in the designer. Creature-only attacks also have icons for the designer. They stay out of player inventories.
- **Ability items** use paired illustrations with stronger effects at Tier 2. Vanish uses IDs 501–502, Fear 511–512 and Blind 521–522.
- **Retail chains** use IDs 1012–1056. Keep all nine variants of a tier identical except for one coloured stone. [West Wood gear and loot](Designs/Balance.md) lists the settings and colours.
- **Character appearance** stays unchanged when equipping an ability item or chain. Neither needs a character overlay. The Wicked still wear black.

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
| `wicked_c1500_1995`, `wicked_camry_1999`, `wicked_cherokee_1996`, `wicked_mustang_1992`, `wicked_dodge_1980`, `wicked_montecarlo_1977`, `wreck_ram`, `wreck_monte` | A car on a garage apron or a verge. Trucks and SUVs alternate with passenger cars. One in four anchor positions uses a wreck. The other spaces pick one of three intact vehicles in their group. Run `node HotW-Client/tools/wrecks.cjs` for the wreck pair. Keep rust, broken glass and chipped paint in the texture, and use the silhouette for the crushed roof, raised bonnet and missing tyres. The neighbourhood keeps 2 or 3 vehicles. | 2 × 3 | Yes (the body: 1.24 wide, the full 3 long) | Yes |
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
| `house` | 5 × 4 | Hillbilly Huts in the wild use the factionless West Wood model below |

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
- The client draws each factionless **Hillbilly Hut** with `westwood_hideout` (5 × 4, pivot in the middle on the ground, never mirrored). A south door uses it as made and a north door turns it half round. A door on a short side uses `westwood_hideout_east` turned three quarters, or `westwood_hideout_west` turned a quarter (both made 4 × 5). Without that art, the generic `building_house` is used. Its rear windows are painted dark on purpose. Place one of `hollow_warning_scarecrow`, `hollow_warning_carcass` or `hollow_warning_mannequin` beside the door. All three use `hollow_warning.png`. The world seed and house determine the choice. Keep the way in clear.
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
  - Water can be waded through at half speed. A walker starts wading where the drawn water starts, 0.35 of a tile into the water's tile from the land (`ShoreInset` in `TileMap.cs`). Wading, a player's sprite sinks by a quarter of its figure's height and other creatures sink by half (to the head anchor, §3.8; most of the sprite for creatures without one), so the water hides its lower half, and its shadow becomes a faint ripple ring. Draw sprites whole; the game does the cutting.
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
| `/give <item>`, `/equip <item>` | Gives you an item or equips gear |
| `/unequip armour` | Takes your armour off (also `ability`, `weapon`, `chain`), to see a character without armour |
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

## Carrion Crow and woodworking

Run `node HotW-Client/tools/ditch-heron.cjs` from the project root. This rebuilds the Unity and designer sheets, 6 × 4 motion atlas and the NPC attack icon. The old key remains ditch_heron. Preserve the gaunt silhouette, angular breaks in the mantle, cold pin eye, damaged feather shafts and heavy crooked bill. Keep a deep gap between the primaries and torn tail at game size. Avoid rounded cheeks and smooth glossy feathers. The last four frames wrench against a fixed beak tip. Keep the small ambient crow separate.

**Use geometry for silhouette and articulation. Paint small detail.** This applies to both real-time art and source models for pre-rendered sprites. The crow uses two faceted masses with painted cutouts that travel with the head, wing and limb joints. Keep shading in broad groups along the feathers. Avoid a per-pixel noise or dither pass, which breaks up the dark wing and shimmers between frames. Keep the upper eyelid angled over the small milky eye, the hooked bill sharply separated from the lower jaw and the feathers broken up by missing sections. Feathers, sockets, skin and feather shafts are texture marks. Check all 24 cells at native size for clipping, especially the upstroke and buried bill.

Run `node HotW-Client/tools/joinery.cjs` for timber props and art. Add `--shelf-only` to refresh the Jaw Collector shelf on the yard atlas without rebuilding models. Leave the wall visible all around the individual jaws. Put contrast into ivory edges, gum sockets and the rubbed pine lip. Never paint a backboard behind the bones. The West Wood reference is weatherboard siding on an old timber house. Keep the exposed boards vertical, grey-brown, uneven and darker near the foot. The top edge and sill are continuous. Each half-wall is a 12-triangle slab. Use the 256 × 256 yard atlas for recesses, seam shadows, knots, fascia, stacked layers, iron stains and the saw sign. Never mesh each plank, batten, nail or pile layer. The player-built door is also a single slab. The atlas mask colours the lintel by faction. Keep the latch and hinges painted. Use the existing soft ground contact shadow along both walls and gates. Keep splintered ends, mismatched grain, dark nail stains and rust in the textures. The woodpile is a world loot source. Its seal belongs in the loot header. Use two ochre slashes with a dark chipped lip for the harvesting X. Keep its centre fixed over the target as it settles. The small double-hit label rises and fades near the progress rail. Preserve both sets of blade-first contact poses. Use only the right-to-left cut against a tree. Other swings alternate. Render them with HotW-Client/tools/swipes.cjs.

Night weather uses broad crossing layers of muted wine-grey mist in NightMist.cginc. Keep the mist low and thin over characters. Let it recede smoothly in the actual light field around illuminated windows, fires and lamps. Apply the same scattered light to ground shadows so the foot of each tree stays grounded without cutting a black hole in the mist. The mill stock sits clear of the deck chair and covered windows have no projected halo. The two tiny jaws on the Jaw Collector's shelf are painted into the yard atlas.

Item quality changes the title and softly tints the tooltip and icon rims. The standard title is #E3BF86. Keep the 32-pixel inventory illustration independent of quality. Dollars read as folded green notes, a dark seal, a thick paper edge and one ochre band. The jaw uses a curved ivory rim with small broken shadow gaps between intact teeth.


### The Hoarder

Run `node HotW-Client/tools/hoard.cjs` to build the salvage piles. Pack full boxes beside low open ones, leaving a path between the stacks. Cartons, a dead CRT, books, a milk crate, vinyl, an old fan and bundles of mail have separate silhouettes. Paint the seams, handles, address labels, fan grille, hinges and record grooves on the two 256-pixel pages. Bake individual UV rectangles at 32 texels per tile from the master swatches. Give small props proportionately fewer texels. Keep the soot-stained timber, faded labels and dusty fabric close to the house palette. Tilt, overlap and spill contents without obstructing the route to the can. Keep the front steps clear in the garden. The Hoarder uses the broad folded hood against a wall of cartons in the sixth speaker row group. His dry low letter sounds are the sixth voice profile. Run `node HotW-Client/tools/hoarder.cjs` for his drooped hood, cross-body strap, satchel, five motion rows and designer thumbnail. Every speaker uses square 64-pixel cells. Compute both UV spans from the loaded page dimensions so a new row cannot intrude on the row below. The extra nineteenth row in Speakers.bytes contains six Hoarder shout poses against the stationary cartons. Render with `node HotW-Client/tools/speakers.cjs`. The initial recoil, lifted chin and forward lean follow the three vocal attacks at 0, 246 and 516 ms. Regenerate the voice, fly loop and non-corpse loot cues with `node HotW-Client/tools/hoarder-audio.cjs`. Use the same 11,025 Hz mono PCM settings as the other effects.

Run `node HotW-Client/tools/night-foley.cjs` to regenerate the four footfall takes per surface, shore splashes, detection calls, flying birds, drip, wind, room tone, night sounds and rummaging through remains. For hush_remains.obj use short muffled grabs and layers of irregular tearing. Keep pitched droplets and suction sounds for water. The Rat tears into a screech and the Maggot growls in two stages. Each species has a separate random seed. Keep day, night and room beds seamless with a two-second overlap. Let the sparse positional noises play independently. Keep long reflections on the distant clips. The drain voices and overlapping calls belong to the night pool. Keep the ambience beneath attack cues. Use soft, irregular impacts on damp boards for the three indoor leak takes. Keep music out of the ambient loops.

Wilderness music is shelved as of Build 164. The following describes the archived trial. West Wood's first track is an 11,025 Hz stereo edit of the supplied Interlude recording. Clean backing passages are aligned at the drum pickup. The game edit slows playback by four percent, softens drum attacks and lets the filtered reflections decay into the wind. Leave space for enemy alerts and long quiet stretches between tracks.

### West Wood conversations

Keep the centre HUD bezel and replace the face during conversation. At 64 pixels, neck angle, hood peak, eye spacing and a sliver of room behind the shoulder do most of the work. The Sawyer wears a repaired, folded hood over a leather apron. The Collector leans in, with her shelf behind her. The Sawyer uses one tight view of the weathered board wall and old saw blade for both sides of the mill door. Keep sky and windows out of this crop. Slope his near shoulder, let the loose hood fold over it and turn the leather strap with his chest. His flared hem hangs in front of the yoke. Check the silhouette of the dark opening across all six poses, especially when he dips his chin. Keep the folds and strap stud clear of the face. Other outdoor portraits use the West Wood forest. Interior portraits use day or night light across the blinds. Run these scripts with Node from the repository root.

- `HotW-Client/tools/sawyer.cjs` reads the original rig and writes a separate 84-pixel sheet plus the designer preview. Keep seams, wear and rivets in the texture. Check the apron against both shoulders in motion.
- `HotW-Client/tools/speakers.cjs` uses the portrait rig for six poses per setting per role. Keep the three rows per role aligned with HudUI.SpeakerFace and the NpcRole order.
- `HotW-Client/tools/voices.cjs` writes twelve short breath and vowel shapes per role at 11,025 Hz, mono signed 16-bit. Keep the 1,664-sample stride aligned with CombatAudio.Letter. Listen to the full exchange as the envelopes overlap. Leave descriptive asides silent. One distant metallic groan accompanies the whole italic line. The words fade over 1.95 seconds and the silent beat lasts 2.85 seconds. Keep the face still until dialogue resumes.


### Console and paper sounds

Run `node HotW-Client/tools/console-panel.cjs` for both 192 by 42 console plates. The power light, grille, bevels, seams and loose socket are painted at native resolution. Draw the cartridge from its inventory art. The deck uses the short game title, while the tooltip keeps the full item name. Keep the CRT game art separate from the West Wood controls below it.

Run `node HotW-Client/tools/paper.cjs` for the two Paper cues. The folds release in little groups on pickup. Placement starts with a low dry tap under the notes. The floor sound is mixed separately. Use the same 11,025 Hz mono PCM import settings as the other materials.


Run `node HotW-Client/tools/whispers.cjs` for the aside and nine console cues. The generator uses the same 11,025 Hz helper as Paper. Listen through the camera move. Use short, quiet electronic controls, soft plastic friction, and a little CRT hum and snow. Keep the release and insertion distinct during a swap. Avoid pitched knocks or a hard clatter on the casing.

## Overhead feedback and the death transition

Leave the Jaw Collector punctuation and its colours intact. Thin bronze caps and one light edge keep small health bars readable. Show remaining HP immediately. Use the gold 4 by 4 dither pattern on just the lost section for 0.30 seconds. Its edges stay fixed as pixels disappear. Hits settle once. Separate rapid numbers in screen space at first contact. Keep the area around the feet clear for the attack tells.

Run `node HotW-Client/tools/level-light.cjs` for the level-up light. The top four 128 x 128 plates in level_light.png hold the core, outward rays, vertical flare and horizontal streak. The lower four are tapered gold points with broken side filaments. They shoot from the chest at uneven speeds and lengths. Leave space between them so the burst never draws a ring. Keep the world pixel grid crisp and save the small spark sprites for the flying cinders.

Run `node HotW-Client/tools/last-breath.cjs` from the project root to generate LastBreath.bytes. This is a 4 by 6 PNG atlas of 320 by 192 frames, rendered from the original portrait sculpt. The jaw rotates separately while the camera passes between the teeth. Retain the black orbital cavities and the amber, blood-stained enamel. The bottom portrait still cuts directly to its original skull. Run `node HotW-Client/tools/threshold.cjs` to rebuild the level-up and death transition sounds at 11,025 Hz.
