using System;
using UnityEngine;

namespace Sin.BattleVfx
{
    [CreateAssetMenu(menuName = "Sin/VFX/Presentation Registry")]
    public sealed class PresentationRegistrySO : ScriptableObject
    {
        public SkillPresentationSO[] skills = Array.Empty<SkillPresentationSO>();
        public SurfacePresentationSO[] surfaces = Array.Empty<SurfacePresentationSO>();

        public SkillPresentationSO Skill(string id)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (var skill in skills)
                    if (skill && string.Equals(id, skill.presentationId, StringComparison.Ordinal)) return skill;
            return null;
        }

        public SurfacePresentationSO Surface(SurfaceKind kind)
        {
            foreach (var surface in surfaces)
                if (surface && surface.kind == kind) return surface;
            return null;
        }
    }
}
