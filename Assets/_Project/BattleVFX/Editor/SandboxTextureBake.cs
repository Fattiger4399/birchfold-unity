using System;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
#endif

namespace Sin.BattleVfx.Editor
{
    internal static class SandboxTextureBake
    {
        internal const int Size = 512;
        internal const string Folder = "Assets/_Project/BattleVFX/Textures";
        internal static readonly string[] Names = { "T_Noise_FBM", "T_Noise_Voronoi", "T_Smoke_Cloud", "T_Splat_Mask", "T_Spark_Streak" };
        internal static string PathFor(int i) => Folder + "/" + Names[i] + ".png";

#if UNITY_EDITOR
        internal static Texture2D[] LoadOrBake()
        {
            SandboxAssets.EnsureFolder(Folder);
            var textures = new Texture2D[Names.Length];
            var scratch = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
            try
            {
                for (int i = 0; i < Names.Length; ++i)
                {
                    string path = PathFor(i);
                    byte[] mask = Pixels(i);
                    bool changed = !File.Exists(path) || !Matches(File.ReadAllBytes(path), mask, scratch);
                    if (changed)
                    {
                        scratch.Reinitialize(Size, Size, TextureFormat.RGBA32, false);
                        var rgb = new Color32[mask.Length];
                        for (int j = 0; j < rgb.Length; j++) rgb[j] = new Color32(mask[j], mask[j], mask[j], 255);
                        scratch.SetPixels32(rgb);
                        byte[] png = scratch.EncodeToPNG();
                        if (png == null || !Matches(png, mask, scratch)) throw new IOException("PNG round-trip failed: " + path);
                        File.WriteAllBytes(path, png); // Keep the existing .meta / GUID.
                    }
                    if (changed || AssetImporter.GetAtPath(path) == null)
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (!importer) throw new IOException("Not an imported texture: " + path);
                    if (Configure(importer)) importer.SaveAndReimport();
                    textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (!textures[i] || textures[i].width != Size || textures[i].height != Size)
                        throw new IOException("Expected an imported 512px mask: " + path);
                }
                return textures;
            }
            finally { UnityEngine.Object.DestroyImmediate(scratch); }
        }

        static bool Matches(byte[] src, byte[] mask, Texture2D scratch)
        {
            // Check IHDR before asking the decoder to allocate. PNG compression and metadata aren't part of the artwork.
            if (src.Length < 33 || src[0] != 137 || src[1] != 80 || src[2] != 78 || src[3] != 71 ||
                src[16] != 0 || src[17] != 0 || src[18] != (Size >> 8) || src[19] != (Size & 255) ||
                src[20] != 0 || src[21] != 0 || src[22] != (Size >> 8) || src[23] != (Size & 255) ||
                !scratch.LoadImage(src) || scratch.width != Size || scratch.height != Size) return false;
            var actual = scratch.GetPixels32();
            for (int j = 0; j < mask.Length; j++)
                if (actual[j].r != mask[j] || actual[j].g != mask[j] || actual[j].b != mask[j] || actual[j].a != 255) return false;
            return true;
        }

        internal static bool Configure(TextureImporter t)
        {
            if (t.textureType == TextureImporterType.Default && !t.sRGBTexture && t.mipmapEnabled &&
                t.wrapModeU == TextureWrapMode.Repeat && t.wrapModeV == TextureWrapMode.Repeat &&
                t.filterMode == FilterMode.Bilinear && t.textureCompression == TextureImporterCompression.Uncompressed &&
                t.maxTextureSize >= Size && t.alphaSource == TextureImporterAlphaSource.None) return false;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = false;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = Math.Max(Size, t.maxTextureSize);
            t.alphaSource = TextureImporterAlphaSource.None;
            return true;
        }
#endif
        // Samples are linear grayscale in Unity order: index zero is the lower-left texel.
        internal static byte[] Pixels(int field)
        {
            var mask = new byte[Size * Size];
            int min = 255, max = 0;
            for (int y = 0; y < Size; ++y)
                for (int x = 0; x < Size; ++x)
                {
                    byte v = (byte)(Clamp(Sample(field, (x + .5) / Size, (y + .5) / Size)) * 255 + .5);
                    mask[y * Size + x] = v;
                    min = Math.Min(min, (int)v); max = Math.Max(max, (int)v);
                }
            if (min > 4 || max < 250) throw new InvalidOperationException("Mask lost contrast: " + Names[field]);
            return mask;
        }

        static double Clamp(double x) => Math.Max(0, Math.Min(1, x));
        static double Smooth(double lo, double hi, double x) { x = Clamp((x - lo) / (hi - lo)); return x * x * (3 - 2 * x); }
        static double Mix(double a, double b, double t) => a + (b - a) * t;
        static double Frac(double x) => x - Math.Floor(x);
        static uint Hash(int x, int y, int period, int seed)
        {
            x %= period; y %= period;
            if (x < 0) x += period;
            if (y < 0) y += period;
            unchecked
            {
                uint h = (uint)x * 0x1f123bb5u ^ (uint)y * 0x5f356495u ^ (uint)seed;
                h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }
        static double Gradient(uint h, double x, double y)
        {
            if ((h & 1) != 0) x = -x;
            if ((h & 2) != 0) y = -y;
            return (h & 4) == 0 ? (x + y) * .70710678118 : (h & 8) == 0 ? x : y;
        }
        static double Noise(double u, double v, int period, int seed)
        {
            double x = u * period, y = v * period;
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            x -= ix; y -= iy;
            double sx = x*x*x*(x*(x*6-15)+10), sy = y*y*y*(y*(y*6-15)+10);
            double a = Gradient(Hash(ix, iy, period, seed), x, y), b = Gradient(Hash(ix+1, iy, period, seed), x-1, y);
            double c = Gradient(Hash(ix, iy+1, period, seed), x, y-1), d = Gradient(Hash(ix+1, iy+1, period, seed), x-1, y-1);
            return Mix(Mix(a, b, sx), Mix(c, d, sx), sy);
        }
        static double Fbm(double u, double v) => .55 * Noise(u, v, 5, 47) + .29 * Noise(v, -u, 11, 151)
            + .16 * Noise(u, v, 23, 239) + .086 * Noise(-v, u, 47, 811) + .043 * Noise(u, v, 97, 997);

        internal static double Sample(int field, double u, double v)
        {
            u = Frac(u); v = Frac(v);
            if (field == 0)
            {
                double p = u + .22 * Noise(u, v, 3, 753), q = v + .26 * Noise(v, u, 4, 309);
                return Smooth(-.17, .17, Fbm(p + .14*Noise(p, q, 7, 717), q) + .11*Math.Abs(Noise(p, q, 13, 461)));
            }
            if (field == 1) return Voronoi(u, v);
            // The last three images are single atlas cells; no neighbouring copy can bleed into their silhouettes.
            double margin = Math.Min(Math.Min(u, 1-u), Math.Min(v, 1-v));
            if (margin <= .045) return 0;
            double value;
            switch (field)
            {
                case 2: value = Smoke(u, v); break;
                case 3: value = Splat(u, v); break;
                case 4: value = Streak(u, v); break;
                default: throw new ArgumentOutOfRangeException(nameof(field));
            }
            return value * Smooth(.045, .078, margin);
        }

        static double Voronoi(double u, double v)
        {
            const int cells = 8;
            double x = cells * (u + .037 * Noise(v, u, 4, 381)), y = cells * (v + .044 * Noise(u, v, 5, 211));
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            double first = 100, second = 100, ax = 0, ay = 0, bx = 0, by = 0;
            for (int j = iy-1; j <= iy+1; j++)
                for (int i = ix-1; i <= ix+1; i++)
                {
                    uint h = Hash(i, j, cells, 1492);
                    double dx = i + .1 + .8*(h & 65535)/65535.0 - x, dy = j + .1 + .8*(h >> 16)/65535.0 - y;
                    double d = dx*dx + dy*dy;
                    if (d < first) { second = first; bx = ax; by = ay; first = d; ax = dx; ay = dy; }
                    else if (d < second) { second = d; bx = dx; by = dy; }
                }
            double edge = (second-first)/(2*Math.Sqrt((ax-bx)*(ax-bx) + (ay-by)*(ay-by)));
            double width = .034 + .021*Noise(u, v, 11, 728);
            return 1 - Smooth(width*.45, width*2, edge);
        }

        static double Ellipse(double x, double y, double rx, double ry) => 1 - (x*x/(rx*rx) + y*y/(ry*ry));
        static double Smoke(double u, double v)
        {
            double n = Fbm(u, v);
            double x = u - .5 + .18*Noise(u, v, 5, 227) + .035*Noise(u, v, 18, 89);
            double y = v - .5 + .15*Noise(v, u, 4, 953) + .025*Noise(v, u, 23, 701);
            double head = Math.Max(Ellipse(x+.14, y-.13, .19, .13), Ellipse(x-.09, y-.17, .16, .19));
            double belly = Math.Max(Ellipse(x-.17, y+.015, .16, .14), Ellipse(x+.09, y+.04, .215, .17));
            double tail = Ellipse(x+.14+.44*(y+.17), y+.19, .108, .18);
            double shape = Math.Max(Math.Max(head, belly), tail);
            double curls = Fbm(u + .19*Noise(u, v, 3, 727), v + .15*Noise(v, u, 5, 281));
            return Smooth(-.33, .29, shape + n*.7) * Mix(.14, 1.08, Smooth(-.26, .19, curls + .085*shape + .12*y));
        }

        static double Splat(double u, double v)
        {
            double x = u-.43, y = v-.47, n = Fbm(u, v), grain = Noise(u, v, 63, 827);
            double t = .88*x + .475*y + .064*Noise(u,v,7,185) + .019*Noise(v,u,27,601);
            double s = -.475*x + .88*y + .083*Noise(v,u,8,763) + .025*Noise(u,v,21,899);
            double pool = Math.Max(Ellipse(t+.12,s+.04-.25*t,.195,.136), Ellipse(t+.048,s-.071+.34*t,.137,.127));
            pool = Math.Max(pool, Ellipse(t+.072,s+.135+.53*t,.092,.105));
            double lower = Ellipse(t-.067,s+.076+.038*Math.Sin(11*t)-.52*t*t,.272,.068);
            double middle = Ellipse(t-.15,s-.027-.20*t+.023*Math.Sin(16*t),.235,.044);
            double crest = Ellipse(t-.116,s-.082-.50*t+.019*Math.Sin(23*t),.167,.027);
            double bank = Math.Max(pool, Math.Max(lower, Math.Max(middle,crest))) + 1.08*n + .38*grain;
            double pores = Math.Max(Ellipse(t+.153,s+.042-.30*(t+.153),.049,.019),
                Math.Max(Ellipse(t+.042,s-.061+.49*(t+.042),.029,.018), Ellipse(t+.193,s-.082,.039,.051)));
            bank = Math.Min(bank, -pores-.10*grain);
            double deposit = Smooth(-.58,-.37,bank) * Mix(.12,.43,Smooth(-.19,.24,n+.24*grain));
            double wet = Smooth(-.09,.10,bank) * Mix(.77,1.1,Smooth(-.21,.17,n+.26*bank));

            // A spray fan lands beyond the torn sheet; droplets are independent of its runnels.
            double big = Math.Max(Ellipse(t-.378,s-.16-.29*(t-.378),.033,.016),
                Math.Max(Ellipse(t-.30,s+.117+.34*(t-.30),.022,.012), Ellipse(t-.414,s-.007+.26*(t-.414),.017,.009)));
            double mist = 0;
            double lane = Ellipse(t-.28, s-.01-.22*t, .265, .204);
            if (lane > -.2)
            {
                double a = t*29, b = s*29;
                uint h = Hash((int)Math.Floor(a),(int)Math.Floor(b),67,1271);
                if ((h & 255)/255.0 < .32*Clamp(lane+.20))
                {
                    double dx = Frac(a)-.28-.44*((h >> 8) & 255)/255.0;
                    double dy = Frac(b)-.28-.44*((h >> 16) & 255)/255.0;
                    double r = .07+.20*Math.Pow((h >> 24)/255.0,2);
                    mist = Smooth(-.32,.20,Ellipse(dx,dy-.18*dx,r,r*.69));
                }
            }
            return Math.Max(Math.Max(deposit, wet), Math.Max(Smooth(-.16,.10,big+.17*n), mist));
        }

        static double Slash(double u, double v, double center, double bottom, double span, double radius, double lean)
        {
            double t = (v-bottom)/span;
            if (t <= 0 || t >= 1) return 0;
            double width = radius * Math.Pow(t, .73) * Smooth(0,.16,1-t) + .001;
            double side = Math.Abs(u - center - lean*t - .009*t*t);
            return (1 - Smooth(width*.18, width, side)) * Smooth(0,.23,t) * Smooth(0,.07,1-t);
        }
        static double Streak(double u, double v) => Math.Max(Slash(u,v,.465,.07,.865,.044,.046),
            Math.Max(.81*Slash(u,v,.39,.24,.53,.015,.032), .70*Slash(u,v,.58,.38,.39,.012,-.023)));
    }

#if UNITY_EDITOR
    sealed class SandboxMaskImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SandboxTextureBake.Folder + "/", StringComparison.Ordinal)) return;
            for (int i = 0; i < SandboxTextureBake.Names.Length; i++)
                if (assetPath == SandboxTextureBake.PathFor(i)) { SandboxTextureBake.Configure((TextureImporter)assetImporter); return; }
        }
    }
#endif
}
