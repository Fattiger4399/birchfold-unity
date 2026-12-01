using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sin.BattleVfx
{
    // One dynamic quad mesh per material. The kind numbers are the SpellFX shader's vertex contract.
    public sealed class SpellParticles : MonoBehaviour
    {
        internal enum Kind { Smoke = 3, Flame, Spark, Mist, Drop, Flash, Cracks, Ash, Void, Miasma }
        const int Capacity = 512;
        static readonly Dictionary<Material, SpellParticles> batches = new Dictionary<Material, SpellParticles>();

        struct Particle
        {
            public Vector3 center, velocity;
            public Color color;
            public float birth, lastStep, life, radius, growth, gravity, stretch, seed;
            public Kind kind;
            public int bounces;
        }
        struct Vertex
        {
            public Vector3 center;
            public Color color;
            public Vector4 uvSize, detail;
            public Vector3 velocity;
        }

        readonly Particle[] live = new Particle[Capacity];
        readonly Vertex[] vertices = new Vertex[Capacity * 4];
        readonly System.Random random = new System.Random(2718);
        Mesh mesh;
        Material shared;
        int count;

        public static void Burst(Vector3 position, Vector3 axis, Color color, int count, Material material)
        {
            Scatter(position, axis, color, count, material, 1.25f, .043f, .48f, 2.5f, stretch: 1.4f, kind: Kind.Drop);
        }

        internal static void Scatter(Vector3 position, Vector3 axis, Color color, int count, Material material,
            float speed, float radius, float lifetime, float gravity = 0f, float growth = 0f, float stretch = 1f,
            float spread = .85f, Kind kind = Kind.Flame, int bounces = 0)
        {
            if (!material || count <= 0) return;
            if (!batches.TryGetValue(material, out var batch) || !batch)
            {
                batch = new GameObject("Spell motes").AddComponent<SpellParticles>();
                batch.Initialize(material);
                batches[material] = batch;
            }
            axis = axis.sqrMagnitude > .00001f ? axis.normalized : Vector3.up;
            int emit = Mathf.Min(count, Capacity - batch.count);
            bool realtime = Realtime(kind);
            float now = realtime ? Time.unscaledTime : Time.time;
            for (int i = 0; i < emit; ++i)
            {
                float y = batch.Range(-1f, 1f), a = batch.Range(0, Mathf.PI * 2);
                float r = Mathf.Sqrt(1f-y*y);
                var jitter = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 v = (axis + jitter * spread) * (speed * batch.Range(.7f, 1.25f));
                if (bounces > 0) v.y = Mathf.Abs(v.y) * .64f + 1.4f;
                if (kind == Kind.Smoke || kind == Kind.Mist) v.y = Mathf.Abs(v.y);
                if (kind == Kind.Miasma) v.y = batch.Range(.06f, .26f);
                batch.live[batch.count++] = new Particle {
                    center = position, velocity = v, birth = now, lastStep = now, kind = kind, bounces = bounces,
                    life = lifetime * (realtime ? 1 : batch.Range(.85f,1.16f)), color = color,
                    radius = radius * batch.Range(.83f,1.16f), growth = growth, gravity = gravity, stretch = stretch,
                    seed = batch.Range(0,1)
                };
            }
        }
        static bool Realtime(Kind kind) => kind == Kind.Flash || kind == Kind.Void || kind == Kind.Cracks;
        float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());

        void Initialize(Material material)
        {
            shared = material;
            mesh = new Mesh { name = "Spell motes / HDR" };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(vertices.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 3));
            var indices = new ushort[Capacity * 6];
            for (int i = 0; i < Capacity; ++i)
            {
                int v = i * 4, n = i * 6;
                indices[n] = indices[n + 3] = (ushort)v;
                indices[n + 1] = (ushort)(v + 1);
                indices[n + 2] = indices[n + 4] = (ushort)(v + 2);
                indices[n + 5] = (ushort)(v + 3);
            }
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length);
            mesh.subMeshCount = 1;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void LateUpdate()
        {
            float scaled = Time.time, real = Time.unscaledTime;
            var bounds = new Bounds();
            int used = 0;
            for (int i = 0; i < count;)
            {
                ref Particle p = ref live[i];
                float now = Realtime(p.kind) ? real : scaled;
                float age = now - p.birth, dt = now - p.lastStep;
                if (age >= p.life) { live[i] = live[--count]; continue; }
                p.lastStep = now;
                Vector3 next = p.center + p.velocity * dt + Vector3.down * (.5f * p.gravity * dt * dt);
                p.velocity.y -= p.gravity * dt;
                // Only ballistic embers need physics. Sweep the full frame's travel so hitstop/hitches cannot tunnel.
                if (p.bounces != 0 && p.velocity.y < 0 && Physics.Linecast(p.center, next, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (p.bounces < 0) { live[i] = live[--count]; continue; }
                    next = hit.point + hit.normal * .015f;
                    p.velocity = Vector3.Reflect(p.velocity, hit.normal) * .48f;
                    if (--p.bounces == 0) p.bounces = -1;
                }
                p.center = next;
                float t = age / p.life, rx = p.radius * Mathf.Max(.01f, 1f+p.growth*t), ry = rx * p.stretch;
                float extent = rx + ry;
                var pb = new Bounds(next, Vector3.one * (extent * 2));
                if (used == 0) bounds = pb; else bounds.Encapsulate(pb);
                Color c = p.color;
                c.a *= 1f-t*t;
                for (int j = 0; j < 4; j++)
                    vertices[used++] = new Vertex { center = next, color = c,
                        uvSize = new Vector4(j == 1 || j == 2 ? 1 : 0, j >= 2 ? 1 : 0, rx, ry),
                        detail = new Vector4((int)p.kind,t,p.seed,0), velocity = p.velocity };
                ++i;
            }
            if (count == 0)
            {
                if (shared) batches.Remove(shared);
                Destroy(gameObject);
                return;
            }
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferData(vertices, 0, 0, used, 0, flags);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6) { bounds = bounds, vertexCount = used }, flags);
            mesh.bounds = bounds;
        }
        void OnDestroy()
        {
            if (!ReferenceEquals(shared,null) && batches.TryGetValue(shared,out var active) && active == this) batches.Remove(shared);
            if (mesh) Destroy(mesh);
        }
    }
}
