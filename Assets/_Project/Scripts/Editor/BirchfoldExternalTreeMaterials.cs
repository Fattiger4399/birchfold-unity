using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using Object = UnityEngine.Object;
using static Birchfold.BirchfoldExternalTreePrefabs;

namespace Birchfold
{
    internal sealed class BirchfoldExternalTreeMaterials
    {
        enum Map { Color, Normal, Opacity }
        static readonly string[] LeafWords = { "foliage", "leaves", "leaf", "needle", "frond", "canopy", "crown" };
        static readonly string[] WoodWords = { "bark", "wood", "branch", "trunk", "stem", "twig" };
        static readonly string[] NormalWords = { "normal", "nrm" };
        static readonly string[] OpacityWords = { "opacity", "alpha", "transparency", "cutout", "mask" };
        static readonly string[] OtherData = { "rough", "gloss", "occlusion", "metallic", "specular", "height", "displace", "ambient", "bump" };
        readonly string dir, shared, kind;
        readonly Dictionary<(Material, bool), Material> materials = new Dictionary<(Material, bool), Material>();
        internal readonly string[] Nearby;

        internal BirchfoldExternalTreeMaterials(string source, string dir, string shared, string kind)
        {
            this.dir = dir; this.shared = shared; this.kind = kind;
            string folder = source.Substring(0, source.LastIndexOf('/'));
            Nearby = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => AssetImporter.GetAtPath(p) is TextureImporter && (!Sources.Contains(folder) || p.IndexOf('/', folder.Length + 1) < 0 ||
                    p.StartsWith(folder + "/Textures/", StringComparison.OrdinalIgnoreCase) || p.StartsWith(folder + "/Maps/", StringComparison.OrdinalIgnoreCase)))
                .Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
        }

        static string Words(string name) => new string(name.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        static bool Has(string text, string[] words) => words.Any(text.Contains);
        static bool FileTexture(Texture texture) => texture && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter;
        static (Texture2D tex, string prop) Assigned(Material source, params string[] props)
        {
            foreach (var prop in props) if (source.HasProperty(prop) && source.GetTexture(prop) is Texture2D t && AssetDatabase.Contains(t)) return (t, prop);
            return (null, null);
        }

        internal bool IsLeaf(Material m, MeshRenderer r)
        {
            Require(m, "unassigned slot on " + r.name + "; assign distinct named bark and leaf/needle materials.");
            string name = Words(m.name);
            if (Has(name, LeafWords) || m.IsKeywordEnabled("_ALPHATEST_ON") || (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > .5f) || m.GetTag("RenderType", false) == "TransparentCutout") return true;
            if (Has(name, WoodWords)) return false;
            var tex = Assigned(m, "_BaseMap", "_MainTex").tex;
            string hint = Words((tex ? tex.name : "") + " " + r.name);
            Require(Has(hint, LeafWords) != Has(hint, WoodWords), "ambiguous slot '" + m.name + "' on " + r.name + "; name bark/trunk and leaves/needles separately (not by slot number).");
            return Has(hint, LeafWords);
        }

        static bool MatchesMap(string file, Map map)
        {
            string n = Words(file); bool normal = Has(n, NormalWords) || file.EndsWith("_n", StringComparison.OrdinalIgnoreCase) || file.EndsWith("_nor", StringComparison.OrdinalIgnoreCase);
            bool opacity = Has(n, OpacityWords) && !n.Contains("basecolor") && !n.Contains("albedo") && !n.Contains("diffuse");
            if (map == Map.Normal) return normal;
            if (map == Map.Opacity) return opacity && !normal;
            return !normal && !opacity && !Has(n, OtherData) && !file.EndsWith("_ao", StringComparison.OrdinalIgnoreCase);
        }

        Texture2D Resolve(Material m, bool leaf, Map map, Texture2D assigned)
        {
            if (FileTexture(assigned)) return assigned;
            var role = leaf ? LeafWords : WoodWords;
            string slot = Words(m.name), embedded = assigned ? Words(assigned.name) : "";
            var ranked = Nearby.Where(p => MatchesMap(Path.GetFileNameWithoutExtension(p), map)).Select(p =>
            {
                string n = Words(Path.GetFileNameWithoutExtension(p));
                int weight = n == embedded ? 100 : n.StartsWith(slot, StringComparison.Ordinal) ? 70 : n.Contains(slot) ? 60 : Has(n, role) ? 20 : 0;
                if (weight > 0 && n.Contains("lod") && !slot.Contains("lod")) weight -= 10;
                return (path: p, weight);
            }).Where(c => c.weight > 0).OrderByDescending(c => c.weight).ToArray();
            if (ranked.Length == 0)
            {
                Require(!assigned, "extract embedded '" + assigned?.name + "' to a separate image and reassign the " + map + " map on " + m.name);
                Require(map != Map.Color, "missing " + (leaf ? "leaf RGBA" : "bark") + " albedo on " + m.name + "; assign Base Map or place a slot-named *_basecolor image beside the model.");
                return null;
            }
            Require(ranked.Length == 1 || ranked[0].weight > ranked[1].weight, "ambiguous " + map + " maps for " + m.name + ": " +
                string.Join(", ", ranked.Where(v => v.weight == ranked[0].weight).Select(v => v.path)) + "; assign the intended map explicitly.");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ranked[0].path);
        }

        static Texture2D Decode(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try { Require(t.LoadImage(File.ReadAllBytes(path)), "separate opacity packing expects PNG/JPG inputs: " + path); return t; }
            catch { Object.DestroyImmediate(t); throw; }
        }

        static byte[] WithOpacity(string colorPath, string opacityPath)
        {
            var color = Decode(colorPath); Texture2D mask = null;
            try
            {
                mask = Decode(opacityPath);
                Require(color.width == mask.width && color.height == mask.height, "align opacity and color to the same resolution/UVs, then retry: " + opacityPath);
                var pixels = color.GetPixels32(); var opacity = mask.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var v = opacity[i];
                    if (Math.Abs(v.r - v.g) > 3 || Math.Abs(v.r - v.b) > 3) throw new InvalidDataException("Expected grayscale opacity (white = foliage); pack the intended channel into base alpha: " + opacityPath);
                    pixels[i].a = v.r;
                }
                color.SetPixels32(pixels); color.Apply(false); return color.EncodeToPNG();
            }
            finally { Object.DestroyImmediate(color); if (mask) Object.DestroyImmediate(mask); }
        }

        Texture2D TextureFor(Texture2D input, bool normal, bool leaf, float cutoff, Texture2D opacity = null)
        {
            string src = AssetDatabase.GetAssetPath(input), mask = opacity ? AssetDatabase.GetAssetPath(opacity) : "";
            var source = (TextureImporter)AssetImporter.GetAtPath(src);
            string key = AssetDatabase.AssetPathToGUID(src) + (opacity ? "_" + AssetDatabase.AssetPathToGUID(mask) : "");
            string path = shared + "/" + (normal ? "Normal_" : leaf ? "Leaf_" : "Bark_") + key + (opacity ? ".png" : Path.GetExtension(src).ToLowerInvariant());
            var old = Owned<Texture2D>(path);
            string recipe = "TreeMap1:" + AssetDatabase.GetAssetDependencyHash(src) + (opacity ? AssetDatabase.GetAssetDependencyHash(mask).ToString() : "") + ":" + Mathf.RoundToInt(cutoff * 100);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var alpha = leaf ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            bool height = normal && source.textureType == TextureImporterType.NormalMap && source.convertToNormalmap;
            bool flip = normal && (source.flipGreenChannel || (source.textureType != TextureImporterType.NormalMap && Words(input.name).Contains("normaldx")));
            bool Correct(TextureImporter i) => i && i.textureType == type && i.sRGBTexture == !normal && !i.isReadable && i.mipmapEnabled && i.anisoLevel == 8 &&
                i.filterMode == FilterMode.Trilinear && i.wrapModeU == source.wrapModeU && i.wrapModeV == source.wrapModeV && i.maxTextureSize == source.maxTextureSize &&
                i.textureCompression == source.textureCompression && (!normal || (i.convertToNormalmap == height && i.flipGreenChannel == flip)) &&
                i.alphaSource == alpha && i.alphaIsTransparency == leaf && i.mipMapsPreserveCoverage == leaf && (!leaf || Mathf.Approximately(i.alphaTestReferenceValue, cutoff));
            var previous = old ? AssetImporter.GetAtPath(path) as TextureImporter : null;
            if (Correct(previous) && previous.userData == recipe) return old;
            // Edit only our own import settings, even when a donor references a shared project atlas.
            if (opacity) File.WriteAllBytes(path, WithOpacity(src, mask)); else File.Copy(src, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); Require(texture, "cannot import copied texture: " + path);
            if (!old) Claim(texture);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = type;
            imp.sRGBTexture = !normal; imp.mipmapEnabled = true; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 8;
            imp.wrapModeU = source.wrapModeU; imp.wrapModeV = source.wrapModeV; imp.maxTextureSize = source.maxTextureSize;
            if (normal) { imp.convertToNormalmap = height; imp.flipGreenChannel = flip; }
            imp.alphaSource = alpha;
            imp.alphaIsTransparency = leaf; imp.mipMapsPreserveCoverage = leaf; if (leaf) imp.alphaTestReferenceValue = cutoff;
            imp.isReadable = leaf; imp.textureCompression = leaf ? TextureImporterCompression.Uncompressed : source.textureCompression;
            imp.SaveAndReimport();
            if (leaf)
            {
                try
                {
                    var pixels = AssetDatabase.LoadAssetAtPath<Texture2D>(path).GetPixels32(0);
                    bool clear = false, visible = false;
                    foreach (var p in pixels) { clear |= p.a < cutoff * 255; visible |= p.a >= cutoff * 255; if (clear && visible) break; }
                    Require(clear && visible, "no usable cutout at " + cutoff + " in " + src + "; supply actual leaf alpha, or a same-size white-opaque grayscale *_opacity.png beside the model.");
                }
                finally
                {
                    imp = (TextureImporter)AssetImporter.GetAtPath(path);
                    imp.isReadable = false; imp.textureCompression = source.textureCompression; imp.SaveAndReimport();
                }
            }
            Stamp(path, recipe); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal Material MaterialFor(Material source, bool leaf)
        {
            if (materials.TryGetValue((source, leaf), out var cached)) return cached;
            Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long id), "expected a persistent named material: " + source.name);
            var shader = Shader.Find(leaf ? "Birchfold/Tree Foliage" : "Universal Render Pipeline/Lit");
            Require(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "missing or broken " + (leaf ? "Birchfold/Tree Foliage" : "URP Lit") + " shader");
            var (assigned, prop) = Assigned(source, "_BaseMap", "_MainTex");
            var color = Resolve(source, leaf, Map.Color, assigned);
            var scale = prop != null ? source.GetTextureScale(prop) : Vector2.one;
            var offset = prop != null ? source.GetTextureOffset(prop) : Vector2.zero;
            var maskSlot = leaf ? Assigned(source, "_OpacityMap", "_AlphaMap", "_TransparencyMap") : default;
            var mask = leaf ? Resolve(source, true, Map.Opacity, maskSlot.tex) : null;
            Require(maskSlot.prop == null || (source.GetTextureScale(maskSlot.prop) == scale && source.GetTextureOffset(maskSlot.prop) == offset), "separate opacity and base map need matching UV transforms: " + source.name);
            float cutoff = leaf && kind != "Birch" ? BirchfoldTreeUpgrader.SpruceCutoff : .45f;
            var atlas = TextureFor(color, false, leaf, cutoff, mask);
            var material = !leaf && source.shader == shader ? new Material(source) : new Material(shader);
            try
            {
                if (leaf) BirchfoldTreeUpgrader.ConfigureLeaf(material, atlas, kind == "Birch", kind == "Blighted", cutoff, false);
                else
                {
                    material.SetTexture("_BaseMap", atlas); material.enableInstancing = true;
                    material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
                    material.SetFloat("_Surface", 0); material.SetFloat("_AlphaClip", 0); material.SetFloat("_Metallic", 0);
                    material.SetFloat("_Smoothness", Mathf.Clamp(source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .28f, 0, .38f));
                    var normal = Resolve(source, false, Map.Normal, Assigned(source, "_BumpMap", "_NormalMap").tex);
                    Require(normal, "missing bark normal on " + source.name + "; assign its Normal Map or place a slot-named *_normal image beside the model.");
                    material.SetTexture("_BumpMap", TextureFor(normal, true, false, 0));
                    material.SetFloat("_BumpScale", source.HasProperty("_BumpScale") ? source.GetFloat("_BumpScale") : 1);
                    BaseShaderGUI.SetMaterialKeywords(material, LitGUI.SetMaterialKeywords);
                }
                material.SetTextureScale("_BaseMap", scale); material.SetTextureOffset("_BaseMap", offset);
                return materials[(source, leaf)] = Store(material, (leaf ? dir : shared) + "/" + (leaf ? "LeafMat_" : "BarkMat_") + guid + "_" + id + ".mat");
            }
            finally { if (material && !EditorUtility.IsPersistent(material)) Object.DestroyImmediate(material); }
        }
    }
}
