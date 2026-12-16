using Sin.BattleUnity;
using Sin.BattleVfx.Chapter2;
using UnityEditor;
using UnityEngine;

namespace Sin.CombatEditor
{
    public static class BlackanvilPresentationSetup
    {
        [MenuItem("Sin/Combat/Chapter 2/Bind foundry registry")]
        public static void Bind()
        {
            const string path="Assets/_Project/CombatData/Chapter2/Resources/Combat/BlackanvilBindings.asset";
            var registry=AssetDatabase.LoadAssetAtPath<Chapter2Registry>("Assets/_Project/BattleVFX/Chapter2/Generated/Chapter2Registry.asset");
            if (!registry) throw new System.IO.FileNotFoundException("WO-010 Chapter2Registry");
            var bindings=AssetDatabase.LoadAssetAtPath<BlackanvilBattles>(path);
            if (!bindings) {
                bindings=ScriptableObject.CreateInstance<BlackanvilBattles>();
                bindings.presentation=registry;
                AssetDatabase.CreateAsset(bindings,path);
            } else if (bindings.presentation!=registry) {
                bindings.presentation=registry;
                EditorUtility.SetDirty(bindings);
            }
            AssetDatabase.SaveAssetIfDirty(bindings);
        }
    }
}
