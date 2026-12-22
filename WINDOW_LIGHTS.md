# Window lights: how a building's lights turn on at night and off by day

This is for the art agent. Read it before you make or change any building, house or home model. You supply the light mask yourself. The game works out everything else from your texture and mask: which pixels are windows, when each one switches on, and the halo outside it. Nobody paints masks for you afterwards.

The code is `MarkWindows` in `HotW-Client/Assets/HotW/Client/Render/WorldArt.cs`. The numbers below are its constants. If this document and the code ever disagree, the code is right; tell the designer.

## 1. What the player sees

- **By day,** every window is dark glass. The lit colour you painted is drained to a dark blue-grey that keeps a faint trace of your shading, and it is lit like any other surface.
- **At dusk,** the windows switch on one by one, each at its own moment. A window that is on shows exactly the colours you painted and glows in the dark: night does not dim it.
- **At dawn,** they go out again in the same order, in reverse.
- **At night,** each lit window also casts a soft halo onto the ground and air in front of it. The halo is tinted by your texture's colour at that window, leaning warm.

The switching runs over the evening's darkening: lights start coming on once it is about a fifth dark and are all on by about seven tenths. Each window gets a moment between 10% and 90% of that span.

## 2. Which models get window lights

Only these model names are treated as buildings with switching windows:

- names starting `building_` (for example `building_house_1`, `building_medic_end_1`);
- the modelled homes listed in `HouseStyle` (`wicked_house_606`, `wicked_house_707` and their `_north`, `_east` and `_west` versions);
- West Wood's hideout, `westwood_hideout` and its `_east` and `_west` versions.

**Any other model's green glows all the time,** day and night (lampposts, campfires, the well, signs). If you make a new building or home under a new name, say so in your handoff notes, so the programmer adds the name to `WindowLit` in `WorldArt.cs`. Otherwise its windows will stay lit all day.

On a window-lit model, **every green pixel is a window light** and goes dark by day. There is no always-on glow on a building. If a building needs a light that stays on (a lamp over a door, a sign), make it a separate model or ask the designer.

## 3. Painting the texture

- **Paint every window as it looks lit at night:** warm glass and the warm orange glow spilling round it onto frames and sills. The game makes the daytime version itself, so do not paint dark glass on the windows you want lit.
- **A window you want dark at all times** (a boarded or derelict window, or the hideout's rear windows): paint it unlit and leave it out of the mask. It is never lit.
- **The glow round the glass counts as window** only if the game can reach it from the green. It searches outwards from the green up to **8 pixels** (`WindowReach`), one pixel at a time (up, down, left and right, not diagonally), through:
  - **warm orange**, which is taken in and goes dark by day with the window. Orange here means red well above green and blue: green about half the red (between about 0.29 and 0.69 of it), blue under about 0.4 of the red, and red above about 30 out of 255;
  - **near-black pixels** (every channel under 34): grille bars, glazing bars, frame shadows. The search passes through them but leaves them as they are.

  The search stops at anything else: brick, boards, shutters, grey or pale frames.
- **Keep orange paint off anything that is not window light.** Orange brick, rust or warm wood within 8 pixels of a lit window, touching its glow, is taken as glow and goes dark by day.
- **The reverse is also true:** orange glow more than 8 pixels from the green, or cut off from it by a pale frame, stays orange all day and looks like a light left on. Keep the painted spill tight round the glass, or put green further out.

## 4. Painting the mask

- **File:** `<texture>_mask.png` beside the texture, **the same size** as the texture (for example `westwood_hideout_mask.png` for the 512 × 512 `westwood_hideout.png`). Black everywhere else.
- **Green marks lit glass.** A pixel counts as green when its green channel is above 140 and at least 40 more than its red. Pure `(0, 255, 0)` is safest.
- **Red is faction colour** and has nothing to do with lights. Never put red and green on the same pixel: the red stops the green from counting.
- Paint green over the glass itself, including door glass and porch lights, which count as windows. You do not need to cover the orange spill; the game finds that (§3).
- **Windows need no triangles of their own.** The game finds them in the mask, so they can be painted onto a big wall face.

## 5. What switches on together

- Everything one search reaches (green plus the orange and dark bars it got through) is a **patch**.
- Patches whose bounding boxes are **6 pixels or less apart** in a 512 texture (`WindowJoin`; it scales with the texture's width, so 3 in a 256 texture, never under 2) are **one window** and switch on at the same moment. This is what keeps the panes either side of a pale glazing rail, or a pair of sash windows, lighting together.
- **To make two windows switch separately,** keep their patches (glow included) more than 6 pixels apart in a 512 texture.
- **To make them switch together,** for example a bay of three, keep them within 6 pixels of each other or join them with dark bars or orange glow.
- The moment each window switches is fixed by where it is on the texture. Every copy of the same model lights the same windows in the same order. That is expected.

## 6. Halos

- Each lit window gets one halo, sized from the window's area and tinted by its colour.
- A window on a face turned away from the camera, or seen edge-on, gets none. Windows on the front (south-facing) and on the sides seen at an angle show halos. Rear windows never do, so do not rely on them for light.

## 7. Checking your work

1. Import the art (`HotW > Art > Reimport World Art` in Unity, or the batch build in `ART_GUIDE.md` §6) and start a local server with `--debug`.
2. Log in as an admin and use these commands in chat:
   - `/settime day`: every window you marked should be dark glass, with no orange left glowing round it;
   - `/settime dusk`, then wait: the windows should come on one at a time, with the panes of one window together;
   - `/settime night`: all marked windows lit, each with a halo where it faces the camera.
   - `/tp X Z` takes you to the building.
3. If a window stays lit by day, its glow is out of reach of the green (§3). If a wall goes dark by day, it is painted too orange near a window. If a window's panes light at different moments, they are more than 6 pixels apart (§5).

## 8. Example: the West Wood hideout

`westwood_hideout.png` (512 × 512) with `westwood_hideout_mask.png`:

- **Green:** the front windows' glass, the door's grille window and a small porch light. The game finds 16 patches and joins them into 5 windows, which switch on at 5 different moments.
- **Rear and back-side windows:** boarded, painted unlit, with no green. They stay dark, as intended.
