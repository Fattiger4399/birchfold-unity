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
    public static partial class BirchfoldCh2World
    {
        static void Atmosphere(Transform root)
        {
            var rig=Child(root,"Dusk"); var key=Child(rig,"Low winter sun");
            key.rotation=Quaternion.Euler(22,127,0);
            var sun=key.gameObject.AddComponent<Light>(); sun.type=LightType.Directional;
            sun.color=new Color(.99f,.88f,.81f); sun.intensity=1.30f; sun.shadows=LightShadows.Soft; sun.shadowStrength=.78f;
            var volume=Child(rig,"Coal snow and furnace glow").gameObject.AddComponent<Volume>();
            string path=Art+"/Lighting/Blackanvil Dusk.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(!profile) {profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
            T Effect<T>() where T:VolumeComponent
            {
                if(profile.TryGet<T>(out var effect))return effect;
                effect=profile.Add<T>(); effect.name=typeof(T).Name; AssetDatabase.AddObjectToAsset(effect,profile);return effect;
            }
            var bloom=Effect<Bloom>();
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.46f);
            bloom.clamp.Override(4.0f);
            var tone=Effect<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
            Dirty(bloom);Dirty(tone);Dirty(profile);
            volume.sharedProfile=profile;volume.isGlobal=true;volume.priority=5;
            Sky(); Mountains(root); Slag(root);

            var lamps=Child(root,"Memorial Lights");
            foreach(var row in manifest["memorial_lights"])
            {
                var t=Child(lamps,(string)row["id"]); t.position=V(row["position"]);
                Point(t,RGB(row["color_linear"]).gamma,(float)row["blender_power_w"]*.13f,5);
                // The lights-only handoff has no lamp geometry. Model the iron foot, copper rim and visible ember.
                void Part(string name,PrimitiveType shape,float y,Vector3 scale,Material m)
                {
                    var go=GameObject.CreatePrimitive(shape);go.name=t.name+" "+name;go.transform.SetParent(t,false);
                    go.transform.localPosition=Vector3.up*y;go.transform.localScale=scale;
                    go.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(go.GetComponent<Collider>());
                }
                Part("Iron post",PrimitiveType.Cylinder,-.66f,new Vector3(.11f,.59f,.11f),palette["MAT_BA_iron"]);
                Part("Copper cup",PrimitiveType.Cylinder,-.14f,new Vector3(.38f,.09f,.38f),palette["MAT_BA_bronze"]);
                Part("Ember",PrimitiveType.Sphere,0,new Vector3(.17f,.35f,.17f),palette["MAT_BA_lava"]);
                Part("Rain cap",PrimitiveType.Cylinder,.28f,new Vector3(.36f,.035f,.36f),palette["MAT_BA_bronze"]);
            }
            var fx=Child(root,"Steam and embers");
            var soft=Lit("Aerosol",Color.white,0);
            soft.shader=Shader.Find("Universal Render Pipeline/Particles/Unlit"); Transparent(soft);
            soft.SetFloat("_Cull",0);soft.SetColor("_BaseColor",Color.white);
            soft.SetTexture("_BaseMap",Texture("SoftPlume",96,(x,y)=>{
                float r=Vector2.Distance(new Vector2(x,y),Vector2.one*.5f)*2;
                float a=Mathf.Pow(Mathf.Clamp01(1-r*r),2.6f)*(.65f+.35f*Mathf.PerlinNoise(x*9,y*9));
                return new Color(1,1,1,a);
            }));
            soft=Store(Art+"/Materials/Aerosol.mat",soft);
            foreach(var building in manifest["buildings"])
            {
                string proto=(string)building["prefab_key"];
                Vector3 at=V(building["position"]); var rot=Q(building["rotation_xyzw"]);
                if(proto=="ch2_hydro_foundry")
                {
                    var steam=Child(fx,"Quench steam "+building["id"]);steam.position=at+rot*new Vector3(3,2.8f,0);
                    Plume(steam,soft,new Color(.71f,.78f,.79f,.14f),1.1f,3,1.8f,2,.6f);
                    var fire=Child(fx,"Forge glow "+building["id"]);fire.position=at+rot*new Vector3(0,2.4f,-3);
                    Point(fire,new Color(1,.42f,.16f),12,9);
                }
                if(proto=="ch2_main_furnace")
                {
                    var crown=Child(fx,"Furnace fire");crown.position=at+Vector3.up*9.2f;
                    Point(crown,new Color(1,.26f,.085f),24,16);
                    FurnaceScattering(crown);
                    Plume(crown,soft,new Color(1,.28f,.06f,.32f),1,3,2.4f,4,.9f);
                    var smoke=Child(fx,"Coal smoke"); smoke.position=crown.position+Vector3.up*4;
                    Plume(smoke,soft,new Color(.23f,.20f,.21f,.22f),2.2f,4,3,2,1.2f);
                }
            }
            var cams=Child(root,"Survey Cameras");
            foreach(var row in manifest["cameras"])
            {
                var t=Child(cams,(string)row["id"]);t.SetPositionAndRotation(V(row["position"]),Q(row["rotation_xyzw"]));
                var cam=t.gameObject.AddComponent<Camera>(); cam.enabled=t.name.StartsWith("02_");
                if(cam.enabled)t.tag="MainCamera";
                cam.orthographic=(string)row["projection"]=="ORTHO"; cam.aspect=(float)row["aspect"];
                if(cam.orthographic){cam.orthographicSize=(float)row["orthographic_size_m"];cam.cullingMask &= ~(1<<2);}
                else cam.fieldOfView=(float)row["vertical_fov_deg"];
                cam.nearClipPlane=(float)row["near_m"];cam.farClipPlane=(float)row["far_m"];
                cam.allowHDR=true;cam.clearFlags=cam.orthographic?CameraClearFlags.SolidColor:CameraClearFlags.Skybox;
                cam.backgroundColor=new Color(.19f,.25f,.31f);
                var cameraData=cam.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;
                cameraData.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
                if(!cam.orthographic)
                {
                    var snow=Child(fx,"Ash snow "+t.name);snow.position=t.position+t.forward*16+Vector3.up*9;
                    Plume(snow,soft,new Color(.86f,.89f,.92f,.30f),.022f,7,-1.4f,12,8);
                }
            }
        }
        static void FurnaceScattering(Transform crown)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){enableInstancing=true};
            Transparent(mat);mat.SetFloat("_Cull",0);
            mat.SetColor("_BaseColor",new Color(.95f,.36f,.14f,.45f));
            mat.SetTexture("_BaseMap",Texture("FurnaceAtmosphere",128,(u,v)=>{
                float dx=2*u-1,dy=2*v-1,r=dx*dx+dy*dy;
                float core=Mathf.Exp(-30*r);
                return new Color(1,.24f+.31f*core,.095f+.15f*core,.40f*Mathf.Exp(-6*r)+.54f*core);
            }));
            mat=Store(Art+"/Materials/FurnaceAtmosphere.mat",mat);
            for(int i=0;i<3;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Ember haze "+i;
                Object.DestroyImmediate(go.GetComponent<Collider>());go.transform.SetParent(crown,false);
                go.transform.localPosition=Vector3.up*5f;
                go.transform.localRotation=i==2?Quaternion.Euler(90,0,0):Quaternion.Euler(0,18+i*90,0);
                go.transform.localScale=new Vector3(12,14,1);
                var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
        }
        static void Point(Transform t,Color color,float intensity,float range)
        {
            var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;
            l.shadows=LightShadows.None;
        }
        static void Plume(Transform t,Material material,Color tint,float scale,float life,float speed,float rate,float radius)
        {
            var ps=t.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); ps.useAutoRandomSeed=false;ps.randomSeed=23014;
            var main=ps.main;main.loop=true;main.prewarm=true;main.startLifetime=life; main.startSize=new ParticleSystem.MinMaxCurve(scale*.6f,scale*1.35f);
            main.startSpeed=0; main.startColor=tint; main.maxParticles=Mathf.CeilToInt(rate*life)+2;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius;
            var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.x=.28f*Mathf.Abs(speed);vel.y=speed;vel.z=.11f;
            var emission=ps.emission;emission.rateOverTime=rate;
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.93f,.16f),new GradientAlphaKey(.55f,.65f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            var growth=ps.sizeOverLifetime;growth.enabled=true;growth.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.7f,1,1.4f));
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;
            renderer.maxParticleSize=.045f;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        static void Sky()
        {
            var tex=new Texture2D(1024,512,TextureFormat.RGBA32,true,false){wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
            var px=new Color32[tex.width*tex.height];
            for(int y=0;y<tex.height;y++) for(int x=0;x<tex.width;x++)
            {
                float lat=((float)y/tex.height-.5f)*Mathf.PI, a=2*Mathf.PI*x/tex.width, alt=Mathf.Sin(lat);
                float c=Mathf.Cos(a),s=Mathf.Sin(a),sun=Mathf.Pow(Mathf.Max(0,c*.72f+s*.69f),3);
                Color low=Color.Lerp(new Color(.43f,.49f,.56f),new Color(.69f,.49f,.44f),sun);
                var col=Color.Lerp(low,new Color(.27f,.33f,.42f),Mathf.Pow(Mathf.Clamp01(alt*1.6f),.68f));
                float noise=.66f*Mathf.PerlinNoise(c*3+16+alt*2,s*3+24+alt*9)+.34f*Mathf.PerlinNoise(c*12+alt*15+62,s*12+alt*27+14);
                col*=.78f+.40f*noise;px[y*tex.width+x]=col;
            }
            tex.SetPixels32(px);tex.Apply();
            var sky=new Material(Shader.Find("Skybox/Panoramic")){enableInstancing=true};
            sky.SetTexture("_MainTex",Store(Art+"/Lighting/WinterSky.asset",tex));sky.SetFloat("_Exposure",1);
            Store(Art+"/Lighting/DuskSky.mat",sky);
        }
        static void SceneLighting(Transform root)
        {
            RenderSettings.sun=root.Find("Dusk/Low winter sun").GetComponent<Light>();
            RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Lighting/DuskSky.mat");
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.68f,.73f,.81f);
            RenderSettings.ambientEquatorColor=new Color(.52f,.55f,.59f);RenderSettings.ambientGroundColor=new Color(.26f,.25f,.26f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.00096f;
            RenderSettings.fogColor=new Color(.40f,.46f,.52f);RenderSettings.reflectionIntensity=.58f;
        }
        static void Mountains(Transform root)
        {
            var t=Child(root,"Outer mountain cirque");t.gameObject.layer=2;
            const int around=512, rings=65, stride=around+1;
            var v=new Vector3[stride*rings];var uv=new Vector2[v.Length];var ix=new List<int>();
            for(int k=0;k<rings;k++) for(int j=0;j<=around;j++)
            {
                float a=2*Mathf.PI*j/around,cos=Mathf.Cos(a),sin=Mathf.Sin(a), f=(float)k/(rings-1);
                float edge=Mathf.Min(503/Mathf.Max(.001f,Mathf.Abs(cos)),329/Mathf.Max(.001f,Mathf.Abs(sin)));
                float radius=edge+f*1550, x=500+cos*radius,z=325+sin*radius;
                float baseY=Ground(new Vector2(Mathf.Clamp(x,0,1000),Mathf.Clamp(z,0,650)));
                float fold=Mathf.PerlinNoise(x*.0041f+21,z*.0041f+16);
                float ridges=Mathf.Pow(1-Mathf.Abs(2*fold-1),2.8f);
                float massif=Mathf.PerlinNoise(x*.0019f+32,z*.0019f+14);
                float lift=50+235*massif+102*ridges+29*Mathf.PerlinNoise(x*.013f,z*.013f);
                float y=baseY-5+lift*Mathf.SmoothStep(0,1,(f-.035f)*1.95f);
                int i=k*stride+j;
                v[i]=new Vector3(x,y,z);uv[i]=new Vector2((j+.5f)/around,(k+.5f)/rings);
                if(k>0 && j>0) ix.AddRange(new[]{i-stride-1,i-stride,i-1,i-stride,i,i-1});
            }
            var mesh=new Mesh {vertices=v,uv=uv,triangles=ix.ToArray()};mesh.RecalculateNormals();
            // Broad windward snowfields follow the same normals as the geometric cirque.
            var normals=mesh.normals;var px=new Color32[around*rings];
            for(int k=0;k<rings;k++)for(int j=0;j<around;j++)
            {
                int i=k*stride+j;var p=v[i];var n=normals[i];
                float detail=Mathf.PerlinNoise(p.x*.027f,p.z*.027f);
                float snow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.98f,n.y+.14f*n.z+.18f*n.x+.22f*(detail-.5f)));
                var rock=new Color(.29f,.34f,.39f);var ice=new Color(.63f,.69f,.73f);
                px[k*around+j]=Color.Lerp(rock,ice,snow)*(.92f+.14f*detail);
            }
            var tex=new Texture2D(around,rings,TextureFormat.RGBA32,true,false){wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
            tex.SetPixels32(px);tex.Apply();
            var mat=Lit("Cirque snowfields",Color.white,.12f);
            mat.SetTexture("_BaseMap",Store(Art+"/Textures/CirqueSnowfields.asset",tex));
            Surface(t,Store(Art+"/Geometry/Cirque.asset",mesh),Store(Art+"/Materials/CirqueSnowfields.mat",mat));
        }
        static void Slag(Transform root)
        {
            var t=Child(root,"Fractured slag runnel");var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new[]{new List<int>(),new List<int>()};
            Vector2[] spine={new(909,542),new(894,490),new(865,446),new(822,401),new(786,374),new(723,347),new(659,324)};
            void Strip(Vector2 a,Vector2 b,float half,int seed)
            {
                var dir=(b-a).normalized;var side=new Vector2(-dir.y,dir.x);int steps=Mathf.CeilToInt((b-a).magnitude/.72f);
                int first=v.Count;
                for(int i=0;i<=steps;i++)
                {
                    float f=(float)i/steps, s=f*Vector2.Distance(a,b);
                    var mid=Vector2.Lerp(a,b,f)+side*(Mathf.PerlinNoise(seed,s*.09f)-.5f)*5*Mathf.Sin(f*Mathf.PI);
                    float width=half*(.52f+Mathf.PerlinNoise(seed+12,s*.30f));
                    for(int j=0;j<4;j++)
                    {
                        var q=mid+side*((j==0?-1:j==1?-.41f:j==2?.41f:1)*width);
                        v.Add(new Vector3(q.x,Ground(q)+.12f,q.y));uv.Add(new Vector2(s*.25f,j*.32f));
                    }
                    if(i==0)continue;int p=first+(i-1)*4;
                    for(int j=0;j<3;j++){int n=p+j;ix[j==1?1:0].AddRange(new[]{n,n+1,n+4,n+1,n+5,n+4});}
                }
            }
            for(int i=1;i<spine.Length;i++)
            {
                Strip(spine[i-1],spine[i],2.6f-i*.21f,13+i);
                var a=Vector2.Lerp(spine[i-1],spine[i],.44f);var b=a+new Vector2(i%2==0?14:-12,-15);
                Strip(a,b,.49f,i+26);
                if(i%2==1)
                {
                    var heat=Child(t,"Slag spill "+i);heat.position=new Vector3(a.x,Ground(a)+1.2f,a.y);
                    Point(heat,new Color(1,.20f,.065f),6,8);
                }
            }
            var mesh=new Mesh {vertices=v.ToArray(),uv=uv.ToArray(),subMeshCount=2};mesh.SetTriangles(ix[0],0);mesh.SetTriangles(ix[1],1);mesh.RecalculateNormals();
            Surface(t,Store(Art+"/Geometry/SlagChannel.asset",mesh),palette["MAT_BA_soot"],palette["MAT_BA_lava"]);
        }
    }
}
