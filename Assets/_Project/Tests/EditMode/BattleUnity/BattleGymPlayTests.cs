using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object=UnityEngine.Object;

namespace Sin.BattleUnity.Tests
{
    public sealed class BattleGymPlayTests
    {
        const string PathToGym="Assets/_Project/CombatData/Scenes/BattleGym.unity";
        [UnityTearDown]public IEnumerator Stop(){if(Application.isPlaying)yield return new ExitPlayMode();}

        [Test]
        public void GymUsesItsOwnNavigationAndHasNoVillageOrTerrainDependency()
        {
            var dependencies=AssetDatabase.GetDependencies(PathToGym,true);
            Assert.That(dependencies,Does.Contain("Assets/_Project/CombatData/Scenes/BoardNavigation.asset"));
            Assert.IsFalse(dependencies.Any(p=>p.EndsWith("Birchfold_Main.unity",StringComparison.Ordinal) ||
                AssetDatabase.GetMainAssetTypeAtPath(p)==typeof(TerrainData)));
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator FourOriginsPresentAllSixteenSkillsAndReturnControl()
        {
            yield return new EnterPlayMode();
            yield return RunGym();
        }

        static IEnumerator RunGym()
        {
            var load=EditorSceneManager.LoadSceneAsyncInPlayMode(PathToGym,new LoadSceneParameters(LoadSceneMode.Single));
            while(!load.isDone)yield return null;
            var gym=Object.FindFirstObjectByType<BattleGym>();
            Assert.That(gym,Is.Not.Null);
            foreach(var root in gym.gameObject.scene.GetRootGameObjects())
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject),t.name);
            var d=gym.director;
            Assert.That(d,Is.Not.Null);
            double startupDeadline=Time.realtimeSinceStartupAsDouble+12;
            while(d.Engine==null || d.GetComponent<BattleEventSequencer>()==null) {
                Assert.Less(Time.realtimeSinceStartupAsDouble,startupDeadline,"BattleGym.Start did not deploy the encounter");
                yield return null;
            }
            var seen=new List<string>();
            var reactionLog=new List<string>();
            d.GetComponent<BattleEventSequencer>().Presented+=e=>{
                if(e.Kind=="SkillCast" && e.SourceId=="protagonist")seen.Add(e.Detail);
                if(e.Kind=="Reaction")reactionLog.Add(e.Detail);
            };
            foreach(string origin in StartingOrigins.Ids) {
                gym.Restart(origin);yield return Ready(d);
                Assert.AreEqual(origin,d.Engine.State.Unit("protagonist").Def.Id);
                var definitions=d.Engine.State.Pack.ToJson();
                var skills=definitions["units"][origin]["skills"].Values<string>().ToArray();
                foreach(string key in skills) {
                    // Reset geometry, resources and surface graph so every slot gets an independent legal target.
                    gym.Restart(origin);yield return Ready(d);
                    var e=d.Engine;var actor=e.State.Unit("protagonist");
                    var target=e.State.Unit((string)definitions["skills"][key]["targetSide"]=="ally" ? "warden":"farmer_a");
                    var aim=key=="skill.pitch_arrow" || key=="skill.pitch_flask" || key=="skill.fireball" ? e.State.Unit("farmer_b"):target;
                    var cast=new CastSkillCommand(actor.Id,key,aim.Position,e.Window,aim.Id);
                    Assert.That(e.PreviewCommand(cast).Legal,Is.True,key+" "+e.PreviewCommand(cast).Error);
                    int before=seen.Count;d.Submit(cast);yield return Ready(d);
                    Assert.That(seen.Skip(before),Does.Contain(key),origin);
                    gym.Refill();Assert.That(actor.MP,Is.EqualTo(actor.MaxMP));Assert.That(actor.Primary,Is.EqualTo(1));
                }
            }
            Assert.That(seen.Distinct().Count(),Is.EqualTo(16));
            Assert.That(reactionLog,Does.Contain("ignite"));
            var space=d.Spatial;
            var a=new Vec3(-7,.08,-1);var b=new Vec3(-3,.08,-1);
            Assert.That(space.CheckLineOfSight(a,b,TrajectoryType.Linear),Is.False);
            Assert.That(space.CheckLineOfSight(a,b,TrajectoryType.Parabolic),Is.True);
            Assert.That(gym.document.rootVisualElement.Q("gymToolbar"),Is.Not.Null);
            gym.Restart(StartingOrigins.Default);yield return Ready(d);
            var hero=d.Engine.State.Unit("protagonist");var foe=d.Engine.State.Unit("farmer_b");
            d.Submit(new CastSkillCommand(hero.Id,"skill.fireball",foe.Position,d.Engine.Window,foe.Id));
            yield return Ready(d);
            yield return Capture(gym);
            Debug.Log("BattleGym Play Mode passed: "+string.Join(", ",seen.Distinct()));
        }

        static IEnumerator Ready(BattleDirector director)
        {
            double stop=Time.realtimeSinceStartupAsDouble+18;
            while(director.Mode!=BattleMode.WaitingPlayerInput || director.Engine.ActiveUnitId!="protagonist"){
                Assert.Less(Time.realtimeSinceStartupAsDouble,stop,"BattleGym window timed out: "+director.Mode);
                yield return null;
            }
            int readyFrame=Time.frameCount;
            while(Time.frameCount==readyFrame)yield return null;
        }

        internal static IEnumerator Capture(BattleGym gym,string filename="01_BattleGym_Overview.png")
        {
            // Both targets render in the normal player loop. Preserve the alpha of the live UI Toolkit overlay.
            const int width=1600,height=900;
            var world=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var overlay=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var cam=gym.tacticalCamera;var panel=gym.document.panelSettings;
            var oldCamera=cam.targetTexture;var oldPanel=panel.targetTexture;var oldActive=RenderTexture.active;
            bool clear=panel.clearColor;var color=panel.colorClearValue;
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try {
                cam.targetTexture=world;panel.targetTexture=overlay;panel.clearColor=true;panel.colorClearValue=Color.clear;
                for(int i=0;i<8;i++)yield return null;
                Color32[] Read(RenderTexture source){
                    RenderTexture.active=source;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();return texture.GetPixels32();
                }
                var pixels=Read(world);var ui=Read(overlay);
                Assert.Greater(ui.Count(p=>p.a>200),width*height/40,"HUD did not render");
                for(int i=0;i<pixels.Length;i++){
                    float alpha=ui[i].a/255f;
                    if(alpha>0) pixels[i]=Color.Lerp((Color)pixels[i],(Color)ui[i],alpha);
                    pixels[i].a=255;
                }
                texture.SetPixels32(pixels);texture.Apply();
                Assert.That(pixels.Count(p=>p.r+p.g+p.b>70),Is.GreaterThan(pixels.Length/10));
                Assert.Greater(pixels.Where((p,i)=>i%101==0).Select(p=>((int)p.r<<16)|(p.g<<8)|p.b).Distinct().Count(),40);
                string dir=System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName,"VerificationRenders","BattleGym");
                Directory.CreateDirectory(dir);
                string requested=System.Environment.GetEnvironmentVariable("SIN_GYM_CAPTURE");
                if(string.IsNullOrEmpty(requested) || requested==filename)File.WriteAllBytes(System.IO.Path.Combine(dir,filename),texture.EncodeToPNG());
            } finally {
                cam.targetTexture=oldCamera;panel.targetTexture=oldPanel;panel.clearColor=clear;panel.colorClearValue=color;
                RenderTexture.active=oldActive;Object.DestroyImmediate(texture);RenderTexture.ReleaseTemporary(world);RenderTexture.ReleaseTemporary(overlay);
            }
        }
    }
}
