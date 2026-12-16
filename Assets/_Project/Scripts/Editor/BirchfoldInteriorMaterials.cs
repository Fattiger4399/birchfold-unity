using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static Birchfold.BirchfoldInteriorSync;

namespace Birchfold
{
    internal static class BirchfoldInteriorMaterials
    {
        const string Lit = "Universal Render Pipeline/Lit";
        internal static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidDataException("Not imported: " + path);
        static string Recipe(JToken row, string prefix)
        {
            string metal = (string)row["metallic_map"];
            return JsonUtility.ToJson(new BirchfoldGlossImporter.Recipe {roughness=prefix + (string)row["roughness"], metallicMap=metal == null ? "" : prefix+metal,
                metalByte=metal == null ? Mathf.RoundToInt(255f*(float)row["metallic"]) : 0});
        }
        static Texture2D Gloss(JToken row)
        {
            string recipe = Recipe(row,"EnterableVista/"), key = Hash128.Compute(recipe).ToString();
            string path = Output + "/Gloss_" + key + ".bfgloss";
            if (!Current(path,key)) { File.WriteAllText(path,recipe); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport); Stamp(path,key); }
            return Load<Texture2D>(path);
        }
        static Material Make(string name, Shader shader,string stamp,Action<Material> bind)
        {
            string path=BirchfoldLibraryPaths.Art("Generated/EnterableVista/"+Leaf(name)+".mat");
            BirchfoldMaterials.Folder(path.Substring(0,path.LastIndexOf('/')));
            if (Current(path,stamp)) return Load<Material>(path);
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path); var target=new Material(shader) {name=name,enableInstancing=true};
            try {
                bind(target);
                if (existing) EditorUtility.CopySerializedIfDifferent(target,existing);
                else AssetDatabase.CreateAsset(target,path);
                // URP marks its hidden version subasset dirty on creation; persist this file, not the artist's other assets.
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(path));
                Check(!AssetDatabase.LoadAllAssetsAtPath(path).Any(EditorUtility.IsDirty),"material not fully saved: "+path);
                Stamp(path,stamp); return Load<Material>(path);
            } finally { if (!EditorUtility.IsPersistent(target)) Object.DestroyImmediate(target); }
        }
        internal static bool ConfigureTexture(TextureImporter imp)
        {
            // A GUID-only .meta can load these square PNGs as Cubemaps; Lit requires Texture2D.
            bool changed = imp.textureShape != TextureImporterShape.Texture2D;
            if (changed) imp.textureShape = TextureImporterShape.Texture2D;
            if (imp.assetPath != Input("vista_surround_albedo.png")) return BirchfoldMaterials.ConfigureTexture(imp) || changed;
            if (imp.textureType == TextureImporterType.Default && imp.sRGBTexture && imp.mipmapEnabled && imp.wrapMode == TextureWrapMode.Clamp) return changed;
            imp.textureType=TextureImporterType.Default; imp.sRGBTexture=true; imp.mipmapEnabled=true; imp.wrapMode=TextureWrapMode.Clamp;
            return true;
        }
        internal static Dictionary<string,Material> Build(JObject manifest, Dictionary<string,string> files)
        {
            BirchfoldMaterials.Folder(Output);
            var maps=files.Keys.Where(k=>k.EndsWith(".png",StringComparison.Ordinal)).Select(Input).ToArray();
            using (new AssetDatabase.AssetEditingScope())
                foreach (var path in maps) {
                    var imp=AssetImporter.GetAtPath(path) as TextureImporter; Check(imp,"missing TextureImporter: "+path);
                    if (ConfigureTexture(imp)) imp.SaveAndReimport();
                }
            foreach (var path in maps) Check(AssetDatabase.LoadAssetAtPath<Texture2D>(path),"expected imported Texture2D: "+path);
            var lit=Shader.Find(Lit); var haze=Shader.Find("Birchfold/Vista Haze");
            Check(lit && haze && !ShaderUtil.ShaderHasError(lit) && !ShaderUtil.ShaderHasError(haze), "required URP Lit or Vista Haze shader is missing/broken");
            var result=new Dictionary<string,Material>(); var same=new Dictionary<string,bool>();
            bool Identical(string rel) {
                if (rel==null) return true;
                if (!same.TryGetValue(rel,out var value)) { var old=BirchfoldLibraryPaths.Art(rel); same[rel]=value=File.Exists(old) && Hash(old)==files[rel]; }
                return value;
            }
            Material Original(string name,JToken s) {
                var m=AssetDatabase.LoadAssetAtPath<Material>(BirchfoldLibraryPaths.Art("Generated/Materials/"+name+".mat"));
                if (!m || m.shader!=lit || !m.enableInstancing || !m.IsKeywordEnabled("_NORMALMAP") || !m.IsKeywordEnabled("_METALLICSPECGLOSSMAP") ||
                    m.GetFloat("_Smoothness")!=1 || m.GetColor("_BaseColor")!=Color.white || m.GetFloat("_BumpScale")!=1 || m.GetFloat("_Surface")!=0 ||
                    m.GetFloat("_AlphaClip")!=0 || m.GetFloat("_Cull")!=(float)CullMode.Off || m.GetFloat("_SmoothnessTextureChannel")!=0 ||
                    m.GetTextureScale("_BaseMap")!=Vector2.one || m.GetTextureOffset("_BaseMap")!=Vector2.zero) return null;
                foreach (var pair in new[]{("base_color","_BaseMap"),("normal","_BumpMap"),("emission","_EmissionMap")}) {
                    var rel=(string)s[pair.Item1]; var map=m.GetTexture(pair.Item2);
                    if (rel==null ? map!=null : (!Identical(rel) || AssetDatabase.GetAssetPath(map)!=BirchfoldLibraryPaths.Art(rel))) return null;
                }
                if (!Identical((string)s["roughness"]) || !Identical((string)s["metallic_map"])) return null;
                string gloss=AssetDatabase.GetAssetPath(m.GetTexture("_MetallicGlossMap"));
                if (!gloss.EndsWith(".bfgloss",StringComparison.Ordinal) || File.ReadAllText(gloss)!=Recipe(s,"")) return null;
                var strength=(float?)s["emission_strength"]??0;
                if (m.IsKeywordEnabled("_EMISSION")!=(strength>0) || (strength>0 && m.GetColor("_EmissionColor")!=new Color(strength,strength,strength,1))) return null;
                return m;
            }
            var slots=manifest["buildings"].Children<JProperty>().SelectMany(p=>p.Value["materials"]).GroupBy(s=>(string)s["name"]);
            foreach (var group in slots) {
                var s=group.First(); string name=group.Key; Check(group.All(other=>JToken.DeepEquals(other,s)), "inconsistent shared material: "+name);
                bool exterior=name.StartsWith("BF7_",StringComparison.Ordinal);
                var old=exterior ? Original(name,s) : null;
                if (old) { result.Add(name,old); continue; }
                var rough=(string)s["roughness"]; Texture2D packed=rough!=null ? Gloss(s) : null;
                Texture2D Map(string key) => (string)s[key] is string rel ? Load<Texture2D>(Input(rel)) : null;
                var baseMap=Map("base_color"); var normal=Map("normal"); var emit=Map("emission");
                string ids=string.Join(":",new[]{baseMap,normal,emit,packed}.Select(t=>t ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t)) : ""));
                result.Add(name,Make(name,lit,Hash128.Compute("Lit1"+s+ids).ToString(),m=>{
                    Check((float)s["metallic"]>=0 && (float)s["metallic"]<=1, "invalid metallic: " + name);
                    m.SetTexture("_BaseMap",baseMap); m.SetTexture("_BumpMap",normal); m.SetTexture("_MetallicGlossMap",packed);
                    m.SetFloat("_Metallic",(float)s["metallic"]); m.SetFloat("_Smoothness",packed ? 1f : 1f-(float)s["roughness_scalar"]);
                    if (exterior) m.SetFloat("_Cull",(float)CullMode.Off);
                    if (emit) { float strength=(float)s["emission_strength"]; m.SetTexture("_EmissionMap",emit); m.SetColor("_EmissionColor",new Color(strength,strength,strength,1)); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive; }
                    if (name=="Mat_CutSection_Cap") { m.SetColor("_BaseColor",new Color32(0x14,0x14,0x16,255)); m.SetFloat("_SpecularHighlights",0); m.SetFloat("_EnvironmentReflections",0); m.SetFloat("_Smoothness",0); }
                    BaseShaderGUI.SetMaterialKeywords(m,LitGUI.SetMaterialKeywords);
                }));
            }
            var vista=manifest["vista"]; string vistaName=(string)vista["material"], albedo=Input((string)vista["albedo"]);
            result.Add(vistaName,Make(vistaName,haze,"Vista1"+AssetDatabase.AssetPathToGUID(albedo),m=>m.SetTexture("_BaseMap",Load<Texture2D>(albedo))));
            return result;
        }
        internal static GameObject Model(string file,IEnumerable<string> names,Dictionary<string,Material> materials)
        {
            string path=Input(file); var imp=(ModelImporter)AssetImporter.GetAtPath(path); bool changed=BirchfoldMaterials.ConfigureModel(imp);
            if (!imp.preserveHierarchy) { imp.preserveHierarchy=true; changed=true; }
            // Forced UInt16 splits authored roof/floor nodes into MeshPart children with different material slots.
            if (imp.indexFormat!=ModelImporterIndexFormat.Auto) { imp.indexFormat=ModelImporterIndexFormat.Auto; changed=true; }
            var external=imp.GetExternalObjectMap(); var expected=names.ToDictionary(n=>n,n=>materials[n],StringComparer.Ordinal);
            foreach (var pair in expected) {
                var id=new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key);
                if (external.TryGetValue(id,out var bound) && bound==pair.Value) continue;
                imp.AddRemap(id,pair.Value); changed=true;
            }
            if (changed) { imp.SaveAndReimport(); imp=(ModelImporter)AssetImporter.GetAtPath(path); }
            Check(imp.useFileScale && Mathf.Approximately(imp.fileScale,.01f), "FBX must use its centimetre units: " + file);
            var model=Load<GameObject>(path); var used=model.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).ToHashSet();
            Check(used.SetEquals(expected.Values), "unmapped or missing FBX slot on "+file+": "+string.Join(",",used.Where(m=>!expected.ContainsValue(m)).Select(m=>m?m.name:"null")));
            return model;
        }
    }
}
