# Changelog

The build number goes up by one for every delivered set of changes. The game shows it at the top left of the screen, and the server prints it when it starts.

## Build 179

- **Pawn shop**. Frayed the runner and mats, scuffed the display timber and cracked the corner of the watch case.
- **Cinder Maw**. Added heat fractures, flaking iron and soot on the stack. The flames keep their original warm colour, size and count and now sample at 56 pixels per tile.
- **ATM**. Added a battered rain hood, worn keys and a dim green tube with a waiting cursor. Raised keypad and transaction volume while preserving the quieter rapid presses.

## Build 178

- **Pawn shop**. Redrew the signs, dollar and diamond marks, shelf contents and gun cabinet directly at their final texture sizes. Replaced the round dial on the utility pole with a vented fuse box.
- **Cinder Maw**. Weathered the ironwork and darkened the base. The chimney now emits drifting soot with irregular textured edges.
- **ATM**. Separated the short terminal wake-up from four changing keypad taps. Rapid presses play more quietly. The cash motor and rejection buzz follow server receipts.

## Build 177

- **West Wood**. Repainted pawn shop, utility and Cinder Maw props at 56 texels per tile. Tapered the poles, tilted the arms and weathered the meter boxes. The entrance light and its halo now follow the lantern on each house rotation.
- **Residents**. The shop assistant uses mirrored profiles for errands and carrying. Retired the F12 four-direction comparison.
- **ATM**. Added low-bit terminal pulses, detuned echoes and a lower rejection buzz over the mechanism.

## Build 176

- **Cash machine**. Moved the ATM clear of doorways, reserved access through the yard and brought visitors closer to the controls. Rebuilt the interface with a green screen and separate keys for exchange, deposit and withdrawal. Updated the machine sounds. All cash totals now include cents.
- **Pawn shop**. Limited the ironwork to the shop lot. Moved the dollar sign outside, added two faded floor coverings and closed the broken faces on the stone figure. Reworked silhouettes and moved fine details into textures.
- **Cinder Maw**. Broader, taller smoke made of small drifting soot clusters.
- Protocol 53 and generator 15 are unchanged.

## Build 175

- **West Wood ATM**. Change 100 cents for a dollar in either direction. Deposits survive death and are shared across your characters on this server. Residents visit the machine outside the pawn shop.
- **Pawn shop**. The assistant walks up to displays, handles different pieces of stock and breaks a sweat during close calls. Added a door chime, worn rug, wall plaque, yard clutter, effigy, railings and a night light. Increased default bids for tiered gear, jawbones and planks.
- **World and controls**. Burning barrels have nearby fire audio. Meter sparks follow the electrical buzz. Changed the Maw smoke and drop prompt. Disabled secondary attack input for melee weapons without a dash.
- **Inventory**. Swapped Bags and Instance Climate, simplified the permanent bag label and added cash totals at the broker, explicit sale quantities, a quest marker and a full inventory warning in loot windows.
- Restart client and server together for protocol 53. Existing saves carry over.

## Build 174

- **West Wood pawn shop**. The broker shows inventory in conversation. A small shop hand examines, sorts and presents parcels, occasionally fumbling a glass jar. Added a ticking clock, four-direction gestures and localised stock sounds. The shop has barred windows, a lower roof, a worn cash board, additional displays and a clearer route around the counter.
- **Bags and climate**. Open bags to see every row together. The panel switches to a capacity and cash summary. Instance Climate replaces the unused action.
- **Cinder Maw**. A dirt trail now leads from the block to a clearing. The Maw has a narrower stack, a flared hood, broken masonry and slag. Two street poles sit beside the roads with clearance around the crossarms.
- **Protocol 52**. Update client and server together. Existing realms use generator 15.

## Build 173

- The bag socket sits beside the window title. Pockets 5–8 stay on the HUD when equipped, with belt storage underneath the title.
- The Pawnbroker holds each sale for one or two game days. Up to four distinct listings rotate each day at five times the current bid, with a 9¢ minimum per piece. Currency exchange has moved out of the broker’s services. Cent uses the Coin handling sounds.
- West Wood’s pawn shop has a worn fascia, barred glass, paper notices, a lower counter and small displays. The Pawnbroker and Ash Tender have individual clothing, voices and portraits.
- The Cinder Maw sits in a woodland clearing. The Ash Tender fetches scrap before each throw. A fuel-dependent flare and roar accompany the burn. Fewer cables cross town, and only nearby pole boxes buzz.
- Build both sides together for protocol 51. The world generator stays at 15.

## Build 172

- West Wood has a local pawn shop. Sell a piece or stack for cents, exchange money and buy back goods at a markup. Quotes reflect time and local supply. Only player sales stock the shelves in this build.
- A keeper feeds the new neighbourhood furnace. The burn prompt identifies where pocket drops convert to XP. Broken power lines at the ends of the grid are lethal. Designers can adjust each item’s Fuel power and Pawn value.
- The extra bag extends the hotbar. Hoarder storage accepts directed drags and has its own sounds. The Sawyer and Hoarder have new dialogue. Four Stray Dogs now vary where they appear.
- Added volume and UI scale settings, increased ambience and Tab look-ahead, and revised the plank and fallback icons. Removed Field Notes. Paused Forestry while retaining saved progress. The verified admin wipe clears local cartridge progress too.
- Protocol 50 requires updating the Windows player and server together.

## Build 171

- Help and Escape share The Wicked’s red forest, aged frames and iron buttons. H opens controls and optional field notes. Removed the permanent hotkey reminder and shortened HUD hints.
- Forestry uses a pine icon and a six-colour progress bar. The first ordinary tree earns 1 XP. The tab unlocks at rank 1. Rank costs are 10, 15, 20, 30, 45, 60, 80 and 100 XP, then 100 per rank. Existing progress carries over. The designer shows the updated costs and reward.
- Missing artwork uses a 32×32 version of the original red question mark.
- Protocol remains 49. Restart both client and server for the shared progression change.

## Build 170

- Four illustrated panel buttons open Professions, Bags, Help and Menu. Press B to fit one extra bag and two belts. The first four pockets are permanent. Items awaiting art use the same red question mark in the game and designer.
- Fell a tree to discover Forestry in Professions (P). One tree earns one XP. The first ranks cost 1, 3, 5 and 7 trees. Forestry is saved on the character through death. Better tools require one Forestry rank per tier above the first.
- Washed Larvae lead moving Maggots and plant their jaws with a short step. PvE warnings against players keep their timing.
- Admins can open F3 and press End in the world, on death or at the roster to respawn as The Wicked on the selected realm. This preserves other characters and the bank.
- Protocol 49 carries Forestry progress and the admin respawn request. Update client and server together.

## Build 169

- Increased the damage needed to sever each section of Washed Larvae, keeping overall health at 174 to 198. Damage to a section still counts towards the same health bar.
- Four quiet scuttles follow the gait. Reworked detection, pincer, injury and death sounds and gave the Larvae its own spit launch and impact. Audition them in the designer.

## Build 168

- Washed Larvae now spawn at levels 4 to 5 with 174 to 198 HP. The armoured end takes sustained damage to cut. Each section lost weakens their resistance to knockback and slowness.
- Watch for a counterbite after a cut. The orange mark locks in place. The faster spit cycle also gives less time between volleys.
- Added ridged horn, worn claws, recessed eyes and a split face plate. The designer shows damage to sever each section and the new timings.

## Build 167

- Washed Larvae have warmer, darker folds and wider, splayed front claws. The shadow follows the belly from the head to the last attached section. Severing still removes health immediately and bleeding remains visual.

## Build 166

- Added Washed Larvae, a rare full-moon predator in West Wood. It hunts Maggots, scuttles in curves and attacks with Pincer Bite or three globs of toxic spit.
- Any of the five sections behind the head can be severed. Lost parts take their remaining HP with them. The wounded front bleeds and keeps fighting.
- Added the creature, bite, previews and rewards to the designer. Protocol 48 carries body positions, hit locations and the three-shot volley. Restart the server and client together.

## Build 165

- Fixed chat typing when HUD labels and chat history change. Press Enter or keypad Enter to write and send, or / to start a command. Escape cancels chat without cancelling building.
- The slash shortcut now handles the opening character even when Unity delivers it several frames later.

## Build 164

- Removed the wilderness music player and track from the client for now. Environmental sounds, roof leaks and cartridge audio are unchanged. Protocol 47 stays compatible.

## Build 163

- West Wood occasionally plays a vocal-free edit of Interlude in the wilderness. The instrumental fades as you approach the village. Indoors, settlements and the CRT stay free of wilderness music.
- The roof leak now alternates three quieter taps and splashes on damp boards.
- Protocol 47 adds the player biome. Update the Windows client and server together. No changes to world generation or saves.

## Build 162

- Reduced the level of the day, night and indoor ambience. Five new distant noises play at irregular intervals, with the most unsettling calls reserved for night.
- Replaced the Rat and Maggot detection calls with a torn screech and a two-stage growl. Both takes are available in the designer.
- Opening remains uses the sound of pulling tissue apart, without the water effects.

## Build 161

- Footsteps follow movement, terrain, water and indoor floors. Nearby residents, other players, dogs and rats have quieter movement.
- West Wood has distinct day, night and indoor ambience. Gusts, wire, insects and distant sounds intensify after sunset. The roof leak and crow takeoffs have spatial audio.
- Enemies call when they target you. Preview both takes in the designer. Opening remains now sounds like rummaging through flesh.
- Jaw Collection grants 30 XP and $5. Only the cash appears on the card. The three red-eyed residents display as Civilian. Peons retain their name.
- Use the updated server and client together. Protocol 46 and world generator 15 keep their existing layouts.

## Build 160

- The Hoarder shouts in three beats with red lettering, a unique performance and a six-pose portrait. Flies buzz by the can, following its position and distance.
- Remains, dropped bags, rewards and timber each have a distinct opening sound. Picking up another stack does not replay it. Audition the new clips in the designer.
- Jaw Collection pays a hidden 15 XP alongside $5 once per character.
- Chat folds to recent lines above the HUD. Enter opens history and input. Realm, faction and whisper text are distinct. Notices stay in history without doubling up in combat.
- Protocol 46 and world generator 15 are unchanged.

## Build 159

- Repacked the salvage art at 32 texels per tile. Dimmed the cartons, skewed stacks and scattered spilled belongings around the Hoarder's house and yard.
- The Hoarder has a drooping hood, a shoulder bag and new dialogue. A scrunched tuna can attracts flies and a green haze in the corner. Press F near it to provoke a response.
- Speaking portraits sample a square from the actual sheet dimensions. The top edge no longer borrows pixels from another speaker.
- Your bags follows the live inventory and accepts unequipped gear directly. The banker refreshes the server's choices when inventory changes.
- Dollars are Currency. Their ID, stack limit and rustling sound are unchanged. Restart client and server for protocol 46.

## Build 158

- The Hoarder moved into a West Wood home. Look for cartons, a desk fan and a discarded TV out front. His bank, portrait and voice are also available in the designer.
- Rent four permanent slots for $2, then $4, $8 and so on. Pay in parts when the cost exceeds your pack capacity. Storage is personal and shared across all characters, factions and realms on the same server. Death leaves stored items intact.
- Removed the rectangular backing behind the Jaw Collector's bones. The wall shows through the gaps.
- Restart both sides for protocol 45. Existing worlds keep their terrain and house locations.

## Build 157

- Plank walls have flat collision along connected boards. Restart client and server together for protocol 44.
- UI clicks stay captured until release. Entity hover follows the rendered sprite. NPC rings fit the model and repeated ability warnings share a single position.
- X resets the camera instantly. Gun aim snaps into position and Tab toggles a view with more space ahead.
- Raised dialogue volume, revised the Jaw Collector's second line, brightened her shelf and removed quest references from the jawbone description.
- Existing stackable items now hold 200 per pocket except Light Ammo at 300. Old cash stacks split as space permits. Equipment and cartridges remain single items.

## Build 156

- Overhead HP changes immediately. The lost segment dissolves in place as gold pixels over 0.3 seconds.
- Pointed gold streaks shoot out from the player on level-up. They replace the circular ripple. The original knockback and central light are unchanged.

## Build 155

- Overhead health bars show the remaining HP immediately on impact.
- The level-up burst uses higher-resolution light and rays. The knockback radius, timing and strength stay the same.

## Build 154

- Restyled overhead names, health and cooldown bars, interaction prompts, casting and hit numbers. Kept the quest markers. Removed the Esc resolution toggle and retained the scale controls.
- Plank posts and connected boards now have matching movement and combat hitboxes. The placement preview shows their footprint.
- Gaining a level sends out a brief burst of light and sparks, pushing nearby hostile creatures away. Added a dedicated sound.
- The skull opens its jaws over the last view of the world before the death summary. Press Esc to skip the transition.
- Added player sound previews, level-up radius and plank placement notes in the designer. Protocol 43 and existing saved data are unchanged.

## Build 153

- Let the Sawyer's hood hang over the collar throughout his six talking poses. The NPC designer now previews the same portraits used in conversations.
- Replaced the hollow console knocks with quiet electronic controls, soft sliding cartridges and a brief CRT hum. Both cartridge previews play the new 11,025 Hz sounds.
- Corrected the Lumber Axe help text to refer to the X on the tree.

## Build 152

- Slowed the Jaw Collector's italic reveal to 1.95 seconds. A low metallic echo fills the 2.85-second pause in her voice and portrait motion.
- Reshaped the Sawyer's shoulders, collar folds and apron. He stands against the same mill boards both indoors and outside.
- Added sounds for opening, navigating, inserting, swapping, powering up, stopping, ejecting, a jammed action and closing the console. These and the Collector's cue are available in designer previews.

## Build 151

- Added Paper to the item designer and assigned it to Dollars. Lifting and placing folded bills have separate rustles.
- The Jaw Collector stops moving and speaking while the italic sleeve description fades in as one line, accompanied by a low breath.
- Reframed the Sawyer against his mill to show the robe and apron. He asks players to bring the wood here.
- Added a textured console deck, cartridge art and tooltips, matching controls below the CRT, and controller bumper selection. Console offers carry a revision in protocol 43.
- Replaced the chopping ring with an animated cut X and a short double-hit popup. The scoring area is unchanged.

## Build 150

- West Wood conversations replace the centre portrait with the speaker. Added five role portraits, local backdrops, individual whispered syllables, gradual dialogue and item previews. Give new residents role names until the owner names them.
- The Jaw Collector wants five intact dog jawbones and pays $5 once. Mounted her shelf against the wall. The Sawyer has a new work apron, patched hood and smaller selection ring.
- Reworked mist to keep red grass visible and to soften contact shadows. Local light clears the haze. Tree strikes always cut right to left, with alternating attacks elsewhere.
- Added an admin-only reset. Open F3 and press Ctrl + Delete twice within seven seconds to erase your own characters on all realms, pending rewards and victories. Login and admin access remain.
- Updated the designer and advanced the network protocol to 42. Restart the server and client together.

## Build 149

- Added Miss Pearl, Jaw Collection, a shelf of tiny jaws, Dollars and Ellis the Sawyer. Ellis alternates between the shop and its yard. He sells the Lumber Axe for $3.
- Gave the sawmill stacks solid footprints and cleared the interfering chair and window haze. Night brings two drifting layers of cool ground mist. Warm window lights still show through.
- Turned both chopping edges into the strike. A smaller amber mark indicates double damage. Trees give 3–5 Wood. Manual drops play a material sound and a ground impact on confirmation.
- Added primary DPS to weapon cards and a colour comparison page to the designer. Existing items retain Standard quality.
- Protocol 41. Restart the server and Windows client together. Generator 15 stays unchanged.

## Build 148

- The Carrion Crow has a more deeply hooded eye, exposed throat and hooked, split bill. Painted plumage follows the joints of its existing attack cycle. Reduced grain on the feathers, face and throat across all 24 poses. Updated the designer preview and attack icon.
- Walls and player-built doors use dark vertical wood siding, stained sills and soft contact shadows. Painted door fittings retain the faction stripe. Simplified the workshop, loose wood and stacked lumber. Fine joinery, seams and wear now live in the atlas. Darkened the Plank item artwork.
- Visual changes only. Protocol 40 and generator 15 remain unchanged.

## Build 147

- Carrion Crow replaces the Ditch Heron using the same IDs and voice. Short airborne protection, one fast follow-up on contact and a buried beak on a miss. Ambient crows stay separate.
- The Lumber Axe bites into trunks. A moving weak spot doubles chopping damage. Trees tip over and leave a timber pile with its own loot seal.
- A boarded West Wood house contains the sawmill. Cut two Wood per Plank and build connected scrap walls in the wilderness.
- Updated the designer and its preview art. Protocol 40, generator 15. Restart both sides.

## Build 146

- Added the Ditch Heron to the Wicked wilderness by day and night. It steps across the target, commits to a narrow stab and gets its bill stuck after a miss.
- Added native-resolution creature motion, a strike icon, a single stabbing streak and four 11,025 Hz cues. The designer includes both retail definitions and previews. The heron shares the Rat gear table.
- Rebuild both sides together. Protocol 39 and world generator 15 are unchanged. Add Ditch Heron to any explicit creature list to enable natural spawns there.

## Build 145

- Softened the Stray Dog's hurt bark. Its two bite sounds now lead with breath and snapping teeth. The NPC preview uses the same recordings.

## Build 144

- Increased hit knockback and slow for players and enemies. A timely follow-up hits with 25% more push. Hardiness reduces damage and knockback. Quickness resists slows.
- Added blue right-click controls with 16px icons for Dash, Cast and Aim on weapon tooltips.
- Reworked the Wicked death cry and swing effects. Added bag, door, reload and seven material sound pairs for inventory handling and loot. Choose and preview materials in the item designer.

## Build 143

- Deepened the Wicked's hit grunt and death groan. Both use human voice recordings at 11,025 Hz. The hit keeps its short impact and the death voice falls away into a breath.

## Build 142

- Added 11,025 Hz combat sounds for the four melee styles, all six enemy specials and weapon attacks. Alternate takes rotate without immediate repeats. The Wicked has a short human hurt sound. Rats, stray dogs and maggots have their own hit and death sounds.
- The designer can play weapon and enemy attacks, including both phases of each special. These previews leave the character and item data unchanged.

## Build 141

- Increased knockback and the brief slowdown on damage for players and mobile NPCs. Hardiness reduces both effects by 1% per point, up to 80%. The equipment and NPC previews show the movement penalty.

## Build 140

- Aligned button and transfer toggle highlights with the mouse in the reduced-resolution menus, including Enter World on the character screen. The native click targets and keyboard controls are unchanged.

## Build 139

- Set the red corners of the Wicked bag and loot windows into worn iron with an uneven enamel finish and a softer glint.

## Build 138

- Painted the three loot emblems over their existing renders. The skull, sack and chest keep their shapes and colours, with more defined shadows and hand-placed highlights.

## Build 137

- Replaced the desaturated loot emblems with new full-colour renders of a broken cranium, a tied cloth sack and an iron-bound oak chest. All three use side lighting and a narrower bronze rim.

## Build 136

- Desaturated the three loot emblems and their metal rims. Softened the skull highlights, dimmed the red glint in the sack and narrowed the cold light under the chest lid. The empty slots and item art are unchanged.

## Build 135

- Repainted the empty gear and storage slots in subdued tones. Open pockets show folded cloth and unavailable pockets show a worn lock in dark red.
- Reworked the remains, loot bag and reward emblems at 64 pixels with a tarnished bronze rim. Inventory item paintings remain unchanged.

## Build 134

- Matched empty Wicked revivals to the current creation kit. Existing equipped items are untouched.
- Kept the dragged item centered on the pointer across both HUD resolutions. Added illustrated item cards, engraved empty slots, folded lining for open pockets and dim red locks for unavailable ones.
- Rebuilt loot around clickable icon rows with counts, source seals, paging, Take all and a single close control. Server revisions protect against stale selections in shared loot.
- Published the Frayed Canvas Bag and Worn Pouch Belt under the existing container IDs. Rats and Maggots independently roll 2% for a bag and 0.75% for a belt. The designer displays capacity and socket type.
- Indoor daylight fades into a central overhead light at dusk. The CRT remains independently lit.
- Protocol 39 requires a matching client and server. Generator 15 and saved inventory layout are unchanged.

## Build 133

- Repainted Jumpy Coupe and Cube Fall as 32×32 inventory icons with worn plastic housings, brass contacts and individual illustrated labels. Both now regenerate with the rest of the item artwork and appear in the designer.

## Build 132

- Completed the retail icon set with 44 chain variants, T3–T5 robes, both tiers of Vanish, Fear and Blind, and three designer-only creature attack icons. The original 13 PNGs are unchanged. Cartridges now share the other items’ point-filtered, uncompressed import settings.
- Added [illustrated art direction and creation notes](Designs/ItemIcons.md). The designer's check reports published retail coverage and lists any missing IDs. Drafts can still use initials.

## Build 131

- Gave the Threadbare Charcoal Robe a stretched collar and a nicked cuff so the T1 fabric looks more worn beside the T2 gown.

## Build 130

- Painted 32×32 icons for the Pitted Boot Knife, Worn Dirk and Crude Metal Baseball Bat.
- Kept the original T0–T2 robe cuts. Reduced the safety pin and fraying, softened the waist on the threadbare robe and replaced the patched gown’s rope with a fold. Stats and drops are unchanged.

## Build 129

- Painted 32×32 icons for the Razor-edged Box Cutter, Lumber Axe, Notched Jackknife, Tattered Black Robe and Threadbare Charcoal Robe.
- Changed the Patched Crimson Gown to the Patched Black Gown and repainted its icon. All six retail robes now use black or near-black cloth. The items retain their IDs, stats and loot chances.
- Set tiers in pale gold bold serif with a black outline for contrast over light artwork. Added the tier to the designer's item preview.

## Build 128

- First three 32×32 retail icon studies for the Kitchen Knife, Patched Crimson Gown and Glass-Gem Ball Chain of Invocation.
- The designer shows the same artwork in its list and preview. Items without icons keep their initials.

## Build 127

- Health and weapon resources now use stepped six-colour shading with small dithered transitions. XP and training keep their previous finish.
- Sharpened lettering at reduced UI resolution and adjusted the smallest type sizes.
- The brighter portrait frame sits in front of the bottom rail again. The idle glance keeps the sleeve below the crop. The skull now sits inside the hood and shares its light and shadow.

## Build 126

- The Wicked portrait follows the character's glance over his raised sleeve. Added more frames to the glance, breathing and hit reaction.
- Death immediately shows the full skull with its jaw open. The same pose remains on the death screen.
- Softened the bottom rail and continued its edge through the portrait frame.

## Build 125

- The Wicked portrait breathes quietly between occasional glances. Wounded and critical poses lower the head and shift the forest from red through amber to cold slate. One eye flickers, then fails. The frame now uses worn iron and a thin brass edge.
- Hover over weapon training to see current and required progress in the bar. Stat tooltips separate the total, base and gear values from the effect. Removed the white dot explanation from the minimap and toned down the shine on bold lettering.
- The interface and fonts now render at 87.5% resolution by default. Switch back to native resolution beside the scale controls in the Esc menu. This leaves the world and CRT resolutions unchanged.

## Build 124

- The Wicked portrait snaps back when hit. The forest loses colour as health drops, one eye falters and death reveals a skull under the hood.
- Added thornwork to the portrait and a matching forest window around the expanded inventory. The previous neutral frame remains available.
- Centred the training bar below the weapon, moved the explanation into its tooltip and added shadows and warm highlights to the panel lettering.

## Build 123

- Removed the large section headings and reduced the character name to match the other text.
- Restored the weapon training bar under the equipped weapon. Hover for exact progress.
- Added red mist, layered pines, overhanging branches and a perched crow to The Wicked's panel. Rebuilt the animated portrait from the player model's hood proportions and dark cloth palette.

## Build 122

- Replaced the placeholder status panel with The Wicked's iron frame and animated 64 × 64 portrait. The portrait changes at 80% and 50% HP and bows on death.
- Added a rotating minimap and grouped stats, health, weapon resource, XP, equipment, inventory and containers. Hover over the weapon bar to see training. Open the extra rows with B or the new All bags button. Removed the faction standings from the panel.
- Added PT Serif for reading and Creepster for headings. Kept the same viewport height, controls and item artwork.

## Build 121

- Renamed the six retail robes without changing their stats, IDs or drop rates.
- Removed the floating names above houses, including the one with the console. Damaged houses still show their health and fire warnings. The prompt beside the CRT stays available.

## Build 120

- Replaced the three placeholder Shift effects with Vanish, Fear and Blind I–II. Existing T1 and T2 drops keep their odds. Saved T3–5 prototypes load as T2. See [West Wood balance](Designs/Balance.md) for ranges and cooldowns.
- Added detection and line-of-sight checks, erratic NPC flight and blind attacks, a timed ground volley and pixel effects. The designer limits active effects to T1 and T2 and keeps the remaining tiers available for placeholders.
- Protocol 38 requires matching client and server builds. Generator 15 is unchanged.

## Build 119

- Revised the robe names and Hardiness curve. Staggered the larger bonuses across the nine stat chains. Each chain describes one stone. Item art stays on the existing placeholders.
- Added generic Healing Burst, Area Blast and Speed Boost gear I–V using existing ability IDs. T3 and T5 unlock extra effects. The designer previews the same tier details as the client.
- Rats and Maggots can drop T1 and T2 abilities. See [gear and drop rates](Designs/Balance.md). Weapon reach and intervals are unchanged.
- Protocol 37 and generator 15 are unchanged.

## Build 118

- Rebalanced the retail melee line, Lumber Axe, Rat Swipe and Maggot Bite. The Stray Dog remains the starter encounter.
- Revised T0–4 robe names and added Lined Black Robes at T5. Every step adds one Hardiness.
- Added 45 stat chains, with one style per tier and a stone colour per stat. The three weapon proficiency lines gain one utility point from T2.
- Added West Wood loot tables for Stray Dogs, Rats and Maggots. Only the two wilderness enemies roll cartridges. The designer now shows equipment odds by type and tier.
- See [West Wood gear and loot](Designs/Balance.md) for the numbers. Protocol 37 and generator 15 are unchanged.

## Build 117

- Rendered the Rat 10% larger with its low profile intact. Added darker sockets, a cold catchlight, clumped fur and stained gums. Updated the shadow and designer preview. Hitboxes and combat stay the same.

## Build 116

- Re-rendered all 18 Rat poses with a low, narrow head, smaller ears, a higher rump and a long, tapering tail. The standing silhouette is 26 pixels high, down from 48 at the same pixel density. The contact shadow and designer preview follow the new proportions. Combat and collision are unchanged.

## Build 115

- Hold primary to alternate a right-to-left swing with a backhand. Releasing resets the sequence. Wicked has new standing and moving return poses for blades and axes, plus a full dash cut.
- Level 2–3 Rats with 21–30 HP join the default wilderness population outside West Wood. They skitter around targets and use a single ordinary swipe. Servers with a custom Gameplay.Creatures list can add "Rat" to enable them.
- Added Rat and Rat Swipe to retail content in the designer and Skitter to combat movement.
- Restart both client and server for protocol 37. Existing worlds are kept.

## Build 114

- All six enemy special warnings use deeper crimson with a narrow bright highlight and stronger dark outline. The orange melee warnings, damage, reach and timing are unchanged.

## Build 113

- Enemy melee warnings are orange. Special attacks have a brighter red boundary and moving highlight.
- Each special has its own edge detail, also identified in the NPC preview. The safe centre of Pulse stays clear. Timing, damage and range are unchanged.
- Protocol 36 and existing worlds carry over.

## Build 112

- Ordinary enemy melee warnings now use blood red with a dark outer edge. Lunges, shoves and ranged specials keep their warmer red-orange markings. The attack areas, timing and damage are unchanged.
- The NPC preview and help identify the new melee colour. Protocol 36 and existing worlds carry over.

## Build 111

- NPCs warn before ordinary melee hits. Watch for a notched steel edge around the attack and a glint closing inward. Special attacks retain their red-orange markings.
- Mobile melee enemies can step into an attack. Only the strike hurts. Sidestep after the aim locks and use the recovery to fight back. Throws, volleys, charges and Toxic Spit can anticipate steady movement. The Stray Dog keeps its simpler pursuit.
- Choose from seven movement patterns on the NPC Overview tab. The Maggot curls towards its prey and pauses between movements.
- Restart both sides for protocol 36. Existing worlds are kept.

## Build 110

- The Maggot’s Toxic Spit now deals 36–40 base damage. Maggot Bite stays at 21–23. Wilderness bonuses and defences still apply.
- Under NPCs → Combat → Special damage, give each attack a fixed value or its own range. Clear a field to restore its weapon-based damage. Automatic shows separate settings for each available special.
- Protocol 35 and existing worlds are unchanged. Restart the server for the new damage and reopen the designer for the controls.

## Build 109

- Under Items → New item, start with blank armour, a chain or an ability while keeping the retail filter on. Armour and chains support stat bonuses. Chains can also have a passive.
- Name an ability and save its draft to use it in loot tables or individual drops. It starts at Tier 1 and can be equipped. Until it gains an effect, pressing Shift or Y gives a short message and uses no cooldown.
- The Maggot has deeper bruised folds, a dark throat and short inward-curving hooks. Its size, pixel density, stats and attacks are unchanged.

## Build 108

- Re-rendered all 24 Maggot poses at their intended size. The Maggot now uses the same 64 pixels per tile as the Stray Dog at 100% scale.
- Matched the shadow and Toxic Spit to the new frames and updated the designer preview and scale help. Combat and collision are unchanged.

## Build 107

- Toxic Spit winds up in 0.35 seconds and lands 0.65 seconds later. The cooldown, damage, slow and 0.60-tile radius are unchanged.
- The mouth and airborne glob share a darker green core and halo. A broken slick with small droplets replaces the radial stain.
- The designer lists cast and flight times. Restart both sides for protocol 35.

## Build 106

- Lowered the Maggot’s back and darkened the segmented skin with rusty shadows and narrow highlights.
- Toxic Spit follows a low arc with the orb’s animated wake and lighting, a thin thread of ooze and falling droplets. Its warning and damage radius are now 0.60 tiles, down from 0.88. Impact leaves a brief splash with no lingering damage. Other volleys are unchanged.
- The designer shows the updated radius and sprite. Use matching builds on protocol 34.

## Build 105

- Maggots lob one glob at a fixed landing circle. The warning lasts 1.5 seconds including the arc. Crossing under it is safe. Damage and slowing apply at impact within 0.88 tiles of the centre.
- Reduced the Maggot’s size and mouth, arched its segmented back and deepened its underside shading. Added a broad contact shadow and muted, low-resolution olive ooze.
- Updated the designer’s artwork, Toxic Spit preview and combat help. Restart the Windows client and server together for protocol 33.

## Build 104

- Added the Maggot to the wilds outside West Wood. Its hooked mouth opens for a bite or fills with toxic spit. A short warning marks the committed shot before launch. The glob stops on collision and slows its victim.
- The designer includes Maggot and Maggot Bite as retail content. Toxic Spit is selectable on other mobile enemies and shows the resulting damage in the preview.
- Protocol 32 requires both client and server to update. Existing explicit creature lists still take precedence over the defaults.

## Build 103

- Ordinary melee swipes extend to 80% of attack range. The trail tapers from the hand to a fine outer edge. Damage, timing, hit detection and the separate scratch, rake and bite effects are unchanged.
- Weapon and NPC previews in the designer show the visible swipe distance alongside the full attack range.

## Build 102

- Added live DPS to the designer for weapons and NPCs. Orb previews calculate bolt and charged cast DPS separately. Combat balance and protocol 31 are unchanged.

## Build 101

- Removed six temporary Tier 0 items (80–85). New characters receive a normal bag and only their assigned starter gear. The Wicked keep weapon #1000.
- Added Delete for custom items, with confirmation, reference checks, undo in Drafts and permanent ID retirement on Apply. Protocol 31 and generator 15 are unchanged.

## Build 100

- Added Tier 0 starter gear for all five factions. The Wicked receive the existing Worn Dirk (#1000). Normal Tier 1 gear and empty-revival kits remain available.
- Melee dashes and charged orb casts unlock at Tier 1. The Tier 1 Lumber Axe never dashes. Starter orbs fire basic bolts.
- Added faction assignments, slot checks, previews and loot exclusions to the designer. Dropped starter items are reserved for the owner. Protocol 31, generator 15.

## Build 99

- When NPC level varies, each ranged spawn stat has a 75% chance to use its level’s portion of the range and a 25% chance to use the entire range. Fixed levels, fixed values and loot rules keep their existing behaviour.
- The designer shows preferred HP and XP by level. Tested save and apply in a disposable library, checked 300,000 simulated rolls, and built Windows, server and bot. Protocol 30 and generator 15 are unchanged.

## Build 98

- NPCs accept a single value or an A–B range for XP, level, max HP, speed, sight, leash, charged-cast chance, collision radius and sprite scale. The server rolls independently at spawn. Explicit level and HP ranges take precedence over wild distance scaling for those fields.
- Protocol 30 sends rolled NPC sizes. Use matching client and server builds. Generator 15 and existing fixed designs carry over.
- Built Windows, server and bot. Verified draft editing and applying in a separate copy, invalid input rejection, 50,000 rolls, equal XP for two taggers, spawn packet round trips and fixed-value behaviour.

## Build 97

- Removed the eight previous loot tables, including automatic cartridge rolls, boss rewards and cache contents. The workshop starts empty. The Cube Fall finale, conquest grants and dropped player inventories keep their separate rules.
- Create shared loot tables and add individual drops to an NPC under Rewards. Every row rolls separately with its own percentage and quantity range. One optional table can supply caches.
- Built Windows and server, applied disposable designer records and tested 100,000 rolls, corpse contents and invalid references. Protocol 29 and generator 15 remain unchanged.

## Build 96

- The NPCs tab adds three West Wood civilians, both Peons, four service NPCs and the escaped Cube to the existing library. The five residents and Cube are retail by default.
- Copies retain their West Wood variant or service role. Street routines still require a resident spawn point. The Cube exposes its finale health and retail label.
- Built the Windows client and server. Tested edits, duplication and spawning against an isolated workshop. Protocol 29 and generator 15 are unchanged.

## Build 95

- The designer opens with **Only show retail content** checked. Untick it to browse older prototypes. Change **Retail content** on Overview and save to curate either library.
- The filter keeps existing assignments intact. Draft review and Apply include all saved drafts. Retail labels stay in the workshop and have no effect on gameplay.

## Build 94

- Open Designer.bat opens a local browser editor. Copy a game template or edit a definition, preview changes and save drafts. Apply to game writes shared client and server definitions. Build Designs.bat checks the catalogue and builds both sides.
- Enemy designs can select a weapon, special attack, attitude, sprite template, habitat and extra item drop. Custom pests still need explicit enablement in Gameplay.Creatures. Weapon animation and random loot eligibility can be set separately.
- No test content was published. Protocol 29 and generator 15 are unchanged. Rebuild and restart both client and server after applying designs.

**Checked**
- Ran the combat checks, built the Windows game, server and bot, and tested the browser editor with a disposable library. Loaded a custom gun, enemy, armour item and an original definition override under Unity Mono. Verified /spawn and /testitem in an isolated client and server.

## Build 93

- Death leaves one of 12 pixel-art splatters with separated streaks, beads and patches of open ground. Each client cycles through every pattern before reusing one. Rotation and proportions vary per kill.
- Falling debris leaves four smaller types of mark. The colour, immediate appearance, fade times and loot rules are unchanged.
- Restart the Windows client. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built the Windows client in Unity 5.4.1f1, compiled the server and bot, and ran the combat regression checks. Verified all 16 ground marks are distinct and the airborne particles match Build 92. Recorded a full cycle of 12 deaths on an isolated test server.

## Build 92

- Charged orbs have four 64 x 64 frames with moving arcs and embers. Both sizes trail curved, tapering strands of energy. Damage, collision and travel speed are unchanged.
- The desaturated blood is a separate preview. The game retains the Build 91 palette.
- Restart the Windows client. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows in Unity 5.4.1f1, compiled the server and bot, and ran the combat regression checks. Recorded charged and quick casts on a private server. Verified that regenerating the art preserves particles.png byte for byte.

## Build 91

- Hollow Husks rake from above the raised paw down to the ground in front of them. Reach, width, contact timing and damage are unchanged.
- World particles use pixel art at sizes matched to their footprint, with point filtering. Attack indicators retain their finer detail.
- Blood pools and splashes appear fully formed. Their darkening and fade times are unchanged.
- Restart the Windows client. Build 89 and 90 servers are compatible. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows in Unity 5.4.1f1, compiled the server and bot, and ran the combat regression checks.

## Build 90

- The three rake cuts now run forward along the attacker's strike, with the same reach, width and contact time.
- Hits spray away from the attacker. Death throws short-lived pieces of tissue and leaves a darkening pool for up to 36 seconds on land or two seconds in water. Loot keeps its distinct corpse model. Wisps dissipate and the lost cube sheds shards.
- New textures cover gunfire, ricochets, magic, abilities, dashes, smoke, debris, fire and wading ripples. The local player can watch the burst for 0.85 seconds or press Escape to continue immediately.
- Restart the Windows client. Build 89 servers are compatible. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows in Unity 5.4.1f1 and compiled the editor, client, server and bot. Ran the combat regression checks and recorded staged encounters on an isolated local server.

## Build 89

- Werewolves and ghouls scratch through a 96-degree fan. Hollow Husks rake downward into a narrow strip in front of them. Stray dogs, rats and bats bite in a small circle at the muzzle as the jaws close. Regional creatures inherit their weapon's style.
- Creature attacks keep their existing damage, cooldowns and reach. The stray stays neutral and keeps its separate pounce. Player swipes, pistol whips and the Cinder atlas are unchanged.
- Restart both the Windows client and server. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows in Unity 5.4.1f1 and compiled the server, bot, editor and client. Tested heading changes, area edges, timing, sidesteps and one hit per target. Recorded each attack from both sides in an isolated local session.

## Build 88

- Raised the supporting arm and shortened the magazine pull in west-facing pistol, Uzi and rifle reloads. Updated both standing and walking.
- The lunge lane now ends in a point, with a matching moving highlight. Melee trails sit closer to the weapon. Hit distance, timing and damage are unchanged.
- Restart the Windows client. A Build 87 server remains compatible. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows with Unity 5.4.1f1. Compared all 360 reload frames with Build 87. Only the 90 west-facing frames changed.

## Build 87

- Walking caps firearm focus at 78%. The cap applies on the first moving step. Hold aim and stop to steady the weapon the rest of the way. Standing aim times and Precision bonuses are unchanged.
- Enemy attack areas now have translucent centres, scorched edges and moving highlights that reach the boundary at impact. The pulse keeps its safe centre. Added textured blade trails, bullet tracers and impact rings.
- Restart the Windows client and server together for matching shot spread. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows with Unity 5.4.1f1 and compiled the editor, client, shared code, server and bot. Tested three ammo classes at two Precision values, including shots on the first walking step and recovery after stopping. Recorded five staged enemy attacks from four camera angles.

## Build 86

- Fixed an issue where a crouching enemy could briefly squash the Wicked and other characters drawn after it. Each character now starts at its own height. The attacker's wind-up still shows.
- Restart the Windows client. Protocol 29 and generator 15 are unchanged.

**Checked**
- Built Windows in Unity 5.4.1f1 and compiled the server, bot, editor and client. Ran an isolated test with the player drawn after the attacker and measured normal player height throughout the crouch. Confirmed that pistol, Uzi and rifle reloads each use all four walking phases.

## Build 85

- Swipes follow the attacker through the full swing. A hit pushes a mobile character back a little and briefly slows walking. A heavy shove can also stun.
- Strays crouch before pouncing. Step out of the lane to dodge. Armed neighbours can throw a single charge or a spread. Move away from the landing marks. A slowing pulse leaves room to dodge inside its inner ring. The marks stay put once an enemy commits.
- Reload with R, a left-stick click or matching ammunition on the equipped gun. You can walk at 40% speed, plus one percentage point per Precision up to full speed. Haste cuts 1% off reload time per point. Changing weapons or being stunned cancels a reload without taking any rounds.
- All eight player firearms have individual magazine sizes and reload times. Existing guns return excess ammunition to your bags on login. Check at your feet if your bags were full. Enemy gun users pause to reload too.
- Aiming takes longer. The Wicked have separate pistol, Uzi and rifle reload poses in all four directions while standing or walking. Changes to blade trails, aim lines, projectiles, impacts and ability effects use dark edges and muted highlights for contrast.
- A quarter of parking spaces on average now show a wrecked Ram or Monte Carlo. Locations and collision stay the same.
- Restart the Windows client and server together for protocol 29. Generator 15 and existing worlds carry over. The older WebGL export is unchanged.

**Checked**
- Compiled the shared, client, editor, server and bot code. Built Windows in Unity 5.4.1f1 and checked combat in West Wood using an isolated local server.
- Tested both sides of hit reactions, collisions, dodges, wind-up interruptions, the safe centre, all firearm definitions, reload movement, timing and ammo conservation, older magazines and network packets. Found both wreck types on seed 18.

## Build 84

- Lethality adds 1 damage per point to weapon hits. Haste shortens left-click melee and orb bolt cooldowns and orb cast time by 1% per point. Reloading stays instant until timed reloads are designed.
- After five seconds without attacking, dealing damage or taking damage, you recover 1 HP per second plus 0.1 per point of Revitalization. Maximum HP no longer affects recovery.
- Lifeblood gives 1 maximum HP per point. Quickness gives 1% movement speed per point and Hardiness reduces damage by 1% per point. Their existing 75% and 80% caps remain.
- Deadeye is now Precision. Existing firearm training and gear carry over. Hover over any of the nine stats to see your base and gear points. Weapon tooltips include your damage and timing bonuses.
- Restart the server and Windows client together for protocol 28. Saved worlds still use generator 15. The previous WebGL export remains on Build 82.

**Checked**
- Built Windows in Unity 5.4.1f1 and compiled the shared, client, editor, server and bot code. Checked the HUD and a Precision chain in West Wood on an isolated server.
- Tested level and proficiency bonuses, the stats packet, speed and mitigation caps, recovery timing, melee swings, firearm damage, orb bolts and cast timing.

## Build 83

- Ability gear replaces hats. Press either Shift key or controller Y. The cooldown follows the last cast when swapping gear. The admin Cube Fall shortcut moves to Ctrl + F2.
- New characters start with a T1 ability. The Wicked, Mirefolk and Dunewalkers get Healing Burst, the Ashborn get Blast and the Frostbound get Haste. T4 adds a cleanse, stun or heal respectively. These items are placeholders.
- Chains give larger stat bonuses. From T3 they also reduce incoming damage at low health, increase weapon damage against wounded targets or restore health on weapon kills.
- Abilities and chains advance once per two regular loot tiers. Existing hats convert to ability items, including hats in bags. Chains above T5 keep their variant at T5.
- Protocol 27 requires the updated server and client. Generator 15 and saved worlds are unchanged. The previous WebGL export remains on Build 82.

**Checked**
- Compiled shared, client, editor and server code and built Windows in Unity 5.4.1f1. Equipped both new slot types in West Wood on a local test server. An old hat ID was unavailable.
- Tested all five starters, 130 old gear IDs, 80,000 loot rolls, healing range, advanced casts, passive triggers, cooldown swaps and the player state packet.

## Build 82

- Fixed a browser crash when walking around West Wood. The HotW WebGL build now reserves 768 MiB at launch. The previous local test hit its 512 MiB limit during exploration.
- The browser releases distant terrain and shadow meshes and rebuilds them from saved tiles on return. The viewing distance, graphics and other platforms are unchanged.
- Protocol 26 and world generator 15 are unchanged. Existing accounts and worlds carry over.

**Checked**
- Compiled the client, shared code, editor and server, and built WebGL with Unity 5.4.1f1.
- Reproduced the 512 MiB failure in Chrome. The updated player finished the same walk, entered a house and returned to the neighbourhood on a local test server. Ten more jumps between distant locations brought the heap to 516 MiB.
- A renderer test with simulated meshes crossed 2,560 chunk boundaries, checked terrain edits and revisits, and kept at most 49 chunks in view.

## Build 81

- Removed the outdoor loot hint from Cube Fall’s final Game Over screen. Practice runs still show their label. Rewards and the ordinary Game Over screen are unchanged.
- Restart the updated client. Protocol 26 and world generator 15 are unchanged.

## Build 80

- The final Cube Fall facility hunter catches the cube at a distance under 11 units, down from 13. Close dodges have a little more room. Lunge speed, timing, chase frequency and the first four floors are unchanged.
- Restart the updated client and server. Protocol 26 keeps capture checks in sync. World generator 15 is unchanged.

## Build 79

- All three Cube Fall hunter forms draw back before they lunge and lean into the direction they committed to. The fifth-floor hunter folds its arms in, closes its teeth into a bright seam and snaps its mouth open on the strike.
- The chase still uses 11 moving ticks and three rest ticks at 30 Hz. The same straight run and dodge produced identical movement, capture and escape timing in builds 78 and 79.
- Restart the updated client. Protocol 25 and generator 15 are unchanged.

## Build 78

- Cube Fall's facility has 8, 20, 37, 64 and 100 rooms with clues on floors one through five. The new clues use details in the room, including paired fixtures, door glass, floor wear, lights, damaged fittings and moving water.
- Original clue placements, maze layouts, collision and pursuit are unchanged. Restart the updated client. Protocol 25 and generator 15 are unchanged.

## Build 77

- Darkened the fifth-floor bloodstain and dimmed its wet highlights so it blends into the tiles. Its shape, location and frequency are unchanged.
- Restart the updated client. Protocol 25 and generator 15 are unchanged.

## Build 76

- Replaced the bloody footprints on Cube Fall’s fifth facility floor with a dark bloodstain beside the same doorways. The clue still appears in 20 of 169 rooms.
- Restart the updated client. Protocol 25, maze layouts and world generator 15 are unchanged.

## Build 75

- Increased the number of clocks on Cube Fall's second facility floor from four to five. Both reverse leaks remain.
- The figure behind the blinds appears in three separate rooms. Its window indicates the left or right doorway that takes you closer to the exit. It still disappears as you approach or when the hunter is active.
- Restart the updated client. Protocol 25, maze layouts and world generator 15 are unchanged.

## Build 74

- Tripled the landing countdown on the single 3D platform with the facility door. The countdown bar uses the same extended time. Other platforms keep their original timing.
- On floor two, the minute hand points straight toward the exit room across the map. The shorter hour hand still indicates a useful door in the current room.
- Client update only. Protocol 25 and generator 15 are unchanged.

## Build 73

- Cube Fall's facility starts at 5 × 5 rooms and grows by two rooms per side on each descent to 13 × 13. F3 fits each floor to the same map panel.
- Each floor has more environmental clues, with priority given to branching rooms. A clue stays consistent on return visits and leads one step closer to the hole.
- Protocol 25 keeps the client and server on the same maze layouts. Restart both after updating. World generator 15 is unchanged.

## Build 72

- The West Wood cube can travel beyond the village. Removed the 16-tile limit around its starting point and reduced its health from 300 to 250 HP.
- Protocol 24 and generator 15 are unchanged. Restart the server for both changes.

## Build 71

- The outdoor Cube Fall ending stays on the CRT with the same 320 × 224 pixel grid, scanlines and score display as the cartridge.
- Raised the outdoor cube from 18 to 300 HP. Admin practice now drops the provisional Negative One trophy on death. Full runs retain the 12 extra heavy rounds. Exiting early still gives no loot.
- Protocol 24 and generator 15 are unchanged. Restart the server for the health and loot changes.

## Build 70

- Admins can press F3 + 8 from the Cube Fall title screen or during a run to start just below the final hole on floor 5. Move up to preview the West Wood ending. F3 + 7 still goes to the current floor's exit. Both shortcuts use practice mode and grant no loot.
- Protocol 24 and generator 15 are unchanged. Builds 66–69 remain compatible.

## Build 69

- Cube Fall reflections and wake ripples fade across the waterline and stay clear of the exit opening.
- Admins can use F3 + 7 on any facility floor to move just south of the exit hole. This ends an active chase and puts the rest of the run into practice. Walk up to drop through.
- Protocol 24 and generator 15 are unchanged. Builds 66–68 remain compatible.

## Build 68

- All three Cube Fall pursuers emerge from the far end of the left and right passages. Their leading limbs reach through first and their trailing limbs follow. Contact timing stays the same.
- Tap F3 in the facility to toggle a live map of every room and passage on the current floor. The white square marks the cube and the red outline marks the exit. The map switches corners to stay clear of the cube.
- Protocol 24 and generator 15 are unchanged. Build 66 and 67 servers remain compatible.

## Build 67

- The cube slips out of sight inside the passage during the first crossing into the facility and every room change after it.
- Pursuers reach through the doorway, duck under the frame and unfold as they clear it. The entrance uses their existing pause, preserving the chase and contact timing. A pursuer already in a room stays visible as the camera pans.
- Protocol 24 and generator 15 are unchanged. Build 66 servers remain compatible.

## Build 66

- Fixed the cube clipping through angled fire doors in Cube Fall. The first crossing into the facility now pans from the actual platform through the matching doorway.
- The pursuer changes shape, gait and close-up on floors three and five. Some junctions have a small environmental clue near a door that shortens the route to the hole.
- Protocol 24 carries the entrance direction so server and client agree on the starting position. Update both together.

## Build 65

- Cube Fall now plays only sound effects on the title screen and throughout the normal 2D area. Music begins at Inverted. Returning to the title or retrying from the beginning stops the previous area's music.

## Build 64

- Recessed the Cube Fall shutter into the violet shaft wall. Its light comes up when the cube approaches. Removed room numbers from the facility.
- The cube and pursuer now pass behind solid objects. Movement and rendering share the footprints of square supports, seats, round tanks, tiled columns and slabs. Light spilling across the floor helps locate the hidden cube.
- Separated the shuttered concourse, waiting halls, pump gallery, old flood line and final basin with different furnishings, lighting and reflections.
- Reworked the secret route's sounds using edits of the existing game recordings. Kept the original entrance music, score awards and Game Over screen.
- Update the client and server together for protocol 23. World generator 15 is unchanged.

## Build 63

- The Cube Fall service door is a sliding steel shutter attached to a single platform. It travels with the platform. Land there and steer into it before dropping past it. F3 + 4 puts it on the first practice platform.
- The facility now has 13 × 13 rooms per floor with looping routes, at least two ways out of each room and at least three in the starting room. Each open fire door has a walkable threshold, a frame and a solid angled leaf.
- The descent now starts in a shuttered concourse under failing yellow-green lights. Empty tiled halls and flooded, rusting passages lead to the red cisterns.
- The first floor plays the original ambience0. Each deeper floor uses a different edit of that recording with existing ambience. The title and opening zones use a slower edit of the 3D theme.
- Protocol 22 keeps maze generation and doorway collisions in sync. Update the client and server together. World generator 15 is unchanged.

## Build 62

- Removed the 18-second forced death in West Wood. An escaped cube can survive for as long as it avoids lethal damage and the console session stays open.
- Admins can press F3 + 6 inside Cube Fall for a developer run through normal, Inverted, Hell and 3D in four zones. Every zone from 5 onward has a hatch. Space retries the developer run after Game Over. Return to the title to exit test mode.
- Kept the practice label, prompts and recovery bar clear of the hatch. Developer runs grant no permanent progress or loot. Normal zone thresholds and hatch odds are unchanged.
- Restart with the updated server and client. Protocol 21 and world generator 15 are unchanged.

## Build 61

- Cube Fall can open a service hatch from zone 121 onward. The same door stays accessible on all eight decks. There is no menu entry.
- Added five procedurally generated floors with fixed room views, sliding camera transitions, failing lights, original ambient loops and a pursuer. The only score cue comes when the cube finds the way down.
- The last drop releases a visible, steerable cube into West Wood. Nearby mobs hunt it regardless of allegiance. Its owner stays by the CRT and can collect the reserved drop after Game Over. The special item is provisionally called Negative One.
- Admin F3 + 4 previews the entrance. F3 + 5 advances a practice floor or previews West Wood. Practice gives no rewards.
- Updated the network protocol to 21. Restart the server and update the client together. The world generator remains at 15.

## Build 60

- Fixed green flecks around the Arrow's windows and door handles when repainting the first Jumpy Coupe car.

## Build 59

- Cube Fall keeps zones 101 and 102 as practice for steering in 3D. From zone 103, gaps get narrower and farther apart, the cube accelerates faster, and recovery time falls from 0.66 seconds to 0.36 by zone 115.

## Build 58

- Cube Fall ramps up faster after the first two 3D platforms. Maximum fall speed reaches 210 at zone 114. Time to roll clear drops from 1.75 seconds to 0.95 seconds by zone 117.

## Build 57

- Retrying after a 3D death starts a new 2D run at zone 1, including after admin practice. Title starts and ordinary 2D retries still include zone 0.

## Build 56

- Admins can hold F3 and tap 3 in Cube Fall to practice Dimension 3. Repeat for an immediate restart. Practice leaves records, coins and trophies unchanged.
- Restored best score updates in normal runs.

## Build 55

- Cube Fall changes to 3D after zone 100. Steer with WASD or the arrow keys and line up with square openings on both axes. If you land, roll into the gap before the timer runs out.
- Replaced OFF AIR and its title shortcut with a hidden Records trophy for zone 101. Existing saves that reached zone 101 qualify. Retry starts at the beginning.

## Build 54

- Cube Fall eases the palette into Inverted and Hell during the zone change.
- A secret area opens after zone 100. Reaching it adds a replay option to the title screen with a separate best score. The unlock stays on this computer.

## Build 53

- Reduced Cube Fall level coins from 14 to 13 pixels across.

## Build 52

- Cube Fall pickups are 14 pixels across when facing the camera, down from 16. The menu and HUD coins stay at 16 pixels. The pickup trigger and coin value are unchanged.
- Restart the client. Protocol 20 and generator 15 are unchanged.

## Build 51

- [Cube Fall’s spinning 3D coin](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/CubeCoin.gif) now appears in platform gaps, the menus and the score panel. The 52 cubes scatter on pickup. Inverted reverses the pickup colours. Hell uses the standard coin.
- Restart the client. Protocol 20 and generator 15 are unchanged.

**Checked**

- Verified the normal, menu and Inverted prefabs against the exported geometry. Tested the face, edge, bob, 52-piece breakup and single award per pickup. Captured normal and Inverted play on the Windows CRT.

## Build 50

- [Hell on the CRT](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/HellArt.gif) now uses the seven original hanging sprites, including the double-width one. The floors pulse between the original reds and particles drift upwards.
- Sprites stay attached to each platform and clear the opening. Art selection and mirroring use separate randomness from gaps and coins.
- Restart the client. Protocol 20 and generator 15 are unchanged.

**Checked**

- Verified all seven graphics in both orientations, including clearance at the gaps and retention while the platform leaves the picture. Rechecked 93 bottom crossings and 496 angled drops. Captured zones 60 and 61 on a local test server.

## Build 49

- Cube Fall now waits for the top of a platform to enter the picture before creating it. When the cube’s lowest corner touches the bottom edge, new platforms stop spawning. A platform hidden below the screen can no longer catch the cube on its way out.
- Protocol 20 and generator 15 are unchanged. Restart the client to pick up the change.

**Checked**

- Tested 93 bottom crossings at different angles and scroll speeds, including the step when the corner crosses the boundary. Checked that spawning resumes at the edge and the next zone starts normally.
- [Watch the Hell run](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/Hell.gif) recorded on the CRT using automated steering and an isolated save.

## Build 48

- The rotating cube now rests on its faces and corners. Let go as its centre passes the edge and gravity tips it into the opening.
- The collection is called Cubes. Press Enter or Space on the equipped cube or in Records to return to the title. Confirming another cube still equips it.
- Each new purchase has the original 1-in-50 chance of a cycling rainbow finish. Existing cubes keep their colours.
- Fixed the swapped Inverted and Hell icons in Records and on the score panel. Rainbow, Inverted and Hell now begin at zones 10, 20 and 60. Previous awards carry over.
- Protocol 20 and generator 15 are unchanged. Restart the Windows client. A Build 47 server works with this build.

**Checked**

- Tested both ledges, 496 angled drops, release after steering, rolling, wrapping, pause, retry and progression through Hell.
- Checked both return actions, the trophy thresholds, Build 47 awards and rainbow purchases across a save and reload. [Watch the seeded rainbow purchase and ledge test](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/RainbowCube.gif).

## Build 47

- Cube Fall is cartridge 02. Insert it or swap at the West Wood console. With F3 open, Shift + F2 gives an admin the cartridge and Home brings them to the CRT. Jumpy Coupe stays on F2. Each game has a separate rare drop roll.
- Roll with A / D or the arrow keys. Drop below the screen to advance, wrap through either side and collect coins. Each new zone raises the points per floor. Space retries after a loss.
- The cartridge uses the original cube art, animated terrain, trophies and audio. The CRT version keeps the portrait field between two score panels. It has local records, 26 unlockable skins and the Rainbow, Inverted and Hell stages. Coins appear more often than in the standalone game. Long zigzags occasionally give way to aligned gaps.
- Restart both client and server for protocol 20. Generator 15 and existing saves carry over.

**Checked**

- Tested both loot rolls, stale selections, full inventory swaps, range checks and ejection across six world seeds. Reconnected to the test server and played the saved cartridge.
- Checked the title, play, pauses, skin purchase and records in the Windows client with temporary inputs and isolated saves. Simulated rolling, wrapping, loss, retry, all skin purchases, persistence and progression through Hell. [Watch the CRT capture](HotW_ArtDirection/HotW/Previews/West%20Wood/Arcade/CubeFall.gif).

## Build 46

- Press Play and the cartridge starts while the camera is moving. You can already choose Drive, Garage or Locations during the pan.
- A mine hit blows up the car and the struck mine, throwing the wheels free amid sparks and smoke. It uses the original explosion sound. Ordinary collisions keep the tumbling crash. Jumping over a mine still scores points.
- Protocol 19 and generator 15 are unchanged. Restart the client for this update.

**Checked**

- A private Windows test accepted Drive before the camera reached the CRT. A test run with mines in the first wave showed both blasts, the remaining mine, the results screen and a retry.
- Rule checks covered clearing a mine, ordinary crashes, sound selection, single payouts and a clean retry. The audio mix still needs a listening check.

## Build 45

- Press **C** in the garage to change the paint on any of the 21 cars. Each car remembers its own colour. Cycle back to the factory finish whenever you like. The original Coupe keeps its existing colour.
- Preview paint before buying a car. Paint changes cost no coins and use the existing colour unlocks. Windows, wheels, stripes and trim retain their original textures.
- Protocol 19 and generator 15 are unchanged. Restart the client to see the new options.

**Checked**

- The Windows client showed all 21 cars repainted in the garage and a purchased car on the road. Tests used a separate server and in-memory cartridge saves.
- Automated checks covered colour unlocks, cycling back to factory paint, purchase, independent saves, reloading and keeping an existing Coupe colour.

## Build 44

- Suburbia now plays the original `JumpyCoupe.mp3` on the title screen and during runs. The asset exporter keeps that choice on future rebuilds.
- Protocol 19 and generator 15 are unchanged. Restart the client to hear the new track.

**Checked**

- The Windows client and server built successfully. The installed track matches the original file byte for byte. A fresh export matched all seven client tracks.
- Cartridge tests verified Suburbia music selection and all four Coupe paint colours. Audio playback still needs a listening check.

## Build 43

- Wicked, his hat and his shadow fade as the camera moves towards the CRT and return as it pulls away. Larger yellow key labels make the controls easier to read.
- The car now steers gently and bobs on its suspension during the title and on the road. The camera and collision checks follow the lane. The menus use Jumpy Coupe’s original navigation sound.
- Cars, buses and trucks drive towards you at different speeds. The police car and ambulance face the oncoming direction. A flashing chevron marks the threatened lane and direction of travel.
- At 800 points in a run, the black van can catch you from behind. Admins can preview it by holding F3 and pressing V during a race. Leave the van a clear lane.
- All five locations now keep scenery beyond both ends of the camera view during play and on the title screen.
- Protocol 19 and generator 15 are unchanged.

**Checked**

- The Windows client showed the character fading, all five locations, moving traffic and the black van passing on the desert road. The test client used an in-memory cartridge save.
- Rule tests covered the van threshold, preview, collision, safe pass and traffic movement. The sound mix still needs a listening check.

## Build 42

- **Jumpy Coupe is now 3D.** The CRT displays a pixelated perspective view of the original cars and roadside models. The camera swings from the title to the road and follows your jumps and lane changes. The soundtrack follows the selected location.
- **Garage.** Browse the 21 original garage cars with A and D. Space shows the price confirmation and Space again buys the car. Backspace cancels. Your existing coins, best score and Coupe paint carry over. Spending coins does not take away unlocked paints.
- **Locations.** Suburbia is open from the start. The original PC best scores unlock Desert at 1,000, Arctic at 2,000, Coast at 3,000 and Retrowave at 5,000. Select the location on its island screen. Runs stay there until you pick another.
- **F1** hides and restores the game HUD, including the panel below the world, the CRT control strip and the racing counters. H opens help. Menus and prompts you need to make a choice remain visible.
- Protocol 19 and generator 15 are unchanged. Build 41 servers still work.

**Checked**

- The server and Windows client built successfully. On a private server the Windows client displayed the garage cars and the five island previews, purchased and drove the Cuboid, jumped barriers, collected coins, crashed and returned to the room with the HUD hidden.
- An isolated test ran the cartridge rules through cancellation, purchase, insufficient funds, saving and reloading, one payout per run and all four score thresholds. The final build excludes test inputs. The soundtrack still needs a listening check.

## Build 41

- One West Wood house now has a games console. Look for **House / Video console** at the door. Insert a cartridge and press Play to move the camera in front of the CRT. Esc takes you back to the console.
- **Jumpy Coupe** brings the green car, two lanes, fast falls and the original sounds to a pixel-art road at sunset. Collect coins, unlock paint colours and beat your best score. Arcade progress stays on this computer.
- Cartridges can turn up in enemy loot (0.5% on eligible rolls) and caches (2.5%). The machine remembers each character's cartridge until they swap or eject it. With F3 open, admins can press F2 for a cartridge and Home to visit the console.
- **Protocol 19** adds the cartridge slot and play state. Restart the server and client together. World generator 15 is unchanged.

**Checked in a private game**

- The server, bot and Windows client built successfully. The Windows client played a run, returned to the room, found the stored cartridge after a server restart and ejected it back into the bag.
- Server tests covered six map seeds, out-of-range use, inventory changes, full bags, swaps and loot rolls. The preview is silent. Audio playback still needs a listening check.

## Build 40

- Restored the Build 38 Lumber Axe character frames, including walking. The horizontal swipe stays.
- All five neighbours have more pronounced hood tips. The Peons wear much darker green. Civilians use a mirrored profile by default. Open F3 and press F12 to compare all four views until the client closes.
- Red-eyed residents visit their own homes and defend West Wood with a pistol, an AK-47 and an Uzi. The smaller Peons make short stops indoors between errands. The parcel is visual. The carrier runs from danger and the other Peon fights unarmed until half health.
- SMGs use a 45° Uzi pose and rifles have the AK-47's curved magazine and wood furniture. Existing player item names, stats and attack timings stay the same.
- A larger 3D cloth sack replaces the satchel for dropped items and caches.
- Protocol 18 adds resident weapons. Restart both client and server. Generator 15 keeps existing worlds and saves.

**Checks**

- Built the server, bot and Windows client. Compared all 120 stationary and moving axe frames and their hat positions with the Build 38 client.
- Simulated house visits, returns, hostility and flight on seed 12345. Checked the new sack, hood profiles, Uzi and resident firing directions on a private server. Watched a red-eyed neighbour enter a house, cross the room, pause and leave.

## Build 39

- Three black-cloaked neighbours watch West Wood. They take short walks near home and fight pests and hated factions. Two smaller Peons in deep green run errands between porches. The parcel carrier bolts at the first sign of trouble. The other fights back until half health. Their routines are independent of the guards and vendors. `Gameplay.WestWoodResidents` defaults to `true`.
- The Wicked breathes through six standing poses and keeps the approved walk and occasional glance. A firmer lift leads into a repeating raised-arm sway. Red light follows the hands for the full cast. The spell timings stay the same.
- The Lumber Axe stays level and its swipe now sweeps sideways for everyone. The north-facing blade stance keeps the left sleeve closer to the body, including on the move.
- The wheel zooms in to 2.5 tiles from the centre, up to 80% larger on screen. Starting zoom stays at 8.5. The stray keeps its original dark coat with the outline removed.
- Protocol 17 adds the five resident types. Relaunch both client and server. Generator 15 keeps existing maps and saves.

**Checks**

- Built the Windows client, server and bot. Reviewed day and night screenshots on seed 12345, the closest zoom, local and remote axe strikes and a remote cast.
- Simulated resident routes and reactions to a pest, neutral stray, neutral faction and hated faction. Compared walk, idle glance and release pixels against v13.

## Build 38

- Restored the stray's dark coat and added a translucent warm grey edge that fades over two texels. Kept the breathing, trot and bite from Build 37.
- Wicked v13 preserves the unarmed walk. Moving attacks use the same six-step timing with a quieter hem and free sleeve. Every action keeps its own head height while walking.
- After 7–12 seconds of rest the Wicked briefly lifts a cuff and looks around. Later glances are spaced 12–20 seconds apart. Walking or acting takes priority.
- The Lumber Axe cuts sideways with two hands. Its previous overhead chop stays available in the art source for a future weapon. Damage, timing, tree harvesting and reach are unchanged.
- Dropped loot and hut caches use a smaller 3D work satchel. The 60-triangle model uses one 64 × 64 texture. Enemy remains and interaction ranges are unchanged. Protocol 16 and generator 15 stay the same.

**Checked**

- Built the Windows client, server and bot. Tested the dog and satchel on a private server in daylight and at night. Checked the hut cache, idle glance and axe in combat.
- Compared all 24 unarmed walk cells and the archived overhead chop with Build 37 pixel for pixel. Checked vertical head anchors across every moving action and audited the new mesh.

## Build 37

- The Wicked v12 keeps the action clock separate from four pre-rendered stride phases. Moving attacks carry weight through the shoulders and cloak. The pistol is closer to the eye line with a bent elbow and the same 45-degree cant. Moving still interrupts charging.
- Players sink by a quarter of their height when wading. The shore, movement speed, NPCs and ripples are unchanged.
- The stray has a lighter dusty coat and six poses apiece for breathing, trotting and biting. It gathers low, lunges, snaps its jaw shut and lands. The neutral behaviour, damage and reach remain the same.
- Crows hold their poses at 10 fps and keep their size as they fly out of view. House CRTs have moving snow and a rolling scan line. A short return panel removes the overlapping faces at inside corners. The art workspace records the approved interior direction.
- With F3 open, admins can spawn remains with F4 and receive a blade, Lumber Axe, revolver, SMG, rifle, orb or bag with F5 through F11. Browse all player items using Page Up and Page Down and give one with Insert. Test firearms come loaded. Test remains contain one light round. The server must support /corpse and /testitem. Protocol 16 and generator 15 stay unchanged.

**Checked**

- Built the Windows client, server and bot. Checked screenshots on isolated local servers for the two inside corners, changing CRT static, the F3 overlay, an actual corpse drop from the test command, player wading, crow departure, dog combat and moving attacks. Tested item commands and checked the saved magazines. The keyboard bindings were checked in code.

## Build 36

- Crows have white eyes, a hooked bill, a hunched back and a ragged throat. They cock their heads and hold still between movements. The bird uses 96 triangles perched and 112 in flight.
- Enemy remains are a 58-triangle carcass with a split rib cage, exposed flesh, bone and a dragged pool of blood. The crow and the remains still share one 128 × 128 texture. Bags and hut caches are unchanged.
- Removed the house exit arrows and replaced them with plain wooden sills. The flooring ends at the walls. Short posts close the outer corners so the black background meets the walls directly. Exit triggers, camera, manual zoom, protocol 16 and generator 15 are unchanged.

**Checked**

- Built the Windows client, server and bot. Inspected the 606, 707, 808 and Hillbilly Hut in a private realm. Tested the 606 exit and confirmed that it returns the player outside.
- Checked the perched crow and enemy drops in the game. Reviewed four angles of the exported models and checked that all 28 art files match the client copies.

## Build 35

- Enemy loot uses a grounded 40-triangle skull and rib cage with a painted stain and clasp. The model stays fixed when the camera turns. Bags and hut caches keep their own art.
- The Wicked's north-facing right-click release widens the shoulders and throws a short red crest over the hood. The other three views, bolt and gameplay timings are unchanged.
- Removed the exterior plant pots. Rebuilt interiors with darker boards, damaged wallpaper, scuffed seating, chipped lino and aged appliances. Warm light comes through the blinds and the CRT casts a cool flicker. The existing leak, dust, floor plans and manual camera remain.
- Articulated crows use 80 triangles perched and 96 in flight. The feather pattern, wing tips, eyes and feet are painted. The birds and enemy remains share a 128 × 128 texture. Interior and AC models share a 256 × 256 texture.
- Protocol 16 and generator 15 are unchanged. Build 34 and 35 can play together.

**Checked**

- Built the Unity Windows client, server and bot. Checked the four rooms, perched bird and enemy loot from two angles in a separate local realm. Observed a north-facing charged release on a second client. Compared the two motion sheets and confirmed that only the six north-facing release cells changed.
- Audited the 24 exported meshes and inspected four angles at gameplay scale.

## Build 34

- The Wicked use six pre-rendered poses per direction for walking, blade swings, chopping, pistol whip, dashing, spell preparation and release, and three firearm grips. The Old Revolver uses the pistol grip. The Lumber Axe keeps its original item ID. Other melee weapons share the blade swing. Combat timings and damage are unchanged.
- Armour colours are paused. The Wicked stay black, with hats anchored per pose. Enemy loot has a new skull, rib cage and glinting coins. Bags and caches retain their own graphics.
- Each house floor follows its outside walls and door. The 808 and Hillbilly Hut each have 20 floor tiles, the 606 has 27 and the 707 has 20. Added worn wood, lino, papered walls and panelling, slatted windows, furniture, appliances and rugs. The camera and zoom controls are unchanged.
- Two crows can visit the neighbourhood. They perch, peck and take flight when approached. Window units and small planters dress the house fronts. Dust catches the light inside and one 606 has a dripping roof.
- Protocol 16 carries equipped weapons on spawn and equipment changes. Restart with the matching client and server. Generator 15 preserves generator 14 outdoor edits and building health with the same options. Old indoor logins return to the faction spawn.

**Checked**

- Built Windows, server and bot. Ran the game against a private test realm with the 808, 606, 707 and Hillbilly Hut, a perched crow, an armoured Wicked, axe combat, SMG combat and enemy loot drops indoors and outdoors.
- Verified footprints, entrances, walkable floor connectivity and cache access for 737 houses across 31 generation runs. Compared outdoor tile arrays and exterior building locations against Build 33 on four seeds with both biome settings. Round-tripped spawn and appearance messages with five weapon states.

## Build 33

- **Wicked pistol.** The grip now tilts 45 degrees in the opposite direction during aim and recoil.
- **Wicked spells.** The quick left-click bolt uses the right arm alone. The charged spell uses both arms. Red arcs gather at the active hands, then open into a pointed flash in the direction of the shot. The charged release also scatters arcs to either side.
- The Wicked's spell trails start after 0.09 seconds and have a fixed emission limit so high frame rates no longer wash out the hand animation. Projectile movement, damage and attack timings are unchanged.
- Protocol 15 and world generator 14 are unchanged. Build 32 and Build 33 can play together.

**Checked**
- Built the Windows client and .NET 8 server and tested both spells in local multiplayer.
- Checked all 56 Wicked frames, the hat markers, armour masks and muzzle flashes. The standing, walking, melee and dash rows match Build 32 pixel for pixel.

## Build 32

- **Melee.** The player's left-click swipe now follows the blade from right to left. The visible trail and server hits on creatures and tiles follow the same arc. Pistol whips, dashes and NPC attacks keep their previous directions.
- **Stray Dogs.** Two level 1 dogs wander the main street and a third follows a trail at the edge of the neighbourhood. They stay through day and night. A dog only bites someone who hurt it. Nearby dogs and bystanders stay out of the fight.
- Each dog has 16 HP and a bite that deals 2–4 damage before armour every 1.1 seconds. A Rusted Blade takes one or two hits. Dogs award 5 XP, use the low-level creature loot table and respawn after 60 seconds. `Gameplay.Creatures` now defaults to `["Stray Dog"]`. An explicit list in `server.json` still takes precedence.
- **The Wicked.** The pistol grip and slide tilt by 45 degrees. The quick bolt and charged cast start with raised arms and show red magic around the hands. The held orb is gone. The projectile still appears on release. Holding the cast button now shows the release before the next charge.
- **Hillbilly Hut.** Each isolated hut has a scarecrow, a hanging deer or a mannequin to one side of the entrance. The choice stays the same on return. The props leave the entrance clear and disappear with the hut.
- **Protocol 15** requires the matching client and server for the dog and changed melee sweep. World generator 14 stays in use. Saved terrain edits and building damage are preserved.

**Checked**
- Built the Windows client and .NET 8 server. Validated 56 frames, including the clothing mask, muzzle flashes, hat markers and both hands in each casting frame.
- Checked melee sweeps at 65 aim angles, the dog population across 17 seeds and two-player retaliation, bystander safety, XP and respawning. Compared Build 31 and 32 terrain and building positions on four seeds with both biome settings.
- Checked dogs by day and night, all three warning models, all four hut door orientations and another player's spell charge and release on a local server.

## Build 31

- **Two more parked vehicles in West Wood.** Look for a faded blue and cream 1980 Dodge D150 pickup and a burgundy 1977 Chevrolet Monte Carlo Landau with a dark vinyl roof.
- The neighbourhood still has 2 or 3 parked vehicles. About a third of parking spaces use the new models. The others keep the same cars as before. The choice stays the same when you return.
- The cars use the existing 2 × 3 spaces and hitboxes. No world or protocol change. Saved worlds are kept and Build 30 clients and servers still connect.

**Checked**
- Unity imported both models and built the Windows client. The Unity compiler check and .NET 8 server build passed.
- Across 100 generated worlds, all six vehicle models appeared and every neighbourhood had 2 or 3 vehicles. The selection test also checked the fallback when both new models are missing.
- On a local test server with seed 12345, both new vehicles appeared together near (245, 256) by day and night and from different camera angles.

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
