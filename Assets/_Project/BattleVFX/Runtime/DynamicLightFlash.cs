using UnityEngine;

namespace Sin.BattleVfx
{
    public sealed class DynamicLightFlash : MonoBehaviour
    {
        const float Rise = .03f, Decay = .25f;
        Light point;
        SkillPresentationSO profile;
        float age;

        public static void Spawn(Transform parent, Vector3 position, SkillPresentationSO skill)
        {
            if (skill.lightIntensity <= 0) return;
            var go = new GameObject("Impact light");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var fx = go.AddComponent<DynamicLightFlash>();
            fx.profile = skill;
            fx.point = go.AddComponent<Light>();
            fx.point.type = LightType.Point;
            fx.point.shadows = LightShadows.None;
            fx.point.color = skill.lightColor;
            fx.point.range = skill.lightRange;
            fx.point.intensity = 0;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= Rise + Decay) { Destroy(gameObject); return; }
            float t = Mathf.Clamp01((age - Rise) / Decay);
            float envelope = age < Rise ? age / Rise : profile.lightDecay.Evaluate(t);
            point.intensity = profile.lightIntensity * Mathf.Max(0, envelope);
        }
    }
}
