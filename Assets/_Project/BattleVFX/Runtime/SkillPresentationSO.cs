using UnityEngine;

namespace Sin.BattleVfx
{
    [CreateAssetMenu(menuName = "Sin/VFX/Skill Presentation")]
    public sealed class SkillPresentationSO : ScriptableObject
    {
        public string presentationId;
        public SpellVisual prefab;
        public SurfaceKind surface;
        public AimShape aim;
        [Tooltip("End the visual at the ground below each target anchor.")]
        public bool groundImpact;
        [Header("Anticipation")]
        [Min(0)] public float anticipationSeconds = .24f;
        [Header("Travel")]
        [Min(.01f)] public float travelSeconds = .55f;
        [Tooltip("Relative speed, not distance. Negative values contribute no motion.")]
        public AnimationCurve speedCurve = AnimationCurve.Linear(0, .65f, 1, 1.35f);
        [Header("Impact")]
        [Range(60, 90)] public int hitstopMs = 80;
        [ColorUsage(false, true)] public Color lightColor = Color.white;
        [Min(0)] public float lightIntensity = 8f;
        [Min(.01f)] public float lightRange = 5f;
        public AnimationCurve lightDecay = new AnimationCurve(
            new Keyframe(0, 1, -4, -4), new Keyframe(.25f, .36f, -1.5f, -1.5f),
            new Keyframe(.5f, .12f, -.6f, -.6f), new Keyframe(1, 0, -.08f, 0));
        [Tooltip("Camera rig local direction")]
        public Vector3 cameraDirection = new Vector3(.3f, .1f, -1);
        [Min(0)] public float cameraStrength = .16f;
        [Header("Aftermath")]
        [Range(.12f, .18f)] public float aftermathDelay = .15f;

        const int Steps = 64;
        [System.NonSerialized] float[] distance;
        void OnValidate() => distance = null;

        public float TravelProgress(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            if (distance == null)
            {
                var integral = new float[Steps + 1];
                float last = Speed(0);
                for (int i = 1; i <= Steps; i++)
                {
                    float next = Speed(i / (float)Steps);
                    integral[i] = integral[i - 1] + (last + next) * .5f;
                    last = next;
                }
                distance = integral;
            }
            if (distance[Steps] <= Mathf.Epsilon) return t;
            int j = Mathf.Min((int)(t * Steps), Steps - 1);
            return Mathf.Lerp(distance[j], distance[j + 1], t * Steps - j) / distance[Steps];
        }

        float Speed(float t) => speedCurve == null ? 1 : Mathf.Max(0, speedCurve.Evaluate(t));
    }
}
