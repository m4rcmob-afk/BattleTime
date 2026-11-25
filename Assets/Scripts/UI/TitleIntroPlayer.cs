using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BattleTime.UI
{
    [RequireComponent(typeof(RawImage), typeof(AudioSource))]
    public sealed class TitleIntroPlayer : MonoBehaviour
    {
        public Texture2D sheet;
        public AudioClip appearanceSound;
        public bool playOnEnable = true;
        public UnityEvent onFinished = new UnityEvent();

        private RawImage image;
        private AudioSource source;
        private Coroutine playback;
        private const int FrameCount = 12;
        private AtlasFrameBlender frameBlender;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            source.pitch = 1;
            image.raycastTarget = false;
            frameBlender = new AtlasFrameBlender(image);
        }

        private void OnEnable()
        {
            if (playOnEnable) Play();
        }

        // May also be invoked by an initial button to unlock browser audio.
        public void Play()
        {
            if (playback != null) StopCoroutine(playback);
            source.Stop();
            playback = StartCoroutine(PlayRoutine());
        }

        private IEnumerator PlayRoutine()
        {
            if (sheet == null || appearanceSound == null)
            {
                Debug.LogError("Assign the title sheet and appearance audio.", this);
                playback = null;
                yield break;
            }

            image.texture = sheet;
            image.enabled = false;
            if (appearanceSound.loadState == AudioDataLoadState.Unloaded)
                appearanceSound.LoadAudioData();
            while (appearanceSound.loadState == AudioDataLoadState.Loading)
                yield return null;
            if (appearanceSound.loadState != AudioDataLoadState.Loaded)
            {
                Debug.LogError("The title audio could not be loaded.", this);
                playback = null;
                yield break;
            }

            source.clip = appearanceSound;
            source.pitch = 1;
            double duration = (double)appearanceSound.samples / appearanceSound.frequency;
            if (duration <= 0)
            {
                Debug.LogError("The title audio has no playable duration.", this);
                playback = null;
                yield break;
            }
            double start = AudioSettings.dspTime + 0.1;
            source.PlayScheduled(start);
            while (AudioSettings.dspTime < start) yield return null;

            image.enabled = true;
            while (AudioSettings.dspTime - start < duration)
            {
                double elapsed = AudioSettings.dspTime - start;
                // 12 equal frame intervals; keep the last frame after completion.
                double position = elapsed / duration * FrameCount;
                int frame = Mathf.Clamp((int)position, 0, FrameCount - 1);
                ShowFrame(frame, (float)(position - System.Math.Floor(position)));
                yield return null;
            }
            ShowFrame(FrameCount - 1);
            playback = null;
            onFinished.Invoke();
        }

        private void ShowFrame(int frame, float weight = 0)
        {
            frameBlender.SetFrames(FrameRect(frame), FrameRect(Mathf.Min(frame + 1, FrameCount - 1)), weight);
        }

        private static Rect FrameRect(int frame)
        {
            int column = frame % 2;
            int row = frame / 2;
            return new Rect(column * 0.5f, 1f - (row + 1) / 6f, 0.5f, 1f / 6f);
        }
        private void OnDestroy() { frameBlender?.Dispose(); }

        private void OnDisable()
        {
            if (playback != null) StopCoroutine(playback);
            playback = null;
            if (source != null) source.Stop();
        }
    }
}
