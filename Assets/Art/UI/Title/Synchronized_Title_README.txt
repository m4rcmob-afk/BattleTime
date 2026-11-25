Synchronized title appearance

1. Allow Unity to import the assets and compile scripts.
2. Choose BattleTime > Create synchronized title (once per scene).
3. Save the scene, then press Play.

The created UI plays the 12 cells left to right, top to bottom, once.
Duration is calculated from the imported audio samples/frequency, not an
estimated MP3 duration or a fixed FPS. Animation and audio share the DSP clock.
The last frame remains visible. onFinished can reveal the menu buttons.
Play() restarts both. Disabling the component stops playback.

Audio: Assets/Audio/UI/BattleTime_Title_Appear.mp3
Source supplied by the user: gaster-vanish.mp3 (approximately 2.3 seconds).
The supplied audio is copied unchanged.

Web browsers may require a user gesture to enable sound. In a web menu,
disable playOnEnable and call Play() from the initial start button after the
browser audio context has been unlocked.

The source image was generated and frame alignment may need visual polish.
The scene generator does not replace the existing scene or menu. It creates a
new centered overlay UI. This feature has not been play-tested in Unity.

Unity reference: https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/audiosource/playscheduled
