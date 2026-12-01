using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Birchfold
{
    [DisallowMultipleComponent]
    public sealed class EnterableBuilding : MonoBehaviour
    {
        public Renderer[] roofRenderers;
        public Collider[] roofColliders;
        public BoxCollider interiorVolume;
        public Collider floor;
        public Light[] interiorLights;

        DoorInteractable door;
        const float OccupiedLightGain = 5f;
        float[] dim;
        float lightLevel;
        bool occupied, floorHovered, cut;

        void Awake()
        {
            door = GetComponent<DoorInteractable>();
            dim = Array.ConvertAll(interiorLights, light => light.intensity);
            SetLights(0);
        }

        internal bool Contains(Vector3 point)
        {
            var local = interiorVolume.transform.InverseTransformPoint(point);
            return new Bounds(interiorVolume.center, interiorVolume.size).Contains(local);
        }

        internal bool IsRoof(Collider surface) => Array.IndexOf(roofColliders, surface) >= 0;
        internal bool CanSeeFloor => Reveal(occupied, door && door.IsOpen, true);
        internal static bool Reveal(bool inside, bool open, bool overFloor) => inside || (open && overFloor);

        internal void SetOccupied(bool value) { occupied = value; Refresh(); }
        internal void SetFloorHover(bool value) { floorHovered = value; Refresh(); }

        void Refresh()
        {
            bool show = Reveal(occupied, door && door.IsOpen, floorHovered);
            if (show == cut) return;
            cut = show;
            SetRoof(show);
        }

        void SetRoof(bool hide)
        {
            foreach (var r in roofRenderers) r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var c in roofColliders) c.enabled = !hide;
        }

        void SetLights(float level)
        {
            for (int i = 0; i < interiorLights.Length; ++i)
            {
                interiorLights[i].intensity = Mathf.Lerp(dim[i], OccupiedLightGain * dim[i], level);
                interiorLights[i].enabled = true;
            }
        }

        void Update()
        {
            float next = Mathf.MoveTowards(lightLevel, cut ? 1 : 0, Time.deltaTime / .25f);
            if (next == lightLevel) return;
            SetLights(lightLevel = next);
        }

        void OnDisable()
        {
            if (dim == null) return;
            occupied = floorHovered = cut = false;
            SetRoof(false);
            SetLights(lightLevel = 0);
        }

        // Edit-mode photographs must not simulate occupancy or overwrite an artist's lighting settings.
        public IDisposable PreviewInterior() => new Preview(this);

        sealed class Preview : IDisposable
        {
            EnterableBuilding building;
            readonly ShadowCastingMode[] shadows;
            readonly bool[] collisions, lamps;
            readonly float[] intensities;

            public Preview(EnterableBuilding b)
            {
                building = b;
                shadows = Array.ConvertAll(b.roofRenderers, r => r.shadowCastingMode);
                collisions = Array.ConvertAll(b.roofColliders, c => c.enabled);
                lamps = Array.ConvertAll(b.interiorLights, light => light.enabled);
                intensities = Array.ConvertAll(b.interiorLights, light => light.intensity);
                b.SetRoof(true);
                for (int i = 0; i < lamps.Length; i++)
                {
                    b.interiorLights[i].intensity = OccupiedLightGain * (b.dim == null ? intensities[i] : b.dim[i]);
                    b.interiorLights[i].enabled = true;
                }
            }

            public void Dispose()
            {
                var b = building;
                if (!b) return;
                building = null;
                for (int i = 0; i < shadows.Length; i++) b.roofRenderers[i].shadowCastingMode = shadows[i];
                for (int i = 0; i < collisions.Length; i++) b.roofColliders[i].enabled = collisions[i];
                for (int i = 0; i < lamps.Length; i++)
                {
                    b.interiorLights[i].intensity = intensities[i];
                    b.interiorLights[i].enabled = lamps[i];
                }
            }
        }
    }
}
