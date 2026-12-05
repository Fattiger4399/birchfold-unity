using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Change the village lighting only during rendering: saving, reloading and disabling keep the authored rig intact.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class EastStreamLook : MonoBehaviour
{
    public EastStreamDaylight daylight;
    public Material cloudSky;
    Material previousSky;
    static readonly int CloudVisibility=Shader.PropertyToID("_EastStreamCloudVisibility");
    float previousVisibility;
    [HideInInspector] public Light sun;
    [HideInInspector] public UniversalRendererData sliceRenderer;
    [HideInInspector] public UniversalAdditionalCameraData[] cameras;
    [HideInInspector] public int[] originalIndices;
    [HideInInspector] public Transform[] generated;
    Quaternion rotation;
    Vector4 lightBounds;
    Color direct, s, h, g, fog;
    float power, strength, near, far;
    AmbientMode ambient;
    LightShadows shadows;
    FogMode fogMode;
    bool fogOn, temperature, applied;
    int nesting;
    bool[] switched;

    void OnEnable() { RenderPipelineManager.beginContextRendering += Begin; RenderPipelineManager.endContextRendering += End; }
    void OnDisable() { RenderPipelineManager.beginContextRendering -= Begin; RenderPipelineManager.endContextRendering -= End; Restore(); nesting = 0; }
    void Begin(ScriptableRenderContext context, List<Camera> rendering)
    {
        if (nesting++ != 0 || !sun || !daylight || !daylight.active || SceneManager.GetActiveScene() != gameObject.scene || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
        applied = true;
        if (cloudSky) {
            previousSky = RenderSettings.skybox; RenderSettings.skybox = cloudSky;
            previousVisibility=Shader.GetGlobalFloat(CloudVisibility);Shader.SetGlobalFloat(CloudVisibility,1);
        }
        rotation = sun.transform.rotation; lightBounds = sun.boundingSphereOverride; direct = sun.color; power = sun.intensity; shadows = sun.shadows; strength = sun.shadowStrength; temperature = sun.useColorTemperature;
        ambient = RenderSettings.ambientMode; s = RenderSettings.ambientSkyColor; h = RenderSettings.ambientEquatorColor; g = RenderSettings.ambientGroundColor;
        fogOn = RenderSettings.fog; fog = RenderSettings.fogColor; fogMode = RenderSettings.fogMode; near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance;
        sun.transform.rotation = Quaternion.Euler(daylight.elevation.value,daylight.azimuth.value,0); sun.color = daylight.sunlight.value; sun.useColorTemperature = false; sun.intensity = daylight.intensity.value; sun.shadows = LightShadows.Soft; sun.shadowStrength = daylight.shadowStrength.value;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = daylight.sky.value; RenderSettings.ambientEquatorColor = daylight.horizon.value; RenderSettings.ambientGroundColor = daylight.ground.value;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = daylight.fogNear.value; RenderSettings.fogEndDistance = Mathf.Max(daylight.fogNear.value+1,daylight.fogFar.value); RenderSettings.fogColor = daylight.mist.value;
        if (cloudSky) {
            RenderSettings.fogStartDistance = 75; RenderSettings.fogEndDistance = 680;
            sun.transform.rotation = Quaternion.Euler(37,115,0);
            sun.shadowStrength = .70f;
        }
        var list = urp.rendererDataList;
        if (switched == null || switched.Length != cameras.Length) switched = new bool[cameras.Length];
        for (int i = 0; i < list.Length; i++) if (list[i] == sliceRenderer) {
            for (int j = 0; j < cameras.Length; j++) {
                var c = cameras[j];
                if (!c || !rendering.Contains(c.GetComponent<Camera>()) || c.scriptableRenderer != urp.GetRenderer(originalIndices[j])) continue;
                c.SetRenderer(i); switched[j] = true;
            }
            break;
        }
    }
    void End(ScriptableRenderContext context, List<Camera> camerasInContext) { if (--nesting <= 0) { nesting = 0; Restore(); } }
    void Restore()
    {
        if (!applied) return;
        applied = false;
        if (cloudSky) { RenderSettings.skybox = previousSky; Shader.SetGlobalFloat(CloudVisibility,previousVisibility); }
        if (sun) { sun.transform.rotation = rotation; sun.color = direct; sun.intensity = power; sun.shadows = shadows; sun.shadowStrength = strength; sun.useColorTemperature = temperature; sun.boundingSphereOverride = lightBounds; }
        RenderSettings.ambientMode = ambient; RenderSettings.ambientSkyColor = s; RenderSettings.ambientEquatorColor = h; RenderSettings.ambientGroundColor = g;
        RenderSettings.fog = fogOn; RenderSettings.fogColor = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far;
        if (switched != null) for (int i = 0; i < switched.Length; i++) if (switched[i]) { if (cameras[i]) cameras[i].SetRenderer(originalIndices[i]); switched[i] = false; }
    }
}
