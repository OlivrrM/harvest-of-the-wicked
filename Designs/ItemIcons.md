# Harvest of the Wicked · Item icon art direction

Use this with [the asset guide](../ART_GUIDE.md#4-item-icons) and [the gear descriptions](Balance.md). The baseline is the art approved through Build 131. The remaining robes, abilities, creature attacks and chain variants in Build 132 are the first expansion of that baseline.

## What made the first set work

These are little painted objects in the same world as the houses and creatures. The influence of Classic RPG inventory art comes through in strong shapes, a little exaggeration and very deliberate metal, cloth and glass highlights. Keep the mood serious. The cheap items should look as if you could find them in an old kitchen drawer, a pawnshop or a pile of worn clothes in West Wood.

Compare at **32 × 32** first. Each thumbnail below is the actual game PNG. If a nice detail disappears at this size, simplify the shape that carries it.

| Original study | Why it reads | What to protect |
|---|---|---|
| ![1001](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1001.png) Kitchen Knife | The broad blade has room to show a broken window-like reflection. The warm wooden grip separates from cool steel. | A near-white edge, one broad shadow plane, two rivets. Keep the dark corners. |
| ![1008](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1008.png) Patched Black Gown | The empty V neck, shoulder light and warmer sleeve patch describe a garment immediately. | Keep the cheap repair. The large pale rope competed with the patch and was removed. |
| ![1013](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1013.png) Glass-Gem Ball Chain of Invocation | A strand with gaps directs the eye to a rusty washer. One sharp white glint and a dark interior sell the violet glass. | The stone is the stat cue. Keep the surrounding metal and the background the same within a tier. |

### Composition and value

1. Read the **name, tier, description and use** before painting. Pick the most recognisable feature and one material cue. A dent can say more than a whole field of scratches.
2. Sketch the silhouette at thumbnail size. Long objects usually run corner to corner. Change the angle, width or pointing direction for neighbouring items. Cloth fills most of the tile. Jewellery needs negative space between the links and around the setting.
3. Lay in a very dark, softly tinted ground. Use a little warmth behind leather and oxidised metal or a cool shadow behind steel. Keep the outside corners nearly black. There is no painted inventory frame.
4. Block broad dark, middle and lit planes. Use reflected light sparingly on the unlit side. Let some edges vanish into the ground. A continuous pale contour makes the object feel like a sticker.
5. Make the surface readable with a few different edge qualities. A cutting edge gets a narrow bright line, a cloth fold gets a broad muted plane, glass gets a dark centre and a hard facet. A worn surface interrupts the reflection. A highlight does not have to describe the entire perimeter.
6. Exaggerate the important piece just enough to survive the reduction. Shorten an overly long handle, open up a collar or enlarge a jewel. Cut a tiny garnish before adding contrast to everything.
7. Check the real slot. The client paints a pale gold, black-outlined tier at upper left, a shortcut near lower left and a count or ammunition at lower right when relevant. Keep these corners quieter. Move the highlight if it intersects a label. Never paint letters, ranks or slot borders into the tile.

The original on-disk reference study covered 2,022 Classic icons. In that study roughly 41% of weapon pixels and 30% of armour pixels were close to black, below 15 on a 0–255 luminance scale. The useful observation is how much dark space surrounds a blade compared with a garment. Use those observations as a guide to composition. Keep third-party reference sheets out of the repository and game. The drawings here use original shapes.

## Quality progression

Quality should be apparent with the tier label covered. The first area is poor and the upgrade curve is steep. A higher early tier often means the object is less broken, more useful or made of a heavier material. Keep prestige for much later. Avoid an escalating collection of trim, sparks, coloured auras, teeth or studs.

### Weapons

| Icon | Material and silhouette |
|---|---|
| ![1000](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1000.png) T0 Razor-edged Box Cutter | Cracked yellow plastic, raised thumb slide, short scored blade. The casing takes most of the space. |
| ![1001](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1001.png) T1 Kitchen Knife | Broad blade, oxidised heel and ordinary wooden handle. |
| ![2](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/2.png) T1 Lumber Axe | Rusted cheek, wrapped haft and a chipped crescent of exposed steel. The head carries most of the visual weight. |
| ![1002](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1002.png) T2 Notched Jackknife | Short folding profile with a pivot, imitation bone grip and a notch through the edge. |
| ![1003](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1003.png) T3 Pitted Boot Knife | Reverse the diagonal. A compact spear point and clustered dark pits separate it from the folding knife. |
| ![1004](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1004.png) T4 Worn Dirk | A longer, narrower point and a rubbed brass guard. Use very little yellow on the tarnished metal. |
| ![1005](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1005.png) T5 Crude Metal Baseball Bat | A long taper, flared knob and rounded barrel make the bat legible. Retain the dent, worn tape and broken stripe of old paint. |

### Robes

**Black and near-black through the current progression.** Visible red or other strongly coloured cloth belongs to the very endgame. A cool or warm highlight is reflected light. It should still read as black cloth. Keep names and descriptions consistent with the artwork.

The approved composition is an empty open-neck garment with shoulders and hanging sleeves. The hood-up, full character and folded-back hood studies were alternatives that the designer passed over. Leave glowing eyes and the character portrait out of these slots. Let the cut, condition and weight of fabric do the work.

| Icon | Read at 32 pixels |
|---|---|
| ![1006](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1006.png) T0 Tattered Black Robe | Torn mantle and a ragged hem with negative space between the strips. The dulled safety pin is secondary. |
| ![1007](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1007.png) T1 Threadbare Charcoal Robe | Still shabby. The old bright continuous collar made it look better than T2. Break the ring of light with a split, keep the worn elbow and nick one cuff. |
| ![1008](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1008.png) T2 Patched Black Gown | V-shaped choir gown, mismatched elbow patch, loose front. A small shadow fold takes the place of the conspicuous tied rope. |
| ![1009](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1009.png) T3 Roughspun Robes | Soot-black drape cloth. Stiff diagonal overlap across the chest, blunt sleeves and muted highlights. |
| ![1010](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1010.png) T4 Heavy Cotton Robes | Heavier body with crooked seams. Let one dull zipper pull catch the light. |
| ![1011](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1011.png) T5 Lined Black Vestments | Better-cut black twill. The turned cuff and collar show the lining. Keep it plain. |

### Chains

Within a tier, reuse the **entire painting** and vary only the **single inset stone**. Keep the seed, links, metal, lighting, viewpoint and setting fixed. The script reads the published Color field for each chain and applies it only to the gem facets. A change to that field requires a render. The designer displays the saved image until then. See [the stat and colour table](Balance.md#chains).

| Same stat across tiers | Read |
|---|---|
| ![1013](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1013.png) T1 | Rusty ball chain and glued glass on a washer. The left strand hangs below the tier. |
| ![1022](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1022.png) T2 | Crooked curb links, dull steel, a chipped cubic zirconia in tin. |
| ![1031](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1031.png) T3 | Elongated Figaro links and a horizontal nameplate. The brass shows through thin gold wash. |
| ![1040](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1040.png) T4 | First real prestige. Twisted pawnshop gold with a fluted pendant. |
| ![1049](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1049.png) T5 | Heavy flat Cuban links. The square stone is set in the box lock itself. |

For a quick colour test, compare ![1012](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1012.png) Lifeblood with ![1018](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1018.png) Lethality, ![1014](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1014.png) Finesse with ![1019](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1019.png) Haste, and ![1016](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1016.png) Quickness with ![1020](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/1020.png) Revitalization. The differences should survive the reduced HUD size. Test the whole row for identical metal. A one-pixel fringe of reflected facet colour can appear at the stone edge after sharpening.

### Abilities and other retail entries

| Pair | Treatment |
|---|---|
| ![501](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/501.png) ![502](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/502.png) Vanish | A Wicked hood dissolves into violet wisps. Leave enough of the eye glow and silhouette to identify the character. T2 lengthens the trails. |
| ![511](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/511.png) ![512](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/512.png) Fear | A screaming, long-jawed skull with deep sockets. T2 ignites the sockets and pushes the red wave outward. |
| ![521](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/521.png) ![522](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/522.png) Blind | Flash passing through a strained eye. T2 opens the flash into longer rays. Keep the lids readable. |
| ![72](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/72.png) ![73](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/73.png) Cartridges | Match the angle, worn charcoal shell, recessed label and exposed brass contacts across the set. Paint the game onto the paper. The green coupe against a sunset and the falling white cube between cyan and magenta platforms should be recognisable without lettering. |
| ![100](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/100.png) ![113](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/113.png) ![117](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/117.png) Creature attacks | Rat Swipe, Stray Bite and Maggot Bite are visible in the designer. Preserve their NPC-only status. Show the attacking part, with a distinct silhouette for each bite. |

## Reproducing the artwork

This is an offline Node drawing workflow. Use the same technique for future batches. Keep model-generated imagery and external reference files out of the render path. No packages or image service are needed.

From the repository root, run the following two commands. The first writes production PNGs and optional contact sheets. The second checks the catalogue and reports published icon coverage.

```powershell
node HotW-Client/tools/item-icons.cjs HotW-Client/Builds/IconReview
dotnet run --project HotW-Server/tools/HotW.Designer -c Release --no-launch-profile -- --check
```

Omit the review directory to generate production files alone. The contact sheets are `all.png` for generated tiles, `robes.png`, `chains.png`, `abilities.png`, `attacks.png` `cartridges.png`, `storage.png` and `supplies.png`. All 71 retail icons are generated by the same command. The client and the designer load the same numbered files.

### File map

- [item-icons.cjs](../HotW-Client/tools/item-icons.cjs) contains the painting helpers, approved weapons, T0–T2 robes, ball chain, ID mapping and writer. The PNG encoder lives in [creature-render.cjs](../HotW-Client/tools/creature-render.cjs).
- [icon-chains.cjs](../HotW-Client/tools/icon-chains.cjs) lays out five sets of nine, reading the applied stone colours via the main script. Keep the original T1 Invocation painting as a regression reference.
- [icon-robes.cjs](../HotW-Client/tools/icon-robes.cjs), [icon-abilities.cjs](../HotW-Client/tools/icon-abilities.cjs) and [icon-attacks.cjs](../HotW-Client/tools/icon-attacks.cjs) paint the remaining garments, paired spells and NPC entries.
- [icon-storage.cjs](../HotW-Client/tools/icon-storage.cjs) paints the ![Bag](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/70.png) tied canvas sack with a single patch and the ![Belt](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/71.png) cracked pouch belt. The brass buckle and the cord catch the light. Keep the rest worn and matte. Ammunition and the cartridge fragment also have art for loot previews.
- [icon-hud.cjs](../HotW-Client/tools/icon-hud.cjs) grades the detailed paintings into a restrained umber range. Use dark cloth and a shallow rim of light for usable pockets. Unavailable pockets carry a shaded, oxblood lock. Keep the brightest edges well below equipped art. Hud/Storage.png uses 32px cells in equipment slot order, followed by bag, belt, open and locked pockets.
- [loot-seals.cjs](../HotW-Client/tools/loot-seals.cjs) renders Hud/LootSeals.png in LootSource order. The 64px medallions share a narrow bronze edge, a deep red ground and a high side light. Use the natural colours of worn materials. Keep the key light off-centre and let the unlit planes fall into shadow. The broken skull reuses the death portrait sculpt, the knotted sack uses a folded cloth surface and the domed oak chest has iron bands and a brass clasp. The final illustration pass in [loot-paint.cjs](../HotW-Client/tools/loot-paint.cjs) uses the item studio to paint over the renders. Preserve their silhouettes. Place the lightest strokes on bone ridges, twisted cord and worn metal. Let the render show through in the shadows. The strokes follow the original sculpt in 64px coordinates, so revisit them after any change of angle. Check all three against the loot window at the default reduced HUD resolution.
- [icon-cartridges.cjs](../HotW-Client/tools/icon-cartridges.cjs) paints both games on a common shell. Draw in cartridge coordinates before the shared tilt. Keep a gap between the tyres and glass, and between the falling cube and its platforms.
- [UI.cs](../HotW-Client/Assets/HotW/Client/UI/UI.cs) draws the slot. [preview.js](../HotW-Server/tools/HotW.Designer/wwwroot/preview.js) draws the designer thumbnail and large preview. Adding a new numbered PNG needs no hard-coded entry in either.

### How to paint another tile

1. Find the stable item ID in the designer. Check the retail filter, category, description and adjacent tiers. Build a new function returning the RGBA buffer from `finish()`. Register the pair of ID and buffer in the appropriate list. Keep the source alongside the other paintings so the next render preserves the work.
2. Start a `studio(seed)` for each silhouette. The coordinate system runs from 0 to 64 with the origin at the upper left. Two units become one output pixel. The centre is (32, 32). Use the item ID for an individual design and one common seed for same-metal variants.
3. Use `wash` for the ground, `poly` for the large masses, `oval` for curved insets and `stroke` for rounded strokes. Paint back to front. The helper `g` evenly spaces colours, while `grad` takes explicit stop positions for sharp turns in a metal reflection. In the local shorthand P, O and L mean polygon, oval and stroke. The last argument can reduce opacity.
4. Judge a highlight by its width after reduction. Start with a 1.5–2 design-unit stroke for a one-pixel glint. Reserve the brightest stroke for the focal area. Use broader and dimmer planes on cloth. If two details merge, erase the weaker one or separate them. The hand-painted edge should survive even with all texture removed.
5. The renderer samples a 192×192 working surface. Each output pixel averages a 6×6 neighbourhood with extra weight near its centre. The seeded grain is applied at output resolution. A final half-strength difference against the four adjacent pixels restores the thin edge highlights. This produces an opaque, 32×32 RGBA tile. Avoid a second blur, sharpening pass or resampling at export.
6. Store the result in [ItemIcons](../HotW-Client/Assets/HotW/Resources/HotW/ItemIcons) as the decimal ID plus `.png`. Preserve existing Unity GUIDs. Give each new asset a unique meta GUID. On Unity 5.4 use Point filtering, Truecolor and mipmaps off. Keep the target 32×32 even if the HUD is rendered at a different resolution.
7. Reopen the designer or refresh its page. Check the library thumbnail and the tier overlay on the large preview. Initials still support unfinished drafts. The coverage report is advisory so a missing image does not prevent saving a design.

### Review before shipping

- Compare the new thumbnail with the approved ones at 1× and at an integer multiple with nearest-neighbour filtering. If it looks good enlarged but becomes a brown or grey mass at 1×, fix the value grouping first.
- Inspect all tiers in order with labels hidden. Then check equipment, the four quick slots and the expanded bag with labels visible. Test the default reduced HUD and the native option. Check 960×540, 1280×720 and 1920×1080 when changing readability.
- For repeated designs, compare pixel differences. All colour variants of a chain tier must be distinct and their differences should be confined to the stone and its immediate edge. Verify existing approved PNGs stay byte-identical when adding a new family.
- Test designer save and apply on a disposable copy. Rebuild the Windows client so Unity imports the PNGs. Check the server build for shared changes. Do not add sample inventory, test accounts or workshop drafts to the live data.
