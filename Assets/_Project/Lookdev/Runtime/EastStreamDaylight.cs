using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable, VolumeComponentMenu("Lookdev/East Stream Daylight"), SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class EastStreamDaylight : VolumeComponent
{
    public ColorParameter sunlight = new(new Color32(255, 228, 191, 255));
    public ClampedFloatParameter elevation = new(26, 5, 85), azimuth = new(50,0,360);
    public MinFloatParameter intensity = new(2.35f,0);
    public ClampedFloatParameter shadowStrength = new(.79f,0,1);
    public ColorParameter sky = new(new Color32(153, 180, 200, 255)), horizon = new(new Color32(136, 155, 163, 255)), ground = new(new Color32(78, 85, 82, 255));
    public ColorParameter mist = new(new Color32(155, 177, 189, 255));
    public MinFloatParameter fogNear = new(64,0), fogFar = new(460,1);
}
