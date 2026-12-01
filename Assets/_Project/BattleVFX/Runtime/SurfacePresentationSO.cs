using UnityEngine;

namespace Sin.BattleVfx
{
    public enum SurfaceKind { Water, Fire, ElectrifiedWater, PurpleOoze, DryWheat, SteamCloud }

    [CreateAssetMenu(menuName = "Sin/VFX/Surface Presentation")]
    public sealed class SurfacePresentationSO : ScriptableObject
    {
        public SurfaceKind kind;
        public Material decalMaterial;
        [Min(.1f)] public float diameter = 3.6f;
        [Min(.1f)] public float lifetime = 3.2f;
        [Header("Edge particles")]
        public Material edgeMaterial;
        public Color edgeColor = Color.white;
        [Range(1, 6)] public int particlesPerTuft = 2;
    }
}
