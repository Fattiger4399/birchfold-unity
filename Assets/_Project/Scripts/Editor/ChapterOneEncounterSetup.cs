using System;
using System.IO;
using Sin.BattleUnity;
using Sin.BattleVfx;
using Sin.BattleVfx.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Birchfold
{
    public static class ChapterOneEncounterSetup
    {
        const string Root = "Assets/_Project", Folder = Root + "/Resources", Path = Folder + "/Chapter1_TestEncounter.prefab";
        const string Generated = Root + "/BattleVFX/Generated/";

        [MenuItem("Birchfold/9. Install Harvest Creek Encounter")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请在 Edit Mode 执行。");
            T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
            var registry = Load<PresentationRegistrySO>(Generated + "PresentationRegistry.asset");
            var hud = Load<VisualTreeAsset>(Root + "/UI/BattleHUD/BattleHud.uxml");
            var actor = Load<Material>(Generated + "PracticeTarget.mat"); var spirit = Load<Material>(Generated + "Spirit.mat");
            var prior = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (File.Exists(Path) && (!prior || !prior.GetComponent<BattleDirector>())) throw new IOException("拒绝替换已有资产：" + Path);
            DecalFeatureMenu.EnableForBirchfold();
            if (prior) return;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root,"Resources");
            var go = new GameObject("Chapter1_TestEncounter");
            try {
                var d = go.AddComponent<BattleDirector>(); go.GetComponent<BattleVfxPlayer>().registry = registry;
                d.hudLayout = hud; d.actorMaterial = actor; d.spiritMaterial = spirit;
                if (!PrefabUtility.SaveAsPrefabAsset(go,Path)) throw new IOException("无法保存："+Path);
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
