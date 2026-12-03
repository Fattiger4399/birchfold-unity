using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sin.BattleVfx
{
    public sealed class SurfaceStamp : MonoBehaviour
    {
        static readonly System.Random variation = new System.Random(3617);
        SurfacePresentationSO profile;
        DecalProjector projector;
        float age;

        public static SurfaceStamp Spawn(SurfacePresentationSO profile, Transform parent, Vector3 point, Vector3 normal, float diameter = 0, bool persistent = false)
        {
            if (!profile || !profile.decalMaterial || normal.sqrMagnitude < .000001f) return null;
            if (diameter <= 0) diameter = profile.diameter;
            normal.Normalize();
            var go = new GameObject(profile.kind + " stamp");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var twist = Quaternion.AngleAxis((float)variation.NextDouble() * 360f, normal);
            go.transform.SetPositionAndRotation(point, twist * Quaternion.FromToRotation(Vector3.forward, -normal));
            var stamp = go.AddComponent<SurfaceStamp>();
            stamp.profile = profile;
            var decal = stamp.projector = go.AddComponent<DecalProjector>();
            decal.material = profile.decalMaterial;
            decal.uvBias = new Vector2((float)variation.NextDouble(), (float)variation.NextDouble());
            decal.size = new Vector3(diameter, diameter, .35f);
            decal.pivot = Vector3.zero;
            stamp.enabled = !persistent;
            go.SetActive(true);
            if (!profile.edgeMaterial) return stamp;
            for (int i = 0; i < 4; i++)
            {
                float a = (i + (float)variation.NextDouble()) * Mathf.PI / 2;
                var radial = go.transform.right * Mathf.Cos(a) + go.transform.up * Mathf.Sin(a);
                float radius = Mathf.Lerp(.28f, .43f, (float)variation.NextDouble()) * diameter;
                SpellParticles.Burst(point + radial * radius + normal * .04f,
                    (radial + normal).normalized, profile.edgeColor, profile.particlesPerTuft, profile.edgeMaterial);
            }
            return stamp;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= profile.lifetime) { Destroy(gameObject); return; }
            if (age > profile.lifetime * .7f) projector.fadeFactor = (1f - age / profile.lifetime) / .3f;
        }
    }
}
