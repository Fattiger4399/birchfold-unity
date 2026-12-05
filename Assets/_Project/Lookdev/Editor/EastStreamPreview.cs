using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// A disabled bookmark renders to its own target, even when the comparison root is off. No gameplay camera takeover.
public sealed class EastStreamPreview : EditorWindow
{
    [MenuItem("Sin/Lookdev/View A - Tactical 45")]
    static void A() => Open(0);
    [MenuItem("Sin/Lookdev/View B - Creek Eye")]
    static void B() => Open(1);
    [MenuItem("Sin/Lookdev/V2 Views/01 Autumn Path")] static void PathView()=>V2(0);
    [MenuItem("Sin/Lookdev/V2 Views/02 Pine Creek")] static void CreekView()=>V2(1);
    [MenuItem("Sin/Lookdev/V2 Views/03 Forest Floor")] static void FloorView()=>V2(2);
    [MenuItem("Sin/Lookdev/V2 Views/04 Tactical 45")] static void TacticalView()=>V2(3);
    static void V2(int index) {EastStreamV2.OpenReview();Open(index); }
    static void Open(int index) { var w = GetWindow<EastStreamPreview>("EastStream A/B"); w.view = index; w.Show(); w.Repaint(); }
    int view, primedViews, ownerID;
    RenderTexture target;
    void OnInspectorUpdate() => Repaint();
    void OnDisable() { if (target) { target.Release(); DestroyImmediate(target); } }
    void OnGUI()
    {
        var root = EastStreamSlice.Root();
        if (!root || EditorApplication.isPlayingOrWillChangePlaymode) { EditorGUILayout.HelpBox("请在 Edit Mode 打开已生成样板的 Birchfold_Main。", MessageType.Info); return; }
        bool v2=root.scene.path==EastStreamV2.ScenePath;
        var labels=v2?new[]{"秋径","松溪","林下","战术"}:new[]{"A · 45° 战术", "B · 溪岸视线"};
        GUILayout.BeginHorizontal(); view = GUILayout.Toolbar(Mathf.Clamp(view,0,labels.Length-1), labels);
        if (GUILayout.Button(root.activeSelf ? "对比：改造后 → 原场景" : "对比：原场景 → 改造后")) EastStreamSlice.Toggle(); GUILayout.EndHorizontal();
        var cams=root.GetComponentsInChildren<Camera>(true);
        var cam = v2?cams.SingleOrDefault(c=>c.name==EastStreamV2.Names[view]):cams.OrderBy(c=>c.name).ElementAt(view);
        if(!cam){EditorGUILayout.HelpBox("请先构建 V2 切片。",MessageType.Info);return;}
        var rect = GUILayoutUtility.GetAspectRect(16f/9);
        if (Event.current.type != EventType.Repaint) return;
        if (!target) { target = new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.HideAndDontSave }; target.Create(); }
        var request = new RenderPipeline.StandardRequest { destination = target };
        if (ownerID != root.GetInstanceID()) { ownerID = root.GetInstanceID(); primedViews = 0; }
        if ((primedViews & (1<<view)) == 0) {
            // Pay first-use shader/renderer cost when opening the bookmark, not when pressing A/B.
            bool on = root.activeSelf, async = ShaderUtil.allowAsyncCompilation;
            try { ShaderUtil.allowAsyncCompilation = false; root.SetActive(!on); RenderPipeline.SubmitRenderRequest(cam,request); }
            finally { root.SetActive(on); ShaderUtil.allowAsyncCompilation = async; }
            primedViews |= 1<<view;
        }
        RenderPipeline.SubmitRenderRequest(cam,request);
        GUI.DrawTexture(rect,target,ScaleMode.ScaleToFit,false);
    }
}
