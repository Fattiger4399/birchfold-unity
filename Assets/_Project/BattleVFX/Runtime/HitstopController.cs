using UnityEngine;

namespace Sin.BattleVfx
{
    public sealed class HitstopController : MonoBehaviour
    {
        static HitstopController owner;
        public static bool IsHolding => owner != null;
        float previous, heldScale, remaining;
        int requestFrame;

        public void Request(int milliseconds)
        {
            if (!isActiveAndEnabled) return;
            if (owner && owner != this) { owner.Request(milliseconds); return; }
            if (!owner)
            {
                if (Time.timeScale <= 0) return;
                owner = this;
                previous = Time.timeScale;
                Time.timeScale = heldScale = Mathf.Min(previous, .001f);
            }
            remaining = Mathf.Max(remaining, Mathf.Clamp(milliseconds, 60, 90) * .001f);
            requestFrame = Time.frameCount;
        }

        void Update()
        {
            if (owner != this || Time.frameCount == requestFrame) return;
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0 || Time.timeScale != heldScale) Release();
        }

        void OnDisable() => Release();
        void Release()
        {
            if (owner != this) return;
            // A separate pause or slow-motion system may have taken ownership since impact.
            if (Time.timeScale == heldScale) Time.timeScale = previous;
            owner = null;
            remaining = 0;
        }
    }
}
