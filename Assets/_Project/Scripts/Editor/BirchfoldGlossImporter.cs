using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Birchfold
{
    // A tiny source recipe gives each atlas/metal combination a stable GUID. Unity's import cache owns the large mip chain.
    [ScriptedImporter(1, "bfgloss")]
    internal sealed class BirchfoldGlossImporter : ScriptedImporter
    {
        [Serializable] internal class Recipe { public string roughness, metallicMap; public int metalByte; }

        static Color32[] ReadPixels(AssetImportContext context, string relative, out int width, out int height)
        {
            var path = BirchfoldMaterials.Source(relative, context.assetPath.StartsWith(BirchfoldInteriorSync.Output + "/", StringComparison.Ordinal) ? "EnterableVista/textures" : "textures");
            context.DependsOnSourceAsset(path);
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("Unreadable PNG: " + path);
                width = image.width;
                height = image.height;
                return image.GetPixels32();
            }
            finally { DestroyImmediate(image); }
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var recipe = JsonUtility.FromJson<Recipe>(File.ReadAllText(ctx.assetPath));
            var pixels = ReadPixels(ctx, recipe.roughness, out var w, out var h);
            Color32[] metal = null;
            if (!string.IsNullOrEmpty(recipe.metallicMap))
            {
                metal = ReadPixels(ctx, recipe.metallicMap, out var mw, out var mh);
                if (w != mw || h != mh) throw new InvalidDataException("Metallic/roughness size mismatch: " + ctx.assetPath);
            }
            byte constant = checked((byte)recipe.metalByte);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(metal == null ? constant : metal[i].r, 0, 0, (byte)(255 - pixels[i].r));
            var map = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = Path.GetFileNameWithoutExtension(ctx.assetPath), filterMode = FilterMode.Trilinear };
            map.SetPixels32(pixels);
            map.Apply(true, false);
            map.Compress(false);
            map.Apply(false, true);
            ctx.AddObjectToAsset("metallicGloss", map);
            ctx.SetMainObject(map);
        }
    }
}
