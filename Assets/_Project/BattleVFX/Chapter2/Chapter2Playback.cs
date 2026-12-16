using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sin.BattleVfx.Chapter2
{
    // Local +Z follows the flood. Place the root at the impact point.
    public sealed class Chapter2Playback : MonoBehaviour
    {
        public MeshRenderer motes;
        public float duration;
        public bool loop;
        public DecalProjector expandingDecal;
        public float decalStart, expansionTime, diameter;
        public Transform bottle;
        public LineRenderer trail;
        public Vector3 launchOffset = new Vector3(-3.4f, 1.1f, 0);
        public const float FlaskImpact = .72f;
        static readonly int Age = Shader.PropertyToID("_EffectAge");
        MaterialPropertyBlock properties;
        float age;

        void OnEnable() { age = 0; Sample(0); }
        void Update()
        {
            age += Time.deltaTime;
            if (!loop && age >= duration) { Destroy(gameObject); return; }
            Sample(loop ? Mathf.Repeat(age, duration) : age);
        }

        Vector3 Arc(float progress) =>
            Vector3.Lerp(launchOffset, Vector3.up * .12f, progress)
            + Vector3.up * (6.4f * progress * (1 - progress));

        // Used by the sandbox to photograph the same timeline that plays in combat.
        public void Sample(float seconds)
        {
            if (motes)
            {
                properties ??= new MaterialPropertyBlock();
                properties.SetFloat(Age, seconds);
                motes.SetPropertyBlock(properties);
            }
            if (expandingDecal)
            {
                float u = Mathf.Clamp01((seconds - decalStart) / expansionTime);
                expandingDecal.enabled = u > 0;
                float width = Mathf.Max(.01f, diameter * (1 - (1-u)*(1-u)));
                expandingDecal.size = new Vector3(width, width, .6f);
                expandingDecal.fadeFactor = Mathf.Clamp01((duration - seconds) / .32f);
            }
            if (!bottle) return;
            float flight = Mathf.Clamp01(seconds / FlaskImpact);
            bottle.gameObject.SetActive(seconds < FlaskImpact);
            bottle.localPosition = Arc(flight);
            bottle.localRotation = Quaternion.Euler(12, 0, -70 + flight * 320);
            trail.enabled = seconds > 0 && seconds < FlaskImpact + .19f;
            for (int i = 0; i < trail.positionCount; i++)
            {
                float sampleTime = seconds - .19f * (1 - i / (float)(trail.positionCount-1));
                trail.SetPosition(i, Arc(Mathf.Clamp01(sampleTime / FlaskImpact)));
            }
        }
    }
}
