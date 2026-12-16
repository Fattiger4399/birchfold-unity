using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Birchfold
{
    // Regression entry for a closed test project. Never runs automatically on editor startup.
    internal static class BirchfoldImporterCheck
    {
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Use the two Birchfold menus interactively.");
            BirchfoldWorldImporter.Build();var before=Snapshot();
            EditorSceneManager.OpenScene(BirchfoldWorldImporter.ScenePath,OpenSceneMode.Single);
            var world=BirchfoldSceneTools.World();
            if(BirchfoldTreeUpgrader.Installed){
                string TreeAssets(){var ids=AssetDatabase.FindAssets("l:BirchfoldTreeCanopy",new[]{BirchfoldLibraryPaths.ArtRoot + "/foliage"});
                    if(ids.Length!=18)throw new InvalidOperationException("Expected nine canopy meshes and nine materials");
                    return string.Join(";",ids.OrderBy(id=>id,StringComparer.Ordinal).Select(id=>id+":"+AssetDatabase.GetAssetDependencyHash(AssetDatabase.GUIDToAssetPath(id))));}
                var first=TreeAssets();BirchfoldTreeUpgrader.Upgrade();if(first!=TreeAssets())throw new InvalidOperationException("Repeated menu 6 changed canopy assets");
            }
            if(world.externalTreesInstalled){
                var parent=world.transform.Find(BirchfoldTreeReplacer.Scatter);
                var roots=parent.Cast<Transform>().ToArray();var poses=roots.Select(t=>t.localToWorldMatrix).ToArray();
                var colliders=parent.GetComponentsInChildren<Collider>(true);
                BirchfoldTreeReplacer.Replace();
                if(!roots.SequenceEqual(parent.Cast<Transform>()) || !poses.SequenceEqual(roots.Select(t=>t.localToWorldMatrix)) || !colliders.SequenceEqual(parent.GetComponentsInChildren<Collider>(true)) || before!=Snapshot())
                    throw new InvalidOperationException("Menu 7 changed the scatter anchors, colliders or prefab selection on the second pass");
            }
            if(world.seamlessInteriorsInstalled){
                var arch=world.transform.Find("02_Architecture");var anchors=arch.Cast<Transform>().ToArray();var poses=anchors.Select(t=>t.localToWorldMatrix).ToArray();
                var rooms=arch.GetComponentsInChildren<EnterableBuilding>();var locks=arch.GetComponentsInChildren<LockedDoorInteractable>();var skirt=world.transform.Find(BirchfoldVista.Node);
                BirchfoldSeamlessSetup.ApplyTo(world);
                if(rooms.Length!=2 || locks.Length!=14 || !skirt || skirt!=world.transform.Find(BirchfoldVista.Node) || !rooms.SequenceEqual(arch.GetComponentsInChildren<EnterableBuilding>()) ||
                    !locks.SequenceEqual(arch.GetComponentsInChildren<LockedDoorInteractable>()) || !poses.SequenceEqual(anchors.Select(t=>t.localToWorldMatrix)) || before!=Snapshot())
                    throw new InvalidOperationException("Menu 8 changed room/lock/vista identity, anchor pose, or scene population on the second pass");
            }
            if(world.densityDressing){
                var note=new GameObject("Density check: artist child"){hideFlags=HideFlags.DontSaveInEditor};
                note.transform.SetParent(world.densityDressing.GetChild(0),false);var pos=note.transform.position;
                try {BirchfoldVisualDensityUpgrader.Upgrade();if(!note || !note.transform.IsChildOf(world.densityDressing) || Vector3.Distance(pos,note.transform.position)>.001f || world.generated.Contains(note.transform))throw new InvalidOperationException("Menu 5 lost or claimed an artist child");}
                finally {if(note)UnityEngine.Object.DestroyImmediate(note);}
                if(before!=Snapshot())throw new InvalidOperationException("Repeated menu 5 changed the layout or created duplicates");
            }
            var extra=new GameObject("Import check: artist child") { hideFlags=HideFlags.DontSaveInEditor };
            extra.transform.SetParent(SceneManager.GetActiveScene().GetRootGameObjects().Single(o=>o.GetComponent<BirchfoldGeneratedWorld>()).transform.Find("03_Dioramas/POI_04"));
            try {BirchfoldWorldImporter.Build();if(!extra || !extra.transform.parent || extra.transform.parent.name!="POI_04")throw new InvalidOperationException("Rebuild lost artist-authored object");}
            finally {if(extra)UnityEngine.Object.DestroyImmediate(extra);}
            var after=Snapshot();
            if(before!=after)throw new InvalidOperationException($"Second build changed scene population or asset identity: {before} -> {after}");
            Debug.Log("Birchfold idempotency PASS: "+after);
            EditorSceneManager.OpenScene(BirchfoldWorldImporter.ScenePath,OpenSceneMode.Single);
            try { BirchfoldViews.Capture(); }
            finally { Selection.activeObject=null;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorUtility.UnloadUnusedAssetsImmediate(); }
        }
        static string Snapshot()
        {
            var root=SceneManager.GetActiveScene().GetRootGameObjects().Single(o=>o.GetComponent<BirchfoldGeneratedWorld>());var terrain=root.GetComponentsInChildren<Terrain>(true).Single();
            var manifest = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(BirchfoldLibraryPaths.World+"/material_manifest.json"));
            var extra = new[]{BirchfoldInteriorSync.Church,BirchfoldInteriorSync.Farm,BirchfoldInteriorSync.Vista}
                .Select(n=>BirchfoldLibraryPaths.Prefab(System.IO.Path.GetFileNameWithoutExtension(n))).ToHashSet();
            var expected = manifest["models"].Select(m=>BirchfoldLibraryPaths.Prefab((string)m["name"]))
                .Append(BirchfoldLibraryPaths.Prefab("Stream_Water")).Concat(extra).ToHashSet();
            bool SurveyPrefab(string guid)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var owner = AssetImporter.GetAtPath(path)?.userData ?? "";
                if (!owner.StartsWith("BirchfoldPrefab1:",StringComparison.Ordinal) &&
                    !owner.StartsWith("Birchfold8:",StringComparison.Ordinal)) return false;
                if (!expected.Contains(path)) throw new InvalidOperationException("Unexpected survey prefab: "+path);
                return true;
            }
            var prefabs = AssetDatabase.FindAssets("t:Prefab",new[]{BirchfoldLibraryPaths.PrefabRoot})
                .Where(SurveyPrefab).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
            int seamless=prefabs.Count(id=>extra.Contains(AssetDatabase.GUIDToAssetPath(id)));
            if(prefabs.Length-seamless!=41 || (root.GetComponent<BirchfoldGeneratedWorld>().seamlessInteriorsInstalled && seamless!=3) || terrain.terrainData.terrainLayers.Length!=(root.GetComponent<BirchfoldGeneratedWorld>().densityDressing?7:6)||root.transform.Find("05_Lighting").GetComponentsInChildren<Camera>(true).Length!=4)throw new InvalidOperationException("Prefab / layer / camera count mismatch");
            var dressing=root.GetComponent<BirchfoldGeneratedWorld>().densityDressing;
            var layout=new Hash128();
            var world=root.GetComponent<BirchfoldGeneratedWorld>();
            if(world.externalTreesInstalled){var owned=world.generated.ToHashSet();foreach(Transform tree in root.transform.Find(BirchfoldTreeReplacer.Scatter)){
                var visual=BirchfoldTreeReplacer.Visual(tree,owned);if(visual)layout.Append(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual));}}
            if(dressing){
                if(dressing.parent!=root.transform.Find("03_Dioramas")||dressing.parent.Cast<Transform>().Count(t=>t.name=="Auto_SetDressing")!=1)throw new InvalidOperationException("Duplicated or misplaced density set");
                var owned=root.GetComponent<BirchfoldGeneratedWorld>().generated.ToHashSet();
                foreach(var t in dressing.GetComponentsInChildren<Transform>(true).Where(owned.Contains)){
                    layout.Append(t.name); var matrix=t.localToWorldMatrix;
                    for(int j=0;j<16;j++)layout.Append(Mathf.RoundToInt(matrix[j]*1000));
                }
            }
            return string.Join(":",root.GetComponentsInChildren<Transform>(true).Length,terrain.terrainData.heightmapResolution,AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(terrain.terrainData)),layout,string.Join(",",prefabs));
        }
    }
}
