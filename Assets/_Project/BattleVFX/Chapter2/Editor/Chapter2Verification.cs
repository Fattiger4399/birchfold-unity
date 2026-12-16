using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sin.BattleVfx.Chapter2.Editor
{
    public static class Chapter2Verification
    {
        const string Sandbox = "Assets/_Project/BattleVFX/Scenes/BattleVFX_Sandbox.unity";
        const string Output = Chapter2Build.Root+"/Verification";
        const int Width = 1440;

        [MenuItem("Sin/VFX/Chapter 2/2. Capture verification sheets")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use Edit Mode.");
            Sin.BattleVfx.Editor.SandboxAssets.Verify(Chapter2Build.Require<PresentationRegistrySO>(
                "Assets/_Project/BattleVFX/Generated/PresentationRegistry.asset"));
            var registry = Chapter2Build.Require<Chapter2Registry>(Chapter2Build.RegistryPath);
            foreach (var id in Chapter2Build.SurfaceIds)
            {
                var decal = registry.Surface(id).GetComponentInChildren<DecalProjector>();
                if (!decal || !decal.material || !decal.material.enableInstancing || !decal.IsValid() ||
                    ShaderUtil.ShaderHasError(decal.material.shader)) throw new InvalidOperationException("Invalid decal: "+id);
            }
            foreach (var key in Chapter2Build.SpellKeys)
            {
                var fx = registry.Spell(key).GetComponent<Chapter2Playback>();
                if (!fx || !fx.motes || !fx.motes.GetComponent<MeshFilter>().sharedMesh ||
                    ShaderUtil.ShaderHasError(fx.motes.sharedMaterial.shader)) throw new InvalidOperationException("Invalid effect: "+key);
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Capture requires a graphics device.");
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Chapter2Build.Root,"Verification");
            var scene = EditorSceneManager.OpenPreviewScene(Sandbox);
            try
            {
                var lab = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleVfxSandbox>()).Single();
                var camera = lab.cameraOffset.GetComponentInChildren<Camera>();
                camera.scene = scene;
                camera.enabled = false;
                // Keep the sandbox receiver, look volume, sun and camera. Clear the demonstration lane.
                foreach (var target in lab.targets) target.gameObject.SetActive(false);
                lab.spirit.gameObject.SetActive(false);
                // URP registers its projector listeners on the first render. Its initial
                // FindObjectsByType scan excludes the isolated preview scene.
                var warmup = RenderTexture.GetTemporary(64,64,24);
                var active = RenderTexture.active;
                try { camera.targetTexture = warmup; camera.Render(); }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = active;
                    RenderTexture.ReleaseTemporary(warmup);
                }
                var slots = new GameObject[4];
                try
                {
                    for (int i=0;i<4;i++)
                    {
                        slots[i] = Spawn(registry.Surface(Chapter2Build.SurfaceIds[i]),scene,new Vector3((i-1.5f)*6.2f,0,0));
                        slots[i].GetComponent<Chapter2Playback>()?.Sample(1.2f);
                    }
                    CheckFootprints(camera, slots);
                    Sheet("Surfaces",640,sheet =>
                    {
                        Shot(sheet,camera,0,260,Width,380,Vector3.zero,45,3.4f);
                        for (int i=0;i<4;i++)
                            Shot(sheet,camera,i*360,0,360,256,slots[i].transform.position,61,2.15f);
                    });
                }
                finally { foreach (var go in slots) if (go) Object.DestroyImmediate(go); }
                Sheet("SpellPeaks",680,sheet =>
                {
                    float[] peak = {.36f,.98f,.94f};
                    float[] detail = {.48f,.48f,1.18f};
                    for (int i=0;i<3;i++)
                    {
                        var go = Spawn(registry.Spell(Chapter2Build.SpellKeys[i]),scene,Vector3.zero);
                        try
                        {
                            var fx = go.GetComponent<Chapter2Playback>();
                            if (i==2) go.transform.rotation = Quaternion.Euler(0,28,0);
                            fx.Sample(peak[i]);
                            Shot(sheet,camera,i*480,342,480,338,Vector3.up*.85f,45,i==2 ? 3.45f : 2.75f);
                            fx.Sample(detail[i]);
                            Vector3 target = i==1 ? fx.bottle.localPosition : Vector3.up*1.2f;
                            Shot(sheet,camera,i*480,0,480,338,target,20,i==1 ? .85f : 2.85f);
                        }
                        finally { Object.DestroyImmediate(go); }
                    }
                });
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static GameObject Spawn(GameObject prefab,Scene scene,Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            go.transform.position = position;
            return go;
        }

        // Compare the real receiver with each projector on/off. Particles alone must
        // never let an empty footprint pass the screenshot gate.
        static void CheckFootprints(Camera camera,GameObject[] slots)
        {
            const int w=480,h=128;
            var buffer = new Texture2D(w,h,TextureFormat.RGB24,false);
            var decals = slots.Select(s=>s.GetComponentInChildren<DecalProjector>()).ToArray();
            try
            {
                foreach (var decal in decals) decal.enabled = false;
                Shot(buffer,camera,0,0,w,h,Vector3.zero,45,3.4f);
                var bare = buffer.GetPixels32();
                foreach (var decal in decals) decal.enabled = true;
                Shot(buffer,camera,0,0,w,h,Vector3.zero,45,3.4f);
                var ink = buffer.GetPixels32();
                for (int i=0;i<slots.Length;i++)
                {
                    int count=0;
                    for (int y=h/4;y<3*h/4;y++)
                        for (int x=i*w/4;x<(i+1)*w/4;x++)
                        {
                            int p=y*w+x;
                            if (Math.Abs(ink[p].r-bare[p].r)+Math.Abs(ink[p].g-bare[p].g)+
                                Math.Abs(ink[p].b-bare[p].b)>20) count++;
                        }
                    if (count<120) throw new InvalidOperationException("Missing footprint: "+slots[i].name);
                }
            }
            finally { Object.DestroyImmediate(buffer); }
        }

        static void Sheet(string name,int height,Action<Texture2D> draw)
        {
            var sheet = new Texture2D(Width,height,TextureFormat.RGB24,false);
            try
            {
                draw(sheet);
                sheet.Apply();
                string path = Output+"/"+name+".png";
                File.WriteAllBytes(path,sheet.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        static void Shot(Texture2D sheet,Camera camera,int x,int y,int w,int h,Vector3 target,float pitch,float size)
        {
            var old = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                camera.transform.rotation = Quaternion.Euler(pitch,0,0);
                camera.transform.position = target-camera.transform.forward*18;
                camera.orthographic = true;
                camera.orthographicSize = size;
                camera.targetTexture = rt;
                camera.aspect = w/(float)h;
                camera.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0,0,w,h),x,y,false);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        public static void BuildAndCapture()
        {
            Chapter2Build.Generate();
            Capture();
            Debug.Log("WO-010 generated and captured four surfaces and three spells.");
        }
    }
}
