using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace Sin.BattleHud
{
    public static class VellumAssets
    {
        const string UI = "Assets/_Project/UI/";
        [Serializable] class Manifest { public HudArt.Entry[] icons = null; }
        [Serializable] class Frames { public Frame[] textures = null; }
        [Serializable] class Frame { public string file, wrap; public Slice slice; }
        [Serializable] class Slice { public int left, bottom, right, top; }

        [MenuItem("Sin/UI/Build Vellum Assets")]
        public static void Build()
        {
            var frames = JsonUtility.FromJson<Frames>(File.ReadAllText(UI + "Textures/Frames/9slice_manifest.json"));
            foreach (var frame in frames.textures)
            {
                var s = frame.slice;
                Import(UI + "Textures/Frames/" + frame.file, new Vector4(s.left,s.bottom,s.right,s.top), frame.wrap == "Repeat");
            }
            foreach (var path in Directory.GetFiles(UI + "Textures/Vellum", "*.png"))
                Import(path.Replace('\\','/'));
            foreach (var path in Directory.GetFiles(UI + "BattleHUD/Editor", "*.png"))
                Import(path.Replace('\\','/'));
            foreach (var path in Directory.GetFiles(UI + "ClassSelect/Resources/ClassSelect/Portraits", "*.png"))
                Import(path.Replace('\\','/'));

            var data = JsonUtility.FromJson<Manifest>(File.ReadAllText(UI + "Textures/Icons/icons_manifest.json"));
            var ids = new HashSet<string>();
            foreach (var icon in data.icons)
            {
                if (!ids.Add(icon.id) || !icon.path.StartsWith("Textures/Icons/", StringComparison.Ordinal) || icon.path.Contains(".."))
                    throw new InvalidDataException(icon.id);
                Import(UI + icon.path);
                icon.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(UI + icon.path);
                if (!icon.texture) throw new FileNotFoundException(icon.path);
            }
            if (ids.Count != 27) throw new InvalidDataException("Expected 27 icon IDs.");
            const string folder = UI + "BattleHUD/Resources";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(UI+"BattleHUD","Resources");
            const string asset = folder + "/VellumArt.asset";
            var art = AssetDatabase.LoadAssetAtPath<HudArt>(asset);
            if (!art) { art = ScriptableObject.CreateInstance<HudArt>(); AssetDatabase.CreateAsset(art, asset); }
            art.icons = data.icons;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
            var fonts = new Dictionary<string,FontAsset>();
            foreach (var file in Directory.GetFiles(UI+"Fonts","*.ttf"))
            {
                string path = file.Replace('\\','/'), key = Path.GetFileNameWithoutExtension(path);
                string dest = UI+"Fonts/"+key+".asset";
                var source = AssetDatabase.LoadAssetAtPath<Font>(path);
                var font = AssetDatabase.LoadAssetAtPath<FontAsset>(dest);
                if (!font)
                {
                    font = FontAsset.CreateFontAsset(source, 52, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                    if (!font) throw new InvalidDataException(path);
                    font.name = key;
                    font.atlasTexture.name = key+" Atlas";
                    font.material.name = key+" Material";
                    AssetDatabase.CreateAsset(font, dest);
                    AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                    AssetDatabase.AddObjectToAsset(font.material, font);
                    EditorUtility.SetDirty(font);
                }
                if (font.sourceFontFile != source || !font.material || !font.atlasTexture || font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                    throw new InvalidDataException(dest);
                fonts.Add(key,font);
            }
            foreach (var pair in fonts)
            {
                var f = pair.Value;
                if (pair.Key.StartsWith("Inter") || pair.Key.StartsWith("EBGaramond"))
                {
                    f.fallbackFontAssetTable = new List<FontAsset> { fonts[pair.Key.StartsWith("Inter")?"NotoSansSC-Regular":"NotoSerifSC-SemiBold"] };
                    EditorUtility.SetDirty(f);
                }
                AssetDatabase.SaveAssetIfDirty(f);
            }
            Debug.Log($"Vellum ready: {fonts.Count} TextCore fonts, {ids.Count} icon bindings");
        }

        static void Import(string path, Vector4 border = default, bool repeat = false)
        {
            bool mip = path.Contains("/Portraits/") || path.Contains("/Editor/Portrait") || path.Contains("/Icons/");
            float bias = path.Contains("/Icons/") ? -.5f : 0;
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single &&
                imp.textureCompression == TextureImporterCompression.Uncompressed && imp.spriteBorder == border &&
                imp.wrapMode == wrap && imp.mipmapEnabled == mip && imp.npotScale == TextureImporterNPOTScale.None &&
                imp.filterMode == FilterMode.Bilinear && Mathf.Approximately(imp.mipMapBias, bias) && imp.sRGBTexture && imp.alphaIsTransparency) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.spriteBorder = border;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = wrap;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipMapBias = bias;
            imp.sRGBTexture = imp.alphaIsTransparency = true;
            imp.mipmapEnabled = mip;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
    }
}