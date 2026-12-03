using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sin.BattleVfx.Editor
{
    public static class DecalFeatureMenu
    {
        const string Title = "Check Or Enable URP Decal";
        const string Menu = "Sin/VFX/" + Title;

        [MenuItem(Menu, true)]
        static bool CanCheck() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Menu)]
        static void Check() => Check(null);

        public static void EnableForBirchfold() => Check("Assets/_Project/Settings/Birchfold_Renderer.asset");

        static void Check(string expectedPath)
        {
            void Notice(string message) {
                if (expectedPath != null) throw new InvalidOperationException(message);
                EditorUtility.DisplayDialog(Title, message, "关闭");
            }
            if (!CanCheck()) { Notice("请在非编译 Edit Mode 执行。"); return; }
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) { Notice("当前质量级别没有使用 URP。未修改。"); return; }
            using var config = new SerializedObject(pipeline);
            int index = config.FindProperty("m_DefaultRendererIndex")?.intValue ?? -1;
            var renderers = pipeline.rendererDataList;
            if (index < 0 || index >= renderers.Length || !(renderers[index] is UniversalRendererData data))
            { Notice("默认 Renderer Data 缺失或不是 Universal Renderer。未修改。"); return; }

            string path = AssetDatabase.GetAssetPath(data);
            if (expectedPath != null && expectedPath != path) throw new InvalidOperationException("非桦坡村默认 Renderer：" + path);
            string target = $"质量：{QualitySettings.names[QualitySettings.GetQualityLevel()]}\nURP：{pipeline.name}，默认 Renderer [{index}]\n{path}";
            if (data.rendererFeatures.Any(f => !f) || data.rendererFeatures.Count(f => f is DecalRendererFeature) > 1)
            { Notice(target + "\n\nFeature 列表含缺失或重复项，请先检查 Renderer Inspector。未修改。"); return; }
            var decal = data.rendererFeatures.OfType<DecalRendererFeature>().SingleOrDefault();
            string settings;
            bool dbuffer = SystemInfo.supportedRenderTargetCount >= 4 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.OpenGLCore && SystemInfo.graphicsDeviceType != GraphicsDeviceType.OpenGLES3;
            if (decal)
            {
                using var feature = new SerializedObject(decal);
                settings = $"Technique: {EnumName(feature, "technique")}；DBuffer: {EnumName(feature, "dBufferSettings.surfaceData")}（仅显式 DBuffer 使用该字段）。";
                if (decal.isActive) { if (expectedPath != null) return; Notice(target + "\n\nDecal 已启用。" + settings + "\n未修改任何资源。"); return; }
            }
            else settings = dbuffer ? "Technique: DBuffer；Surface Data: Albedo Normal MAOS（颜色、法线、湿面光滑度）。" : "当前图形设备不支持 DBuffer，将使用 Screen Space（无接收面 MAOS 混合）。";

            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !AssetDatabase.IsMainAsset(data) ||
                !AssetDatabase.IsOpenForEdit(path) || !File.Exists(path) || new FileInfo(path).IsReadOnly ||
                (decal && AssetDatabase.GetAssetPath(decal) != path))
            { Notice(target + "\n\n目标不是可编辑的工程主资产，或 Decal 指向外部资产。未修改。"); return; }
            var contents = AssetDatabase.LoadAllAssetsAtPath(path);
            if (contents.Any(o => o && EditorUtility.IsDirty(o)) || contents.OfType<DecalRendererFeature>().Any(f => f != decal))
            { Notice(target + "\n\n目标有未保存的编辑或未挂接的 Decal 子资产。请先处理，未修改。"); return; }

            using var renderer = new SerializedObject(data);
            var list = renderer.FindProperty("m_RendererFeatures");
            var map = renderer.FindProperty("m_RendererFeatureMap");
            if (list == null || map == null || list.arraySize != map.arraySize)
            { Notice(target + "\n\nURP Feature 引用表不一致。未修改。"); return; }
            string action = decal ? "启用已有 Decal（保留所有设置）" : "添加并启用 Decal";
            if (expectedPath == null && !EditorUtility.DisplayDialog(Title, target + "\n\n" + action + "？\n" + settings + "\n只保存上述 Renderer Data；共享它的其他相机或质量级别也会受影响。", action, "取消")) return;

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Title);
            bool created = !decal;
            try
            {
                if (created)
                {
                    decal = ScriptableObject.CreateInstance<DecalRendererFeature>();
                    decal.name = "Decal";
                    Undo.RegisterCreatedObjectUndo(decal, Title);
                    using var feature = new SerializedObject(decal);
                    SetEnum(feature, "technique", dbuffer ? "DBuffer" : "ScreenSpace");
                    if (dbuffer) SetEnum(feature, "dBufferSettings.surfaceData", "AlbedoNormalMAOS");
                    feature.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.AddObjectToAsset(decal, data);
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(decal, out string _, out long id) || id == 0)
                        throw new InvalidOperationException("Unity 没有返回 Decal 子资产的本地 ID。");
                    int i = list.arraySize;
                    list.arraySize++; map.arraySize++;
                    list.GetArrayElementAtIndex(i).objectReferenceValue = decal;
                    map.GetArrayElementAtIndex(i).longValue = id;
                    renderer.ApplyModifiedProperties();
                }
                else Undo.RegisterCompleteObjectUndo(decal, Title);
                decal.SetActive(true);
                if (!decal.isActive || !data.rendererFeatures.Contains(decal) || AssetDatabase.GetAssetPath(decal) != path)
                    throw new InvalidOperationException("Decal 持久化引用校验失败。");
                data.SetDirty();
                EditorUtility.SetDirty(decal);
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
                Undo.CollapseUndoOperations(group);
                Debug.Log($"Decal 已启用：{path}。{settings}", data);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                if (created && decal) UnityEngine.Object.DestroyImmediate(decal, true);
                data.SetDirty();
                throw;
            }
        }

        static string EnumName(SerializedObject o, string field)
        {
            var p = o.FindProperty("m_Settings." + field);
            return p != null && p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length ? p.enumNames[p.enumValueIndex] : "未知";
        }

        static void SetEnum(SerializedObject o, string field, string name)
        {
            var p = o.FindProperty("m_Settings." + field);
            int index = p == null ? -1 : Array.IndexOf(p.enumNames, name);
            if (index < 0) throw new InvalidOperationException($"不兼容的 URP Decal 设置：{field}.{name}");
            p.enumValueIndex = index;
        }
    }
}
