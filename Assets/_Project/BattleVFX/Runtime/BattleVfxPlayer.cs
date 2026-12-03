using System;
using System.Collections;
using System.Collections.Generic;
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
            var anchors = (Transform[])targets.Clone();
            Fly(skill, origin, points, i => ShowImpact(skill, points[i], anchors[i]));
            return true;
        }

        // Arrival is visual only. The caller decides which targets really hit and when rule-owned surfaces change.
        public SpellVisual Fly(SkillPresentationSO skill, Vector3 origin, Vector3[] points, Action<int> arrived,
            SpellKind? variant = null, float? channelLength = null)
        {
            if (!isActiveAndEnabled || !skill || !skill.prefab || points == null || points.Length == 0) return null;
            var spell = Instantiate(skill.prefab, origin, Quaternion.identity, transform);
            spell.StartCoroutine(RunFlight(spell,Sequence(spell, skill, origin, points, arrived, variant, channelLength)));
            return spell;
        }

        static IEnumerator RunFlight(SpellVisual spell, IEnumerator sequence)
        {
            // A failure in a nested Unity coroutine otherwise strands a waiter on an arrival that never fires.
            var stack = new Stack<IEnumerator>(); stack.Push(sequence);
            try {
                while (stack.Count > 0) {
                    object next;
                    try {
                        var step = stack.Peek();
                        if (!step.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                        next = step.Current;
                    } catch (Exception ex) { Debug.LogException(ex,spell); yield break; }
                    if (next is IEnumerator child && !(next is CustomYieldInstruction)) stack.Push(child); else yield return next;
                }
                spell.Completed = true;
            } finally {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                if (spell) Destroy(spell.gameObject);
            }
        }

        IEnumerator Sequence(SpellVisual spell, SkillPresentationSO skill, Vector3 origin, Vector3[] points, Action<int> arrived, SpellKind? variant, float? channelLength)
        {
            if (variant == SpellKind.DetonationWave) { yield return spell.Detonate(points[0], skill); yield break; }
            if (variant == SpellKind.Strike) { yield return spell.Travel(origin,points,skill,arrived,variant); yield break; }
            var guide = new GameObject("Anticipation");
            guide.transform.SetParent(spell.transform, false);
            var surface = registry.Surface(skill.surface);
            var ground = Ground(points[0], out var hit) ? hit.point : points[0];
            guide.AddComponent<GroundAimIndicator>().Draw(skill.aim, origin, points[0], ground,
                surface ? surface.diameter * .5f : 1.5f, spell.effectMaterial, skill.lightColor, channelLength:channelLength ?? 12f);
            if (skill.anticipationSeconds > 0) yield return new WaitForSeconds(skill.anticipationSeconds);
            guide.SetActive(false);
            yield return spell.Travel(origin, points, skill, arrived, variant, channelLength);
        }

        public void ShowImpact(SkillPresentationSO skill, Vector3 point, Transform target = null, bool combat = false)
        {
            if (!skill) return;
            if (target)
                foreach (var flash in target.GetComponentsInChildren<HitFlashController>()) flash.Pulse(combat ? Color.white : skill.lightColor);
            GetComponent<HitstopController>().Request(skill.hitstopMs);
            DynamicLightFlash.Spawn(transform, point + Vector3.up * .4f, skill);
            CameraPulse?.Invoke(skill.cameraDirection, skill.cameraStrength);
            if (!combat) Stamp(skill.surface, point);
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
