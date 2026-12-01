using System;
using System.Collections.Generic;
using UnityEngine;

namespace Birchfold
{
    public sealed class InteractableClue : MonoBehaviour
    {
        [SerializeField] string clueId, title;
        [SerializeField, TextArea] string body;
        [SerializeField] Collider trigger;
        [SerializeField] Renderer[] highlight;
        [SerializeField] Vector3 approachWorld;

        public string Id => clueId;
        public string DisplayName => title;
        public string Body => body;
        public Vector3 ApproachPoint => approachWorld;
        public Collider Trigger => trigger;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        List<(Renderer renderer, int index, Material material, MaterialPropertyBlock saved)> slots;
        MaterialPropertyBlock scratch;
        bool hovered;

        public void Configure(string id, string title, string body, Collider trigger, Renderer[] highlight, Vector3 approachWorld)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
                throw new ArgumentException("Clues need a stable ID, a display title and a description.");
            if (!(trigger is BoxCollider || trigger is SphereCollider || trigger is CapsuleCollider || trigger is MeshCollider mesh && mesh.convex))
                throw new ArgumentException("Use a close-fitting primitive or convex clue collider.", nameof(trigger));
            Hover(false);
            slots = null;
            clueId = id;
            this.title = title;
            this.body = body;
            this.trigger = trigger;
            this.highlight = highlight;
            this.approachWorld = approachWorld;
        }

        public float DistanceFrom(Vector3 worldPosition) => trigger && trigger.enabled && trigger.gameObject.activeInHierarchy
            ? Vector3.Distance(worldPosition, trigger.ClosestPoint(worldPosition)) : float.PositiveInfinity;

        public void Hover(bool value)
        {
            if (value == hovered) return;
            hovered = value;
            if (slots == null) CacheSlots();
            foreach (var slot in slots)
            {
                if (!slot.renderer) continue;
                if (!value)
                {
                    slot.renderer.SetPropertyBlock(slot.saved.isEmpty ? null : slot.saved, slot.index);
                    continue;
                }
                slot.renderer.GetPropertyBlock(slot.saved, slot.index);
                // A per-slot block takes precedence over the entire renderer-wide block.
                if (slot.saved.isEmpty) slot.renderer.GetPropertyBlock(scratch);
                else slot.renderer.GetPropertyBlock(scratch, slot.index);
                var c = scratch.HasColor(BaseColor) ? scratch.GetColor(BaseColor) : slot.material.GetColor(BaseColor);
                // The imported Lit albedo tint is already white; a warm multiplier remains visible over its texture.
                scratch.SetColor(BaseColor, new Color(c.r * 1.14f + .11f, c.g * 1.06f + .06f, c.b * .9f + .02f, c.a));
                slot.renderer.SetPropertyBlock(scratch, slot.index);
            }
        }

        void CacheSlots()
        {
            scratch ??= new MaterialPropertyBlock();
            slots = new List<(Renderer, int, Material, MaterialPropertyBlock)>();
            if (highlight == null) return;
            var seen = new HashSet<Renderer>();
            foreach (var renderer in highlight)
            {
                if (!renderer || !seen.Add(renderer)) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] && materials[i].HasProperty(BaseColor))
                        slots.Add((renderer, i, materials[i], new MaterialPropertyBlock()));
            }
        }

        void OnDisable() => Hover(false);
    }
}
