using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class NormalizedFoliageImports : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!NormalizedFoliageLibrary.IsLibraryAsset(assetPath)) return;
        var t = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        bool normal = file.EndsWith("_normal"), linear = normal || file.EndsWith("_roughness") || file.EndsWith("_metallicgloss");
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = !linear;
        t.flipGreenChannel = false;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = !linear;
        t.anisoLevel = 4;
        t.mipmapEnabled = true;
    }
    void OnPreprocessModel()
    {
        if (!NormalizedFoliageLibrary.IsLibraryAsset(assetPath)) return;
        var m = (ModelImporter)assetImporter;
        m.bakeAxisConversion = true; m.useFileUnits = true; m.globalScale = 1;
        m.importAnimation = false; m.importCameras = false; m.importLights = false;
        m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        m.isReadable = Path.GetFileName(assetPath).StartsWith("ph_", StringComparison.Ordinal);
    }
}

public static class NormalizedFoliageLibrary
{
    internal const string Art = "Assets/_Project/Art/foliage", Prefabs = "Assets/_Project/Prefabs/foliage";
    internal const string Source = "../02_assets/foliage/external_foliage_library/normalized";
    const string Owner = "NormalizedFoliage";
    [Serializable] internal class Slot {
        public string slot_name, alpha_mode, basecolor, normal, roughness;
        public float[] base_color_factor;
        public float roughness_factor, metallic_factor;
    }
    [Serializable] internal class Entry {
        public string asset_id, category, fbx, fbx_sha256;
        public string[] lod_objects;
        public Dictionary<string,Slot> slots;
        // Only the unchanged donor manifest carries the original numbered folder names.
        internal string Type => category.Length > 3 && char.IsDigit(category[0]) && char.IsDigit(category[1]) && category[2]=='_'
            ? category.Substring(3) : category;
        internal string Folder => Art + "/" + Type + "/" + asset_id;
        internal string ModelPath => Folder + "/" + asset_id + ".fbx";
        internal string PathToPrefab => Prefabs + "/" + Type + "/" + asset_id + ".prefab";
    }
    [Serializable] class Manifest { public Entry[] assets; }
    const string ManifestFile = "/normalized_manifest.json";
    static (string path, DateTime modified) importManifest;
    static HashSet<string> importFolders;
    internal static bool IsLibraryAsset(string path)
    {
        if (!path.StartsWith(Art + "/", StringComparison.Ordinal)) return false;
        string manifest = File.Exists(Art + ManifestFile) ? Art + ManifestFile : Source + ManifestFile;
        if (!File.Exists(manifest)) return false;
        var version = (manifest, File.GetLastWriteTimeUtc(manifest));
        if (importFolders == null || version != importManifest)
        {
            importFolders = Entries().Select(e => e.Folder).ToHashSet(StringComparer.Ordinal);
            importManifest = version;
        }
        return importFolders.Contains(path.Substring(0,path.LastIndexOf('/')));
    }
    internal static Entry[] Entries(bool upstream=false) {
        string folder=upstream||!File.Exists(Art+ManifestFile)?Source:Art;
        return JsonConvert.DeserializeObject<Manifest>(File.ReadAllText(folder+ManifestFile)).assets.Where(e=>!string.IsNullOrEmpty(e.fbx)).ToArray();
    }
    internal static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
    internal static string Hash(string file) {
        using var sha = SHA256.Create(); using var stream = File.OpenRead(file);
        return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static void PackGloss(string source, string dest)
    {
        var tex = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        try {
            Require(tex.LoadImage(File.ReadAllBytes(source)), source);
            var pixels = tex.GetPixels32();
            for (int i=0;i<pixels.Length;i++) pixels[i] = new Color32(0,0,0,(byte)(255-pixels[i].r));
            tex.SetPixels32(pixels); tex.Apply();
            File.WriteAllBytes(dest,tex.EncodeToPNG());
        } finally { Object.DestroyImmediate(tex); }
    }
    static string Gloss(string rough) => Path.GetFileNameWithoutExtension(rough) + "_MetallicGloss.png";
    [MenuItem("Sin/Lookdev/1. Sync Normalized Foliage Library")]
    public static void Sync()
    {
        var entries = Entries(true);
        Require(entries.Length == 111 && entries.Select(e=>e.asset_id).Distinct().Count()==111,"Expected 111 unique runtime models.");
        var changed = new HashSet<string>(); int packed = 0;
        var packedSources = new Dictionary<string,string>();
        foreach (var e in entries) {
            string from = Path.Combine(Source,e.fbx);
            Require(e.fbx == e.category+"/"+e.asset_id+"/"+e.asset_id+".fbx" && Hash(from)==e.fbx_sha256, "FBX manifest mismatch: "+e.asset_id);
            Directory.CreateDirectory(e.Folder); Directory.CreateDirectory(Path.GetDirectoryName(e.PathToPrefab));
            foreach (var file in Directory.EnumerateFiles(Path.GetDirectoryName(from),"*.png").Append(from)) {
                string dest = e.Folder+"/"+Path.GetFileName(file);
                if (File.Exists(dest) && Hash(file)==Hash(dest)) continue;
                File.Copy(file,dest,true); changed.Add(dest);
            }
            foreach (string rough in e.slots.Values.Select(s=>s.roughness).Where(s=>!string.IsNullOrEmpty(s)).Distinct()) {
                string gloss = e.Folder+"/"+Gloss(rough);
                string sourceHash=Hash(e.Folder+"/"+rough);
                if (!File.Exists(gloss) || AssetImporter.GetAtPath(gloss)?.userData!=sourceHash) {
                    PackGloss(e.Folder+"/"+rough,gloss); packedSources[gloss]=sourceHash; packed++;
                }
            }
        }
        string manifest=Art+ManifestFile;
        if(!File.Exists(manifest)||Hash(manifest)!=Hash(Source+ManifestFile))
            File.Copy(Source+ManifestFile,manifest,true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var pair in packedSources) {
            var settings=AssetImporter.GetAtPath(pair.Key); settings.userData=pair.Value;AssetDatabase.WriteImportSettingsIfDirty(pair.Key);
        }
        foreach (var e in entries) MakePrefab(e);
        Debug.Log($"Normalized foliage: {entries.Length} verified prefabs, {changed.Count} changed source files, {packed} gloss maps packed.");
    }

    static void CheckOwnership(string path)
    {
        var obj = AssetDatabase.LoadMainAssetAtPath(path);
        Require(!File.Exists(path) || (obj && AssetDatabase.GetLabels(obj).Contains(Owner)),"Unowned library asset: "+path);
    }
    static void Label(Object obj) => AssetDatabase.SetLabels(obj,new[]{Owner});
    static Material MaterialFor(Entry e, Slot slot, Vector4 height)
    {
        bool leaf = slot.alpha_mode=="MASK";
        var shader = Shader.Find(leaf?"Sin/Normalized Foliage":"Universal Render Pipeline/Lit");
        Require(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"Unsupported shader: "+e.asset_id);
        string path=e.Folder+"/"+slot.slot_name+".mat"; CheckOwnership(path);
        var mat = new Material(shader) { name=slot.slot_name, enableInstancing=true };
        Texture Map(string file) {
            if (string.IsNullOrEmpty(file)) return null;
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(e.Folder+"/"+file);
            Require(texture,e.asset_id+"/"+file); return texture;
        }
        try {
            mat.SetTexture("_BaseMap",Map(slot.basecolor));
            var factor=slot.base_color_factor; mat.SetColor("_BaseColor",new Color(factor[0],factor[1],factor[2],1));
            if (!string.IsNullOrEmpty(slot.normal)) { mat.SetTexture("_BumpMap",Map(slot.normal)); mat.EnableKeyword("_NORMALMAP"); }
            if (leaf) {
                bool needles=e.Type=="conifer_trees" || e.asset_id.Contains("juniper");
                mat.SetFloat("_Cutoff",needles?.52f:.45f);
                float season=e.Type=="broadleaf_trees"?.86f:e.Type=="grass_sedges"?.58f:e.Type=="shrubs_bushes"?.47f:.13f;
                if(e.asset_id.Contains("sedge")||e.asset_id.Contains("reed")||e.asset_id.Contains("cattail"))season=.12f;
                mat.SetFloat("_Autumn",needles?.035f:season); mat.SetVector("_HeightPlane",height);
                mat.SetFloat("_Wind",needles?.032f:.047f);
            } else {
                mat.SetFloat("_Smoothness",1-slot.roughness_factor); mat.SetFloat("_Metallic",slot.metallic_factor);
                if (!string.IsNullOrEmpty(slot.roughness)) {
                    mat.SetTexture("_MetallicGlossMap",Map(Gloss(slot.roughness)));
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness",1);
                }
            }
            var old=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old) { EditorUtility.CopySerializedIfDifferent(mat,old); AssetDatabase.SaveAssetIfDirty(old); return old; }
            AssetDatabase.CreateAsset(mat,path); Label(mat); return mat;
        } finally { if (!EditorUtility.IsPersistent(mat)) Object.DestroyImmediate(mat); }
    }

    static void MakePrefab(Entry e)
    {
        string modelPath=e.ModelPath;
        var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var meshRenderers=model.GetComponentsInChildren<MeshRenderer>(true);
        var remaps=importer.GetExternalObjectMap();
        var slots=new Dictionary<string,Material>();
        var actualNames=new Dictionary<string,string>();
        foreach (var pair in e.slots) {
            string name=pair.Key;
            bool Matches(string n) => n==name || System.Text.RegularExpressions.Regex.Replace(n,@"\.\d{3}$","")==name;
            var renderer=meshRenderers.FirstOrDefault(r=>r.sharedMaterials.Any(m=>m && Matches(m.name)));
            Require(renderer, "Missing named FBX slot "+modelPath+" / "+name+"; present: "+string.Join(",",meshRenderers.SelectMany(r=>r.sharedMaterials).Select(m=>m?m.name:"null").Distinct()));
            var local=model.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
            var bounds=Birchfold.BirchfoldFoliageRenderer.TransformBounds(local,renderer.GetComponent<MeshFilter>().sharedMesh.bounds);
            var plane=local.GetRow(1); plane.w-=bounds.min.y; plane/=Mathf.Max(.001f,bounds.size.y);
            var rendered=renderer.sharedMaterials.First(m=>m && Matches(m.name));
            actualNames[name]=remaps.Where(kv=>kv.Value==rendered && Matches(kv.Key.name)).Select(kv=>kv.Key.name).SingleOrDefault() ?? rendered.name;
            slots[name]=MaterialFor(e,pair.Value,plane);
        }
        bool dirty=false;
        foreach (var pair in slots) {
            var key=new AssetImporter.SourceAssetIdentifier(typeof(Material),actualNames[pair.Key]);
            if(remaps.TryGetValue(key,out var mapped) && mapped==pair.Value) continue;
            importer.AddRemap(key,pair.Value); dirty=true;
        }
        if (dirty) importer.SaveAndReimport();
        model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        CheckOwnership(e.PathToPrefab);
        var root=Object.Instantiate(model); root.name=e.asset_id;
        try {
            foreach(var group in root.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(group);
            var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
            var lods=new LOD[3]; float[] thresholds={.19f,.065f,.009f};
            for(int i=0;i<e.lod_objects.Length;i++) {
                var rs=renderers.Where(r=>r.name==e.lod_objects[i]).ToArray();
                Require(rs.Length==1 && rs[0].sharedMaterials.All(m=>m && slots.Values.Contains(m)), "Invalid named LOD / material remap: "+e.lod_objects[i]);
                rs[0].enabled=true; lods[i]=new LOD(thresholds[i],rs);
            }
            if(e.lod_objects.Length==2) {
                var one=lods[1].renderers[0]; var two=Object.Instantiate(one.gameObject,one.transform.parent);
                two.name=e.asset_id+"_LOD2"; var filter=two.GetComponent<MeshFilter>();
                string path=e.Folder+"/"+two.name+".asset"; CheckOwnership(path);
                var mesh=NormalizedFoliageReduction.Reduce(filter.sharedMesh); mesh.name=two.name;
                var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(old){ EditorUtility.CopySerializedIfDifferent(mesh,old); AssetDatabase.SaveAssetIfDirty(old); Object.DestroyImmediate(mesh); filter.sharedMesh=old; }
                else {AssetDatabase.CreateAsset(mesh,path); Label(mesh); filter.sharedMesh=mesh;}
                lods[2]=new LOD(thresholds[2],new[]{two.GetComponent<MeshRenderer>()});
            }
            var groupNew=root.AddComponent<LODGroup>(); groupNew.fadeMode=LODFadeMode.None; groupNew.SetLODs(lods); groupNew.RecalculateBounds();
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,e.PathToPrefab); Require(prefab,e.PathToPrefab); Label(prefab);
            Validate(e,prefab);
        } finally {Object.DestroyImmediate(root);}
    }
    internal static void Validate(Entry entry, GameObject prefab) {
        var settings=(ModelImporter)AssetImporter.GetAtPath(entry.ModelPath);
        Require(settings.bakeAxisConversion && settings.useFileUnits && Mathf.Approximately(settings.globalScale,1),entry.asset_id+" import scale/axis");
        var groups=prefab.GetComponentsInChildren<LODGroup>(true);
        Require(groups.Length==1 && groups[0].fadeMode==LODFadeMode.None,entry.asset_id);
        var levels=groups[0].GetLODs(); var all=prefab.GetComponentsInChildren<MeshRenderer>(true);
        Require(levels.Length==3 && levels.SelectMany(l=>l.renderers).Distinct().Count()==all.Length && all.Length==3,entry.asset_id+" LOD coverage");
        for(int i=0;i<3;i++) {
            var r=levels[i].renderers.Single(); var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            Require(r.enabled && r.name==entry.asset_id+"_LOD"+i && mesh && mesh.subMeshCount==r.sharedMaterials.Length,entry.asset_id+" LOD "+i);
            foreach(var m in r.sharedMaterials) {
                Require(m && m.enableInstancing && m.shader && m.shader.name!="Hidden/InternalErrorShader" && m.shader.isSupported && !ShaderUtil.ShaderHasError(m.shader),r.name+" material");
                var slot=entry.slots[m.name];
                Require((string.IsNullOrEmpty(slot.basecolor)||m.GetTexture("_BaseMap")) && (string.IsNullOrEmpty(slot.normal)||m.GetTexture("_BumpMap")) &&
                        (string.IsNullOrEmpty(slot.roughness)||slot.alpha_mode=="MASK"||m.GetTexture("_MetallicGlossMap")),m.name+" missing texture");
            }
        }
    }
}
