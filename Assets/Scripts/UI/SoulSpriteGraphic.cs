using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Uses the supplied sheet without resaving or repainting its image pixels.
    // Tight body bounds align each frame; the visual never changes the control area.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SoulSpriteGraphic : RawImage
    {
        public enum SoulState { Idle, Charge, Hurt, Shatter }
        public SoulState State { get; private set; }
        private AtlasFrameBlender blender;
        private double stateStart;
        private static readonly Rect[] Idle = {
            Source(35,63,333,326), Source(402,63,711,326), Source(791,63,1112,326),
            Source(1193,63,1502,326), Source(1582,63,1938,338), Source(2007,63,2316,338) };
        private static readonly Rect[] Charge = {
            Source(424,452,723,717,40), Source(826,452,1124,717,40),
            Source(1227,452,1525,717,40), Source(1628,452,1927,717,40) };
        private static readonly Rect[] Hurt = {
            Source(436,831,722,1107), Source(826,832,1124,1107),
            Source(1227,831,1525,1107), Source(1628,831,1915,1107), Source(46,831,332,1107) };
        private static readonly Rect[] Shatter = {
            DeathCell(189.5f), DeathCell(579.5f), DeathCell(975), DeathCell(1376),
            DeathCell(1777), DeathCell(2178), DeathCell(2568) };

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            blender = new AtlasFrameBlender(this, true);
            stateStart = Time.unscaledTimeAsDouble;
        }

        public void SetState(SoulState state)
        {
            if (State == state) return;
            State = state;
            stateStart = Time.unscaledTimeAsDouble;
        }
        public void PlayHurt() { State = SoulState.Hurt; stateStart = Time.unscaledTimeAsDouble; }
        public void PlayShatter() { State = SoulState.Shatter; stateStart = Time.unscaledTimeAsDouble; }

        private void LateUpdate()
        {
            if (blender == null || texture == null) return;
            Rect[] frames = State == SoulState.Charge ? Charge : State == SoulState.Hurt ? Hurt : State == SoulState.Shatter ? Shatter : Idle;
            double elapsed = Time.unscaledTimeAsDouble - stateStart;
            // A gentle 1.2-second heartbeat. Blending updates every display frame.
            double position = elapsed * (State == SoulState.Idle ? 5 : 8);
            bool loop = State == SoulState.Idle || State == SoulState.Charge;
            if (!loop && position >= frames.Length)
            {
                if (State == SoulState.Hurt) { SetState(SoulState.Idle); frames = Idle; position = 0; loop = true; }
                else position = frames.Length - 1;
            }
            int current = loop ? (int)(position % frames.Length) : Mathf.Min((int)position, frames.Length - 1);
            int next = loop ? (current + 1) % frames.Length : Mathf.Min(current + 1, frames.Length - 1);
            float weight = (float)(position - System.Math.Floor(position));
            blender.SetFrames(frames[current], frames[next], weight);
        }

        protected override void OnDestroy()
        {
            blender?.Dispose();
            base.OnDestroy();
        }

        private static Rect Source(float left, float top, float right, float bottom, float padding = 12)
        {
            left = Mathf.Max(0, left - padding); top = Mathf.Max(0, top - padding);
            right = Mathf.Min(2752, right + padding); bottom = Mathf.Min(1536, bottom + padding);
            return new Rect(left / 2752, 1 - bottom / 1536, (right - left) / 2752, (bottom - top) / 1536);
        }
        private static Rect DeathCell(float centerX)
        { return Source(centerX - 180, 1180, centerX + 180, 1530, 0); }
    }
}
