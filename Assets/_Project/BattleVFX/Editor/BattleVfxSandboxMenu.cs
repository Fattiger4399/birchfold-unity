using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sin.BattleVfx.Editor
{
    static class BattleVfxSandboxMenu
    {
        const string Menu = "Sin/VFX/Build BattleVFX Sandbox Scene";
        const string ScenePath = SandboxAssets.Root + "/Scenes/BattleVFX_Sandbox.unity";

        [MenuItem(Menu, true)] static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
        [MenuItem(Menu)] static void Build()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null || HasDirtyScene())
            {
                EditorUtility.DisplayDialog("Battle VFX", "Save your open scenes and exit Prefab Mode first. Nothing was changed.", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                // Patch only the sandbox camera and our look volume; never rebuild a user's scene.
                var scene = SceneManager.GetActiveScene();
                if (scene.path != ScenePath || SceneManager.sceneCount != 1) scene = EditorSceneManager.OpenScene(ScenePath);
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<BattleVfxSandbox>(out var lab))
                    {
                        Verify(lab);
                        if (UpgradeLook(lab))
                        {
                            EditorSceneManager.MarkSceneDirty(scene);
                            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
                        }
                        Debug.Log("BattleVFX look ready: five masks, HDR bloom, soft particles. Press Play.", lab);
                        return;
                    }
                throw new InvalidOperationException("Existing scene has no sandbox host; refusing to overwrite it: " + ScenePath);
            }
            if (File.Exists(ScenePath)) throw new IOException("Unrecognized file at " + ScenePath);
            var previous = SceneManager.GetActiveScene();
            // Unity forbids additive creation while any open scene is untitled, even when clean.
            var mode = NewSceneMode.Additive;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) mode = NewSceneMode.Single;
            if (mode == NewSceneMode.Single && !EditorUtility.DisplayDialog("Battle VFX",
                "当前有未命名场景，没有待保存的修改。关闭当前场景并打开法术沙盒？", "打开沙盒", "取消")) return;
            var staging = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            try
            {
                if (SceneManager.GetActiveScene() != staging) SceneManager.SetActiveScene(staging);
                if (!staging.IsValid() || !staging.isLoaded || SceneManager.GetActiveScene() != staging)
                    throw new InvalidOperationException($"Sandbox scene is not active (expected handle {staging.handle}, active {SceneManager.GetActiveScene().handle}). Nothing was generated.");
                SandboxAssets.EnsureFolder(SandboxAssets.Root + "/Scenes");
                var registry = SandboxAssets.Registry();
                var lab = Populate(registry);
                Verify(lab);
                UpgradeLook(lab);
                if (!EditorSceneManager.SaveScene(staging, ScenePath)) throw new IOException(ScenePath);
            }
            finally
            {
                if (mode == NewSceneMode.Additive)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(staging, true);
                }
            }
            if (mode == NewSceneMode.Additive && !HasDirtyScene()) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!HasDirtyScene()) Debug.Assert(SceneManager.GetActiveScene().path == ScenePath, "Expected the built sandbox, not Untitled.");
            Debug.Log("BattleVFX sandbox saved. Press Play. Decals have a separate opt-in under Sin/VFX.");
        }
        static bool HasDirtyScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return true;
            return false;
        }
        static BattleVfxSandbox Populate(PresentationRegistrySO registry)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.46f, .53f, .63f);
            RenderSettings.ambientEquatorColor = new Color(.40f, .37f, .32f);
            RenderSettings.ambientGroundColor = new Color(.21f, .20f, .17f);
            var sun = new GameObject("Low autumn sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(31, -48, 0);
            sun.color = new Color(1, .83f, .63f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            var soil = SandboxAssets.Material("AutumnGround", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", new Color(.39f,.36f,.24f)); m.SetFloat("_Smoothness", .17f);
            });
            var plane = Primitive("Dry loam • decal receiver", PrimitiveType.Plane, Vector3.zero, soil);
            plane.transform.localScale = new Vector3(4, 1, 3);

            var rig = new GameObject("Tactical camera rig").transform;
            rig.SetPositionAndRotation(new Vector3(1, 14, -14), Quaternion.Euler(45, 0, 0));
            var offset = new GameObject("Impact offset").transform;
            offset.SetParent(rig, false);
            var camera = new GameObject("Lab camera").AddComponent<Camera>();
            camera.transform.SetParent(offset, false);
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 8.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.23f, .265f, .29f);
            camera.farClipPlane = 70;

            var host = new GameObject("Battle VFX Lab");
            var player = host.AddComponent<BattleVfxPlayer>();
            player.registry = registry;
            var lab = host.AddComponent<BattleVfxSandbox>();
            lab.origin = new GameObject("Cast origin").transform;
            lab.origin.position = new Vector3(-6, 1, 0);
            lab.cameraOffset = offset;
            var targetMat = SandboxAssets.Material("PracticeTarget", "Sin/BattleVFX/HitFlash");
            var positions = new[] { new Vector3(6,1,0), new Vector3(8,1,3), new Vector3(10,1,-1.5f) };
            lab.targets = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var target = Primitive("Target " + (i+1), PrimitiveType.Capsule, positions[i], targetMat);
                Object.DestroyImmediate(target.GetComponent<Collider>());
                target.AddComponent<HitFlashController>();
                lab.targets[i] = target.transform;
            }
            var spirit = Primitive("Spirit stand-in", PrimitiveType.Capsule, new Vector3(-6,1,-2.6f),
                SandboxAssets.Material("Spirit", "Sin/BattleVFX/SpiritDissolve"));
            Object.DestroyImmediate(spirit.GetComponent<Collider>());
            lab.spirit = spirit.AddComponent<DeploySolver>();
            lab.beatProfiles = new[] { registry.Skill("vfx.water_dragon"), registry.Skill("vfx.chain_lightning"), registry.Skill("vfx.purple_detonation") };
            return lab;
        }
        static bool UpgradeLook(BattleVfxSandbox lab)
        {
            const string name = "Global Volume - BattleVFX";
            var camera = lab.cameraOffset.GetComponentInChildren<Camera>(true);
            if (!camera || camera.gameObject.scene != lab.gameObject.scene)
                throw new InvalidOperationException("Sandbox camera missing; refusing to change other cameras.");
            var node = lab.transform.Find(name);
            if (node && !node.GetComponent<Volume>())
                throw new InvalidOperationException("A non-volume object already uses the sandbox volume name.");
            var profile = SandboxAssets.UpgradeLookAssets();
            bool changed = !node;
            if (!node)
            {
                node = new GameObject(name, typeof(Volume)).transform;
                node.SetParent(lab.transform, false);
            }
            var volume = node.GetComponent<Volume>();
            if (volume.sharedProfile != profile || !volume.isGlobal || volume.priority != 10f || !volume.enabled || volume.weight != 1f)
            {
                volume.sharedProfile = profile;
                volume.enabled = volume.isGlobal = true;
                volume.weight = 1f;
                volume.priority = 10f;
                changed = true;
            }
            var data = camera.GetUniversalAdditionalCameraData();
            int layers = data.volumeLayerMask | (1 << node.gameObject.layer);
            if (!camera.allowHDR || !data.renderPostProcessing || data.requiresDepthOption != CameraOverrideOption.On ||
                data.requiresColorOption != CameraOverrideOption.On || data.volumeLayerMask.value != layers)
            {
                camera.allowHDR = data.renderPostProcessing = true;
                data.requiresDepthOption = data.requiresColorOption = CameraOverrideOption.On;
                data.volumeLayerMask = layers;
                changed = true;
            }
            Debug.Assert(data.renderPostProcessing && data.requiresDepthTexture && data.requiresColorTexture &&
                volume.sharedProfile.Has<Tonemapping>() && volume.sharedProfile.Has<Bloom>(), "Incomplete sandbox camera/volume setup.");
            return changed;
        }
        static GameObject Primitive(string name, PrimitiveType type, Vector3 point, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = point;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }
        static void Verify(BattleVfxSandbox lab)
        {
            SandboxAssets.Verify(lab.GetComponent<BattleVfxPlayer>().registry);
            if (!lab.origin || !lab.cameraOffset || !lab.spirit || lab.targets == null || lab.targets.Length != 3 ||
                Array.Exists(lab.targets, t => !t || !t.GetComponent<HitFlashController>()) ||
                lab.beatProfiles == null || lab.beatProfiles.Length < 2 || Array.Exists(lab.beatProfiles, s => !s))
                throw new InvalidOperationException("Incomplete sandbox wiring; no existing scene or material will be overwritten.");
            Debug.Log("BattleVFX self-check passed: registry, speed curves, decal passes, targets and scene bindings.", lab);
        }
    }
}
