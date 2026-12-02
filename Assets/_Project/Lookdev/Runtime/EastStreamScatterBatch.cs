using System;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class EastStreamScatterBatch : MonoBehaviour
{
    [Serializable] public struct Pose { public Vector3 position; public Quaternion rotation; public float scale; }
    [Serializable] public struct Part { public Mesh mesh; public Material[] materials; public Matrix4x4 toAnchor; }
    [SerializeField] string role;
    [SerializeField] Part[] parts;
    [SerializeField] Pose[] poses;
    public string Role => role;
    public int InstanceCount => poses?.Length ?? 0;
    public Part[] Parts => parts;
    public Vector3[] Anchors => Array.ConvertAll(poses, p => transform.TransformPoint(p.position));
    Matrix4x4[][] matrices;
    Matrix4x4 cachedTransform;
    Bounds worldBounds;
    readonly Plane[] planes = new Plane[6];

    public void Configure(string habitat, Part[] prototype, Pose[] localPoses)
    {
        if (localPoses.Length == 0 || localPoses.Length > 511 || prototype.Length == 0) throw new ArgumentException("Invalid stream scatter batch");
        role = habitat; parts = prototype; poses = localPoses; matrices = null;
    }
    void OnValidate() => matrices = null;
    void OnEnable() { matrices = null; RenderPipelineManager.beginCameraRendering += Draw; }
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

    void Draw(ScriptableRenderContext _, Camera camera)
    {
        if (InstanceCount == 0 || !SystemInfo.supportsInstancing || camera.cameraType == CameraType.Preview ||
            (camera.cullingMask & (1 << gameObject.layer)) == 0) return;
        var root = transform.localToWorldMatrix;
        if (matrices == null || cachedTransform != root) {
            matrices = new Matrix4x4[parts.Length][]; cachedTransform = root;
            for (int i = 0; i < parts.Length; i++) {
                matrices[i] = new Matrix4x4[poses.Length];
                for (int j = 0; j < poses.Length; j++) {
                    var p = poses[j]; var m = root * Matrix4x4.TRS(p.position, p.rotation, Vector3.one * p.scale) * parts[i].toAnchor;
                    matrices[i][j] = m; var bounds = parts[i].mesh.bounds;
                    var a = m.MultiplyVector(Vector3.right * bounds.extents.x); var b = m.MultiplyVector(Vector3.up * bounds.extents.y); var c = m.MultiplyVector(Vector3.forward * bounds.extents.z);
                    var extent = Vector3.Max(a,-a) + Vector3.Max(b,-b) + Vector3.Max(c,-c);
                    var box = new Bounds(m.MultiplyPoint3x4(bounds.center), 2 * extent);
                    if (i == 0 && j == 0) worldBounds = box; else worldBounds.Encapsulate(box);
                }
            }
            worldBounds.Expand(.15f); // Includes tip motion in the vegetation shader.
        }
        GeometryUtility.CalculateFrustumPlanes(camera,planes);
        if (!GeometryUtility.TestPlanesAABB(planes,worldBounds)) return;
        bool small = role == nameof(LookdevBiomePaletteSO.ClusterGrass) || role == nameof(LookdevBiomePaletteSO.RiverbedPebbles) || role == nameof(LookdevBiomePaletteSO.BankReeds);
        var cast = small && worldBounds.SqrDistance(camera.transform.position) > 14*14 ? ShadowCastingMode.Off : ShadowCastingMode.On;
        for (int i = 0; i < parts.Length; i++) for (int slot = 0; slot < parts[i].materials.Length; slot++) {
            var rp = new RenderParams(parts[i].materials[slot]) { camera = camera, layer = gameObject.layer, worldBounds = worldBounds,
                shadowCastingMode = cast, receiveShadows = true, lightProbeUsage = LightProbeUsage.BlendProbes };
            Graphics.RenderMeshInstanced(rp,parts[i].mesh,slot,matrices[i]);
        }
    }
}
