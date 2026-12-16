using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    internal static class BirchfoldInteriorSync
    {
        internal const string Root = BirchfoldLibraryPaths.ArtRoot + "/architecture/EnterableVista";
        internal static string Input(string relative) => BirchfoldLibraryPaths.Art("EnterableVista/" + relative);
        internal const string Output = BirchfoldLibraryPaths.ArtRoot + "/architecture/Generated/EnterableVista";
        internal const string Church = "Asset_Timber_Church_Enterable.fbx", Farm = "Asset_Farmhouse_A_Enterable.fbx", Vista = "Vista_Surround_Mountains.fbx";
        const string Manifest = "enterable_manifest.json", Receipt = "stage8_generated.json", Owner = "Birchfold8:";
        static readonly string[] Required = {Church, Farm, Vista, Manifest, "vista_surround_albedo.png", "qa_stage8.json", "README.md"};
        internal static void Check(bool ok, string message) { if (!ok) throw new InvalidDataException("Birchfold interiors: " + message); }
        static string Hex(byte[] hash) => BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        internal static string Hash(string path)
        {
            using var file = File.OpenRead(path); using var sha = SHA256.Create();
            return Hex(sha.ComputeHash(file));
        }
        internal static string Leaf(string name)
        {
            Check(!string.IsNullOrWhiteSpace(name) && name==name.Trim() && Regex.IsMatch(name, @"\A[A-Za-z0-9_][A-Za-z0-9_ ·-]*\z"), "invalid asset name: " + name); return name;
        }
        static Dictionary<string,string> Inventory(string dir)
        {
            var json = JObject.Parse(File.ReadAllText(dir + "/" + Receipt), new JsonLoadSettings {DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error});
            var files = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in json.Properties())
            {
                Check(Required.Contains(p.Name) || Regex.IsMatch(p.Name, @"\Atextures/[A-Za-z0-9_]+/[A-Za-z0-9_]+\.png\z"), "invalid bundle path: " + p.Name);
                string digest = (string)p.Value; Check(digest != null && Regex.IsMatch(digest, @"\A[0-9a-f]{64}\z"), "invalid SHA-256: " + p.Name);
                files.Add(p.Name, digest);
            }
            Check(Required.All(files.ContainsKey) && files.Count < 1024, "incomplete or excessive bundle inventory");
            files.Add(Receipt, Hash(dir + "/" + Receipt)); return files;
        }
        internal static (JObject manifest, Dictionary<string,string> files) Sync()
        {
            string upstream = Path.GetFullPath(Path.Combine(Application.dataPath,"../../05_unity_export/enterable_vista"));
            bool local = !Directory.Exists(upstream); string source = local ? Root : upstream;
            string SourceFile(string relative) => local ? Input(relative) : Path.Combine(upstream, relative);
            var files = Inventory(source); string receipt = Root + "/" + Receipt;
            var old = File.Exists(receipt) ? Inventory(Root) : new Dictionary<string,string>();
            // Only the shipped receipt or one previously stamped by this sync can authorize replacement.
            bool owned = old.TryGetValue(Receipt,out string prior) && (prior == "5b73c6b4bb58d7c09d1feed215a1246f68c5f6b7fd6ddb9ef8df5a976ffabcd1" || AssetImporter.GetAtPath(receipt)?.userData == Owner + prior);
            Check(!local || owned,"local bundle receipt is unrecognized; restore the verified handoff before importing");
            var writes = new List<string>();
            foreach (var p in files)
            {
                Check(Hash(SourceFile(p.Key)) == p.Value, "damaged handoff file: " + p.Key);
                string path = Input(p.Key);
                if (local) continue;
                if (File.Exists(path)) { string h = Hash(path);
                    Check(owned && old.TryGetValue(p.Key, out var previous) && (previous == h || h == p.Value), "preserving modified/unowned file: " + path);
                    if (h == p.Value) continue; }
                else Check(!File.Exists(path + ".meta"), "orphaned GUID at " + path);
                writes.Add(p.Key);
            }
            var data = JObject.Parse(File.ReadAllText(SourceFile(Manifest)));
            Check((int)data["version"] == 1 && (string)data["units"] == "metres" && (string)data["buildings"]?["church"]?["fbx"] == Church &&
                (string)data["buildings"]?["farmhouse"]?["fbx"] == Farm && (string)data["vista"]?["fbx"] == Vista && (string)data["vista"]?["albedo"] == "vista_surround_albedo.png", "unrecognized manifest");
            foreach (var slot in data["buildings"].Children<JProperty>().SelectMany(b => b.Value["materials"]))
            {
                Leaf((string)slot["name"]);
                foreach (var k in new[]{"base_color","roughness","normal","emission","metallic_map"})
                    if ((string)slot[k] is string rel) Check(rel.StartsWith("textures/",StringComparison.Ordinal) && files.ContainsKey(rel), "unlisted texture: " + rel);
            }
            foreach (var key in writes.OrderBy(k => k == Receipt))
            {
                string path = Input(key); Directory.CreateDirectory(Path.GetDirectoryName(path));
                // File.Replace leaves the GUID and previous complete file intact if writing the new bytes fails.
                string tmp = "Library/" + Guid.NewGuid().ToString("N");
                try { File.Copy(SourceFile(key),tmp); Check(Hash(tmp) == files[key], "upstream changed during sync: " + key);
                    if (File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path); }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            if (writes.Count != 0 || !AssetImporter.GetAtPath(receipt) || !AssetImporter.GetAtPath(Root + "/" + Church)) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(receipt); Check(imp, "bundle receipt not imported");
            if (!local && imp.userData != Owner + files[Receipt]) { imp.userData = Owner + files[Receipt]; AssetDatabase.WriteImportSettingsIfDirty(receipt); }
            return (data,files);
        }
        internal static string RecoveredMaterialStamp(byte[] data,string info)
        {
            var legacy = Regex.Match(info ?? "", @"\ABirchfold8:([0-9a-f]{32}):([0-9a-f]{64})\z");
            if (!legacy.Success) return null;
            // URP 17 inserts this exact AssetVersion v10 document before or after the material, depending on its local ID.
            var doc = Regex.Match(Encoding.ASCII.GetString(data), @"(?m)^--- !u!114 &-?[1-9][0-9]{0,18}\n(?<body>(?s:.*?))(?=^--- !u!|\z)");
            if (!doc.Success) return null;
            using var sha = SHA256.Create(); var body = doc.Groups["body"];
            if (Hex(sha.ComputeHash(data,body.Index,body.Length)) != "fb01f799a25af3757fb00d0a5c0b162eb3d46c18981927e7236d1a82cc94b799") return null;
            using var prior = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            prior.AppendData(data,0,doc.Index); int end = doc.Index + doc.Length;
            prior.AppendData(data,end,data.Length-end);
            if (Hex(prior.GetHashAndReset()) != legacy.Groups[2].Value) return null;
            return Owner + legacy.Groups[1].Value + ":" + Hex(sha.ComputeHash(data));
        }
        internal static bool Current(string path,string stamp)
        {
            if (!File.Exists(path)) { Check(!File.Exists(path+".meta") && !Directory.Exists(path), "occupied path: " + path); return false; }
            var imp = AssetImporter.GetAtPath(path); string info = imp?.userData, bytes = ":" + Hash(path);
            string protect = "preserving unowned/modified asset: " + path;
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            Check(info != null && info.StartsWith(Owner,StringComparison.Ordinal) && main && !EditorUtility.IsDirty(main),protect);
            // d4c326f serialized the new, empty door.thresholdLink on the released church.
            // The two exact byte hashes allow its old receipt to advance without claiming artist edits.
            const string oldChurch = ":62fdf9d22d54b8d99a0c1cdc0b9922049e5d97c967b3a79bee5f16296c6348bf";
            const string newChurch = ":804d15d249c72335eef3ed4f990fef96fa1c7c8156e910df3a49579b6fd0d61a";
            if (bytes == newChurch && info.EndsWith(oldChurch,StringComparison.Ordinal) &&
                path == BirchfoldLibraryPaths.Prefab(Path.GetFileNameWithoutExtension(Church))) {
                Check(!EditorUtility.IsDirty(imp),protect);
                info = info.Substring(0,info.Length-oldChurch.Length) + bytes;
                imp.userData = info; AssetDatabase.WriteImportSettingsIfDirty(path);
            }
            if (path.EndsWith(".mat",StringComparison.Ordinal) &&
                (path.StartsWith(Output+"/",StringComparison.Ordinal) || path == BirchfoldLibraryPaths.Art("Generated/EnterableVista/MAT_Vista_Surround_Mountains.mat"))) {
                Check(main is Material && !EditorUtility.IsDirty(imp) && AssetDatabase.LoadAllAssetsAtPath(path).All(o=>o && !EditorUtility.IsDirty(o)),protect);
                if (!info.EndsWith(bytes,StringComparison.Ordinal)) {
                    Check(new FileInfo(path).Length <= 1024*1024,protect);
                    string recovered = RecoveredMaterialStamp(File.ReadAllBytes(path),info);
                    Check(recovered != null,protect);
                    imp.userData = recovered; AssetDatabase.WriteImportSettingsIfDirty(path);
                    return recovered.StartsWith(Owner+stamp+":",StringComparison.Ordinal);
                }
            }
            Check(info.EndsWith(bytes,StringComparison.Ordinal),protect);
            return info == Owner + stamp + bytes;
        }
        internal static void Stamp(string path,string stamp)
        {
            var imp = AssetImporter.GetAtPath(path); imp.userData = Owner + stamp + ":" + Hash(path); AssetDatabase.WriteImportSettingsIfDirty(path);
        }
    }
}
