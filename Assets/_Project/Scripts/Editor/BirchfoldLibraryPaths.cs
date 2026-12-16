using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace Birchfold
{
    // Stage 7/8 manifests keep their export-relative names. Resolve them at the Unity boundary.
    public static class BirchfoldLibraryPaths
    {
        public const string ArtRoot = "Assets/_Project/Art";
        public const string PrefabRoot = "Assets/_Project/Prefabs";
        public const string World = ArtRoot + "/worlds/birchfold";
        internal const string Conifers = "foliage/conifer_trees", Broadleaves = "foliage/broadleaf_trees";
        static readonly Dictionary<string,string> materialCategories = new(StringComparer.Ordinal);
        static DateTime manifestTime;

        static string Category(string model)
        {
            if (model.StartsWith("Asset_Birch_", StringComparison.Ordinal)) return Broadleaves;
            if (model.StartsWith("Asset_Spruce_", StringComparison.Ordinal)) return Conifers;
            if (model == "Asset_Forest_Grass" || model == "Asset_Curled_Sedge" || model == "Eco_Dry_Stubble")
                return "foliage/grass_sedges";
            if (model == "Asset_Fern_Cluster" || model == "Asset_Hemostasis_Herb") return "foliage/ferns_groundcover";
            if (model.StartsWith("Asset_Wet_Boulder_", StringComparison.Ordinal) || model == "Asset_Stream_Pebbles")
                return "foliage/woodland_rocks";
            if (model.StartsWith("Asset_Farmhouse_", StringComparison.Ordinal) || model.Contains("Church") ||
                model.StartsWith("Asset_Wood_Fence_", StringComparison.Ordinal) || model == "Asset_Hay_Shed" ||
                model == "Asset_Stone_Wall_Seg" || model == "Asset_Pasture_Gate") return "architecture";
            if (model.StartsWith("Beyond the survey", StringComparison.Ordinal) || model == "Stream_Water" ||
                model == "Vista_Surround_Mountains") return "worlds/birchfold";
            return "props";
        }

        public static string Prefab(string model) => PrefabRoot + "/" + Category(model) + "/" + model + ".prefab";

        static string MaterialCategory(string name)
        {
            if (name == "MAT_StreamWater.mat" || name == "MAT_BirchfoldGradientSky.mat") return "worlds/birchfold";
            const string manifest = World + "/material_manifest.json";
            DateTime modified = File.GetLastWriteTimeUtc(manifest);
            if (modified != manifestTime || materialCategories.Count == 0)
            {
                materialCategories.Clear();
                foreach (var model in JObject.Parse(File.ReadAllText(manifest))["models"])
                    foreach (var slot in model["materials"])
                        materialCategories[((string)slot["name"]).TrimEnd() + ".mat"] = Category(((string)slot["base_color"]).Split('/')[1]);
                manifestTime = modified;
            }
            return materialCategories[name];
        }

        public static string Art(string relative)
        {
            string[] parts = relative.Split('/');
            if (parts[0] == "models" || parts[0] == "textures" || parts[0] == "SmoothedMeshes")
                return ArtRoot + "/" + Category(Path.GetFileNameWithoutExtension(parts[1])) + "/" + relative;
            if (parts[0] == "Generated" && parts[1] == "MetallicGloss")
                return ArtRoot + "/" + Category(parts[2]) + "/" + relative;
            if (relative.StartsWith("Generated/Materials/", StringComparison.Ordinal))
                return ArtRoot + "/" + MaterialCategory(parts[2]) + "/" + relative;
            if (parts[0] == "EnterableVista" || relative.StartsWith("Generated/EnterableVista/", StringComparison.Ordinal))
            {
                string name = parts[parts.Length - 1];
                if (name != "Vista_Surround_Mountains.fbx" && name != "vista_surround_albedo.png" &&
                    name != "vista_surround_albedo.mat" && name != "MAT_Vista_Surround_Mountains.mat")
                    return ArtRoot + "/architecture/" + relative;
            }
            return World + "/" + relative;
        }

        public static bool IsSurveyMaterial(string path) => path.StartsWith(ArtRoot + "/", StringComparison.Ordinal) &&
            path.Contains("/Generated/Materials/") && path.EndsWith(".mat", StringComparison.Ordinal);

        // Only run stage-7 import settings on the file a handoff with this relative name would produce.
        internal static bool IsHandoffPath(string path, string folder)
        {
            if (!path.StartsWith(ArtRoot + "/", StringComparison.Ordinal)) return false;
            int start = path.IndexOf("/" + folder + "/", ArtRoot.Length, StringComparison.Ordinal);
            return start >= 0 && path == Art(path.Substring(start + 1));
        }
    }
}
