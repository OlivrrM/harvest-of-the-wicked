# Changelog

The build number goes up by one for every delivered set of changes. The game shows it at the top left of the screen, and the server prints it when it starts.

## Build 30

- **Wading snaps:** a character now drops half under the moment they start wading and stands back up the moment they leave the water, with no easing. The eased version still looked half sunk for a moment after stepping onto land, as if clipping into the ground.
- No protocol change: Build 29 clients still connect.

**Checked:**
- **Unity build:** no errors.

## Build 29

- **Wading:** water no longer blocks anyone. Walk into it and you wade at half speed (dashes too), drawn half under the water as in RotMG, with a faint ripple ring round you in place of your shadow.
  - Wading starts where the drawn water starts, 0.35 of a tile into the water's tile from the land, so you sink as you cross the mud band and rise as you come out. The sinking eases in and out over a fifth of a second.
  - It works for everyone who walks: players and anything else (`WadeSpeedMultiplier` in `Balance.cs`).
  - Nothing can be built on water, and lake shores look the same as before.
  - Build 28's water hitbox (stopping at the drawn water) is gone, since water no longer blocks.
- **No enemies:** no pests or Hollow creatures spawn any more. Add each one back as its art is done by listing it in `Creatures` in the `Gameplay` section of `server.json` (by name, such as `"Thicket Rat"`, or sprite key, such as `"rat_b1"`). A name that matches nothing is logged when the server starts. An admin's `/spawn` still works for any creature.
- **Protocol 14:** Build 28 and older clients are refused, since they would predict water and the smaller Build 28 prop hitboxes wrongly. (Build 28 should have bumped it for the props.)

**Checked:**
- **Server build and Unity build:** no errors.
- **Movement, run against the server's code:** crossing a 12-tile lake, the character wades from 0.41 into the first water tile to 0.32 before the far shore, at 2.3 tiles a second instead of 4.6, and walks out the other side.
- **In game, on a test server:** in the lake north of the neighbourhood the character is drawn cut off at the waist, with the ripple ring at the waterline. The server reports no enemy creatures, and none spawned.

## Build 28

- **Lakes look natural near the neighbourhood:** lakes and rock outcrops that reached the neighbourhood's square used to be cut off in a straight line along its edge. Now they shrink back along their own outline over the last 18 tiles or so, so they end before the square with an uneven shore.
  - Lake shores everywhere meander now. Before, many lakes had long straight sides and square corners because of how the water was laid out; the amount of water is about the same.
- **Water collision matches what you see:** walkers used to stop at the edge of the water's tile, on the mud, well short of the water drawn there. A water tile now blocks only from 0.35 of a tile in on each side that borders land, which is where the drawn water starts (`ShoreInset` in `TileMap.cs`). Water still blocks everywhere else.
- **Smaller prop hitboxes:** bins, oil drums, burn barrels, lawn chairs and mailboxes now block with a box inside their model rather than round it. Two of them a tile apart leave a gap you can walk through (bin and drum: 0.69 of a tile, before 0.55, for a character 0.6 wide). Shots use the same boxes.
- **Two new cars:** the art agent's 1996 Cherokee and 1992 Mustang. About half the parked cars, picked by where they stand, are a Cherokee in place of a C1500 or a Mustang in place of a Camry, so all four turn up. The number of cars is unchanged.
- **The hillbilly hideout:** every abandoned house in the woods is now the art agent's boarded-up hideout, made for each door side. Its front windows and door light up one by one at dusk and are dark glass by day. Its rear windows stay dark on purpose.
- **Rare ruins:** about three ruins a map instead of about 29, as they are to become dungeon entrances later (`TilesPerRuin` in `WorldGenerator.cs`).
- **WINDOW_LIGHTS.md:** a new document for the art agent on how building lights switch between day and night, so it can make the light masks itself. It is linked from the ART_GUIDE.
- **World generator 14:** worlds are regenerated, and terrain edits and building damage are reset. No protocol change: Build 27 clients still connect, but should update, since they still use the old water and prop hitboxes and are corrected by the server near them.

**Checked:**
- **Server build and Unity build:** no errors. The hideout's three models and both cars imported with their textures, and the hideout's light mask was found.
- **The generated map, seed 12345:** the lakes north and west of the neighbourhood that the square used to cut now end in a natural shore short of it, the rock outcrop cut by the square's south edge is gone, and there are 3 ruins.
- **Collision, run against the server's code:** walking into a lake stops with the character's edge 0.35 of a tile into the water's tile. A character walks between a bin and a drum on neighbouring tiles, and between two props two tiles apart.
- **In game, on a test server:** the hideout stands in place of abandoned houses, facing the right way, with dark windows by day and lit ones at night. A Cherokee is parked in the neighbourhood with the C1500 and the Camry. The lake north of the neighbourhood has an uneven shore.

## Build 27

- **The woods fade out round the neighbourhood:** the thick forest round the houses used to stop dead at the edge of the neighbourhood's square, where the thinner ordinary forest began. Now it carries on past the edge and thins out gradually over about 22 tiles, with a ragged, uneven edge, so the square no longer shows.
  - The forest inside the square is unchanged.
  - The trails that leave the neighbourhood carry on as worn tracks that fade out into the trees, so the thicker woods don't close them off.
  - Ruins, lakes and rock are left alone. With village walls on, the ring round the walls and the ways out of the gates stay clear.
  - How far the fade reaches is `FringeWidth` in `WorldGenerator.Suburb.cs`.
- **World generator 13:** worlds are regenerated, and terrain edits and building damage are reset. No protocol change: Build 26 clients still connect.

**Checked:**
- **Server build and Unity build:** no errors.
- **The generated map, seed 12345:** the thick woods thin out over about 20 tiles past the square on every side, and the street's trails run on out.
- **In game, on a test server:** at the square's west edge, where Build 26 went from thick woods to thin forest in one step, the trees now thin out gradually.

## Build 26

- **Only West Wood:** the whole map is West Wood now, until the other biomes have their own art.
  - The Wicked's neighbourhood stands in the middle of the map, with forest all round it.
  - The other four biomes and their bases are gone, and so are the Hollow's blight, its lair and keep, and the Hollow creatures that lived there.
  - Ruins and abandoned houses still stand in the woods, and pests still spawn.
  - Characters of every faction start in the neighbourhood, since the other factions have no base. The five-character rotation is unchanged.
  - Set `OtherBiomes` to `true` in the `Gameplay` section of `server.json` to bring everything back.
- **World generator 12:** worlds are regenerated, and terrain edits and building damage are reset. No protocol change: Build 25 clients still connect.

**Checked:**
- **Server build and Unity build:** no errors.
- **The generated map, seed 12345:** all West Wood, with 20 buildings instead of 49 (the neighbourhood, abandoned houses and no others), and every faction's start point in the neighbourhood.
- **In game, on a test server:** both realms regenerated on start, and a character appears on the neighbourhood's main street in the middle of the map.

## Build 25

- **Slightly bigger bush shadows:** a bush's contact shadow reaches 0.06 tiles further on each side of its dense base, about 0.5 tiles across instead of 0.4 (`BushGrow` in `Client/Render/ChunkMeshBuilder.cs`). How dark it is hasn't changed.
- **No world or protocol change:** worlds are kept, and Build 24 clients and servers still connect.

**Checked:**
- **Unity build:** no errors.
- **In game, on a test server:** the bush shadow is a little wider than in Build 24, and other props are unchanged.

## Build 24

- **Bush shadows fit the bush:** a bush's contact shadow was nearly a whole tile across, because the bush's twigs splay out just above the ground and were counted as its foot. Bushes now take their shadow from their dense base only, the lowest quarter of their height, so it is about 0.4 tiles across instead of 0.9 to 1.
  - Other props are unchanged: for curbside bags, rocks and the rest, the lowest 0.3 tiles is still the foot.
- **No world or protocol change:** worlds are kept, and Build 23 clients and servers still connect.

**Checked:**
- **Unity build:** no errors.
- **In game, on a test server:** bushes have a small shadow at their base, and the other props' shadows are as in Build 23.

## Build 23

- **Lighter contact shadows:** the dark shadows at the base of props are about a quarter lighter than in Build 22, and still much darker than before it.
  - How dark now: cars 65%; wheelie bins, burn barrels, mailboxes and curbside bags 50%; chairs 45%; boulders and stumps 42%; bushes 38%; trees, lampposts and other props 34%; chain-link and fences 25%.
  - A car's shadow also fades out a little sooner: 0.3 tiles past it, down from 0.34.
  - Their shapes and how far they reach are otherwise unchanged.
- **No world or protocol change:** worlds are kept, and Build 22 clients and servers still connect.

**Checked:**
- **Unity build:** no errors.
- **In game, on a test server, in the same view as Builds 20 and 22:** at the base of a burn barrel the ground is 50% darker (64% in Build 22), and beside a car 64% darker (84% in Build 22). Before Build 22 it was no darker than the lawn around it.

## Build 22

- **Contact shadows under props:** each prop now stands in a tight, dark shadow at its base, as in the street preview (Street.png). It comes on top of the soft, round shadow props already had.
  - The shadow takes the shape of the prop's foot (everything within 0.3 tiles of its lowest point) and turns with it: long under a car, round under a drum, a thin line under a fence.
  - It is darkest under the foot, stays dark just past it, and fades out within about a fifth of a tile (a third under cars).
  - How dark: cars 85%; wheelie bins, burn barrels, mailboxes and curbside bags 65%; chairs 60%; boulders and stumps 55%; bushes 50%; trees, lampposts and other props 45%.
  - Chain-link and wooden fences get a faint line (30%), and so do the chain-link's end posts.
  - Set per block in `ContactShadow` in `Client/Render/ChunkMeshBuilder.cs`, and drawn by the new `ContactShadow.shader`.
- **No world or protocol change:** worlds are kept, and Build 21 clients and servers still connect.

**Checked:**
- **Unity build:** no errors.
- **In game, on a test server, against the same view in Build 20:**
  - By day the ground at the base of the burn barrels and bins is about 64% darker, and under the cars about 84% darker, fading out within 10 to 15 pixels. Before, it was nearly as bright as the open lawn.
  - Chain-link shows a faint line, and trees, boulders and bushes sit on darker ground.
  - At night the props in the burn barrels' light keep their shadows, and the halos and lit windows are unchanged.

## Build 21

- **Plain bloom:** the halos round flames and lit windows are a soft, smooth glow, with no rings and no grain.
  - Their strength is unchanged: faint by day and stronger at night, and each window's halo still comes on with its window.
  - The shader is now `Bloom.shader` (it was `BandedBloom.shader`).
- **No world or protocol change:** worlds are kept, and Build 20 clients and servers still connect.

**Checked:**
- **Unity build:** no errors.
- **In game, on a test server:** at night the burn barrels and lit windows have smooth halos, with no rings.

## Build 20

- **A smaller neighbourhood:** 5 to 7 houses, down from 12 to 26. That is two of each house model, give or take one, dealt evenly so each model appears about twice.
  - It grows only when new house models are added (`HomesPerModel` in `WorldGenerator.Suburb.cs`).
  - The main street is shorter, with at most one side street (when the village has walls, a street runs out to each gate). Now and then one house stands alone down a track.
- **Houses seldom face each other:** a house goes straight across the street from another only 15% of the time. Otherwise it moves along to stand opposite a gap. In 100 test worlds there were 20 facing pairs, against 926 in Build 19.
- **Both cars, every time:** each neighbourhood has 2 or 3 parked cars, and the red pickup and the grey sedan take turns, so both are always there.
  - The sedan was in Build 19 too, but each car's model was picked from its position, and some neighbourhoods had only one car.
- **A shaded edge on paths:** gravel darkens to 83% of its brightness where it fades into the lawn, grass or dirt beside it, as in the street preview (Street.png). A walk's edge is now about a fifth darker than its middle. In Build 19 the edges were slightly lighter.
- **House lights go off by day:** windows, door glass and porch lights are dark glass by day.
  - They come on one window at a time around dusk, from about half a minute before the clock's dusk to about 20 seconds after, and go out the same way at dawn.
  - The panes of one window light together.
  - Burn barrels and other fires are unchanged.
- **Halos on the new houses' windows:** at night each lit window now has a soft, warm halo, which comes on with its window.
  - These houses never had window halos: the game looked for windows built from their own triangles, and these models paint their windows onto the walls.
  - A window on a wall seen edge-on (a side wall) or facing away has no halo.
- **Banded bloom instead of grain:** the halos round flames and lit windows have no grain now. Each halo is cut into five even rings of colour, like the stepped gradients of an old renderer.
  - Each ring is a soft step, drawn 70% of the way from the smooth glow. A burn barrel at night shows two or three faint rings, and by day they barely show.
  - `BLOOM_RINGS` and `BLOOM_BANDING` at the top of `BandedBloom.shader` set how many rings there are and how strong they look.
- **World generator 11:** worlds are regenerated, and terrain edits and building damage are reset. **Protocol 13:** Build 19 clients are refused.

**Checked:**
- **Generator test:** 100 worlds (two map sizes, walls on and off).
  - No generator failures, and every house door is reachable from the spawn.
  - Each neighbourhood has 5 to 7 houses (6.0 to 6.3 on average), with each model about twice. There were 20 facing pairs in all.
  - Every world has 2 or 3 cars and both car models, and every car is whole. Lawn appears only in gardens.
- **Unity build:** no errors.
- **In game, on a test server:** the first world has 6 houses, 26 fence sections and 2 parked cars; the second has 5 houses, 21 fence sections and 3 cars.
  - By day: the pickup in a garage apron and the sedan on the verge in one view, with the windows dark. A walk's edge measured about a fifth darker than its middle.
  - At dusk: windows lit one by one, each window's panes together.
  - At night: every lit window that faces the camera has its halo, and side walls have none. The burn barrels show faint rings and no grain.

## Build 19

- **The neighbourhood follows the art agent's street preview:**
  - **Closer together:** houses stand 2 tiles apart, in runs of 1 to 3, with 4 to 7 tiles of woods before the next run. There are still at most 3 houses on each side of a stretch of street.
  - **Front gardens:** each house faces the street over a verge, then 2 rows of garden up to its front. The lawn tile is only in the garden and in the open corners of the L and T houses, no longer all round each house.
  - **Fences:** chain-link runs along the front of each garden, between the verge and the lawn. It leaves gaps for the walk and the L house's garage apron. A tile beside the walk is often missing, and now and then another. Most gardens also have fence down one or both sides: 1 or 2 tiles deep, or up to 3 beside an open corner of the house.
  - **Props:**
    - The mailbox stands on the verge beside the walk.
    - Bins, sometimes with bags, sit at a front corner of the garden or in the gap beside it.
    - Some houses have a drum, a folding chair by the walk or in a recess, and bushes against the house.
    - Trees, rocks and bushes grow in the gaps between houses.
    - Burn barrels (2 or 3) stand in front of gaps between houses.
  - **Cars:** now and then one sits in an L house's garage apron, nose to the street. Sometimes one is parked along the verge across the street from a house.
  - **Woods:** the woods close in a row or two behind the houses and a couple of rows past the far side of a street.
  - Houses down their own track, and the houses facing a turning circle, get the same gardens.
- **Paths 1 tile wide:** streets, walks, tracks and trails are all 1 tile wide, and there are no drives. Turning circles are smaller: rows of 3 and 5 tiles.
  - Gravel and lawn now spread onto the ground beside them about a third as far as before. A 1-tile path looks about 1.3 tiles wide instead of about 2, and lawn stays inside its fence.
- **Cars 2 tiles wide:** a car stands across 2 by 3 tiles, centred on the line between its two columns, as the art agent's notes ask. Its hitbox matches the body, about 1.25 tiles wide.
- **Faction people off for now:** guards, riflemen, mystics and vendors no longer spawn in any village, until they have their own art.
  - That includes the other factions' vendors, so there is no trading for now.
  - Pests, the Hollow and supply caches are unchanged, and an admin's `/spawn` still works.
  - To bring them back, set `FactionNpcs` to `true` in the `Gameplay` section of `server.json`.
  - While they are off, a faction's population never drains, so no faction can be wiped out.
- **World generator 10:** worlds are regenerated, and terrain edits and building damage are reset. **Protocol 12:** Build 18 clients are refused.

**Checked:**
- **Generator test:** 100 worlds (two map sizes, walls on and off). No generator failures and every house door reachable from the spawn. Lawn appears only in front gardens, every car is whole, and the only 2 by 2 gravel is in turning circles. A neighbourhood has 12 to 22 houses without walls, 23 to 26 with.
- **In game, on a test server:**
  - an L house and a box house side by side, by day, next to the preview;
  - a side street, a turning circle with the house facing it, and the burn barrels at night.
- **NPCs:** the server started with 34 NPCs, all Hollow, down from 115.

## Build 18

- **The Wicked's neighbourhood:** The Wicked's village is now laid out like an American suburb, built only from the art agent's new houses and props.
  - A main street runs across the clearing, with one or two side streets off it. Each side street ends in a turning circle or a dead end, and dirt trails lead from the street ends into the woods.
  - Houses stand on their own lawns, set back from the street, each with a gravel drive or a front walk.
  - Houses come in runs of at most 3, with lawns that meet, then a strip of woods before the next run. One or two houses stand alone in the trees at the end of a long drive.
  - **More spread out:** each house has 3 to 4 tiles of yard on each side and 3 to 5 in front and behind. Runs are 8 to 12 tiles of woods apart. The clearing is bigger to fit them: 40 tiles from its middle to its edge, up from 24.
  - **Mixed houses:** the three new house models (a box, a T and an L) are mixed at random and turned to face their street. Two houses side by side are never the same model.
  - **Kerbside clutter:** each house gets a mailbox by its drive or walk (four kinds). Some also get wheelie bins and bags, an oil drum, a lawn chair, a tree in the back yard, chain-link fencing along part of the yard, or a car (a pickup or a sedan) in the drive.
  - **Burn barrels:** two or three stand about the streets, with animated flames and flickering light.
  - **No functional buildings for now:** no sawmill, workshop, medic, quartermaster or hall, and no stand-ins. They come back once their art is in.
    - Until then The Wicked have no sawyer, carpenter, quartermaster or elder.
    - Dead Wicked wake up on the main street instead of in a medic.
  - **Left out:** the Build 15 medieval props, as the art agent's notes ask: braziers, ritual fires, iron fences, brick posts, the barn, the shack and sedge. Other factions keep the Build 15 village layout.
  - **Old art kept:** the Build 15 Wicked building art is still in the project, unused.
- **Water:**
  - Every pond and stream now has a dark mud outline along its shore, like the art agent's preview, and the water darkens a little towards its banks.
  - The water surface plays the art agent's 16-frame animation (5 frames a second, a 3.2-second loop).
- **New forest models:** the art agent's newest trees, stumps and bushes replace the earlier ones.
- **Hitboxes:**
  - Houses block only where their walls are, so the open corner of an L or T house is lawn you can walk across.
  - Cars, bins, drums and burn barrels block walkers and shots.
  - Mailboxes and chairs block walkers only. Bags block nothing.
  - Chain-link blocks walkers along a thin strip at the edge of its tiles, and shots pass through it.
- **World generator 9:** worlds are regenerated, and terrain edits and building damage are reset. **Protocol 11:** Build 17 clients are refused.

**Checked in game, on a test server:**
- The neighbourhood by day and by night: all three house models, and houses facing each of the four ways.
- Lawns, drives, mailboxes, bins, chairs, chain-link fencing and parked cars.
- Burn barrels burning and lighting the street at night.
- The pond's mud outline. Two shots a second apart confirmed the water animates.
- Teleporting onto a house's door led into its interior.
- Walking round the houses wasn't tried in game; the hitbox shapes were checked in a code test.

## Build 17

- **Daylight back to Build 15's colours:** the gloomy day grade from Build 16 is switched off for now, while the village is redesigned.
  - The grade code is still there with neutral values: saturation 1 and haze 0, under white daylight. It can be tuned again once the new models are in.
  - The values Build 16 used are noted next to the constants in `LightField.cs`. Night is unchanged.
- Client only.

## Build 16

- **Gloomy daylight:** day is now overcast instead of bright.
  - Colours are drained to about half their saturation and sink slightly into a grey haze, under slightly dimmer, cooler light.
  - The deep red grass becomes a muted maroon, while the black trees, rocks and walls stay readable against it.
  - The effect fades out through dusk, so night looks as before. Flames, lit windows and glowing parts aren't affected.
  - Characters get the same treatment, so they sit in the scene.
  - To tune it, change `DayAmbient`, `DaySaturation`, `DayHaze` and `HazeColor` at the top of `HotW-Client/Assets/HotW/Client/Render/LightField.cs`.
- Client only: the protocol and the world are unchanged, so Build 15 servers still work.

**Checked in game:** The Wicked's village by day, next to the Build 15 shot.

## Build 15

- **The Wicked's village:** faction bases are now small villages in clearings deep in the woods, in place of the wide plaza.
  - The plaza is narrow and ragged, with the well in its middle. Buildings face it closely, with short roads to their doors and dirt trails wandering off into the trees. The forest grows back in right up to the edge of the clearing, with a few trees standing inside it.
  - The Wicked's village is dressed like a cult's hideout: braziers round the plaza and along paths, two or three ritual fires at the edge of the clearing with room to stand round them, a shuttered barn and a boarded shack, sedge by the walls, and refuse sacks.
  - Iron fence panels and brick posts are scattered at random: never in rows, never touching each other or a wall, and only now and then a short run or a post at a panel's end.
  - Other factions get the same village layout, without the dressing, until their art is in.
- **The art agent's models are in the game:** the house, hall, medic and sawmill (with their short-side versions), the well, braziers, ritual fires, fences, posts, barn, shack, sedge and bin bags. The workshop and quartermaster have no models yet, so they use the house scaled up.
- **Fire and glow:** braziers and ritual fires burn with the animated flame sprite sheets, each fire with its own phase. Flames and lit windows have a soft, grainy halo, in steps broken up by a crawling film grain. It is faint by day and stronger at night. Ritual fires light 4.5 tiles round them, and braziers and fires flicker.
- **The sawmill deck:** The Wicked's sawmill has an open deck at its west end that you can walk onto.
  - Its low roof fades out while you stand under it.
  - The saw bench there works like the sawyer: walk up to it and press F (or A) to saw logs into lumber.
- **The medic's sign** swings when you walk into it.
- **Hitboxes:** the well, barn and shack block walkers and shots. Fences block walkers through a thin rail but not shots. Ritual fires and posts block walkers. Sedge and bin bags don't block anything.
- **World generator 8:** worlds are regenerated, and tile edits are dropped. **Protocol 10:** Build 14 clients are refused.

**Checked in game, on a test server:** the village by day and by night, with the well, flames, window glow, fences, posts, barn and shack all showing. Standing on the sawmill deck faded its roof and showed the saw bench prompt. Pressing F at the bench was not tried in game.

## Build 14

- **No keeps or bosses in faction bases (for now):** each base's keep and the boss inside it are gone, while the art agent works on new buildings and props. The middle of the plaza is left open: a well will stand there once its model is in. Some factions will get bosses again later, though not every faction. The Hollow's lair at the centre of the world keeps its keep and the Hollow King.
- **New way to wipe out a faction:** destroy all of its buildings and its population: its population pool empty and none of its people alive. A faction whose buildings are all in ruins can't refill its population. Buildings are rebuilt 20 minutes after they fall (`BuildingRebuildSeconds`), so they have to be down together.
  - Before, killing every defender and emptying the population was enough.
  - The faction panel's tooltip now shows how many of a faction's buildings are standing. Its leader line only appears for a faction with a living boss.
  - Admin test command: `/ruin <faction> [people]` destroys all of a faction's buildings and empties its population; with `people` it also kills all of its people.
- **World generator 7:** saved worlds are regenerated (tile edits are dropped). **Protocol 9:** Build 13 clients are refused.

**Checked in game:** the West Wood plaza without its keep. On a test server, ruining a faction's buildings alone left it standing with 13 people alive; killing those wiped it out.

## Build 13

- **Bushes are undergrowth:** walkers and bullets pass straight through them (the hedge block, which is drawn as a bush wherever a bush model exists). In the Mirefolk's land, which has no bush model yet, the low hedges the game shapes are walk-through too.
- **Bushes grow in clumps:** most bushes now grow in patches of several, and only a few grow alone. There are about seven times as many as before.
- **More rocks by rock walls, and rock packs:** boulders gather on the ground around rock walls and sometimes lie in packs of a few together. Totals for one test world:

  | | Before | Now |
  |---|---|---|
  | Boulders | 809 | 2,676 |
  | Within 2 tiles of a rock wall | 13% | 45% |
  | Next to another boulder | 5% | 25% |
  | Bushes | 194 | 1,314 |
  | Next to another bush | 1% | 67% |

  - The amounts are set by the constants above `Terrain` in `HotW-Server/src/HotW.Server/World/WorldGenerator.cs`.
- **World generator 6:** worlds saved by an older server are regenerated, and the tile edits saved in them (chopped trees, built walls) are dropped.
- **Protocol 8:** Build 12 clients are refused.

## Build 12

- **Thinner tree trunks:** a tree's hitbox is now 0.3 tiles wide, down from 0.5. Players can slip between two trees side by side or diagonal, as the models suggest. Wolves (0.9 wide) still can't. Bullets have more room too.
  - The world generator is unchanged; tree numbers are the same as in Build 8.
- **Protocol 7:** movement prediction must match the server, so Build 11 clients are refused.
- **Launchers:** `HotW-Server/run-server.bat` builds the server and runs it, and there are `Start Server` and `Start Client` shortcuts in the root folder (see the README).

## Build 11

- **Smaller hitboxes for thin props:** a block can now block walkers and shots with a square smaller than its tile, centred on it, much like Minecraft's fences. Walls, doors and buildings still fill their tile. Box widths, in tiles:

  | Block | Width |
  |---|---|
  | tree | 0.5 (the trunk) |
  | boulder, bush/hedge, crate | 0.8 |
  | table, saw bench, bed | 0.9 |
  | pillar | 0.7 |
  | lamppost | 0.3 |

  - Bullets and aim lines pass between trees standing side by side and bounce off the trunk itself.
  - You walk right up to a trunk. A one-tile gap in a row of trees is now 1.5 tiles wide to walk through.
  - Two trees side by side, even diagonally, still have too narrow a gap to walk between. Forests block walkers where they did before.
  - Monsters see past trees through the same gaps. They still path around whole tiles.
  - The sizes are set by `Half` in `Shared/World/Tiles.cs`.
- **Protocol 6:** movement prediction has to match the server, so Build 10 clients are refused. The world generator is unchanged.

## Build 10

- **Roads blend:** the gravel road now spills over the ground beside it and frays into it like the other grounds do, as in the art agent's worn mockup. Roads have a higher priority than grass and dirt, so paths and plazas spread a little past their tiles; only stone and wood floor cover a road's edge. Wood floors still keep straight edges.
  - Set by Blend Edges on `Resources/HotW/WorldArt/Ground/road.asset`, which is now on by default for roads.

**Checked in game:** the West Wood plaza and its paths by day.

## Build 9

- **Gravel roads:** the art agent's darker gravel `ground_road.png` replaces the cobblestones, so faction plazas and the paths to them are now worn, dark gravel. It came in the water and gravel handoff as an alternative (`Alternatives/Gravel`), with the cobblestones left as the working road, so Build 8 still used the cobblestones. Those were nearly identical to Build 7's road, which is why the change didn't show.
  - Like every road, it keeps straight edges and repeats every 8 tiles, as the agent's notes ask. The agent's worn mockup also shows the grass fraying over the road's edges; that would mean turning edge blending on for roads.
- The protocol and the world generator are unchanged (both version 5).

**Checked in game:** the West Wood plaza and the paths from its buildings by day.

## Build 8

Notes from play-testing Build 7, plus the art agent's ruins, undergrowth, rock texture, water and dirt.

- **Bigger trees:** tree models are drawn 1.3 times their size (the Scale setting on the `tree_1` to `tree_1_v6` assets), so canopies spread over neighbouring tiles. A tree still blocks only its own tile.
- **Rougher rock:** rock walls carry the art agent's `stonewall.png` on their sides and tops. Their tops rise and fall more (±0.18 of a tile, up from ±0.12). Slopes on the tops are shaded about three times as strongly, so the facets show. Longer stretches of outline bend at a point pushed in or out, and the bevel can no longer turn upside down. Outline points still reach at most 0.4 of a tile in, so corners don't fold.
- **Wall textures:** a wall the game shapes takes the texture named after it (`stonewall.png` for rock, and likewise `crackedwall`, `metalwall`, `ruinwall`, `hedge`). It repeats at 32 pixels per tile: sides take it as seen from the side they face, tops as seen from above.
- **Ruins:** the art agent's ruin wall pieces (post, end, straight, corner, tee and cross, five variants each) build the walls of ruins and the Hollow's ring. Those walls are a new block, **Ruin Wall**, which plays exactly like the rock wall did. Rock walls now only make natural rock: outcrops and the edge of the world. Cracked and metal ruins use the agent's pieces for those walls too.
- **Undergrowth:** West Wood's boulders and bushes use the art agent's models (three variants each). Hedges only grow wild, one tile here and there, so a hedge is now drawn as a bush wherever a bush model exists. In the Mirefolk's biome, which has no bush yet, hedges keep the shape the game makes.
- **One floor for the bases:** each faction's plaza is now paved with road, the same `ground_road.png` as the paths leading to it (it used to be stone). The art agent's updated road texture is in.
  - Paths often reach the plaza at a corner, where a lamppost stood. Such a lamppost now moves one tile into the plaza instead of blocking the path.
- **New ground textures:** the art agent's water, the browner dirt and the ruins' stone floor. Dirt and stone look the same in every biome. Stone is used for ruin floors, keep interiors and the rocky ground of factions 2 and 3.
- **Ground that blends:** where one ground spills over another, it no longer stops at a ragged line. It thins out in clumps over most of a tile, with its bright details (grass blades, pebbles, cobbles) lasting longest. The game works out each texture's bright details by itself, so nothing extra is needed from the art.
  - Within a few pixels of its own tiles a spilling ground is always whole, so tile edges never show as straight lines.
  - Shores are the exception: on water, which you can't walk on, the land keeps a short, crisp edge close to the real tile edge.
- **Shadows under props:** trees, boulders, bushes, pillars, crates, tables, saw benches, beds, stumps, lampposts, rubble and torches darken the ground around them with a soft, round shadow, like ambient occlusion. A tree's shadow reaches 1.5 tiles, past its canopy, so the ground near the trunk is about a third darker. Where shadows overlap, the ground never drops below half its light.
- **Fog:** black fog fills the distance outdoors. It is clear for 7 tiles around you and reaches its thickest (85%) at 17 tiles. Height counts as nearness, so tree tops and walls stand out of it a little, and lamps and flames shine through it. There is no fog indoors.
  - Type `/fog` to see the settings, `/fog off`, `/fog on` or `/fog reset` to change them, or `/fog <start> <end> [strength]` to try your own (start and end in tiles from you, strength 0 to 1).
  - The settings are kept on your computer and never sent to the server.
- A changed tile now redraws every chunk within two tiles of it, since prop shadows reach that far.
- The protocol is now version 5: block 23 (Ruin Wall) is new, which Build 7 clients can't draw. The world generator is now version 5 (ruin walls, road plazas and lamppost positions), so a realm saved by an earlier build drops its terrain edits and building damage once, with a warning from the server.

**Checked in game:** West Wood by day, with and without fog, and at night with fog. Also a rock outcrop by water, a big rock mass, a ruin of the new ruin walls by the West Wood lake, bushes and boulders, the West Wood plaza by day and at night with its lampposts lit, and the keep interior (no fog). The fade between grounds was also compared at actual size against Build 7's edge in a model of the shader using the real textures. Under a tree, ground near the trunk measures 33% darker than open grass, against 22% in the first try.

**Choices to review**
- **Fog defaults:** clear to 7 tiles, thickest at 17, strength 0.85. Experiment with `/fog`; if you settle on other numbers, the defaults are at the top of `Client/Render/Fog.cs`.
- **Bushes are hedges:** a bush is a wild hedge tile, so it still blocks movement as hedges did. West Wood has about 110 of them, mostly alone among the trees.
- **Shadow strength:** trees darken the ground under them by up to 38%, boulders 36%, bushes 34%, and small props less. The numbers are in `PropShadow` in `ChunkMeshBuilder.cs`.
- **How wide the blend is:** the fade reaches up to 0.45 of a tile either side of the edge, and the edge sits a little deeper into the lower ground than in Build 7 (0.25 to 0.65 of a tile in, not 0.05 to 0.5). The numbers are `BlendSoftness` and `BlendRelief` in `WorldArt.cs`.
- **Stone floor:** the ruins' `ground_stone.png` now covers all stone ground, including keep interiors and the rocky patches of factions 2 and 3, which may want their own textures later.
- **Tree size:** 1.3 is set on each tree asset, so the art agent can change it per model in the Inspector.

## Build 7

The world no longer looks like tiles: grounds blend into each other and generated walls have bevelled, uneven shapes. Also the art agent's player v07 and West Wood ground v01.

- **The Wicked v07:** the two right-facing melee frames are redrawn, in the white sheet, its mask and the black unarmoured sheet. Every other frame is unchanged.
- **West Wood ground:** the art agent's grass and road textures (256 × 256, each repeating every 8 tiles). One road texture serves every biome, and roads keep straight edges, as the agent asked.
- **Grass matches the reference:** daylight is now neutral, no longer cool and dimmed (about 0.8), and trees no longer darken the ground under them. By day the grass on screen measures (102, 7.5, 13), the same as the agent's texture and the floor of the Trees preview. That preview's darker corners are a vignette in the preview itself, so the game doesn't copy them.
- **`/settime day`** now jumps past the minute-long dawn fade, straight to full daylight.
- **Blended ground:** every ground now has a texture: the art agent's, or a plain one the game makes in the old placeholder colour (flagstones, cobbles, planks, rippled water, mottled earth). Where grounds meet, the higher-priority ground spills over the other with a ragged edge, so dirt patches, shores and stone floors are no longer squares.
  - Water is level with the land, no longer sunk with banks; the land's ragged edge runs over it.
  - Stone now blends too: ruin floors, plazas and the rocky patches of factions 2 and 3. Roads and wood floors keep straight edges on every side.
  - Ground surrounded on every corner by another disappears under it, so no specks are left. Water always keeps some of its middle, so a one-tile pond still shows.
- **Generated walls:** rock, cracked and metal walls are no longer cubes. Rock walls make the outcrops, the edge of the world, some ruins and the Hollow's ring; cracked walls stand in ruins and the Hollow's ring; metal walls stand in ruins and as the two blocks inside each keep.
  - Neighbouring wall tiles join into one mass with leaning sides, a bevel around the top, cut outer corners, filled inner corners and an outline that wanders a little off the tile grid.
  - Rock is the roughest: each side breaks at a ledge part way up, and big masses swell into low humps in the middle. Edges keep the old height, so walls hide no more of what's behind them.
  - Cracked walls are worn masonry with cracks, and metal walls are clean. Both have corners cut straight across, like bevelled blocks.
  - Hedges without a model are shaped the same way, low and rounded.
  - Built walls (base walls, buildings, interiors, lumber walls and doors) are unchanged, and collision is still per whole tile.
- A changed tile now redraws every chunk around it, so wall shapes and ground edges stay joined across chunk borders.
- The protocol stays at version 4 and the world generator is unchanged.

**Checked in game:** West Wood by day and night (grass colour measured against the reference); a rock outcrop by water, a big rock mass and the edge of the world; a metal ruin, a cracked ruin and the West Wood base's plaza and roads; melee swings both ways with and without armour.

**Choices to review**
- **Brighter days:** neutral daylight brightens everything by day, placeholders included. Nights are unchanged.
- **Wall colours:** rock is still the placeholder light grey, metal blue-grey, and West Wood's hedges take its near-black leaf colour. The grey rock stands out against the dark red grass, and the art agent can't change it yet. Say if walls should get textures (the game needs a small addition first) or a colour per biome.
- **How rough:**
  - Rock wanders up to 0.12 tile off the grid, cuts corners by 0.2 and has ledges of ±0.08.
  - Humps rise up to 0.3 tile, and only inside masses.
  - That's well short of the Realm of the Mad God example. The numbers are in `WallStyle` in `ChunkMeshBuilder.Walls.cs`.
- **Stone over grass:** stone has the higher priority, so ruin floors and plazas spill over the grass at their edges. If grass should overgrow the paving instead, stone's priority can go below grass's.

## Build 6

The Wicked's armour-ready art and their home, West Wood, from the art agent's handoff (player v05 and West Wood props v01).

- **Armour on The Wicked:** faction 1's art is now two sheets with the same v03 poses.
  - `player_1.png` has white clothing, which worn armour dyes. Each tier has its own colour: the faction's red turned by that tier's hue shift (the same shifts as before), at 75% saturation and 55% brightness. Tier 1 is rust, tier 2 wine, tier 5 ochre and tier 10 violet.
  - `player_1_unarmoured.png` is the original black sheet. It shows whenever no armour is worn, so an unarmoured Wicked looks black, not white.
  - Eyes, hands, weapons and effects are never coloured. Hats sit on the new mask's anchors on both sheets.
  - Other factions keep the hue shift on their placeholder art. Any player art can switch to white clothing by adding an `_unarmoured` sheet.
- **Faction 1 is The Wicked of West Wood**, replacing the placeholder names The Verdant Kin, Sylvan and Gloomwood Forest. Its colour is red (#C8191F), used for its UI labels, the faction-coloured parts of its buildings and the base of its armour colours. West Wood creatures that borrow another creature's art are tinted red (#DC3C3C).
- **West Wood:** the grass is deep red, matched to the designer's reference. The trees are the art agent's three living pines and three dead pines, picked at random per tile, and a chopped tree leaves the new stump.
  - Trees, stumps, boulders and hedges now remember the biome they grew in, so West Wood's models apply across the whole biome, including its dirt patches (about 1 tree in 6). The art agent's `tree_grass` files are renamed `tree_1` to `tree_1_v6` and `stump_1`.
  - A stump keeps its tree's biome and regrows into a West Wood tree.
- **Admin test commands:** `/unequip armour` (or `weapon`, `hat`, `chain`) and `/chop`, which fells the nearest tree.
- The world generator is now version 4. A realm saved by an earlier build drops its terrain edits and building damage once, with a warning from the server. The protocol stays at version 4.

**Checked in game:** five Wicked side by side by day and by night (no armour, and tiers 1, 2, 5 and 10); fighting West Wood rats; hats on black and dyed cloaks; chopping and regrowth.

**Choices to review**
- **Armour colours:** none were chosen yet, so each tier turns a little further from the faction's red, alternating towards orange and towards purple. `ArmourDyeSaturation` and `ArmourDyeBrightness` in `Balance.cs` set how strong they are, and a list of colours per tier could replace the rule.
- **Reds:** #C8191F for the faction and #DC3C3C for creatures are brighter than the grass, so labels stay readable on the dark UI. The grass is (0.44, 0.035, 0.03) before lighting.
- **Race:** the character screen shows "Wicked of the West Wood". The design gives the race no name, so this reuses the faction's.
- **Placeholders in West Wood:** green hedges, grey boulders and rock walls, and water still appear there. Say if West Wood shouldn't have some of them.
- **Living and dead trees:** about half and half, since all six tree models are equally likely.

## Build 5

Gameplay notes from play-testing Build 4.

- **Faster weapon stats:** Invocation, Finesse and Deadeye train twice as fast. Each point now takes 20 + 10 × the current stat in damage, down from 40 + 20 ×. Reaching 10 Finesse (tier 2 melee) takes about 630 damage instead of about 1,260.
- **Dash needs a click each time:** holding right click no longer repeats the melee dash; release and press again. Enemy AI dashes are unchanged.
- **Slower Finesse after a dash:** for 3 seconds after each dash, Finesse refills at a fifth of its usual speed.
- **Cooldown bars:** small bars under your character show cooldowns while they run: the weapon (pale), the dash (blue) and the chain ability (gold). Weapons with cooldowns under 0.3 s get no bar, so it doesn't flicker on fast guns.
- The network protocol is now version 4, so Build 5 clients and servers only connect to each other.

**Choices to review**
- "At least 2× faster" is exactly 2× for now. If tier 2 still comes too late, the numbers are in `Balance.ProficiencyToNext`.
- "Much slower after dashing" is 3 seconds at 20% speed (`FinesseDashRecovery`, `FinesseRegenAfterDash` in `Balance.cs`).

## Build 4

Faction 1 now uses the pre-rendered player art for The Wicked. The sheet has two 64 × 64 frames for each of seven actions in four directions. Both dash frames show the blade. The firing frame adds a muzzle flash, and the orb release has a bright core and a red trail.

The matching mask tints the cloak and sleeves with armour and positions hats in each frame. The hood and eyes keep their original colours.

## Build 3

The world art pipeline, for the planned look: pre-rendered sprite characters, and low-poly PS1-style models on the tile grid seen from a Warcraft 3-like angle. Gameplay, the camera, the field of view and the sprites are unchanged. Until world art is added, the game looks exactly as it did in build 2.

### New: world art
How to make and name each kind of world art is in the README's **World art** section.
- **Block models:** any block can be a model saved in `Assets/HotW/Art/World` and named after the block, such as `tree.fbx` or `door.fbx`.
  - Walls can have connecting pieces (post, end, straight, corner, tee and cross), turned to fit their neighbours.
  - Doors run along their wall, and beds lie with their heads against a wall.
  - Trees, boulders, stumps, crates and rubble get a random quarter turn.
  - Optional versions per faction (`basewall_2`), per ground (`tree_snow`) and random variants (`tree_v2`).
- **Building models:** each kind of building can be one model, made with its door facing south. It is mirrored or turned so its door lands on the building's door tile, whichever side that is.
  - A second model (`_end`) covers doors on a short side.
  - Models made for a particular side (`_north`, `_east`, `_west`) can be used instead of mirroring.
  - A modelled building chars as it burns, and its flames sit on the model's roof.
- **Ground textures:** `ground_grass.png` and so on, at 32 pixels per tile.
  - Where two grounds meet, the higher priority spills over the lower with a ragged edge. `ground_blend.png` can shape that edge.
  - Roads, paving, floors and water keep straight edges.
- **Textures:**
  - Pixel-sharp, packed at start-up into one atlas, so each chunk of terrain still draws in one go.
  - Transparent pixels are cut out.
  - A `_mask.png` marks faction colour (red) and parts that glow at night (green).
- **Lighting:** models get the same day and night lighting, torchlight and indoor darkness as everything else. They are shaded by the same fixed sun as the placeholders, which each model can turn off.
- **Settings:** each model's Scale, Offset, Quarter Turns, Turn, Mirror X, Flip Faces and Sun Shading can be adjusted on its asset, and survive re-importing.
- **Templates:** **HotW > Art > Export World Model Templates** writes an OBJ of every block, wall piece and building, at the exact size and facing the game expects.
  - They share one palette texture, `world.png`.
  - Every ground texture is included too.
  - They are in `Assets/HotW/Art/WorldTemplates` now.
- **Debug overlay:** F3 shows how many world models and ground textures loaded, and the atlas size.

### Other changes
- **Building sizes:** these are now in one table shared by the server and the client (`BuildingKind.Footprint`), so building models and the world generator always agree. The generated world is unchanged; a rendered map is byte-for-byte identical.
- **Large chunks:** a chunk with many detailed models is split over several meshes instead of passing Unity's vertex limit per mesh.
- **Protocol:** unchanged (version 3), so build 2 and build 3 servers and clients work together.

### Choices to review
- **Door sides:** north and west doors use mirrored copies of a building model, so lettering on a building would read backwards there. Models made for those sides fix that.
- **Ground edges:** a higher-priority ground spills about half a tile into its lower-priority neighbour, so the ragged edge sits inside the lower ground's tiles rather than on the tile line.
- **Default priorities and edges:**
  - Priority, lowest first: dirt, mud, sand, ash, grass, snow, blight, road, stone, wood floor.
  - Only natural grounds have ragged edges.
  - Both are settings on each ground asset.
- **Faction colour:** it shows only where a model's mask is red, multiplied into the texture. The templates don't mark it, so models made from them look the same for every faction until a mask is painted.
- **Texture memory:** world textures stay readable so the game can build its atlas at start-up. That costs one extra copy of each in memory, which is small at PS1 texture sizes.

### Tested
- **Builds:**
  - The shared, client and editor code compiles with Unity 5.4's own compiler.
  - The Windows build succeeds.
  - The Xbox 360 build succeeds with the new shader included and no shader warnings. It has not been run on a console.
- **World generation:** with the shared size table, a rendered map of seed 12345 is byte-for-byte identical to build 2's.
- **In the game:** 31 exported templates and 6 ground textures were imported. The test palette had red and blue swapped, so models stood out from placeholders. Screenshots showed:
  - a test wall built with `/place`, with every piece type and a door, joined with no gaps;
  - buildings with doors on all four sides, each door at the end of its road and on its door tile;
  - trees, and beds with their heads against the medic's walls;
  - lamp heads glowing at night through the mask;
  - a burning medic model charring, with flames on its roof;
  - grass spilling over dirt with ragged edges.
- **Without world art:** the test files were removed, their baked assets went with them, and the world looks as it did in build 2.
- **Bug found and fixed in testing:** the first exported templates came into Unity inside out, so the exporter now writes faces in the order OBJ expects.
- **Not tested:**
  - FBX exported from Blender, which isn't installed here. Mirror X and Flip Faces are there in case a model comes in mirrored or inside out.
  - Performance with many detailed models on the Xbox 360.

## Build 2

Everything asked for in `Brief3.txt`.

### Fixes to build 1
1. **Orb left click was too strong.** A bolt now does 5% of a charged cast's damage (it was 10%). It still slows the target to 55% speed for 1.6 seconds and costs the same mana. The charged cast (right click) is unchanged.
2. **Pests too close to faction bases.**
   - Pests now spawn at least 12 tiles outside a faction base. Full-moon creatures spawn at least 36 tiles out. Before, they could spawn right at the edge of a base.
   - Pests never hunt anyone standing inside a faction base. If you run into a base, a pest chasing you gives up and walks back out into the wild. Full-moon creatures give up 12 tiles before the edge.
   - Pests that wander up to a base turn back.
   - Standing still in your faction base is therefore safe from pests, whether you are inside a building or outside. Only players of other factions can hurt you there, plus fire if you stand inside one of your buildings while it burns.
3. **Destroying other factions' buildings.** The server already let players damage buildings, but nothing showed the damage, so it looked as if hits did nothing. Now:
   - A damaged building shows a health bar with its owner, name and percentage. Below 50% the bar turns orange and reads "burning!". Inside a damaged building, the bar sits at the top of the screen.
   - Attacking a building is an act of war. You stop being a civilian, the owners' guards nearby come for you, and the owners' players get a warning, at most once a minute per building.
   - A melee swing now damages a building once, however many of its wall tiles it touches. Bullets and orb shots that hit its walls also count.
   - These rules from `Brief.txt` are unchanged:
     - Below 50% health the building burns. Inside it the room is on fire, you take damage, and the blank area outside the room shows flames.
     - At 0% it collapses into rubble and everyone inside is thrown out. The owners' regard for the attacker's faction drops by 100.
     - A collapsed building is rebuilt after 20 minutes. A damaged one starts repairing itself 3 minutes after the last hit, gaining 2% a second.
4. **Speckled floors in faction bases.** About 15% of each base's ground was random stone tiles. Base ground is now plain, with stone only on the central plaza.
5. **Placed doors looked like lumber.** A placed door now looks like a door: two posts and a lintel, a plank door with bands in its faction's colour, and a handle. It turns to line up with the walls on either side, and the ground shows beneath it.
6. **Chat can scroll.**
   - The mouse wheel over the chat scrolls back through the last 200 lines.
   - While scrolled back, the chat shows 14 lines and how many newer lines are below. New messages do not move the lines you are reading.
   - Sending a message or pressing Escape jumps back to the newest line. A closed chat also jumps back 8 seconds after the mouse leaves it.
   - Over the chat, the wheel no longer zooms the camera.
7. **Firearms reach further, and the aim arc shows only while aiming.**
   - Player guns reach 50% further. The scope view now looks up to 9 tiles ahead (it was 6), so you can see what you are shooting at.
   - The arc and aim line appear only while you hold right click.

   | Gun | Range before (tiles) | Range now |
   |---|---|---|
   | Scrap SMG | 9 | 14 |
   | Ricochet Repeater | 11 | 16 |
   | Old Revolver | 12 | 18 |
   | Service Pistol | 13 | 20 |
   | Cinder Hand-Cannon | 14 | 21 |
   | Grave Carbine | 15 | 22 |
   | Hunting Rifle | 17 | 26 |
   | Sovereign's Longshot | 22 | 30, the most the view allows |

   Enemy guns are unchanged.
8. **Tooltips cut off their last line.** A tooltip's height is now measured at the same width as its text, so every line shows in full.
9. **"The The" in building notices.** Fire and collapse notices said "The The Verdant Kin House is burning!". They now read "The Verdant Kin House is burning!".

### Loot
- **Fewer drops.** Enemies drop about half as often as before. Bosses and treasure caches are unchanged. The chance that an enemy drops anything at all:

  | Enemy | Chance |
  |---|---|
  | Day pests | 11% |
  | Night pests | 16% |
  | The Hollow's soldiers | 20% |
  | Faction members | 23% |
  | Full-moon creatures | 85%; they no longer always drop gear |

- **Corpses instead of bags.**
  - An enemy's loot now lies in its remains, for example "Thornwolf remains". The remains are a pile of bones, flesh and blood, and F searches them.
  - Items dropped by a player, by dying or by dragging them out of the bags, still make a bag.
  - Remains only merge with remains, and bags with bags. Both disappear after 3 minutes, as bags did.
  - The remains art is a placeholder. Its sprite key is `corpse`.

### Waking up in the medic's house
- Every faction base now has a **Medic** building. It has a whitewashed roof with a red-cross sign, and beds along three walls inside.
- When the rotation brings you back to a character that died, it wakes up beside a bed in its faction's medic building, with the notice "You wake up in the medic's house, aching but alive."
- Characters that did not die start where they left off, as before. If the medic building is destroyed, a revived character starts at the faction's spawn point instead.
- Beds are a new solid block. For now they appear only in medic buildings.

### Factions repopulate in peacetime
- A faction's population pays for its people coming back after they die. It already grew by 1 every 2 minutes, which could fall behind steady losses to pests.
- Once no player of another faction has attacked the faction for 2 minutes, its population now grows by 1 every 30 seconds.
- Attacks by pests do not stop this; only attacks by players do. "Attacks" means hurting its NPCs or damaging its buildings.

### Other changes
- **Admin commands:**
  - `/die` kills you on the spot, to test death and waking up.
  - `/place <item> <dx> <dz>` puts a wall, door or torch next to you.
  - `/buildinghp <percent>` sets the nearest building's health; below 50 it burns.
  - `/tpb <building>`, for example `/tpb medic`, takes you to a building's door, your faction's first.
- **New `server.json` settings** in the `Gameplay` section. An existing `server.json` picks up their defaults automatically.

  | Setting | Default | Meaning |
  |---|---|---|
  | `PestBaseBuffer` | 12 | Tiles from a faction base inside which no pest spawns. Full-moon creatures also stop hunting at this distance. |
  | `MoonPestBaseBuffer` | 36 | Tiles from a faction base inside which no full-moon creature spawns. |
  | `PopulationPeaceSeconds` | 120 | Seconds without a player attack before a faction counts as at peace. |
  | `PeacefulPopulationRegenSeconds` | 30 | Seconds per point of population while at peace. `PopulationRegenSeconds` (120) still applies while under attack. |

- **Test bot (`HotW.Bot`):**
  - `--lives N` plays on after each death, N lives in all.
  - `--idle` stands still like an AFK player.
  - `--siege House/1` (admin accounts only) stands beside the nearest faction-1 house and keeps hitting its wall.
  - In the `--chat` script, a `wait N` line pauses for N seconds and a `siege` line starts the siege at that point.
  - The bot now logs every hit it takes, and its home base's bounds.
- **Protocol:** the network protocol is now version 3, so build-1 clients cannot join a build-2 server, and the reverse.

### Saved games
- **One-time world reset:** the world generator changed (new medic buildings, plain base floors). Terrain edits and building damage reset once, and characters start again at their faction's spawn point. The server log shows a warning when this happens.
- Characters, items and accounts carry over unchanged.

### Choices to review
- **Base safety:**
  - Inside a base you are completely safe from pests. Outside it, the buffers are 12 tiles for pests and 36 for full-moon creatures. Both are settings (see the table above).
  - Faction guards still fight pests that come near.
- **Building health is unchanged:** keep 9000, hall 5000, house 2500, others 4000. Now that a swing counts once per building, melee sieges are slower than before. If sieges feel too slow, lower the health rather than bringing back multiple hits per swing.
- **Gun damage at range:** a bullet's damage grows with the distance it flies, so longer ranges also raise the best damage at the far end. For example, the Old Revolver can now reach +54% instead of +36%. Enemy guns keep their old ranges.
- **Full-moon creatures** no longer always drop gear. They are still the most generous enemies apart from bosses.
- **Peacetime growth:** 1 population every 30 seconds is the full 80 in 40 minutes. Respawning a faction member costs 1 and a faction leader 10.
- **Medic wake-up** applies only to characters coming back from death, not to every login.

### Tested
- **Builds:** the server and bot build with no errors and no warnings. The Unity Windows build succeeds with no compile errors, and the shared, client and editor code compiles with Unity 5.4's own compiler.
- **Xbox 360 build:** it still succeeds and produces `Builds/Xbox360/Xbox360.xex`. The log shows the same harmless `OLDNAMES.lib` messages as build 1. It has not been run on a console.
- **World generation:** with seed 12345, every base has plain ground and a medic house with its beds.
- **Waking up:** a bot died as each faction in turn. Each time the rotation came back to a dead character, it woke inside its faction's medic house with the notice. This worked for Verdant Kin, Ashborn, Frostbound and Mirefolk.
- **Pests and bases**, with bots standing still under a full moon:

  | Where the bot stood | Time | Hits taken |
  |---|---|---|
  | Deep inside its base | 4.5 minutes | None |
  | 2 tiles inside the base edge | 3 minutes | None |
  | 20 tiles outside the base (the control) | under 3 minutes | Killed by a Moss Bat |

- **Siege**, with a bot attacking a Verdant Kin house and keep while a Verdant Kin player was online:
  - The building's health dropped with each swing, and the attacker stopped being a civilian.
  - The defender got "Our House is under attack by botdie of The Frostbound!".
  - A Verdant guard killed the level-1 attacker in about 2 seconds.
  - Further attacks went past 50% and down to 0. Everyone online got "The Verdant Kin Keep is burning!" and "The Verdant Kin House was destroyed by botdie.", and the destroyed house became rubble.
- **Regression:** six ordinary bots fought for 40 seconds, all OK, with no prediction errors and no server errors.
- **Automated play with screenshots** showed:
  - the build label;
  - a placed door drawn as a door;
  - two enemy remains;
  - a burning keep at 40%, labelled "The Verdant Kin Keep 40% (burning!)" with an orange bar over its roof;
  - the medic's whitewashed roof and red-cross sign;
  - inside a burning medic house at 31%: beds, flames outside the room, the bar at the top of the screen, and fire damage to the player.
- **Not tested in play:** mouse-wheel chat scrolling, the tooltip fix and peacetime population growth. They compile and I checked them by reading the code. The automated client cannot turn the mouse wheel or hover, and the factions were already at full population.

## Build 1

Everything asked for in `Brief2.txt`.

### Fixes to build 0
1. **Roofs drawn beyond the render distance.** A roof now appears only once every chunk under it has loaded and is within the render distance, which is 3 chunks around the camera. Terrain uses the same limit. Fires on roofs follow the same rule.
2. **`/` did not open chat.** It now opens the chat box with `/` already typed.
3. **`/help` was one cut-off line.** It now shows one command per line. Long lists (`/who`, `/items`, `/types`, `/rep`) are split over several lines, and long chat lines wrap.
4. **Walking into a house could bounce you straight back out.** Each interior is now turned so its exit is on the same side as the outside door. You arrive one step inside, walking away from the exit.
5. **Orbs ricocheted.** Only firearms ricochet now.
6. **The scope camera was too smooth.** The aimed view now follows the mouse almost immediately.
7. **Leashing.** You can now kite an enemy as far from home as you like, as long as you keep hurting it.
   - If you stop for 8 seconds, it gives up and walks home, regenerating 15% of its health per second on the way.
   - If you hit it on the way back, it turns and fights again.
   - This applies to enemies with a home: guards, the Hollow and faction leaders. Pests have no home. They drop the chase once you are far enough away and stay where they are.
8. **Drops on top of each other made separate bags.** Items dropped within about a tile of an existing bag now go into that bag, up to 24 items.

### New
- **Build number** at the top left of the screen.
- **Camera:** X (right-stick click on a controller) turns the camera back to its starting angle.
- **Names:** your character is named after your username. The name field is gone.

#### Equipment
There are 4 slots: Weapon, Armour, Hat and Chain.
- **Armour** gives Hardiness (+2 + 3×tier) and, from tier 3, some Lifeblood. It also changes the colour of your clothes: each tier shifts the hue by a different amount, and each faction's shift is slightly different. The shift uses a clothing mask on the player art.
- **Hats** are drawn on your head from 4 angles, the same on every character. Each hat boosts one weapon type: +(2×tier+1) to that weapon's stat and +2% damage per tier.
- **Chains** give stats. Some give one stat; the 4 named kinds (Warden's, Duelist's, Hunter's and Sage's) give two. From tier 5, a chain also has a **Space** ability (Y on a controller), aimed at the mouse:
  - **Heal burst:** heals everyone friendly to you (your faction, or anyone whose reputation with you is good enough) within 6 tiles of that point, including you.
  - **Blast:** damages enemies at that point.
  - **Haste:** +30% speed for 4 seconds for friendly players within 6 tiles of that point.

#### Inventory
- You start with one 4-slot bag.
- Below your 4 slots are 2 bag slots and 2 pouch-belt slots. Each container adds 4 slots, up to 16 in all.
- Bags are rare drops from most enemies. Pouch belts drop only from dangerous ones: full-moon pests, faction leaders, the Hollow's elites and the Hollow King.
- B shows all your bags. Number keys 1-9 use your 1st to 9th slot.
- Drag items between slots. Right click uses or equips an item. Dragging an item out of the panel drops it.

#### Stats
There are now six stats:
- **Lifeblood:** +2 HP per point.
- **Invocation, Finesse and Deadeye:** the weapon stats. A weapon of a tier needs (tier−1)×10 in its stat.
- **Quickness (new):** +0.5% movement speed per point.
- **Hardiness (new):** −0.5% damage taken per point.

Stats from gear show in green. Weapon requirements count gear stats too, so taking off a hat can make your weapon unusable until you put it back.

#### Weapon stats as resources
The bar under your HP is the current weapon's resource. Its maximum is 10 + the stat.
- **Invocation (orbs):** mana.
  - A bolt costs the orb's tier. A charged cast costs 5×tier, so tier 10 costs 10 times tier 1.
  - Mana starts regenerating 1 second after you last spent it.
- **Finesse (melee):** each dash costs 3 + 2×tier.
  - It regenerates steadily, but only at about a third of the rate while you are swiping.
- **Deadeye (firearms):** shots without aiming fly anywhere within an arc.
  - Aiming (right click) narrows the arc, twice as fast while standing still, and the bar fills as it narrows.
  - Each shot loses some aim to recoil.
  - Every Deadeye point above the gun's requirement makes the arc narrower and the aiming 4% faster.

| Gun class (ammo) | Widest arc | Narrowest arc | Time to aim fully |
|---|---|---|---|
| Light (SMG) | 34° | 7° | 0.55 s |
| Medium | 26° | 3.5° | 1.1 s |
| Heavy (sniper) | 20° | 0.8° | 2 s |

#### Firearms
- **Ammo** drops less often. The quartermaster's free ration is now 30 light, 15 medium or 4 heavy.
- **Damage grows with distance:** light rounds gain +1.5% per tile, medium +3% and heavy +5%. The bonus caps at +30%, +60% and +100%.
- **Ricochets:** each ricochet still costs 10% damage, and the distance bonus starts again from zero after every bounce.
- **Pistol whip:** with an empty gun, left click (or V; X on a controller) hits for 12% of the gun's minimum damage at close range and stuns for 1 second. Each further stun on the same target within 15 seconds lasts half as long.

#### Combat
- All weapon damage is raised by 75%.

#### Biomes, gear and drops
- **Biome pests:** each biome has its own five pests (two by day, two by night and one under a full moon), with their own names, levels and colours.
- **Wild pests:** pests far from the faction bases are tougher, up to 8 levels higher.
- **Starting gear:**
  - Faction 1 (Verdant Kin) starts with a tier-1 blade and tier-1 armour.
  - Faction 2 (Ashborn) starts with a tier-1 orb and a tier-1 orb hat.
  - Everyone also gets the starting bag.
- **Biome affinities:**
  - Biome 1 (Verdant) drops many low-tier melee weapons, good high-tier firearms, armour at all tiers and hats mostly at high tiers.
  - Biome 2 (Ashborn) drops almost only orbs, hats at all tiers, and armour at all tiers but less often.
- **Drop tiers** follow the enemy's level: tier ≈ 1 + (level−1)/5, give or take one.
- **Ammo by level:** high-level enemies mostly drop heavy ammo, low-level ones light and medium.

#### World
- There are no roads between the faction bases.
- Small roads run from each building's door to the base's central plaza. Building doors face the plaza.
- Bases have no walls. To bring them back, set `"BaseWalls": true` in the `Gameplay` section of `server.json`.

#### Civilians
- Civilians no longer get extra speed or regeneration.
- Civilian status is lost only by hurting someone of another faction: players or faction NPCs, but not pests or the Hollow. Holding a weapon no longer matters.
- You become a civilian again after 5 minutes without hurting another faction. The HUD counts this down.

### Other changes
- **Admin command:** `/equip <item>` puts an item straight into its equipment slot.
- **Sawyer** lends a Lumberjack Axe to players who have none, because not every starting kit includes one.
- **Testing flag:** `-hotw-autocreate` now also enters the world.
- **Art pipeline:** it imports player clothing masks (`<sheet>_mask.png`) and hat sheets (`hat_<type>_<tier>.png`); see README. Until real art exists, the game generates placeholders, which **HotW > Art > Export Placeholder Sprite Sheets** also exports.
- **Protocol:** the network protocol is now version 2, so build-0 clients cannot join a build-1 server, and the reverse.

### Saved games
- **Build-0 characters convert automatically:**
  - The weapon goes into the Weapon slot.
  - The old 4 slots go into the starting bag.
  - The character takes the account's username.
- **One-time world reset:** the world generator changed, so terrain edits and building damage are reset once and characters start again at their faction's spawn point. The server log shows a warning when this happens.

### Choices to review
- **Resource maximum:** I set it to 10 + stat, so a character with 0 in a stat can still cast or dash a few times.
- **Stun halving:** it resets after 15 seconds without a stun.
- **"Less damage per ricochet":** I kept the 10% loss per bounce. Restarting the distance bonus after each bounce makes every ricochet cost more than before in practice.
- **Containers:** a bag or belt can only come off when it is empty. A bag or belt you pick up equips itself into a free slot.
- **Gear and levels:** gear has no level requirement.
- **Civilians and pests:** hurting pests or the Hollow does not end civilian status. Only hurting another faction does.
- **Factions 3-5 (Frostbound, Mirefolk, Dunewalkers):** their starting gear is a placeholder (a gun or orb plus a tier-1 hat or armour) and their biomes drop an even mix.
- **Weapon tiers:** firearms exist only up to tier 3, and melee weapons and orbs up to tier 4. Higher-tier drops use the best weapon that exists until the item rundown arrives.
- **Item placeholders:** armour, hat and chain names and numbers are placeholders too.

### Tested
- **Server and bots:** both build with no errors. Six bots played for 40 seconds, all OK, with no prediction errors.
- **Unity build:** the shared, client and editor code compiles with Unity 5.4's own compiler, and the Windows build succeeds.
- **Xbox 360 build:** it also succeeds. Scripts, shaders and the Xbox's ahead-of-time compile all pass, and it produces `Builds/Xbox360/Xbox360.xex`. It has not been run on a console.
- **Automated play with screenshots** showed these working:
  - the build label;
  - armour tint changing by tier;
  - hats;
  - the new equipment and bag slots;
  - drops merging into one bag;
  - a base with no walls, a plaza and small roads.
