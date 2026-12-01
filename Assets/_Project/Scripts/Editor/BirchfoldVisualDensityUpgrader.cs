using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldVisualDensityUpgrader
    {
        const string SetName = "Auto_SetDressing";
        [MenuItem("Birchfold/5. Upgrade Village Density & PBR Quality", false, 5)]
        public static void Upgrade()
        {
            var world = BirchfoldSceneTools.World();
            try {
                ApplyTo(world);
                BirchfoldSceneTools.Save(world);
                Debug.Log("桦坡村 · 密度与 PBR 已保存。可从同一农院机位进入 Play 对比。", world);
            } finally { EditorUtility.ClearProgressBar(); }
        }

        static UniversalRendererData[] ActiveRenderers(BirchfoldGeneratedWorld world, UniversalRenderPipelineAsset pipeline)
        {
            if (!pipeline || !AssetDatabase.GetAssetPath(pipeline).StartsWith("Assets/", StringComparison.Ordinal))
                throw new InvalidDataException("当前质量级别必须使用工程内可编辑的 URP Asset。");
            var so = new SerializedObject(pipeline);
            var list = so.FindProperty("m_RendererDataList");
            var indices = new HashSet<int> { so.FindProperty("m_DefaultRendererIndex").intValue };
            var owned = new HashSet<Transform>(world.generated);
            foreach (var camera in world.GetComponentsInChildren<UniversalAdditionalCameraData>(true).Where(c=>owned.Contains(c.transform))) {
                int index = new SerializedObject(camera).FindProperty("m_RendererIndex").intValue;
                if (index >= 0) indices.Add(index);
            }
            return indices.Select(i => i >= 0 && i < list.arraySize ? list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData : null)
                .Select(r => r && AssetDatabase.GetAssetPath(r).StartsWith("Assets/", StringComparison.Ordinal) && !r.rendererFeatures.Any(f=>!f) ? r :
                    throw new InvalidDataException("使用中的 Universal Renderer Data 缺失、只读或含丢失的 Feature；未修改渲染器。")).Distinct().ToArray();
        }

        static void ContactLighting(UniversalRenderPipelineAsset pipeline, UniversalRendererData[] renderers)
        {
            foreach (var renderer in renderers) {
                var ao = renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().SingleOrDefault();
                if (!ao) {
                    var so = new SerializedObject(renderer);
                    var features = so.FindProperty("m_RendererFeatures"); var ids = so.FindProperty("m_RendererFeatureMap");
                    if (features.arraySize != ids.arraySize) throw new InvalidDataException("Renderer Feature 本地引用表不完整："+renderer.name);
                    ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); ao.name = "Screen Space Ambient Occlusion";
                    AssetDatabase.AddObjectToAsset(ao, renderer);
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out string _, out long id) || id == 0) {
                        Object.DestroyImmediate(ao, true); throw new IOException("无法持久化 SSAO Feature");
                    }
                    int i = features.arraySize; features.arraySize++; ids.arraySize++;
                    features.GetArrayElementAtIndex(i).objectReferenceValue = ao; ids.GetArrayElementAtIndex(i).longValue = id;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var serialized = new SerializedObject(ao); var settings = serialized.FindProperty("m_Settings");
                settings.FindPropertyRelative("AOMethod").enumValueIndex = 1; // URP 17: InterleavedGradient.
                settings.FindPropertyRelative("Source").enumValueIndex = 1; // DepthNormals: include cutout geometry.
                settings.FindPropertyRelative("AfterOpaque").boolValue = false;
                settings.FindPropertyRelative("Intensity").floatValue = .85f;
                settings.FindPropertyRelative("Radius").floatValue = .55f;
                settings.FindPropertyRelative("DirectLightingStrength").floatValue = .35f;
                serialized.ApplyModifiedPropertiesWithoutUndo(); ao.SetActive(true); renderer.SetDirty();
                EditorUtility.SetDirty(ao); EditorUtility.SetDirty(renderer);
                if (!ao.isActive || renderer.rendererFeatures.Count(f => f is ScreenSpaceAmbientOcclusion) != 1)
                    throw new InvalidDataException("SSAO 激活校验失败："+renderer.name);
            }
            var shadows = new SerializedObject(pipeline);
            shadows.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            shadows.FindProperty("m_AnyShadowsSupported").boolValue = true;
            shadows.FindProperty("m_SoftShadowsSupported").boolValue = true;
            shadows.ApplyModifiedPropertiesWithoutUndo();
            pipeline.mainLightShadowmapResolution = Mathf.Max(4096, pipeline.mainLightShadowmapResolution);
            pipeline.shadowDistance = 85; pipeline.shadowCascadeCount = 4; pipeline.cascade4Split = new Vector3(.12f,.32f,.62f);
            pipeline.shadowDepthBias = .38f; pipeline.shadowNormalBias = .32f;
            EditorUtility.SetDirty(pipeline);
        }

        internal static void ApplyTo(BirchfoldGeneratedWorld world)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var renderers = ActiveRenderers(world,pipeline);
            var parent = world.transform.Find("03_Dioramas");
            var owned = new HashSet<Transform>(world.generated);
            var old = world.densityDressing;
            if (!parent || !owned.Contains(parent) || (old && (!owned.Contains(old) || old.parent != parent)) ||
                parent.Cast<Transform>().Any(t=>t.name == SetName && t != old))
                throw new InvalidOperationException("未识别布景所有权；保留同名节点，不会覆盖。");
            var moved = new Dictionary<Transform,Transform>();
            bool navigationChanged = false, wasActive = old && old.gameObject.activeSelf; var wasName = old ? old.name : null;
            if (old) { old.gameObject.SetActive(false); old.name = SetName + " (previous)"; }
            var fresh = BirchfoldWorldImporter.Group(SetName,parent);
            try {
                EditorUtility.DisplayProgressBar("桦坡村 · 画质升级","校准宅院、路沿与树影",.1f);
                BirchfoldVillageDressing.Build(world,fresh);
                // Take ownership before reattaching artist children, never after.
                BirchfoldSceneTools.Own(world,fresh); world.densityDressing = fresh;
                if (old) BirchfoldWorldImporter.KeepUserChildren(old,fresh,owned,moved);
                if (world.GetComponentInChildren<BirchfoldExplorationSession>(true)) {
                    EditorUtility.DisplayProgressBar("桦坡村 · 画质升级","先验证新布景没有截断五条调查路径",.35f);
                    BirchfoldExplorationSetup.ApplyTo(world); navigationChanged = true;
                }
                EditorUtility.DisplayProgressBar("桦坡村 · 画质升级","生成院坪，绑定 PBR 材质",.55f);
                BirchfoldGroundUpgrade.Apply(world);
                EditorUtility.DisplayProgressBar("桦坡村 · 画质升级","更新成簇的草蕨与接地光影",.8f);
                ContactLighting(pipeline,renderers);
                var sun=RenderSettings.sun;
                if(sun && owned.Contains(sun.transform)) {
                    sun.shadows=LightShadows.Soft; var lightData=sun.GetUniversalAdditionalLightData();
                    lightData.usePipelineSettings=true; EditorUtility.SetDirty(sun); EditorUtility.SetDirty(lightData);
                }
                BirchfoldDensityFoliage.Apply(world);
            } catch {
                foreach (var entry in moved) if (entry.Key) entry.Key.SetParent(entry.Value,true);
                Object.DestroyImmediate(fresh.gameObject);
                world.densityDressing = old;
                if (old) { old.name = wasName; old.gameObject.SetActive(wasActive); }
                world.generated = world.generated.Where(t=>t).ToArray();
                if (navigationChanged) {
                    try { BirchfoldExplorationSetup.ApplyTo(world); }
                    catch (Exception recovery) { Debug.LogError("恢复旧布景后需重新运行菜单 4："+recovery.Message); }
                }
                throw;
            }
            if (old) Object.DestroyImmediate(old.gameObject);
            world.generated = world.generated.Where(t=>t).ToArray(); EditorUtility.SetDirty(world);
        }
    }
}
