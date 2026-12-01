using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Birchfold
{
    internal static class BirchfoldSceneTools
    {
        internal static BirchfoldGeneratedWorld World()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=BirchfoldWorldImporter.ScenePath || SceneManager.sceneCount!=1 || PrefabStageUtility.GetCurrentPrefabStage()!=null)
                throw new InvalidOperationException("请退出 Play Mode，仅打开 Birchfold_Main 场景，再运行此菜单。");
            return scene.GetRootGameObjects().Select(x=>x.GetComponent<BirchfoldGeneratedWorld>()).Single(x=>x);
        }
        internal static void Own(BirchfoldGeneratedWorld world, Transform added)
        {
            world.generated=world.generated.Concat(added.GetComponentsInChildren<Transform>(true)).Distinct().ToArray();
            EditorUtility.SetDirty(world);
        }
        internal static void Save(BirchfoldGeneratedWorld world)
        {
            AssetDatabase.SaveAssets();var scene=world.gameObject.scene;EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("无法保存场景："+scene.path);
        }
    }
}
