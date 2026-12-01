using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Birchfold
{
    internal static class BirchfoldVista
    {
        internal const string Node = "01_Terrain/Vista_Surround", HazeShader = "Birchfold/Vista Haze";
        const string Legacy = "Beyond the survey • evening foothills";
        const string SkyPath = BirchfoldWorldImporter.Art + "/Generated/Materials/MAT_BirchfoldGradientSky.mat", SkyLabel = "BirchfoldVistaSky";
        internal static readonly Color32 Zenith = new(0x3c,0x4d,0x63,255), Horizon = new(0x97,0x8f,0x84,255), Nadir = new(0x5e,0x59,0x53,255);
        internal const float Far = 3000f;

        static void Check(bool ok, string message) { if (!ok) throw new InvalidDataException("Birchfold vista: " + message); }

        static Material Sky()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Shaders/BirchfoldGradientSky.shader");
            Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "gradient sky shader unavailable");
            var asset = AssetDatabase.LoadMainAssetAtPath(SkyPath);
            var mat = asset as Material;
            if (!asset)
            {
                Check(!File.Exists(SkyPath) && !File.Exists(SkyPath + ".meta"), "unrecognized sky asset at " + SkyPath);
                BirchfoldMaterials.Folder(Path.GetDirectoryName(SkyPath).Replace('\\','/'));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, SkyPath);
                AssetDatabase.SetLabels(mat, new[]{SkyLabel});
            }
            else Check(mat && AssetDatabase.GetLabels(mat).Contains(SkyLabel), "refusing to overwrite unowned sky at " + SkyPath);
            mat.shader = shader; mat.enableInstancing = true;
            mat.SetColor("_ZenithColor", Zenith); mat.SetColor("_HorizonColor", Horizon); mat.SetColor("_NadirColor", Nadir);
            EditorUtility.SetDirty(mat); AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        internal static IEnumerable<MeshRenderer> LegacyRenderers(BirchfoldGeneratedWorld world, HashSet<Transform> owned)
        {
            var legacy = world.transform.Find("01_Terrain/Backdrop/" + Legacy);
            Check(legacy && owned.Contains(legacy), "missing owned Stage 7 backdrop anchor");
            return legacy.GetComponentsInChildren<MeshRenderer>(true).Where(r => owned.Contains(r.transform) &&
                r.TryGetComponent<MeshFilter>(out var f) && AssetDatabase.GetAssetPath(f.sharedMesh) == BirchfoldWorldImporter.Art + "/models/" + Legacy + ".fbx");
        }

        static void CameraSky(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = Mathf.Max(Far, cam.farClipPlane);
            EditorUtility.SetDirty(cam);
        }

        internal static void ConfigureCamera(BirchfoldGeneratedWorld world, BirchfoldExplorationSession session)
        {
            if (!world.seamlessInteriorsInstalled || !session) return;
            Check(session.tactical && session.tactical.transform.IsChildOf(session.transform) && session.transform.IsChildOf(world.transform), "unexpected tactical camera");
            CameraSky(session.tactical);
        }

        internal static void Apply(BirchfoldGeneratedWorld world, GameObject importedVista)
        {
            var owned = world.generated.ToHashSet();
            var group = world.transform.Find("01_Terrain"); var rig = world.transform.Find("05_Lighting");
            Check(group && owned.Contains(group) && group.localToWorldMatrix.isIdentity && rig && owned.Contains(rig), "missing owned lighting/identity terrain group");
            var cameras = rig.GetComponentsInChildren<Camera>(true).Where(c => owned.Contains(c.transform)).ToArray();
            Check(cameras.Length == 4, "expected four survey cameras");
            var legacy = LegacyRenderers(world, owned).ToArray(); Check(legacy.Length > 0, "missing original backdrop mesh");
            Check(importedVista && PrefabUtility.IsPartOfPrefabAsset(importedVista), "expected canonical imported vista prefab");
            var skirt = group.Cast<Transform>().SingleOrDefault(t => t.name == "Vista_Surround");
            if (skirt) Check(owned.Contains(skirt) && PrefabUtility.GetCorrespondingObjectFromSource(skirt.gameObject) == importedVista &&
                skirt.localToWorldMatrix.isIdentity, "refusing to replace a moved or unowned Vista_Surround");
            var sky = Sky();
            if (!skirt)
            {
                skirt = ((GameObject)PrefabUtility.InstantiatePrefab(importedVista, group)).transform;
                skirt.name = "Vista_Surround"; skirt.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); skirt.localScale = Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(skirt.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(skirt);
                BirchfoldSceneTools.Own(world, skirt);
            }
            foreach (var r in legacy) { r.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(r); }
            foreach (var c in cameras) CameraSky(c);
            ConfigureCamera(world, world.GetComponentsInChildren<BirchfoldExplorationSession>(true).SingleOrDefault(s => owned.Contains(s.transform)));
            RenderSettings.skybox = sky; BirchfoldViews.LinearFog(world);
        }
    }
}
