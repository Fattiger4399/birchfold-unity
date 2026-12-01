using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Birchfold
{
    internal static class BirchfoldPolish
    {
        const string Prefabs = "Assets/_Project/Prefabs/Environment/";
        // Surveyed rock and fern anchors from stage55_bank, locked to the 20 mm hero 05 camera.
        // Scale and spin here are in the original Blender basis, not Unity Euler angles.
        static readonly (float x, float z, float spin, Vector3 scale)[] Rocks = {
            (399.3203f,253.8136f,165,new(.85f,.68f,.60f)), (399.5230f,255.0432f,177,new(1.56f,.64f,.54f)),
            (399.7551f,257.8139f,-4,new(1.75f,.94f,.69f)), (400.7990f,260.8089f,163,new(1.58f,.86f,.64f)),
            (398.5456f,260.7688f,195,new(1.55f,1f,.65f)), (401.6554f,261.8108f,-11,new(1.42f,.67f,.54f)) };
        static readonly (float x, float z, float spin, Vector3 scale)[] Ferns = {
            (399.2640f,254.3974f,18,new(1.28f,1.03f,1.20f)), (398.6758f,257.1614f,141,new(1.82f,1.44f,1.55f)),
            (400.1989f,260.0200f,-83,new(1.63f,1.32f,1.51f)), (399.7381f,261.1084f,-32,new(1.35f,1.61f,1.38f)),
            (399.7126f,254.9262f,151,new(1.15f,1.10f,1.19f)) };

        [MenuItem("Birchfold/3. Apply Visual Polish", false, 3)]
        public static void Apply()
        {
            var world = BirchfoldSceneTools.World();
            ApplyTo(world);
            if (world.densityDressing) BirchfoldGroundUpgrade.Apply(world);
            BirchfoldExplorationSetup.RebakeIfInstalled(world);
            BirchfoldSceneTools.Save(world);
        }

        internal static void ApplyTo(BirchfoldGeneratedWorld world)
        {
            var owned = new HashSet<Transform>(world.generated);
            Transform Child(Transform parent, string name) => parent.Cast<Transform>().Single(t => owned.Contains(t) && t.name == name);
            var ground = Child(world.transform, "01_Terrain");
            var terrain = Child(ground, "Terrain_Surface").GetComponent<Terrain>();
            var stream = Child(ground, "Stream_Water");
            var water = stream.GetComponentsInChildren<MeshRenderer>(true).Single(r => owned.Contains(r.transform)).sharedMaterial;
            const string waterPath = BirchfoldWorldImporter.Art + "/Generated/Materials/MAT_StreamWater.mat";
            if (!water || AssetDatabase.GetAssetPath(water) != waterPath || !water.shader || water.shader.name != "Birchfold/StreamWater" || !water.HasProperty("_Smoothness"))
                throw new InvalidOperationException("Expected generated stream material and Birchfold/StreamWater shader on the stream.");
            var rig = Child(world.transform, "05_Lighting");
            var sun = Child(rig, "Low sun · southwest").GetComponent<Light>();
            var volume = Child(rig, "Global Volume · Early Autumn").GetComponent<Volume>();
            var profile = volume.sharedProfile;
            if (!sun || sun.type != LightType.Directional || !volume.isGlobal || !profile ||
                (AssetDatabase.Contains(profile) && AssetDatabase.GetAssetPath(profile) != world.gameObject.scene.path) ||
                !profile.TryGet<ColorAdjustments>(out var adjust) || AssetDatabase.Contains(adjust) && AssetDatabase.GetAssetPath(adjust) != world.gameObject.scene.path)
                throw new InvalidOperationException("Expected the generated sun and scene-local early-autumn color adjustments.");
            var poi = Child(Child(world.transform, "03_Dioramas"), "POI_05");
            var set = poi.Cast<Transform>().Where(owned.Contains).Select(t => t.GetComponent<BirchfoldPolishSet>()).SingleOrDefault(marker => marker);
            var hero = Child(rig, "04_hero_rift_hollow_05").GetComponent<Camera>();

            BirchfoldTerrain.Polish(terrain);
            water.SetColor("_ClearColor", new Color32(0x1a, 0x3d, 0x45, 168));
            water.SetColor("_PlumColor", new Color32(0x2b, 0x10, 0x33, 235));
            water.SetFloat("_Smoothness", .94f); water.SetFloat("_RippleStrength", .8f);
            EditorUtility.SetDirty(water); AssetDatabase.SaveAssetIfDirty(water);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0x5a, 0x6c, 0x82, 255);
            RenderSettings.ambientEquatorColor = new Color32(0x9c, 0x8c, 0x78, 255);
            RenderSettings.ambientGroundColor = new Color32(0x3a, 0x3d, 0x33, 255);
            sun.transform.rotation = Quaternion.Euler(15, 56, 0); // Source azimuth: southwest light travels northeast.
            sun.useColorTemperature = false;
            sun.color = new Color32(0xff, 0xd0, 0x91, 255); sun.intensity = 2.4f;
            RenderSettings.sun = sun;
            RenderSettings.fogColor = new Color32(0xad, 0xa4, 0x96, 255);
            BirchfoldViews.LinearFog(world);
            adjust.postExposure.Override(.22f); adjust.contrast.Override(12); EditorUtility.SetDirty(adjust);
            if (!set) DressBank(world, poi, terrain, hero);
        }

        static void DressBank(BirchfoldGeneratedWorld world, Transform poi, Terrain terrain, Camera hero)
        {
            var ground = terrain.GetComponent<TerrainCollider>();
            var rock = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Asset_Wet_Boulder_A.prefab");
            var fern = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Asset_Fern_Cluster.prefab");
            if (!rock || !fern || !ground || !hero || (poi.lossyScale - Vector3.one).sqrMagnitude > .0001f)
                throw new InvalidOperationException("Missing original 05 prefabs, collider, hero camera, or unscaled POI.");
            Physics.SyncTransforms();
            var bank = BirchfoldWorldImporter.Group("Left bank · wet ledges", poi);
            try
            {
                void Place(GameObject prefab, (float x, float z, float spin, Vector3 scale)[] rows, float sink, float upright)
                {
                    int index = 0;
                    foreach (var row in rows)
                    {
                        var ray = new Ray(new Vector3(row.x, terrain.GetPosition().y + terrain.terrainData.size.y + 1, row.z), Vector3.down);
                        if (!ground.Raycast(ray, out var hit, terrain.terrainData.size.y + 2) || hit.normal.y <= 0)
                            throw new InvalidOperationException($"05 left wall: no ground at ({row.x}, {row.z}).");
                        // Source uses a horizontal sensor fit; Game View's current aspect is irrelevant.
                        var eye = hero.transform.InverseTransformPoint(hit.point);
                        float u = .5f - hero.lensShift.x + eye.x * hero.focalLength / (eye.z * hero.sensorSize.x);
                        if (!(eye.z > 0 && u >= 0 && u < .40f))
                            throw new InvalidOperationException("05 bank anchor outside the source camera's left wall: u=" + u);
                        var up = Vector3.Lerp(hit.normal, Vector3.up, upright).normalized;
                        var tangent = Vector3.Cross(hit.normal, Vector3.up);
                        float yaw = Mathf.Atan2(-tangent.z, tangent.x) * Mathf.Rad2Deg - row.spin;
                        var instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, bank)).transform;
                        instance.name = $"{prefab.name} {++index:00}";
                        instance.SetPositionAndRotation(hit.point - sink * up, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.AngleAxis(yaw, Vector3.up));
                        instance.localScale = BirchfoldSpace.BlenderToUnityPos(row.scale.x, row.scale.y, row.scale.z);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    }
                }
                Place(rock, Rocks, .285f, .10f);
                Place(fern, Ferns, .105f, .64f);
                bank.gameObject.AddComponent<BirchfoldPolishSet>();
                BirchfoldSceneTools.Own(world, bank);
            }
            catch { Object.DestroyImmediate(bank.gameObject); throw; }
        }
    }
}
