using UnityEngine;

namespace Sin.BattleVfx
{
    [RequireComponent(typeof(Renderer))]
    public sealed class HitFlashController : MonoBehaviour
    {
        static readonly int Flash = Shader.PropertyToID("_HitFlash"), Tint = Shader.PropertyToID("_FlashColor");
        Renderer target;
        MaterialPropertyBlock block;
        float remaining;

        void Awake() { target = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }
        public void Pulse(Color color)
        {
            if (!isActiveAndEnabled) return;
            remaining = .08f;
            target.GetPropertyBlock(block);
            block.SetColor(Tint, color);
            block.SetFloat(Flash, 1);
            target.SetPropertyBlock(block);
        }

        void Update()
        {
            if (remaining <= 0) return;
            remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
            SetAmount(remaining / .08f);
        }

        void OnDisable() { if (remaining > 0) { remaining = 0; SetAmount(0); } }
        void SetAmount(float value)
        {
            target.GetPropertyBlock(block);
            block.SetFloat(Flash, value);
            target.SetPropertyBlock(block);
        }
    }
}
