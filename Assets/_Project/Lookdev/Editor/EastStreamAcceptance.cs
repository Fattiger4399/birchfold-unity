#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Birchfold;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class EastStreamAcceptance
{
    [UnityTearDown] public IEnumerator Stop() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    [UnityTest, Timeout(240000)]
    public IEnumerator CompareBothViewsInVillagePlayMode()
    {
        yield return new EnterPlayMode();
        var load = EditorSceneManager.LoadSceneAsyncInPlayMode(EastStreamSlice.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
        while (!load.isDone) yield return null;
        var root = EastStreamSlice.Root(); Assert.That(root, Is.Not.Null);
        var bookmarks = root.GetComponentsInChildren<Camera>(true).OrderBy(c => c.name).ToArray();
        Assert.That(bookmarks.Length, Is.EqualTo(2)); Assert.That(bookmarks.All(c => !c.enabled && !c.CompareTag("MainCamera")));
        Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
        var probe = root.GetComponentInChildren<ReflectionProbe>(true); Assert.That(probe.customBakedTexture,Is.Not.Null);
        Assert.That(root.GetComponentInChildren<Volume>(true).sharedProfile.TryGet<SplitToning>(out _));
        foreach (var id in AssetDatabase.FindAssets("t:Shader", new[]{"Assets/_Project/Lookdev"})) {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
            Assert.That(shader.isSupported && !ShaderUtil.ShaderHasError(shader), Is.True, shader.name);
        }
        var tactical = Object.FindFirstObjectByType<BirchfoldTacticalCamera>(); Assert.That(tactical,Is.Not.Null);
        var cam = tactical.GetComponent<Camera>(); tactical.enabled = false;
        var dir = Path.GetFullPath("VerificationRenders/EastStream"); Directory.CreateDirectory(dir);
        var rt = RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        int vsync = QualitySettings.vSyncCount, fps = Application.targetFrameRate; var target = cam.targetTexture;
        bool state = root.activeSelf; var sun = RenderSettings.sun; var originalRotation = sun.transform.rotation; var originalFog = RenderSettings.fogColor;
        try {
            cam.targetTexture = rt; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            using var counter = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            Assert.That(counter.Valid, "Draw Calls Count counter unavailable");
            string csv = "view,slice,frames,wall_seconds,fps,draw_calls_median,toggle_cpu_ms,warm_first_frame_ms\n";
            var water = root.GetComponentInChildren<EastStreamWaterVisibility>(true).source;
            var oldMaterial = water.sharedMaterial;
            for (int i = 0; i < bookmarks.Length; i++) {
                var book = bookmarks[i]; cam.transform.SetPositionAndRotation(book.transform.position,book.transform.rotation);
                cam.fieldOfView = book.fieldOfView; cam.farClipPlane = book.farClipPlane; cam.aspect = 16f/9;
                // Separate shader/pipeline first-use costs from a viewer switching back and forth.
                foreach (bool prime in new[]{false,true}) { root.SetActive(prime); for (int j=0;j<12;j++) yield return null; }
                foreach (bool on in new[]{false,true}) {
                    double start = Time.realtimeSinceStartupAsDouble; root.SetActive(on);
                    double toggleMs = (Time.realtimeSinceStartupAsDouble-start)*1000;
                    yield return null; double firstMs = (Time.realtimeSinceStartupAsDouble-start)*1000;
                    for (int warm = 0; warm < 45; warm++) yield return null;
                    long[] calls = new long[90]; start = Time.realtimeSinceStartupAsDouble;
                    for(int j=0;j<calls.Length;j++) { yield return null; calls[j] = counter.LastValue; }
                    double seconds = Time.realtimeSinceStartupAsDouble - start; Array.Sort(calls);
                    long draws = calls[calls.Length/2]; Assert.That(draws, Is.GreaterThan(0), "PlayMode frames were not rendered");
                    string label = (i==0 ? "A" : "B") + (on ? "-After" : "-Before");
                    csv += FormattableString.Invariant($"{label[0]},{on},{calls.Length},{seconds:F4},{calls.Length/seconds:F2},{draws},{toggleMs:F3},{firstMs:F2}\n");
                    var old = RenderTexture.active; var img = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    try { RenderTexture.active = rt; img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); img.Apply(); File.WriteAllBytes(Path.Combine(dir,label+".png"), img.EncodeToPNG()); }
                    finally { RenderTexture.active = old; Object.DestroyImmediate(img); }
                    Assert.That(firstMs,Is.LessThan(1000),"Warmed A/B switch exceeded one second");
                    Assert.That(water.enabled && !water.forceRenderingOff && water.sharedMaterial == oldMaterial);
                    Assert.That(Quaternion.Angle(sun.transform.rotation,originalRotation), Is.LessThan(.01f)); Assert.That(RenderSettings.fogColor, Is.EqualTo(originalFog));
                }
            }
            File.WriteAllText(Path.Combine(dir,"playmode.csv"), csv);
            Debug.Log(SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType + " / 1280×720 PlayMode\n" + csv);
        } finally { cam.targetTexture = target; RenderTexture.ReleaseTemporary(rt); QualitySettings.vSyncCount = vsync; Application.targetFrameRate = fps; root.SetActive(state); tactical.enabled = true; }
    }
}
#endif
