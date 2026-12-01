using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldTreeReplacer
    {
        internal const string Input = BirchfoldExternalTreePrefabs.Sources;
        internal const string Scatter = "04_Foliage/Trees_Rocks";
        const string Original = "Assets/_Project/Prefabs/Environment/Asset_";
        static readonly string[] Kinds = {"Spruce","Birch","Blighted"};
        static readonly Dictionary<string,string> OriginalKinds=(from family in new[]{("Spruce_Healthy_","Spruce"),("Birch_Autumn_","Birch"),("Spruce_Blighted_","Blighted")} from v in "ABC" select (path:Original+family.Item1+v+".prefab",kind:family.Item2)).ToDictionary(x=>x.path,x=>x.kind,StringComparer.Ordinal);
        static string Kind(Transform tree)
        {
            var source=PrefabUtility.GetCorrespondingObjectFromSource(tree.gameObject);
            return source && OriginalKinds.TryGetValue(AssetDatabase.GetAssetPath(source),out string kind) ? kind : null;
        }
        static bool External(Transform t) => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) &&
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).StartsWith(BirchfoldExternalTreePrefabs.Output+"/",StringComparison.Ordinal);
        internal static Transform Visual(Transform anchor,HashSet<Transform> owned) => anchor.Cast<Transform>().SingleOrDefault(t=>owned.Contains(t) && External(t));
        internal static string[] Sources()
        {
            if(!AssetDatabase.IsValidFolder(Input))return Array.Empty<string>();
            return AssetDatabase.FindAssets("t:GameObject",new[]{Input}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p=>
                new[]{".fbx",".obj",".prefab"}.Contains(Path.GetExtension(p),StringComparer.OrdinalIgnoreCase) && Kinds.Any(k=>Path.GetFileNameWithoutExtension(p).StartsWith(k+"_",StringComparison.OrdinalIgnoreCase)) &&
                !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(p),@"(?:^|[_. -])LOD[ _-]*[1-9]\d*(?:$|[_. -])",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                .OrderBy(p=>p,StringComparer.Ordinal).ToArray();
        }
        static int Pick(string name,Vector3 local,string[] ids)
        {
            // GUID-based rendezvous hashing ignores discovery order and only moves trees won by a new donor.
            uint Step(uint h,int value)=>unchecked((h^(uint)value)*16777619u);
            uint Text(uint h,string value){foreach(char c in value)h=Step(h,c);return h;}
            uint seed=Text(2166136261u,name);seed=Step(seed,Mathf.RoundToInt(local.x*1000));seed=Step(seed,Mathf.RoundToInt(local.y*1000));seed=Step(seed,Mathf.RoundToInt(local.z*1000));
            int pick=0;uint best=0;
            for(int i=0;i<ids.Length;i++){
                uint h=Text(seed,ids[i]);h=unchecked((h^(h>>16))*0x85ebca6bu);h^=h>>13;
                if(i==0 || h>best || (h==best && string.CompareOrdinal(ids[i],ids[pick])<0)){pick=i;best=h;}
            }
            return pick;
        }
#if UNITY_INCLUDE_TESTS
        [NUnit.Framework.Test]
        public static void MappingIgnoresDiscoveryOrderAndOnlyMovesToNewDonors()
        {
            string[] old={"model-A","model-B"}, reversed={old[1],old[0]}, expanded={"model-C",old[0],old[1]};
            var seen=new HashSet<string>();
            for(int i=0;i<64;i++){
                var p=new Vector3(i*.173f,8,i+4.7f);string a=old[Pick("Spruce",p,old)],b=expanded[Pick("Spruce",p,expanded)];
                NUnit.Framework.Assert.AreEqual(a,reversed[Pick("Spruce",p,reversed)]);
                NUnit.Framework.Assert.IsTrue(b==a || b==expanded[0]);seen.Add(b);
            }
            NUnit.Framework.Assert.AreEqual(3,seen.Count);
        }
#endif
        sealed class Change
        {
            internal Transform anchor,old,added;
            internal MeshRenderer[] hide;
            internal GameObject wanted;
        }
        [MenuItem("Birchfold/7. Replace Trees From External Folder",false,7)]
        internal static void Replace()
        {
            var world=BirchfoldSceneTools.World();
            try {
                BirchfoldTreeUpgrader.Apply();BirchfoldTreeUpgrader.ApplySceneLighting(world);
                Apply(world);BirchfoldSceneTools.Save(world);SceneView.RepaintAll();
            } finally {EditorUtility.ClearProgressBar();}
        }
        internal static void Apply(BirchfoldGeneratedWorld world,BirchfoldGeneratedWorld rebuilding=null)
        {
            var folder=world.transform.Find(Scatter);if(!folder || world.generated==null)throw new InvalidDataException("缺少散布树或所有权清单。");
            var owned=new HashSet<Transform>(world.generated.Where(t=>t));var paths=Sources();
            var choices=new Dictionary<string,(string[] ids,GameObject[] prefabs)>();
            if(paths.Length>0)EditorUtility.DisplayProgressBar("桦坡村 · 外部乔木","检查模型、材质和 LOD",.1f);
            var required=new HashSet<string>();
            if(rebuilding){var prior=rebuilding.generated.ToHashSet();foreach(Transform t in rebuilding.transform.Find(Scatter))if(Visual(t,prior))required.Add(Kind(t));}
            foreach(var kind in Kinds){
                string[] Match(string prefix)=>paths.Where(p=>Path.GetFileName(p).StartsWith(prefix+"_",StringComparison.OrdinalIgnoreCase)).ToArray();
                var candidates=Match(kind);
                if(kind=="Blighted" && candidates.Length==0){candidates=Match("Spruce");if(candidates.Length!=0)Debug.Log("未提供 Blighted_ 模型：使用云杉几何和单独的病染树冠材质。");}
                if(candidates.Length==0){if(required.Contains(kind))throw new IOException("重建会丢失已安装的 "+kind+"，请恢复 ExternalTrees 来源后再试。");continue;}
                var ids=candidates.Select(AssetDatabase.AssetPathToGUID).ToArray();var prefabs=new GameObject[ids.Length];
                for(int i=0;i<ids.Length;i++){
                    var prefab=BirchfoldExternalTreePrefabs.Build(candidates[i],kind,out int tris);var lod=prefab?prefab.GetComponent<LODGroup>():null;
                    if(!prefab || !lod || tris<=0 || prefab.GetComponentsInChildren<Collider>(true).Length!=0 || prefab.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)throw new InvalidDataException("外部树必须仅包含可渲染的 LOD 模型："+candidates[i]);
                    prefabs[i]=prefab;Debug.Log($"外部树 {kind} · {Path.GetFileName(candidates[i])}：每棵 LOD0 {tris:N0} 三角面，{lod.lodCount} 级 LOD。");
                }
                choices.Add(kind,(ids,prefabs));
            }
            if(choices.Count==0){Debug.LogWarning("外部树替换 0 棵：将 Spruce_* / Birch_* / Blighted_* 模型放入 "+Input+"。保留现有树木；光照和雾效可独立使用。");return;}
            var changes=new List<Change>();int current=0,missing=0,custom=0;
            foreach(Transform tree in folder){
                if(!owned.Contains(tree))continue;string kind=Kind(tree);if(kind==null)continue;
                if(!choices.TryGetValue(kind,out var available)){missing++;continue;}
                var original=PrefabUtility.GetCorrespondingObjectFromSource(tree.gameObject);
                var wanted=available.prefabs[Pick(original.name,tree.localPosition,available.ids)];var old=Visual(tree,owned);
                if(old){var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(old);foreach(var t in old.GetComponentsInChildren<Transform>(true))
                    if(!owned.Contains(t) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(t,path))owned.Add(t);}
                var model=tree.Find("Model");if(!model)throw new InvalidDataException("旧树缺少 Model："+tree.name);
                var renderers=model.GetComponentsInChildren<MeshRenderer>(true).Where(r=>owned.Contains(r.transform) &&
                    AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(r))==BirchfoldWorldImporter.Art+"/models/"+original.name+".fbx").ToArray();
                if(renderers.Length==0)throw new InvalidDataException("旧树不存在可识别的原模型渲染器："+tree.name);
                var hide=renderers.Where(r=>r.enabled).ToArray();
                if(old && PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject)==wanted && hide.Length==0){current++;continue;}
                if(!old && (hide.Length==0 || !model.gameObject.activeInHierarchy || tree.Cast<Transform>().Any(t=>!owned.Contains(t) && External(t)))){custom++;continue;}
                if(old && PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject)!=wanted && (old.localPosition!=Vector3.zero || old.localRotation!=Quaternion.identity || old.localScale!=Vector3.one ||
                    PrefabUtility.HasPrefabInstanceAnyOverrides(old.gameObject,false) || old.GetComponentsInChildren<Transform>(true).Any(t=>!owned.Contains(t)))){custom++;continue;}
                changes.Add(new Change{anchor=tree,wanted=wanted,old=old,hide=hide});
            }
            // The linked scatter root and its collider stay put. Stage all new renderers before retiring any old visual.
            try {
                int n=0;foreach(var c in changes){
                    if((n++ & 63)==0)EditorUtility.DisplayProgressBar("桦坡村 · 外部乔木","原位替换树冠和树干",.25f+.65f*n/changes.Count);
                    if(c.old && PrefabUtility.GetCorrespondingObjectFromSource(c.old.gameObject)==c.wanted)continue;
                    c.added=((GameObject)PrefabUtility.InstantiatePrefab(c.wanted,c.anchor)).transform;
                    c.added.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);c.added.localScale=Vector3.one;
                    foreach(var t in c.added.GetComponentsInChildren<Transform>(true))owned.Add(t);
                }
                foreach(var c in changes)foreach(var r in c.hide){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
            } catch {
                foreach(var c in changes){if(c.added)Object.DestroyImmediate(c.added.gameObject);foreach(var r in c.hide){r.enabled=true;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}}
                throw;
            }
            foreach(var c in changes)if(c.added && c.old){foreach(var t in c.old.GetComponentsInChildren<Transform>(true))owned.Remove(t);Object.DestroyImmediate(c.old.gameObject);}
            if(changes.Count>0 || current>0){world.externalTreesInstalled=true;if(changes.Count>0 || owned.Count!=world.generated.Length)world.generated=owned.Where(t=>t).ToArray();EditorUtility.SetDirty(world);}
            Debug.Log($"外部树替换完成：本次 {changes.Count} 棵，已是目标 {current} 棵；缺少对应种类 {missing} 棵，保留手工覆盖/已隐藏 {custom} 棵。石块、原始根变换和碰撞体未改动。");
        }
    }
}
