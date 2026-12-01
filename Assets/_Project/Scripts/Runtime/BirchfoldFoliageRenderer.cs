using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Birchfold
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BirchfoldFoliageRenderer : MonoBehaviour
    {
        public const int BinaryVersion = 0x31474642; // BFG1: original nine Blender float32 values per row.
        const int MaxBatch = 511, TriangleBudget = 3200000;
        [SerializeField] TextAsset instances;
        [SerializeField] GameObject[] sources;
        [SerializeField] Mesh[] distantMeshes;
        [Serializable]
        public struct LightingPrototype
        {
            public GameObject source;
            public Mesh near, distant;
            public Material[] materials;
        }
        [SerializeField, HideInInspector] LightingPrototype[] lighting;
        public bool GroundcoverLightingInstalled => lighting != null && lighting.Length != 0;
        public IReadOnlyList<GameObject> Sources => sources;
        public IReadOnlyList<Mesh> DistantSources => distantMeshes;
        public IReadOnlyList<LightingPrototype> GroundcoverLighting => lighting;
        [SerializeField] bool castShadows = false;
        [SerializeField] bool receiveShadows = true;
        [SerializeField, HideInInspector] RectInt habitat;
        [SerializeField, HideInInspector] byte[] retention;
        [SerializeField, HideInInspector] Vector3[] grassVerge, fernVerge;
        [SerializeField, HideInInspector] Material grassMaterial, fernMaterial;
        public bool DensityInstalled => retention != null && retention.Length != 0;

        sealed class Prototype
        {
            public Mesh mesh, distant;
            public Material[] materials;
            public int triangles, distantTriangles;
            public bool grassFern;
        }
        sealed class Cell
        {
            public Bounds bounds, world;
            public Matrix4x4[] matrices;
            public Prototype prototype;
            public int requested;
            public bool distant;
        }
        List<Cell> cells;
        readonly Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly HashSet<Material> materials = new HashSet<Material>();
        readonly Plane[] planes = new Plane[6];
        readonly Matrix4x4[] moved = new Matrix4x4[MaxBatch];
        int total;
        bool renderFailed;

        public int InstanceCount { get { Load(); return total; } }
        public int GrassFernCount => CountFor("Asset_Forest_Grass") + CountFor("Asset_Fern_Cluster");
        public int CountFor(string assetName) { Load(); return counts.TryGetValue(assetName, out int n) ? n : 0; }
        public IEnumerable<Material> Materials { get { Load(); return materials; } }
        public int LastSubmittedCount { get; private set; }
        public int LastCameraId { get; private set; }
        public int LastGrassFernSubmittedCount { get; private set; }
        public int LastDrawCallCount { get; private set; }
        int effectiveGrassFern;
        public int EffectiveGrassFernCount { get { Load(); return effectiveGrassFern; } }
        public static bool IsGrassFern(string name) => name == "Asset_Forest_Grass" || name == "Asset_Fern_Cluster";
        public static Vector2Int CellAt(float east,float north) => new(Mathf.FloorToInt(east/20), Mathf.FloorToInt(north/20));

        public void Configure(TextAsset data, GameObject[] prefabs, Mesh[] lods)
        {
            instances = data; sources = prefabs; distantMeshes = lods; lighting = null; Invalidate(); Load();
        }
        public void InstallGroundcoverLighting(LightingPrototype[] value)
        {
            if (value == null || value.Length != sources.Length) throw new ArgumentException("Missing groundcover lighting prototypes");
            lighting = value; Invalidate();
        }
        public void InstallDensity(RectInt area, byte[] chances, Vector3[] vergeGrass, Vector3[] vergeFern, Material grass, Material fern)
        {
            if (area.width <= 0 || area.height <= 0 || chances?.Length != checked(area.width * area.height) ||
                vergeGrass == null || vergeFern == null || !grass || !fern) throw new ArgumentException("Incomplete foliage habitat");
            habitat = area; retention = chances; grassVerge = vergeGrass; fernVerge = vergeFern; grassMaterial = grass; fernMaterial = fern;
            Invalidate(); Load();
        }
        void Invalidate() { cells = null; renderFailed = false; }
        void OnValidate() => Invalidate();
        void OnEnable() { Invalidate(); RenderPipelineManager.beginCameraRendering += BeginCamera; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= BeginCamera; }

        public static Bounds TransformBounds(Matrix4x4 m, Bounds b)
        {
            var e = b.extents;
            var size = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                                   Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                                   Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            return new Bounds(m.MultiplyPoint3x4(b.center), 2 * size);
        }

        static int Triangles(Mesh m)
        {
            int totalIndices = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (m.GetTopology(s) != MeshTopology.Triangles) throw new InvalidDataException("Not a triangle mesh: " + m.name);
                totalIndices = checked(totalIndices + (int)m.GetIndexCount(s));
            }
            if (totalIndices == 0) throw new InvalidDataException("Empty foliage mesh: " + m.name);
            return totalIndices / 3;
        }

        void Load()
        {
            if (cells != null) return;
            if (!instances || sources == null || distantMeshes?.Length != sources.Length) throw new InvalidDataException("Missing GN data or prototype references");
            bool density = DensityInstalled;
            if (density && (!grassMaterial || !fernMaterial || grassVerge == null || fernVerge == null || habitat.width <= 0 || habitat.height <= 0 || retention.Length != checked(habitat.width * habitat.height)))
                throw new InvalidDataException("Damaged groundcover density map or material binding");
            var result = new List<Cell>(); counts.Clear(); materials.Clear(); total = effectiveGrassFern = 0;
            using var stream = new MemoryStream(instances.bytes, false);
            using var r = new BinaryReader(stream);
            if (r.ReadInt32() != BinaryVersion || r.ReadInt32() != sources.Length) throw new InvalidDataException("GN binary header mismatch");
            for (int i = 0; i < sources.Length; i++)
            {
                string name = r.ReadString(); int nCells = r.ReadInt32(); var source = sources[i];
                if (!source || source.name != name || nCells <= 0 || counts.ContainsKey(name)) throw new InvalidDataException("GN prototype mismatch: " + name);
                // Stage 7 flattens each FBX to exactly one mesh, not necessarily on the prefab root.
                var filters = source.GetComponentsInChildren<MeshFilter>();
                if (filters.Length != 1 || !filters[0].sharedMesh || !filters[0].TryGetComponent<MeshRenderer>(out var renderer)) throw new InvalidDataException("Expected one renderable GN mesh: " + name);
                var p = new Prototype { mesh = filters[0].sharedMesh, distant = distantMeshes[i], materials = renderer.sharedMaterials, grassFern = IsGrassFern(name) };
                if (GroundcoverLightingInstalled)
                {
                    if (lighting.Length != sources.Length || lighting[i].source != source || !lighting[i].near ||
                        (bool)lighting[i].distant != (bool)p.distant || lighting[i].materials == null)
                        throw new InvalidDataException("Invalid groundcover lighting binding: " + name);
                    p.mesh = lighting[i].near; p.distant = lighting[i].distant; p.materials = lighting[i].materials;
                }
                bool clumped = density && p.grassFern;
                if (clumped) p.materials = new[] { name == "Asset_Forest_Grass" ? grassMaterial : fernMaterial };
                if (p.materials.Length != p.mesh.subMeshCount || (p.distant && p.distant.subMeshCount != p.materials.Length)) throw new InvalidDataException("GN submesh/material mismatch: " + name);
                foreach (var mat in p.materials)
                {
                    if (!mat || !mat.enableInstancing) throw new InvalidDataException("Missing or non-instanced material: " + name);
                    materials.Add(mat);
                }
                p.triangles = Triangles(p.mesh); p.distantTriangles = p.distant ? Triangles(p.distant) : 0;
                var local = source.transform.worldToLocalMatrix * filters[0].transform.localToWorldMatrix;
                Bounds meshBounds = p.mesh.bounds; if (p.distant) meshBounds.Encapsulate(p.distant.bounds);
                int groupCount = 0; var random = new System.Random(2357 + i);
                void FinishCell(Matrix4x4[] matrices, int used)
                {
                    if (used == 0) return;
                    if (used < matrices.Length) Array.Resize(ref matrices, used);
                    var cell = new Cell { matrices = matrices, prototype = p, bounds = TransformBounds(matrices[0], meshBounds) };
                    for (int k = 1; k < used; k++) cell.bounds.Encapsulate(TransformBounds(matrices[k], meshBounds));
                    result.Add(cell);
                    if (p.grassFern) effectiveGrassFern = checked(effectiveGrassFern + used);
                }
                for (int c = 0; c < nCells; c++)
                {
                    int n = r.ReadInt32();
                    if (n <= 0 || n > (stream.Length - stream.Position) / 36) throw new InvalidDataException("Truncated GN cell: " + name);
                    var matrices = new Matrix4x4[n]; int used = 0;
                    for (int k = 0; k < n; k++)
                    {
                        float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), rx = r.ReadSingle(), ry = r.ReadSingle(), rz = r.ReadSingle();
                        float sx = r.ReadSingle(), sy = r.ReadSingle(), sz = r.ReadSingle(), scale = 1;
                        if (clumped)
                        {
                            int u = Mathf.Clamp(Mathf.FloorToInt(x) - habitat.xMin, 0, habitat.width-1);
                            int v = Mathf.Clamp(Mathf.FloorToInt(y) - habitat.yMin, 0, habitat.height-1);
                            scale = Mathf.Lerp(1.35f, 1.75f, (float)random.NextDouble());
                            if (random.Next(255) >= retention[v * habitat.width + u]) continue;
                        }
                        matrices[used++] = BirchfoldSpace.TRS(x,y,z,rx,ry,rz,sx*scale,sy*scale,sz*scale) * local;
                    }
                    FinishCell(matrices, used); groupCount = checked(groupCount + n);
                }
                if (clumped)
                {
                    // Supplemental tufts cover verges inside the original GN eaves exclusion. Keep them spatially culled too.
                    var verge = name == "Asset_Forest_Grass" ? grassVerge : fernVerge;
                    foreach (var chunk in verge.GroupBy(v => CellAt(v.x,v.z)))
                    {
                        var rows = chunk.OrderBy(_ => random.Next()).Select(v => Matrix4x4.TRS(v, Quaternion.AngleAxis(360 * (float)random.NextDouble(), Vector3.up),
                            Vector3.one * Mathf.Lerp(1.35f, 1.75f, (float)random.NextDouble())) * local).ToArray();
                        FinishCell(rows, rows.Length);
                    }
                }
                counts.Add(name, groupCount); total = checked(total + groupCount);
            }
            if (stream.Position != stream.Length) throw new InvalidDataException("Trailing GN records");
            cells = result;
        }

        void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (!instances || renderFailed || (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) || (camera.cullingMask & (1 << gameObject.layer)) == 0) return;
            try { Submit(camera); }
            catch (Exception e) { renderFailed = true; LastCameraId = 0; Debug.LogException(e, this); }
        }

        void Submit(Camera cam)
        {
            LastSubmittedCount = LastGrassFernSubmittedCount = LastDrawCallCount = 0; LastCameraId = cam.GetInstanceID(); Load();
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            var owner = transform.localToWorldMatrix; bool stationary = owner.isIdentity;
            float focalPixels = .5f * Mathf.Max(1, cam.pixelHeight);
            focalPixels /= cam.orthographic ? Mathf.Max(.001f, cam.orthographicSize) : Mathf.Tan(.5f * cam.fieldOfView * Mathf.Deg2Rad);
            double requestedTriangles = 0;
            foreach (var cell in cells)
            {
                cell.world = stationary ? cell.bounds : TransformBounds(owner, cell.bounds);
                cell.requested = 0;
                if (!GeometryUtility.TestPlanesAABB(planes, cell.world)) continue;
                float pixelsPerMetre = cam.orthographic ? focalPixels : focalPixels / Mathf.Sqrt(Mathf.Max(1f, cell.world.SqrDistance(cam.transform.position)));
                var p = cell.prototype;
                cell.distant = p.distant && pixelsPerMetre < 42f;
                // Keep every grass/fern placement at distance; thin tiny pebbles/sedge deterministically first.
                float density = p.distant ? 1f : Mathf.Clamp(pixelsPerMetre / 22f, .05f, 1f);
                cell.requested = Mathf.CeilToInt(cell.matrices.Length * density);
                requestedTriangles += (double)cell.requested * (cell.distant ? p.distantTriangles : p.triangles);
            }
            double densityLimit = Math.Min(1.0, TriangleBudget / Math.Max(1.0, requestedTriangles));
            foreach (var cell in cells)
            {
                int count = (int)(cell.requested * densityLimit);
                if (count == 0) continue;
                var p = cell.prototype; var mesh = cell.distant ? p.distant : p.mesh;
                for (int start = 0; start < count; start += MaxBatch)
                {
                    int batch = Math.Min(MaxBatch, count - start);
                    if (!stationary) for (int j = 0; j < batch; j++) moved[j] = owner * cell.matrices[start + j];
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        bool groundcoverShadows = DensityInstalled && p.grassFern;
                        var rp = new RenderParams(p.materials[s]) { camera = cam, worldBounds = cell.world, layer = gameObject.layer, renderingLayerMask = 1, instanceID = gameObject.GetInstanceID(),
                            shadowCastingMode = (castShadows || groundcoverShadows) ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = this.receiveShadows || groundcoverShadows,
                            lightProbeUsage = LightProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.ForceNoMotion };
                        Graphics.RenderMeshInstanced(rp, mesh, s, stationary ? cell.matrices : moved, batch, stationary ? start : 0);
                        LastDrawCallCount++;
                    }
                }
                LastSubmittedCount += count;
                if (p.grassFern) LastGrassFernSubmittedCount += count;
            }
        }
    }
}
