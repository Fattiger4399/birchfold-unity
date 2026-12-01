using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldVistaViews
    {
        internal const string Cutaway = "05_church_interior_cutaway", RearSlope = "06_vista_horizon_blend";
        static void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException("Stage 8 capture: " + why); }
        static float Ground(Terrain terrain, Vector3 p) => terrain.GetPosition().y + terrain.SampleHeight(p);

        internal static void Capture(BirchfoldGeneratedWorld world, Terrain terrain, Camera survey, JObject report, Action<Camera, MeshRenderer> photograph)
        {
            var owned = world.generated.ToHashSet();
            var sky = RenderSettings.skybox;
            var pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Check(pipe && pipe.additionalLightsRenderingMode == LightRenderingMode.PerPixel && pipe.supportsAdditionalLightShadows && pipe.supportsSoftShadows, "URP cannot render interior light shadows");
            bool Rgb(Color actual, Color32 expected) => ((Color32)actual).Equals(expected);
            Check(sky && sky.shader && sky.shader.name == "Birchfold/Gradient Sky" && !ShaderUtil.ShaderHasError(sky.shader) &&
                Rgb(sky.GetColor("_ZenithColor"), BirchfoldVista.Zenith) && Rgb(sky.GetColor("_HorizonColor"), BirchfoldVista.Horizon) &&
                Rgb(sky.GetColor("_NadirColor"), BirchfoldVista.Nadir) && sky.GetFloat("_HorizonExponent") > 0 &&
                RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogStartDistance == 75 &&
                RenderSettings.fogEndDistance == 680 && Rgb(RenderSettings.fogColor, BirchfoldVista.Horizon), "sky stops/linear horizon fog changed");
            Check(world.GetComponentsInChildren<Camera>(true).Where(c => owned.Contains(c.transform)).All(c => c.clearFlags == CameraClearFlags.Skybox && c.farClipPlane >= 2500), "owned survey or exploration camera clips the skirt or clears to solid color");
            var skirt = world.transform.Find(BirchfoldVista.Node);
            Check(skirt && owned.Contains(skirt) && skirt.localToWorldMatrix.isIdentity && PrefabUtility.IsPartOfPrefabInstance(skirt) &&
                !skirt.GetComponentsInChildren<Collider>(true).Any(c => owned.Contains(c.transform)), "misplaced or collidable vista");
            var ridge = skirt.GetComponentsInChildren<MeshRenderer>(true).Single(r => owned.Contains(r.transform));
            Check(ridge.enabled && ridge.gameObject.activeInHierarchy && !ridge.forceRenderingOff && !ridge.receiveShadows && ridge.shadowCastingMode == ShadowCastingMode.Off && ridge.sharedMaterial &&
                ridge.sharedMaterial.shader.name == BirchfoldVista.HazeShader && ridge.sharedMaterial.GetTexture("_BaseMap") is Texture2D map && map.wrapMode == TextureWrapMode.Clamp &&
                AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map)) is TextureImporter image && image.sRGBTexture && image.mipmapEnabled &&
                !BirchfoldVista.LegacyRenderers(world, owned).Any(r => r.enabled), "skirt material/texture/shadow modes or old foothills invalid");
            var span = ridge.bounds.size; var center = ridge.bounds.center; var surveyCenter = terrain.GetPosition() + .5f * terrain.terrainData.size;
            Check(Mathf.Abs(span.x-2800)<.5f && Mathf.Abs(span.z-2800)<.5f && Mathf.Abs(center.x-surveyCenter.x)<.5f && Mathf.Abs(center.z-surveyCenter.z)<.5f, "2.8 km annulus does not register to the survey");

            var architecture = world.transform.Find("02_Architecture");
            var church = architecture.Find("church_01").GetComponentsInChildren<EnterableBuilding>(true).Single(b => owned.Contains(b.transform));
            var farmhouse = architecture.Find("house_01").GetComponentsInChildren<EnterableBuilding>(true).Single(b => owned.Contains(b.transform));
            foreach (var building in new[]{church, farmhouse})
            {
                var anchor = building.transform.parent; var oldModel = anchor.Find("Model");
                var source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(anchor.gameObject);
                bool Original(Component c) => owned.Contains(c.transform) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(c,source);
                Check(oldModel && !oldModel.GetComponentsInChildren<Renderer>(true).Any(r => Original(r) && r.enabled) &&
                    !anchor.GetComponentsInChildren<Collider>(true).Any(c => (c.transform == anchor || c.transform.IsChildOf(oldModel)) && Original(c) && c.enabled), "old sealed model is still drawn or solid: " + anchor.name);
                var volume = building.interiorVolume;
                Check(building.isActiveAndEnabled && volume && volume.isTrigger && volume.enabled && building.floor && building.floor.enabled && !building.floor.isTrigger &&
                    building.roofRenderers.Length > 0 && building.roofRenderers.All(r => r && r.enabled && r.shadowCastingMode == ShadowCastingMode.On) &&
                    building.roofColliders.Length > 0 && building.roofColliders.All(c => c && c.enabled) &&
                    building.interiorLights.Length == (building == church ? 4 : 1) && building.interiorLights.All(l => l && l.isActiveAndEnabled && l.intensity > 0 && l.type == LightType.Point && l.shadows == LightShadows.Soft && l.useColorTemperature && l.colorTemperature >= 2200 && l.colorTemperature <= 3000) &&
                    building.GetComponentsInChildren<MeshCollider>(true).Any(c => c.name == "COL_StairRamp" && c.enabled && !c.convex && c.sharedMesh && !c.isTrigger), "invalid floor/ramp/trigger/roof/light setup: " + building.name);
                var door = building.GetComponent<DoorInteractable>();
                Check(door && door.hinge && door.blocker && door.clickCollider && door.clickCollider.enabled, "missing hinged door or click target: " + building.name);
            }
            var locked = architecture.GetComponentsInChildren<LockedDoorInteractable>(true).Where(d => owned.Contains(d.transform)).ToArray();
            Check(locked.Length == 14 && locked.All(d => d.isActiveAndEnabled && d.TryGetComponent<BoxCollider>(out var box) && box.isTrigger && box.enabled) &&
                architecture.Cast<Transform>().Where(t => owned.Contains(t) && t.name != "church_01" && t.name != "house_01").All(t => locked.Count(d => d.transform.IsChildOf(t)) == 1), "expected a separate locked door on each of the other 14 buildings");

            var go = new GameObject(Cutaway) {hideFlags = HideFlags.HideAndDontSave};
            try
            {
                var cam = go.AddComponent<Camera>(); cam.CopyFrom(survey); cam.enabled = false; cam.targetTexture = null;
                cam.usePhysicalProperties = false; cam.lensShift = Vector2.zero; cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = .1f; cam.farClipPlane = BirchfoldVista.Far; cam.aspect = 16f/9;
                var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = survey.GetUniversalAdditionalCameraData().antialiasing;
                Physics.SyncTransforms();
                var interior = church.interiorVolume.bounds;
                var target = new Vector3(interior.center.x, interior.min.y + .75f, interior.center.z);
                var from = church.transform.TransformDirection(new Vector3(-.5f, 1, -.8660254f)).normalized;
                cam.orthographic = true; cam.orthographicSize = .62f * Mathf.Max(interior.size.x, interior.size.z);
                cam.transform.SetPositionAndRotation(target + from * (interior.extents.magnitude * 1.8f), Quaternion.LookRotation(-from));
                var dim = church.interiorLights.Select(l => l.intensity).ToArray();
                using (church.PreviewInterior())
                {
                    Check(church.roofRenderers.All(r => r.enabled && r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) && church.roofColliders.All(c => !c.enabled) &&
                        !church.interiorLights.Where((l,i) => !l.isActiveAndEnabled || l.intensity <= dim[i]).Any() && Mathf.Abs(Vector3.Dot(cam.transform.forward, Vector3.down) - .707107f) < .001f,
                        "cutaway did not exercise the runtime roof/collider/warm-light transition at 45 degrees");
                    photograph(cam, null);
                }

                Check(dim.SequenceEqual(church.interiorLights.Select(l => l.intensity)) && church.roofColliders.All(c => c.enabled) &&
                    church.roofRenderers.All(r => r.shadowCastingMode == ShadowCastingMode.On), "preview did not restore exterior state");

                // North is the church's actual uphill shoulder (+9 m on the survey); face the village water line, not the tower.
                Vector3 eye = church.transform.position + new Vector3(-16,0,32);
                float rearGround = Ground(terrain, eye); eye.y = rearGround + 4;
                var valley = world.transform.Find("03_Dioramas/POI_02/POI02_Eave_Rain_Barrel");
                Check(valley && rearGround > Ground(terrain, church.transform.position) + 3, "missing village target or camera is not on the church rear slope");
                go.name = RearSlope; cam.orthographic = false; cam.fieldOfView = 48;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(valley.position + 4 * Vector3.up - eye));
                photograph(cam, ridge);
                report["stage8"] = JObject.FromObject(new {enterableBuildings = 2, lockedDoors = locked.Length, churchLights = church.interiorLights.Length, skirtWidth = span.x, rearSlopeGroundM = rearGround, fogStartM = 75, fogEndM = 680});
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
