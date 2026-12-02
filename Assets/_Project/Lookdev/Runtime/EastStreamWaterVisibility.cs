using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class EastStreamWaterVisibility : MonoBehaviour
{
    public MeshRenderer source;
    public MeshRenderer[] replacements;
    int cameras;
    bool sourceWasOff;
    bool[] wasOff;

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }

    void Begin(ScriptableRenderContext context, Camera camera)
    {
        if (!source || replacements == null || cameras++ != 0) return;
        if (wasOff == null || wasOff.Length != replacements.Length) wasOff = new bool[replacements.Length];
        sourceWasOff = source.forceRenderingOff;
        bool visible = !sourceWasOff && source.enabled && source.gameObject.activeInHierarchy;
        for (int i=0;i<replacements.Length;i++) if (replacements[i]) {
            wasOff[i] = replacements[i].forceRenderingOff;
            if (!visible) replacements[i].forceRenderingOff = true;
        }
        if (visible) source.forceRenderingOff = true;
    }

    void End(ScriptableRenderContext context, Camera camera)
    {
        if (cameras == 1) Restore(); else if (cameras > 1) cameras--;
    }

    void Restore()
    {
        if (cameras == 0) return;
        if (source) source.forceRenderingOff = sourceWasOff;
        for (int i=0;i<replacements.Length;i++) if (replacements[i]) replacements[i].forceRenderingOff = wasOff[i];
        cameras = 0;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Begin;
        RenderPipelineManager.endCameraRendering -= End;
        Restore();
    }
}
