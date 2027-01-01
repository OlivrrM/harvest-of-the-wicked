# Harvest of the Wicked sound audit

Build 164 · Main game · 11,025 Hz mono effects

These are opportunities for sound, not a queue of sounds to play on every action. A dedicated sound is missing even where a general voice, weapon or item material already plays. The two cartridges have separate working sound systems. Keep their mixes and deliberate silences separate from the world.

## Where I'd start

1. Add distinct sounds for Vanish, Fear and Blind, with one sound per cast and a shorter release when the effect breaks.
2. Add a close impact layer for wood, brick and metal in combat and construction.
3. Extend the soundscape around the CRT, fires and outdoor water.

Build 161 covers surface footsteps, paws and skittering, water entry and exit, room tone, daytime trees, night insects, wind, distant movement, the roof leak and crow takeoff. Enemies call on acquiring the listener. The remains sound uses short grabs and tearing. The indoor leak alternates three soft impacts. Wilderness music is shelved. Keep the environmental sounds active.

## Coverage by area

| Area | Events that could have their own sound |
| --- | --- |
| Movement | Extra scuffs on hard turns, knockback, and distinctive movement for the Maggot and Carrion Crow. |
| West Wood outdoors | Distant dogs, insects near water, an occasional car body creak and full moon variations. Environmental crows landing, pecking and calling. |
| Interiors | CRT static outside cartridge play, the mill at rest, loose junk settling in the Hoarder’s piles. |
| Enemies and residents | Idle, suspicion, lost target and retreat cues. Crow wingbeats and pull-out. Individual hurt and death voices for residents, Peons, service NPCs, other factions and prototype mobs without a matching voice. |
| Weapons | Aiming, dry fire, a finished or interrupted reload, different magazine and mechanism sounds per firearm, sustained orb charging, interrupted casts and the end of a dash. Weapon contact with wood, brick, metal or a target. Projectile impact, ricochet and near miss. Most melee weapons still share a swing family. |
| Abilities and damage | Vanish activation and breaking stealth, Fear spreading and breaking, Blind launch and burst, stun, recovery, healing, a heavy hit versus a glancing blow, low health, and entering or leaving combat. Short sounds for important status changes beat constant loops. |
| Building and gathering | Start or cancel placement, successful plank or torch placement, a blocked placement, damage to a wall, splintering or destruction, repair and rebuilding, building fire and collapse. Tree strikes, weak spots, felling and the working saw already have sound. |
| Loot, storage and shops | Loot appearing or being emptied, a failed pickup, a full bag, opening storage, renting a shelf, depositing, withdrawing, buying, insufficient funds and confirming a donation. Preserve existing item handling, bag toggles, ground drops and the four loot-opening sounds. |
| Quests and progression | Accepting, objective progress, the last needed jaw, turning in a quest, proficiency increases, unlocking equipment, reputation changes and new faction standing. Levelling up already has its own sound. |
| Dialogue and menus | Choosing a response, moving to another page, ending a conversation, login, character and realm selection, entering the world, going back, toggles, errors, disconnects, respawning and transferring a character. Keep routine mouse hover silent. |
| Multiplayer | Incoming whispers, party-independent faction or realm announcements, a nearby ally under attack, a base under siege, faction elimination, victory and reset countdowns. Ordinary chat can stay silent. |
| Console crossover | The cube arriving outside in West Wood, being struck by a mob and leaving its special drop could use distinct world cues. Keep them separate from the cartridge's game-over sound. |

## Implementation notes

Check `Client/World/CombatAudio.cs`, `WorldView.cs`, `Client/GameClient.cs` and the contents of `Resources/HotW/Combat` before adding clips. Track a local predicted action separately from the server response. Use confirmed state for rewards, spending and construction. Cull distant sources, limit loops per room and reserve space for attacks and dialogue. For frequently repeated sounds, vary takes without playing the previous one again. Expose new authorable NPC and item sounds in the designer preview.
