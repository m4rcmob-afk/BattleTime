# BattleTime main menu

Open `Assets/Scenes/MainMenu.unity` and press Play. This scene is first in
Build Settings; the previous SampleScene is preserved.

Sequence:

1. Black screen for 0.65 seconds (after the audio assets finish loading).
2. Large centred title, with all 12 frames timed to the imported appearance
   sound (Unity reports 2.324898 seconds).
3. Brief title hold, then a 0.85-second eased slide upward and slight reduction.
4. Background reveal and restrained white flash behind the title (22% peak).
5. Pelear, Opciones and Créditos appear in order with short eased slides.
   SILVER LINING starts with the first button and fades to 45% volume.
6. Button idle loops continue. Backgrounds alternate Waterfall, Last Corridor,
   Throne Room, with soft crossfades. Menu soundtrack loops.

MainMenuSequence on the scene root exposes intro timing, flash opacity and an
onFight event. Pelear now starts a 13-second character cinematic and the battle
view described in BattleIntro_README.md. Combat rules remain pending. Options controls music
volume, and Credits opens a team/music information panel.

The interface uses the Input System UI module for keyboard, mouse and touch.
In WebGL, the black start screen requires a click/tap before the intro begins,
because browsers may block audio autoplay. Desktop/editor starts automatically.
Unity reference:
https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/audio

The scene can be recreated using BattleTime > Build main menu scene. Recreating
it resets its scene-level configuration, so save custom work separately first.

Validation performed: Unity imported the assets and compiled the scripts;
the scene builder completed successfully; Play Mode reached the displayed menu,
and the background was observed changing from Waterfall to Last Corridor.
Audio file is copied unchanged from the user-supplied MP3. Browser playback,
touch input and seamless audio loop boundaries have not yet been tested.

## Smooth atlas playback

TitleIntroPlayer, MenuButtonLoop and MenuBackgroundCycle now interpolate the
current and following atlas frames continuously with a UI shader. The last
loop frame blends back into the first. This is temporal crossfading of the
existing keyframes, not newly drawn frames or optical-flow motion synthesis.
The authored animation speed and title/audio duration remain unchanged.
Point sampling retains the artwork's pixel edges. Premultiplied colour blending
preserves transparent outlines, button fades and the background crossfade.
Each image owns a temporary material that is released when it is destroyed.
The shader is in Resources so it is included in builds.

Validation: BattleTime > Validate animation blending passed GPU checks for
both endpoints, the midpoint, transparent RGB isolation and alpha fades.
Unity compiled the scripts/shader and the full intro reached the menu in Play
Mode with backgrounds and buttons rendered through the interpolation shader.
WebGL/mobile rendering and frame-rate measurements remain untested.

## Button audio and destination music

The scene maps Pelear to Fight_Confirm (undertale.mp3), Opciones to
Options_Confirm (yellow-undertale.mp3), and Créditos to Credits_Confirm
(savepoint.mp3). Files are copied unchanged from the supplied sources.

On selection, the confirmation starts immediately as menu music fades out over
0.3 seconds. The menu music pauses and retains its playhead. After confirmation
finishes, the selected destination music fades in over 0.45 seconds, if assigned.
Section Music on MainMenuSequence has three slots in Pelear/Options/Credits
order. They are assigned to Final_Save_Battle (Final Save ALL OR NOTHING),
Shop_3_Options (Shop 3), and Last_Goodbye_Credits (Last Goodbye), respectively.
Each destination track loops. An empty entry stays silent after confirmation.

Returning fades destination music out, restores the saved menu playhead and
fades menu music in. The music-volume preference survives transitions.
Repeated selections/return presses are blocked while a transition is running.
Public ReturnToMenu() is also available for the future battle flow.
The section transition uses unscaled time and the audio clock for the sound's
duration. Music Volume and Button Sound Volume are independently adjustable.

BattleTime > Validate button audio flow exercises all three confirmations,
duplicate-input guards, destination-music handoff and looping, and returning
to the menu. The validator uses the actual assigned destination tracks.

Audio validation result: PASS in the Unity editor for all three mappings and
the complete fade-out / destination / return path, including repeated-input
guards. Copied audio files were verified byte-for-byte against the originals.

Credits now use a vertically scrollable masked panel with a scrollbar and a
fixed return button. They list the team, Undertale/Deltarune references,
the four music tracks, four sound effects, environmental motifs and Unity.
Opening and scrolling through the panel were checked in Unity Play Mode.
