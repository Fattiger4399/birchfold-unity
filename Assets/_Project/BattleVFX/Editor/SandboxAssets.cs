using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Sin.BattleVfx.Editor
{
    static class SandboxAssets
    {
        internal const string Root = "Assets/_Project/BattleVFX";
        const string Generated = Root + "/Generated/";
        internal static readonly string[] Ids = { "vfx.fireball", "vfx.water_dragon", "vfx.chain_lightning", "vfx.purple_detonation" };
        static readonly Color[] Palette = {
            new Color(.23f,.7f,.85f), new Color(1,.24f,.055f), new Color(.55f,.92f,1),
            new Color(.8f,.095f,.65f), new Color(.72f,.52f,.21f), new Color(.72f,.79f,.84f)
        };

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'), Path.GetFileName(path))))
                throw new IOException("Could not create " + path);
        }
        static T Existing<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset is T found) return found;
            if (asset || File.Exists(path) || Directory.Exists(path)) throw new IOException("Refusing to replace " + path);
            return null;
        }
        static T Data<T>(string file, Action<T> setup = null) where T : ScriptableObject
        {
            string path = Generated + file + ".asset";
            var asset = Existing<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            if (!AssetDatabase.Contains(asset)) throw new IOException(path);
            return asset;
        }
        internal static Material Material(string file, string shaderName, Action<Material> setup = null)
        {
            string path = Generated + file + ".mat";
            var mat = Existing<Material>(path);
            if (mat) return mat;
            var shader = Shader.Find(shaderName);
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Missing or invalid shader: " + shaderName);
            mat = new Material(shader) { name = file, enableInstancing = true };
            setup?.Invoke(mat);
            AssetDatabase.CreateAsset(mat, path);
            if (!AssetDatabase.Contains(mat)) throw new IOException(path);
            return mat;
        }
        static SpellVisual Prefab(string id, SpellKind kind, Material effect, Material water)
        {
            string path = Generated + id + ".prefab";
            var saved = Existing<GameObject>(path);
            if (!saved)
            {
                var go = new GameObject(id);
                try
                {
                    var spell = go.AddComponent<SpellVisual>();
                    spell.kind = kind;
                    spell.effectMaterial = effect;
                    spell.waterMaterial = water;
                    saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                    if (!saved) throw new IOException(path);
                }
                finally { Object.DestroyImmediate(go); }
            }
            if (!saved.TryGetComponent<SpellVisual>(out var visual)) throw new InvalidOperationException("Missing SpellVisual: " + path);
            return visual;
        }

        internal static PresentationRegistrySO Registry()
        {
            EnsureFolder(Root + "/Generated");
            var fx = Material("SpellFX", "Sin/BattleVFX/SpellFX");
            var water = Material("WaterDragonFlow", "Sin/BattleVFX/WaterDragonFlow");
            var kinds = (SurfaceKind[])Enum.GetValues(typeof(SurfaceKind));
            var surfaces = new SurfacePresentationSO[kinds.Length];
            foreach (var kind in kinds)
            {
                var mat = Material(kind + "Decal", "Sin/VFX/SurfaceDecal", m => m.SetFloat("_SurfaceKind", (int)kind));
                surfaces[(int)kind] = Data<SurfacePresentationSO>(kind.ToString(), s =>
                {
                    s.kind = kind; s.decalMaterial = mat; s.edgeMaterial = fx; s.edgeColor = Palette[(int)kind];
                });
            }
            var stamps = new[] { SurfaceKind.Fire, SurfaceKind.Water, SurfaceKind.ElectrifiedWater, SurfaceKind.PurpleOoze };
            var shapes = new[] { AimShape.Arc, AimShape.Channel, AimShape.Circle, AimShape.Circle };
            var travel = new[] { .52f, .78f, .08f, .24f };
            var skills = new SkillPresentationSO[Ids.Length];
            for (int i = 0; i < Ids.Length; i++)
            {
                var visual = Prefab(Ids[i], (SpellKind)i, fx, water);
                skills[i] = Data<SkillPresentationSO>(Ids[i], s =>
                {
                    s.presentationId = Ids[i]; s.prefab = visual; s.surface = stamps[i]; s.aim = shapes[i];
                    s.groundImpact = visual.kind == SpellKind.Fireball || visual.kind == SpellKind.PurpleDetonation;
                    s.lightColor = Palette[(int)s.surface]; s.travelSeconds = travel[i];
                    s.lightIntensity = i == 0 || i == 3 ? 14 : 9;
                    s.cameraStrength = i == 2 ? .095f : .16f;
                });
            }
            return Data<PresentationRegistrySO>("PresentationRegistry", r => { r.skills = skills; r.surfaces = surfaces; });
        }

        internal static VolumeProfile UpgradeLookAssets()
        {
            var maps = SandboxTextureBake.LoadOrBake();
            string[] slots = { "_FbmTex", "_VoronoiTex", "_SmokeTex", "_SplatTex", "_StreakTex" };
            if (maps.Length != slots.Length || Array.Exists(maps, t => !t || t.width != 512 || t.height != 512))
                throw new InvalidOperationException("Incomplete BattleVFX texture bake.");

            void Bind(string file, string shader)
            {
                var mat = Existing<Material>(Generated + file + ".mat");
                if (!mat || !mat.shader || mat.shader.name != shader || !mat.HasProperty(slots[0]) || ShaderUtil.ShaderHasError(mat.shader))
                    throw new InvalidOperationException("Expected upgraded " + shader + " on generated material " + file);
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!mat.HasProperty(slots[i]) || mat.GetTexture(slots[i]) == maps[i]) continue;
                    mat.SetTexture(slots[i], maps[i]);
                    changed = true;
                }
                if (changed) { EditorUtility.SetDirty(mat); AssetDatabase.SaveAssetIfDirty(mat); }
            }
            Bind("SpellFX", "Sin/BattleVFX/SpellFX");
            Bind("WaterDragonFlow", "Sin/BattleVFX/WaterDragonFlow");
            foreach (SurfaceKind kind in Enum.GetValues(typeof(SurfaceKind))) Bind(kind + "Decal", "Sin/VFX/SurfaceDecal");

            var profile = Data<VolumeProfile>("BattleVFX Look");
            void Add<T>(Action<T> setup) where T : VolumeComponent
            {
                if (profile.Has<T>()) return; // Keep art direction edits on subsequent upgrades.
                var component = profile.Add<T>();
                setup(component);
                AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }
            Add<Tonemapping>(t => t.mode.Override(TonemappingMode.ACES));
            Add<Bloom>(b => { b.threshold.Override(1f); b.intensity.Override(.45f); b.scatter.Override(.65f); });
            Add<SplitToning>(t =>
            {
                t.shadows.Override(new Color(.46f,.49f,.52f));
                t.highlights.Override(new Color(.54f,.51f,.47f));
            });
            Add<Vignette>(v => { v.intensity.Override(.16f); v.smoothness.Override(.47f); });
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }

        internal static void Verify(PresentationRegistrySO registry)
        {
            void Check(bool valid, string why) { if (!valid) throw new InvalidOperationException("BattleVFX self-check: " + why); }
            Check(registry && registry.skills != null && registry.surfaces != null, "registry");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in registry.skills)
            {
                Check(s && !string.IsNullOrWhiteSpace(s.presentationId) && seen.Add(s.presentationId), "missing/duplicate skill");
                Check(s.prefab && s.prefab.effectMaterial && s.prefab.waterMaterial, s.presentationId + " prefab");
                Check(s.hitstopMs >= 60 && s.hitstopMs <= 90 && s.aftermathDelay >= .12f && s.aftermathDelay <= .18f, s.presentationId + " impact/aftermath");
                Check(s.anticipationSeconds >= 0 && s.travelSeconds > 0 && s.lightDecay != null && s.lightDecay.length > 0, s.presentationId + " timing");
                float last = s.TravelProgress(0);
                Check(last == 0, "speed curve start");
                for (int i = 1; i <= 64; i++)
                {
                    float next = s.TravelProgress(i / 64f);
                    Check(next >= last && next <= 1.00001f, "speed curve: " + s.presentationId);
                    last = next;
                }
                Check(Mathf.Approximately(last, 1), "speed curve end");
            }
            for (int i = 0; i < Ids.Length; i++)
                Check(registry.Skill(Ids[i]) && registry.Skill(Ids[i]).prefab.kind == (SpellKind)i, Ids[i]);
            var expected = (SurfaceKind[])Enum.GetValues(typeof(SurfaceKind));
            Check(registry.surfaces.Length == expected.Length, "surface count");
            foreach (var kind in expected)
            {
                var s = registry.Surface(kind);
                Check(s && s.decalMaterial && s.edgeMaterial && s.diameter > 0 && s.lifetime > 0, "surface " + kind);
                var m = s.decalMaterial;
                Check(m.HasProperty("_SurfaceKind") && Mathf.RoundToInt(m.GetFloat("_SurfaceKind")) == (int)kind, "decal profile " + kind);
                Check(m.FindPass("DBufferProjector") >= 0 || m.FindPass("DecalScreenSpaceProjector") >= 0, "no supported projector pass: " + kind);
            }
        }
    }
}
