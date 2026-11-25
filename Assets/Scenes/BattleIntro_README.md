# BattleTime battle introduction

MainMenu now contains BattleIntroSequence with four transparent character
textures. Pressing Pelear fades the menu to black while its confirmation effect
plays. Final Save is then scheduled on the audio DSP clock. The cinematic uses
the same scheduled start and a single 13.000-second timeline.

| Time from music start | Shot |
| --- | --- |
| 0–2 s | Alessandro appears from darkness with a slow camera-like push. |
| 2–4 s | Jheremy is revealed on the left; the other bosses remain subdued. |
| 4–6 s | Marco is revealed in the centre. |
| 6–8 s | Steven is revealed on the right. |
| 8–10 s | The complete boss formation appears. |
| 10–12 s | Alessandro fades into the yellow soul. |
| 12–13 s | Bosses settle into battle positions and the HUD appears. |

At the 13-second boundary the timeline ends; the first display update at or
after that boundary enables soul movement. CompletionOvershoot records the
display-frame delay, since a screen can only update on rendered frames.
There is no accumulated per-shot delay. Final Save continues without restarting.
The confirmation sound and the black pre-transition are outside these 13 seconds.

Battle layout: Jheremy left, Marco centre, Steven right. Alessandro's full
portrait is disabled after the cinematic. Only the yellow soul is controlled,
using arrows/WASD or dragging inside the arena on a touchscreen. A return button
uses the existing menu-music restoration. HP 20/20 is an initial visual value.
ATACAR and OBJETOS are currently visual commands; damage, turns, attacks,
inventory, victory and defeat are not implemented by this view.

The presentation uses supplied-character cutouts with code-driven position,
scale, opacity and particles rather than a low-frame-count sprite animation.
Visible alpha bounds are fitted through UVs so differences in source margins
do not affect the character scale. Source PNG pixels are not changed by setup.

BattleTime > Configure battle introduction refreshes character references and
UV bounds on the existing MainMenu component. It preserves the rest of the scene.
BattleTime > Validate button audio flow now checks the 13-second timeline,
music playhead, boss order, soul replacement and return-to-menu path. It records
seven intro frames and a battle screenshot under Temp/BattleIntroValidation.

Reference reviewed: the opening of
https://www.youtube.com/watch?v=kDrH8sYwreU
The supplied video was used for the dark silhouette/reveal approach. The game
uses its own four-character arrangement and presentation, not the video itself.

Validation: runtime and Editor scripts compile with Unity's C# compiler and
actual project references. The full Play Mode validation passed. The measured
timeline and Final Save playhead both read 13.000 seconds at completion in the
test run. Boss order/positions, player-portrait removal, visible soul geometry,
music handoff and returning to menu passed. Eight screenshots were captured
and the final battle composition was inspected. An initial missing soul
CanvasRenderer and obscured centre name were corrected and revalidated.

Soul visual update: SoulSpriteGraphic now uses Golden_Soul_Atlas_v1.jpg with a golden heartbeat loop and a sparkling cinematic reveal. Black is removed by the atlas shader. Hurt/shatter states are prepared for future combat events. The original source pixels are preserved.

Cinematic v2 replaces the earlier silhouette/portrait slideshow with ThroneCinematic and four new 4x4 action sheets. See Docs/ThroneCinematic_v2.md for timeline, prompts, export, and current validation evidence. The old shot table above describes v1 only. Runtime remains exactly 13 DSP-clock seconds and the exported review video is 780 frames at 60 fps.
