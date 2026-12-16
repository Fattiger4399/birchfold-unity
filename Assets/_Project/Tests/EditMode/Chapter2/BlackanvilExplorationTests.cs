using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Birchfold.Chapter2.Tests
{
    public class BlackanvilExplorationTests
    {
        const string ScenePath="Assets/_Project/Scenes/Blackanvil_Main.unity";
        const string Output="VerificationRenders/Chapter2_Blackanvil/Playable";
        static bool Capture => Environment.GetCommandLineArgs().Contains("-blackanvilCaptures");
        static BlackanvilExploration Session => Object.FindFirstObjectByType<BlackanvilExploration>();

        [Test]
        public void ShippedSceneHasAllActionsAndPreservesDuskAndWinterEcology()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var roots=scene.GetRootGameObjects();
                var s=roots.SelectMany(r=>r.GetComponentsInChildren<BlackanvilExploration>(true)).Single();
                Assert.That(s.sites.Select(p=>p.id),Is.EquivalentTo(Enumerable.Range(1,18).Select(i=>i.ToString("00"))));
                Assert.That(s.points.Where(p=>p.action==SiteAction.Clue).Select(p=>p.id),Is.EquivalentTo(
                    new[]{"C2_01","C2_02A","C2_02B","C2_03","C2_04","C2_05","C2_06","C2_07","C2_08","C2_09"}));
                Assert.AreEqual(6,s.points.Count(p=>p.action==SiteAction.Interior));
                Assert.AreEqual(4,s.points.Count(p=>p.action==SiteAction.Encounter));
                Assert.That(s.cables.Select(c=>c.terminal),Is.EquivalentTo(new[]{"15","18"}));
                Assert.That(s.cables.All(c=>c.samples.Length==97 && c.west=="05"));
                var manifest=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Assets/_Project/Art/worlds/blackanvil/ch2_unity_manifest.json"));
                foreach(var cable in s.cables)
                {
                    var row=manifest["cables"].Single(c=>(string)c["to_site"]==cable.terminal);
                    for(int i=0;i<97;i++)
                    {
                        var p=row["strands"][0]["points"][i];
                        Assert.That(cable.samples[i],Is.EqualTo(new Vector3((float)p[0],(float)p[1],(float)p[2])));
                    }
                    int raised=cable.ridgeLift.Count(h=>h>0);
                    if(cable.terminal=="15") Assert.That(raised,Is.Zero);
                    else { Assert.That(raised,Is.InRange(1,40)); Assert.That(cable.ridgeLift.Max(),Is.LessThan(9)); }
                }
                Assert.AreEqual(6,s.survey.Length);
                Assert.That(s.walkable);
                foreach(var t in roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)))
                    Assert.AreEqual(0,GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject),t.name);
                var renderers=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true));
                foreach(var mat in renderers.SelectMany(r=>r.sharedMaterials).Distinct())
                    Assert.IsTrue(mat && mat.shader && mat.shader.isSupported && mat.shader.name!="Hidden/InternalErrorShader",mat?mat.name:"missing material");
                var ecology=roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(m=>m && m.name=="Winter Ecology" && m.GetType().Name=="BirchfoldFoliageRenderer");
                Assert.IsFalse(new SerializedObject(ecology).FindProperty("castShadows").boolValue);
                Assert.AreEqual(19501,ecology.GetType().GetProperty("InstanceCount").GetValue(ecology));
                var volume=roots.SelectMany(r=>r.GetComponentsInChildren<Volume>(true)).Single(v=>v.sharedProfile.name=="Blackanvil Dusk");
                Assert.That(volume.sharedProfile.TryGet(out Bloom bloom));
                Assert.That(bloom.intensity.value,Is.EqualTo(.22f).Within(.001f));
                Assert.That(bloom.threshold.value,Is.EqualTo(1.25f).Within(.001f));
                Assert.That(bloom.clamp.value,Is.EqualTo(4f).Within(.001f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [UnityTest]
        public IEnumerator PlayFromShippedScene()
        {
            EditorSceneManager.OpenScene(ScenePath);
            if (Capture)
            {
                var game=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
                game.Focus();
                PlayModeWindow.SetCustomRenderingResolution(1920,1080,"Blackanvil verification");
            }
            yield return new EnterPlayMode();
            yield return null;
            var s=Session;
            Assert.That(Camera.main,Is.SameAs(s.tactical));
            Assert.That(Camera.allCameras.Count(c=>c.isActiveAndEnabled),Is.EqualTo(1));
            Assert.That(s.survey.All(c=>!c.enabled && !c.CompareTag("MainCamera")));
            Assert.That(s.traveler.gameObject.activeInHierarchy);
            Assert.IsTrue(s.tactical.GetUniversalAdditionalCameraData().renderPostProcessing);
            Assert.AreEqual("01",s.LocalSite.id);
            var start=s.traveler.position;
            if (Capture)
            {
                yield return CaptureFrame("01_frozen_road");
                float begin=Time.realtimeSinceStartup; int frame=Time.frameCount;
                while (Time.realtimeSinceStartup-begin<5) yield return null;
                TestContext.Out.WriteLine($"POI01 Game View {Screen.width}x{Screen.height}: {(Time.frameCount-frame)/(Time.realtimeSinceStartup-begin):F1} frames/s");
            }
            for (int i=0;i<60;i++)
            {
                s.Step(new ExplorationInput{movement=Vector2.up},1f/60);
                Assert.That(Mathf.Abs(s.Ground(s.traveler.position).y-s.traveler.position.y),Is.LessThan(.03f));
            }
            Assert.That(Vector3.Distance(start,s.traveler.position),Is.GreaterThan(4));
            yield return null;
            var aim=s.tactical.WorldToViewportPoint(s.traveler.position+Vector3.up*1.62f);
            Assert.That(Vector2.Distance(new Vector2(aim.x,aim.y),new Vector2(.5f,.5f)),Is.LessThan(.02f));
            Assert.That(s.ClickWorld(new Ray(start+Vector3.up*8,Vector3.down)));
            for (int i=0;i<100;i++) s.StepMovement(Vector2.zero,1f/60);
            Assert.That(Vector3.Distance(start,s.traveler.position),Is.LessThan(.3f));
            Assert.That(s.TravelTo("02"));
            s.Step(new ExplorationInput{use=true},1f/60);
            Assert.That(s.Card?.id,Is.EqualTo("C2_01"));
            s.Step(new ExplorationInput{close=true},1f/60);
            Assert.That(s.Card,Is.Null);
            float yaw=s.Yaw;
            s.Orbit(30,100); Assert.That(s.Distance,Is.EqualTo(.55f)); Assert.That(s.Yaw,Is.EqualTo(yaw+30));
            s.Orbit(-30,-100); Assert.That(s.Distance,Is.EqualTo(38)); s.Orbit(0,31.4f);
            foreach(var site in s.sites)
            {
                Assert.IsTrue(s.TravelTo(site.id));
                Assert.That(s.LocalSite.id,Is.EqualTo(site.id));
                Assert.That(Mathf.Abs(s.Ground(s.traveler.position).y-s.traveler.position.y),Is.LessThan(.02f));
            }
            // Traverse the full mine-floor to furnace ascent through the same click movement loop.
            Assert.That(s.TravelTo("07"));
            var furnace=s.sites.Single(p=>p.id=="17").ground;
            Assert.That(s.WalkTo(furnace),"continuous route from ice ford to furnace");
            float floorY=s.traveler.position.y;
            for(int step=0;step<12000 && Vector3.Distance(s.traveler.position,furnace)>.4f;step++)
            {
                s.StepMovement(Vector2.zero,.1f);
                Assert.That(Mathf.Abs(s.Ground(s.traveler.position).y-s.traveler.position.y),Is.LessThan(.03f));
            }
            Assert.That(Vector3.Distance(s.traveler.position,furnace),Is.LessThan(.41f),"arrival "+s.traveler.position);
            Assert.That(s.traveler.position.y-floorY,Is.GreaterThan(175));
            foreach(var p in s.points.Where(p=>p.action==SiteAction.Clue))
            {
                Assert.IsTrue(s.TravelTo(p.site));
                if (Capture && p.site=="05")
                {
                    float adjustment=112-s.Yaw;
                    s.Orbit(adjustment,0);
                    yield return CaptureFrame("02_winch_investigation");
                    s.Orbit(-adjustment,0);
                }
                Assert.That(s.ClickWorld(new Ray(p.ground+Vector3.up*4,Vector3.down)),p.id);
                Assert.That(s.Card,Is.SameAs(p),p.id);
                Assert.That(s.Card.note.Length,Is.GreaterThan(50));
                s.CloseCard();
                Assert.That(s.Interact(p)); s.CloseCard();
            }
            Assert.AreEqual(10,s.journal.Count);
            foreach(var p in s.points.Where(p=>p.action==SiteAction.Interior))
            {
                // Approach each independent entrance marker as a player arriving outside the doorway.
                s.traveler.position=p.ground+Vector3.right*.2f;
                s.RefreshLocation(); Assert.That(s.Nearby,Is.SameAs(p));
                Assert.That(s.Interact(s.Nearby)); Assert.That(s.Card.note,Does.Contain("\n")); s.CloseCard();
            }
            foreach(var line in s.cables)
            foreach(bool reverse in new[]{false,true})
            {
                string from=reverse?line.terminal:"05",to=reverse?"05":line.terminal;
                Assert.That(s.TravelTo(from)); Assert.That(s.Interact(s.points.Single(p=>p.id=="winch_"+from)));
                Assert.That(s.Board(line)); Assert.That(s.carriage.gameObject.activeSelf);
                Assert.That(s.TravelTo("01"),Is.False);
                float deadline=Time.realtimeSinceStartup+8;
                bool airborne=false;
                while(s.Riding!=null && Time.realtimeSinceStartup<deadline)
                {
                    if(s.RideTime>.32f && s.RideTime<3.68f)
                    {
                        float t=(s.RideTime-.32f)/3.36f;
                        float sample=(reverse?1-t:t)*96;
                        int k=Mathf.Min((int)sample,95);
                        var expected=Vector3.Lerp(line.Rail(k),line.Rail(k+1),sample-k)-Vector3.up*2.05f;
                        Assert.That(Vector3.Distance(s.traveler.position,expected),Is.LessThan(.05f));
                        float clearance=s.traveler.position.y-s.Ground(s.traveler.position).y;
                        Assert.That(clearance,Is.GreaterThan(.17f),"basket above the ridge");
                        airborne|=clearance>40;
                    }
                    yield return null;
                }
                Assert.That(airborne,"clearance over the pit");
                Assert.That(s.Riding,Is.Null); Assert.That(s.LocalSite.id,Is.EqualTo(to));
                Assert.That(s.carriage.gameObject.activeSelf,Is.False);
            }
            foreach(var p in s.points.Where(p=>p.action==SiteAction.Encounter))
            {
                Assert.IsTrue(s.TravelTo(p.site));
                for(int i=0;i<4 && s.Card==null;i++) yield return null;
                Assert.That(s.Card,Is.SameAs(p),"walk-in "+p.id);
                var before=s.traveler.position;
                Assert.IsTrue(s.StartBattle());
                var fight=s.Battle;
                bool cast=false;
                for(int step=0; step<120 && !cast; step++)
                {
                    fight.Tick();
                    if (!fight.engine.AwaitingCommand) continue;
                    var order=fight.orders[0];
                    cast=order.command is Sin.BattleCore.CastSkillCommand;
                    Assert.IsTrue(fight.Execute(0),p.id+" "+order.label);
                }
                Assert.That(cast,"playable cast "+p.id);
                s.StepMovement(Vector2.up,.1f); Assert.That(s.TravelTo("01"),Is.False);
                s.CloseCard(); yield return null;
                Assert.That(s.Battle,Is.Null); Assert.That(s.Card,Is.Null);
                Assert.That(s.traveler.position,Is.EqualTo(before));
            }
            Assert.AreEqual(10,s.journal.Count);
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        static IEnumerator CaptureFrame(string file)
        {
            var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
            view.Focus();
            for(int i=0;i<18;i++) { view.Repaint(); yield return null; }
            Assert.That(new Vector2Int(Screen.width,Screen.height),Is.EqualTo(new Vector2Int(1920,1080)));
            // Read the live Game View backbuffer after camera, post-processing and IMGUI.
            RenderTexture target=null;
            for(Type t=view.GetType(); t!=null && !target;t=t.BaseType)
                foreach(var field in t.GetFields(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                    if (typeof(RenderTexture).IsAssignableFrom(field.FieldType) && field.GetValue(view) is RenderTexture rt &&
                        rt.width==1920 && rt.height==1080) { target=rt; break; }
            Assert.That(target,"Game View render texture");
            var previous=RenderTexture.active;
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target; image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    var pixels=image.GetPixels32();
                    var row=new Color32[image.width];
                    for(int y=0;y<image.height/2;y++)
                    {
                        int a=y*image.width,b=(image.height-1-y)*image.width;
                        Array.Copy(pixels,a,row,0,image.width);
                        Array.Copy(pixels,b,pixels,a,image.width);
                        Array.Copy(row,0,pixels,b,image.width);
                    }
                    image.SetPixels32(pixels); image.Apply();
                }
                Directory.CreateDirectory(Output);
                File.WriteAllBytes(Path.Combine(Output,file+".png"),image.EncodeToPNG());
            }
            finally { RenderTexture.active=previous; Object.DestroyImmediate(image); }
        }
    }
}
