BattleTime animated menu backgrounds v1

Three separate image-generated atlases, each with 6 phases in 2 columns x 3 rows.
Order: left to right, top to bottom.
Waterfall: water highlights, ripples, crystal light.
Last Corridor: warm light, drifting dust.
Throne Room: golden flowers, leaves, soft window light.

Unity setup: wait for import and compilation, then choose
BattleTime > Create cycling menu background. Save the scene and press Play.
One generated background Canvas is sufficient per scene. Existing scene objects
are not replaced. Put the menu on an overlay Canvas with sorting order above -100.
The background cycles Waterfall -> Last Corridor -> Throne Room -> Waterfall.
Default: 12 seconds per location including a 2-second crossfade, 3 FPS per loop.
Settings are adjustable on MenuBackgroundCycle. Uses unscaled time.
The display crops to fill without stretching. Atlases have different frame aspect
ratios, so framing should be reviewed at the intended screen resolution.
Generated frames contain small scenery variations; review temporal consistency
and the wraparound in Unity before treating them as final production animations.
Not compiled or play-tested in Unity in this session.

Created with the built-in image generation tool. Final prompts:
waterfallPrompt
Asset: Waterfall animated menu background sprite atlas for BattleTime. Reference supplied image is mood/style guidance only; use ONLY its blue waterfall cavern theme, never combine three locations. Create a polished rich atmospheric pixel-art cavern scene as a SEAMLESS LOOP SPRITESHEET of exactly SIX frames arranged TWO columns by THREE rows. Canvas 1920x1620, every frame is a full 960x540 16:9 landscape view, edge-to-edge in each cell, NO gutters or borders or labels. Each frame depicts the SAME locked camera and IDENTICAL architecture, rocks, mushrooms and composition; only water highlights, tiny bioluminescent specks and crystal glow change in six cyclic phases. A wide deep blue violet underground cavern, luminous cyan waterfall on the right third spilling into gently rippling pool along bottom edge, cyan and violet crystals at edges, tiny luminous mushrooms in foreground corners, mist near waterfall, subtle old stone arch framing outer edges. Dark calm center occupying central 50% for overlayed menu buttons, dark quiet upper center for title. No star icon, no characters, no UI, no letters, no logo. More cohesive and spacious than source. Crisp finely crafted pixel art with controlled clusters, elegant contrast, saturated accents confined to margins; no painterly blur. Animation: six evenly spaced phases of downward flowing water texture, expanding repeating surface ripple highlights and gentle sinusoidal crystal glow. Frame6 must transition smoothly to frame1. Keep all camera, terrain silhouettes and geometry perfectly static. Do NOT draw six different environments or perspectives. Opaque full backgrounds. Read left to right top to bottom.

corridorPrompt
Create an animated game menu BACKGROUND SPRITESHEET of the Last Corridor, using ONLY the golden corridor section of provided reference as visual inspiration. Exactly SIX frames in 2 columns x 3 rows, grid fills canvas with no gutters. Each frame must be an identical WIDE landscape locked-camera corridor scene. An elegant long amber-gold cathedral corridor, repeated columns and vaulted arches receding toward a distant dark doorway on right-center, tall luminous arched windows on left, warm bands of sunlight on a reflective tiled floor, dark mahogany and purple shadows, fine gold dust. Improve depth and restraint. Keep central 50% low-detail and shaded enough for overlayed BattleTime title and menu. No characters, no skeleton, no text or UI. Pixel art, crisp coherent limited palette matching source, fine crafted clusters. SIX FRAME SEAMLESS IDLE LOOP: only sunbeam intensity gently breathes in a sinusoidal cycle and tiny dust motes drift in a closed cycle; architecture, camera, perspective, shadows geometry, tiles and columns remain perfectly IDENTICAL every frame. Frame6 wraps naturally to frame1, no narrative changes. Order left-to-right top-to-bottom. No extra locations, no waterfall, no throne. Opaque backgrounds. All cells equal size, aligned edge-to-edge, no borders or labels. This is a production animation atlas of ONE scene repeated in six animation phases, not six different concepts.

thronePrompt
Animated pixel-art game menu background atlas: Asgore's throne room, inspired by ONLY the rightmost scene of supplied image, expanded into full panoramic scenery. Exactly SIX animation frames in TWO columns x THREE rows, identical-sized wide landscape cells edge to edge, no gutter, no labels, no captions. All six show the SAME locked camera scene, exact same throne, columns, windows, flowers and perspective. A dignified abandoned royal hall with three tall gothic windows emitting muted pale green daylight, dark stone walls with climbing ivy, simple EMPTY brown wooden throne on a low dais on the RIGHT THIRD, abundant golden flowers across the floor especially bottom and outer edges, a shadowed central stone aisle and quiet dark upper center reserved for title and buttons. No figures or king, no text, no UI. Rich elegant hand-crafted pixel art, emerald shadow palette, restrained golden flowers, ivory window highlights, fine crisp pixel clusters. Six phase SEAMLESS IDLE LOOP: subtle flower-head sway through a full sinusoidal cycle, just a few golden leaves drifting through a closed cycle, soft window illumination breathing; architecture and throne absolutely stationary with no changes, no camera movement or zoom. First to sixth phases evenly spaced in time, sixth naturally loops to first. Read left to right top to bottom. No corridor or waterfall mixed in. Opaque full backgrounds, no decorative cell frames. This is six frames of one background, NOT six different design alternatives.
