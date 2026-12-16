using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace Birchfold
{
    internal static class BirchfoldSync
    {
        const string DefaultZip = @"D:\Pipeline\renders\stage_7\birchfold_unity6_urp.zip";
        const string History = "Library/BirchfoldSyncedFiles.json";
        static string Hash(string file) { using var stream=File.OpenRead(file); using var sha=SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(stream)); }
        static bool Allowed(string name) => name=="README.md" || name=="material_manifest.json" ||
            (name.StartsWith("models/", StringComparison.Ordinal) && name.EndsWith(".fbx", StringComparison.Ordinal)) ||
            (name.StartsWith("textures/", StringComparison.Ordinal) && name.EndsWith(".png", StringComparison.Ordinal)) ||
            (name.StartsWith("terrain/", StringComparison.Ordinal) && new[]{".png",".raw",".json"}.Contains(Path.GetExtension(name))) ||
            (name.StartsWith("data/", StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal));
        static string Destination(string root,string name)
        {
            if(!Allowed(name) || name.Split('/').Any(p=>p=="."||p==".."||p.Length==0||p.IndexOfAny(Path.GetInvalidFileNameChars())>=0)||name.Contains("\\"))throw new InvalidDataException("Invalid export path: "+name);
            if (root == null) return BirchfoldLibraryPaths.Art(name);
            string dest=Path.GetFullPath(Path.Combine(root,name)); if(!dest.StartsWith(Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(name);return dest;
        }
        internal static void Run()
        {
            string zip=DefaultZip;
            if(!File.Exists(zip) && !Application.isBatchMode)zip=EditorUtility.OpenFilePanel("选择桦坡村 Stage 7 移交包","","zip");
            if(!File.Exists(zip))throw new FileNotFoundException("Missing Stage 7 handoff zip",zip);
            var old=File.Exists(History)?JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(History)):new Dictionary<string,string>();
            var next=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); string temp=Path.GetFullPath("Library/BirchfoldSync-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
            try {
                using(var archive=ZipFile.OpenRead(zip)) {
                    long bytes=0;const string prefix="05_unity_export/";
                    foreach(var e in archive.Entries.Where(e=>e.FullName.StartsWith(prefix,StringComparison.Ordinal)&&e.Name.Length>0)) {
                        string name=e.FullName.Substring(prefix.Length),dest=Destination(temp,name);
                        if(next.ContainsKey(name)|| e.Length<=0 || (bytes+=e.Length)>4L*1024*1024*1024 || next.Count>=4096)throw new InvalidDataException("Invalid export entry: "+name);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));e.ExtractToFile(dest);next.Add(name,Hash(dest));
                    }
                }
                foreach(string n in new[]{"material_manifest.json","terrain/terrain_meta.json","terrain/terrain_carved_513.raw","models/Stream_Water.fbx","data/unity_placements.json","data/unity_scatter_instances.json"})if(!next.ContainsKey(n))throw new InvalidDataException(n);
                var updates=new List<string>();var removes=new List<string>();
                foreach(var pair in next) {
                    string dest=Destination(null,pair.Key);if(File.Exists(dest)){string hash=Hash(dest);if(hash==pair.Value)continue;if(!old.TryGetValue(pair.Key,out string prior)||prior!=hash)throw new IOException("同步将覆盖本地改动，请先备份: "+dest);}updates.Add(pair.Key);
                }
                foreach(var p in old.Where(p=>!next.ContainsKey(p.Key))) {string dest=Destination(null,p.Key);if(!File.Exists(dest))continue;if(Hash(dest)!=p.Value)throw new IOException("不删除本地已编辑源文件: "+dest);removes.Add(p.Key);}
                foreach(var n in updates){string dest=Destination(null,n);Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(Destination(temp,n),dest,true);}
                foreach(var n in removes)if(!AssetDatabase.DeleteAsset(Destination(null,n)))throw new IOException(n);
                File.WriteAllText(History,JsonConvert.SerializeObject(next));AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"Birchfold sync: {next.Count} files, {updates.Count} changed, {removes.Count} removed.");
            } finally {Directory.Delete(temp,true);}
        }
    }
}
