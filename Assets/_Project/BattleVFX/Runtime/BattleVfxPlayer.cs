using System;
using System.Collections;
using UnityEngine;

namespace Sin.BattleVfx
{
    [RequireComponent(typeof(HitstopController))]
    public sealed class BattleVfxPlayer : MonoBehaviour
    {
        public PresentationRegistrySO registry;
        public LayerMask groundMask = 1;
        // Subscribe on a dedicated camera offset rig, or leave unbound for a manual camera.
        public event Action<Vector3, float> CameraPulse;
        public event Action<string> ImpactShown;

        public bool Cast(string presentationId, Vector3 origin, params Transform[] targets)
        {
            var skill = registry ? registry.Skill(presentationId) : null;
            if (!isActiveAndEnabled || !skill || !skill.prefab || targets == null || targets.Length == 0) return false;
            var points = new Vector3[targets.Length];
            for (int i = 0; i < points.Length; i++)
            {
                if (!targets[i]) return false;
                points[i] = targets[i].position;
                if (skill.groundImpact && Ground(points[i], out var hit)) points[i] = hit.point + hit.normal * .06f;
            }
            var spell = Instantiate(skill.prefab, origin, Quaternion.identity, transform);
            spell.StartCoroutine(Sequence(spell, skill, origin, points, (Transform[])targets.Clone()));
            return true;
        }

        IEnumerator Sequence(SpellVisual spell, SkillPresentationSO skill, Vector3 origin, Vector3[] points, Transform[] targets)
        {
            try
            {
                var guide = new GameObject("Anticipation");
                guide.transform.SetParent(spell.transform, false);
                var surface = registry.Surface(skill.surface);
                var ground = Ground(points[0], out var hit) ? hit.point : points[0];
                guide.AddComponent<GroundAimIndicator>().Draw(skill.aim, origin, points[0], ground,
                    surface ? surface.diameter * .5f : 1.5f, spell.effectMaterial, skill.lightColor);
                if (skill.anticipationSeconds > 0) yield return new WaitForSeconds(skill.anticipationSeconds);
                guide.SetActive(false);
                yield return spell.Travel(origin, points, skill, i => ShowImpact(skill, points[i], targets[i]));
            }
            finally { if (spell) Destroy(spell.gameObject); }
        }

        public void ShowImpact(SkillPresentationSO skill, Vector3 point, Transform target = null)
        {
            if (!skill) return;
            if (target && target.TryGetComponent<HitFlashController>(out var flash)) flash.Pulse(skill.lightColor);
            GetComponent<HitstopController>().Request(skill.hitstopMs);
            DynamicLightFlash.Spawn(transform, point + Vector3.up * .4f, skill);
            CameraPulse?.Invoke(skill.cameraDirection, skill.cameraStrength);
            Stamp(skill.surface, point);
            ImpactShown?.Invoke(skill.presentationId);
        }

        public void Stamp(SurfaceKind kind, Vector3 aboveGround)
        {
            if (registry && Ground(aboveGround, out var hit)) SurfaceStamp.Spawn(registry.Surface(kind), transform, hit.point, hit.normal);
        }

        bool Ground(Vector3 point, out RaycastHit hit) => Physics.Raycast(point + Vector3.up * .5f, Vector3.down, out hit,
            20f, groundMask, QueryTriggerInteraction.Ignore);
    }
}
