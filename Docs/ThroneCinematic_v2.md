# Cinemática de la sala del trono — revisión 2

Recursos: Assets/Resources/Cinematic, cuatro hojas 4×4 (16 poses por personaje), generadas con la herramienta integrada image_gen a partir de las referencias del usuario. Los originales no se modificaron.

Timeline de audio: 13.000 s. Render de revisión: 780 fotogramas a 60/1 fps (AVI MJPEG sin audio); la música Final Save sigue sincronizada en el juego. 60 fps de salida no significa 60 dibujos distintos por segundo: poses de acción, deformación continua y cámara se combinan para la reproducción.

0–3.3 Alessandro entra, gira una sola daga y se prepara.
3.3–4.7 Cámara a Jheremy, junto a la pared derecha y sin armas.
4.7–5.7 Marco sentado, cabeza baja y mirada seria.
5.7–6.7 Steven al costado derecho del trono, sin ballesta.
6.7–8.65 Los tres se incorporan.
8.65–10.05 Invocan sus respectivas armas.
10.05–12 Formación Jheremy / Marco / Steven; Alessandro se desvanece hacia el alma.
12–13 Corte a la arena, alma y HUD, sin superponer dos juegos de armas.

La continuidad se revisa en capturas de la exportación. La tasa real en WebGL depende del dispositivo. Archivo de revisión: Docs/Cinematic/BattleTime_Intro_13s.avi.

## Prompts finales

### A

Edit reference Alessandro into a production CINEMATIC ACTION SPRITE SHEET. EXACT 4 columns x 4 rows, sixteen equally sized cells in reading order, same full body size and planted foot baseline each cell. True transparent alpha, no scenery, no text or grid. Preserve exact identity, glasses, black hair, burgundy scarf, blue-purple striped sweater, strap, trousers boots and ONE red curved dagger only. Each cell is a different coherent consecutive pose. Frames 0-2 entering to stand, dagger low; frames 3-10 performing exactly ONE controlled full 360-degree dagger wrist twirl (8 successive angles around gripping hand, blade never duplicated, no motion trails that resemble extra blades); frames 11-15 settling into ready combat stance, knees bent dagger held across front. Full body and weapon inside EVERY cell, generous margins. Consistent illustrated pixel-art RPG style of reference, sharp face, no mutations, always exactly two arms two legs and exactly one dagger. No added weapons. Camera stays front three-quarter. Professional animation breakdown with anticipation and follow-through.

### J

Reference Jheremy: create transparent cinematic sprite sheet EXACT 4 columns x 4 rows sixteen equal cells reading order. Same full-body scale baseline each cell, complete boots head hands all weapon tips inside. Preserve short sidepart black hair glasses stern face cream fur dark armor winged crest blue tunic. Frames0-3 leaning against an INVISIBLE wall with ARMS CROSSED, absolutely NO weapons; eyes initially relaxed then looking forward seriously. Frames4-8 uncross arms and push away from wall into standing, NO weapons. Frame9 hands empty palms charging small red left/cyan right lights, no blades. Frames10-12 materialize exactly TWO daggers, red/orange dagger viewer left hand and cyan/blue dagger viewer right hand. Frames13-15 final combat stance with the same exactly two daggers as reference. No floating spare weapons, no sheathed weapons, no clones no trails, two arms two legs. Transparent alpha, no actual wall, no backdrop, no text numbers or grid. Illustrated pixel-art RPG aesthetic matching reference, consistent identity across all16 poses, action anticipation and follow through.

### M

Edit Marco reference into cinematic sprite sheet EXACT uniform 4 columns x4 rows 16 consecutive fullbody poses reading order. True transparent alpha no scenery furniture text grid or numbers. Preserve face glasses middlepart black hair serious expression purple gold cape fur dark armor winged crest boots. Frames0-3 SEATED on an INVISIBLE throne (do not draw throne) knees bent, head lowered then lifts gaze forward seriously, BOTH HANDS EMPTY NO WEAPONS. Frames4-8 leaning forward then rising from chair into full upright stance, still EMPTY HANDS. Frame9 extends gripping hand red/cyan magical light with NO polearm. Frames10-12 summon exactly ONE long red/cyan glowing polearm same as reference. Frames13-15 settles in combat stance with exactly that SINGLE polearm, entire weapon inside cell. NEVER two weapons, no detached blade, no sheathed weapon no trails resembling copies. Same cell scale complete feet baseline and consistent body proportions. Detailed illustrated pixel-art RPG style. Pose progression anatomically coherent two arms two legs, face identity locked, strong anticipation follow-through.

### S

Steven reference into transparent cinematic action sheet EXACT 4 columns x4 rows 16 equal cells reading order. Same complete fullbody scale consistent feet baseline safety margins. Preserve exact face glasses wavy black hair cream fur dark bronze armor winged crest blue tunic boots. Frames0-3 casually leaning against INVISIBLE side of throne with relaxed lowered arms, empty hands absolutely NO weapons, then looks forward seriously. Frames4-8 pushes away and straightens into upright standing, EMPTY hands. Frame9 hands positioned for crossbow grip charging faint cyan/red light, NO weapon. Frames10-12 materializes exactly ONE crossbow with a SINGLE red/cyan energy arrow loaded in it. Frames13-15 ready pose holding the same ONE crossbow across torso matching reference. No second crossbow no spare floating arrows no trail clones no equipment on back. No throne wall scene text grid numbers. True transparent alpha, consistent detailed illustrated pixel-art RPG aesthetic. Anatomically coherent transitions with anticipation, exactly two arms two legs.


Validation completed in Unity Play Mode: BATTLETIME_CINEMATIC_VALIDATION_PASS duration=13 music=13.000 overshoot=0.0000. New action assets loaded; the cinematic ended at its scheduled boundary, soul geometry and battle ordering passed, and all three menu audio handoffs/restoration passed. The review AVI was checked via its stream header: scale=1, rate=60, length=780, exact duration=13.0 seconds. The AVI is silent; Final Save is played by the game. This verifies timing and integration, not 60 unique authored poses per second or a universal hardware FPS guarantee.

## Continuous pose interpolation (20 November)
ThroneCinematic now samples fractional pose positions instead of integer frame jumps. CinematicMotionFrames loads precomputed bidirectional DIS optical-flow vectors (four 2 MB binary data files). CinematicMotion.shader inverse-warps adjacent poses and uses a dominant alpha silhouette for unmatched/occluded pixels to reduce ghost weapons. Body motion and camera remain continuous; the action timeline and audio boundary remain 13 seconds. Tools/BuildCinematicMotion.py calculates analysis vectors from unchanged source PNGs; OpenCV was installed only under Temp/CinematicTools. Runtime has no Python/OpenCV dependency. Motion data is linear RGBAHalf, bilinear, no mipmaps. Resources cost approximately 8 MB of GPU motion data. Optical flow is approximate, particularly during large weapon rotations; dominant silhouettes favor intact weapons over transparent trails.

Implementation reference: https://docs.opencv.org/4.x/d4/dee/tutorial_optical_flow.html
Final shader revision samples one motion-warped pose at a time (dominant RGB and alpha), because blending RGB still painted a ghost blade over opaque clothing. Final export passed Unity shader validation and remained 780 frames / 60 fps = 13.000 seconds; reviewed the dagger mid-turn and Marco/Steven pose transitions. No source artwork was redrawn or overwritten.

Latest Play validation passed: timeline 13.000 s, measured music 13.021 s at the first completion render (21 ms display delay), full audio handoff regression PASS. Review export remains exactly 780/60 = 13.000 s.

## Black transition and stable actors
Prepare now hides every cinematic visual (including reused states) before fading the full-screen black layer in. WaitForBlack enforces completed fade plus a minimum 0.25-second fully black hold, then Final Save and the cinematic share a scheduled DSP start. The black hold is outside the 13-second timeline. Cinematic actors disable the battle-only breathing mesh deformation entirely; motion fields are spatially regularized and head flow uses a coherent translation. Camera easing uses quintic acceleration/deceleration. Battle idle behavior is unaffected.

Validation PASS: pre-start captured frame has RGB min/max (0,0) for all channels; scheduled start is after BlackReadyAt; all cinematic DeformationStrength values are zero; 13-second cinematic/audio regression passed (music=13.000 s, overshoot=0.0000 in this run).
