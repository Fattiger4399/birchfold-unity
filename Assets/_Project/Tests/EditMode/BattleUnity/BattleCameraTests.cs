using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sin.BattleUnity.Tests
{
    public sealed class BattleCameraTests
    {
        const float Dt = 1f / 30f;
        TerrainData data;
        Terrain terrain;
        Transform player, eye;
        Component rig;
        Vector3 Origin => terrain.transform.position;
        Vector3 At(float x, float z) => Origin + new Vector3(x, 0, z);
        // Intersect the actual optical axis with the aim plane (flat fixtures only).
        Vector3 Aim => eye.position + eye.forward * ((Origin.y + 1f - eye.position.y) / eye.forward.y);
        static void Near(Vector3 a, Vector3 b) => Assert.That(Vector3.Distance(a,b), Is.LessThan(.003f), $"{a} vs {b}");
        void Call(string method, params object[] args) => rig.GetType().GetMethod(method,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(rig,args);
        void Frame(KeyCode key = KeyCode.None, bool middle = false, float drag = 0, float scroll = 0, bool recenter = false, float scaled = 0)
            => Call("StepCamera", scaled, Dt, (Func<KeyCode,bool>)(k => k == key), middle, drag, scroll, recenter);
        void Settle() { for (int i = 0; i < 75; i++) Frame(); }

        [SetUp] public void SetUp()
        {
            data = new TerrainData { heightmapResolution = 129, size = new Vector3(180,40,160) };
            var root = Terrain.CreateTerrainGameObject(data);
            terrain = root.GetComponent<Terrain>(); root.transform.position = new Vector3(110,6,200);
            var world = root.AddComponent(Type.GetType("Birchfold.BirchfoldGeneratedWorld, Assembly-CSharp", true));
            world.GetType().GetField("seamlessInteriorsInstalled").SetValue(world,true);
            player = new GameObject("Test player").transform; player.SetParent(root.transform); player.position = At(90,80);
            eye = new GameObject("Test camera",typeof(Camera)).transform; eye.SetParent(root.transform);
            eye.GetComponent<Camera>().aspect = 1.6f;
            rig = eye.gameObject.AddComponent(Type.GetType("Birchfold.BirchfoldTacticalCamera, Assembly-CSharp", true));
            Call("Configure", player, terrain, null);
        }
        [TearDown] public void TearDown()
        {
            if (terrain) Object.DestroyImmediate(terrain.gameObject);
            if (data) Object.DestroyImmediate(data);
        }

        [Test] public void DeploymentSnapsFromExplorationAndOnlyExplorationRestoresFollowAndInset()
        {
            Frame(scaled:Dt);
            player.position = At(3,2); // As in JumpToEncounter: the warp precedes the combat mode switch.
            Call("SetCombatMode",true);
            Near(Aim,player.position + Vector3.up); // Synchronous: no LateUpdate or focus event yet.
            var atDeployment = eye.position;
            Call("RequestAutoFocus",player.position,true); Settle();
            Near(eye.position,atDeployment); // Already inside the safe viewport: no zoom or drift.
            player.position = At(169,155);
            Frame(recenter:true); Settle(); Near(eye.position,atDeployment);
            Call("SetCombatMode",false);
            for (int i = 0; i < 60; i++) Frame(scaled:Dt);
            Near(Aim, At(180-48,160-48) + Vector3.up);
            player.position = At(3,2);
            for (int i = 0; i < 60; i++) Frame(scaled:Dt);
            Near(Aim, At(48,48) + Vector3.up);
            Assert.That(eye.position.x,Is.GreaterThanOrEqualTo(Origin.x+48));
            Assert.That(eye.position.z,Is.GreaterThanOrEqualTo(Origin.z+48));
        }

        [Test] public void FullOrbitAtMaximumZoomAroundAllFourExtendedCorners()
        {
            Call("SetCombatMode",true); Frame(scroll:-100); Settle();
            foreach (var corner in new[]{At(-15,-15),At(195,175),At(-15,175),At(195,-15)})
            {
                Call("RequestAutoFocus",corner,false); Settle();
                for (int i = 1; i <= 24; i++)
                {
                    Frame(middle:true,drag:5); // Fifteen degrees per drag; exercise the transform at every stop.
                    var pivot = corner + Vector3.up;
                    Near(Aim,pivot);
                    var back = Quaternion.Euler(0,35+i*15,0) * Vector3.back;
                    Near(eye.position, pivot + 37f * (Vector3.up + back));
                }
            }
        }

        [TestCase(KeyCode.W)] [TestCase(KeyCode.A)] [TestCase(KeyCode.S)] [TestCase(KeyCode.D)]
        [TestCase(KeyCode.Q)] [TestCase(KeyCode.E)] [TestCase(KeyCode.Mouse2)] [TestCase(KeyCode.None)]
        public void ManualFrameOverridesLiveAutoFocusAndPunchAtZeroTimeScale(KeyCode key)
        {
            // Enter before the first tick, so initialization cannot silently enable following again.
            Call("SetCombatMode",true);
            var goal = At(174,152); var initial = Aim; float h0 = eye.position.y;
            Call("RequestAutoFocus",goal,true); Frame(); Frame();
            var start = Aim; float h = eye.position.y; var heading = eye.eulerAngles.y;
            Assert.That(Vector3.Distance(start,initial),Is.GreaterThan(1)); Assert.That(h,Is.LessThan(h0));
            Call("RequestAutoFocus",goal,true); // A new event in the exact frame of input must also lose.
            bool drag = key == KeyCode.Mouse2, zoom = key == KeyCode.None;
            Frame(key,drag,drag ? 3 : 0,zoom ? 1 : 0,recenter:true);
            var step = Aim - start;
            player.position = At(5,4); Frame(recenter:true); Settle();
            Vector3 local = key == KeyCode.W ? Vector3.forward : key == KeyCode.S ? Vector3.back :
                key == KeyCode.D ? Vector3.right : key == KeyCode.A ? Vector3.left : Vector3.zero;
            if (local != Vector3.zero)
            {
                var direction = Quaternion.Euler(0,heading,0) * local;
                Assert.That(Vector3.Dot(step.normalized,direction),Is.GreaterThan(.99f));
                Assert.That(Vector3.Dot((Aim-start).normalized,direction),Is.GreaterThan(.99f));
                Assert.That(Vector3.Distance(start,Aim),Is.InRange(.1f,2f));
            }
            else { Near(step,Vector3.zero); Near(Aim,start); }
            float rotation = drag ? 9 : key == KeyCode.Q ? -85*Dt : key == KeyCode.E ? 85*Dt : 0;
            Assert.That(Mathf.DeltaAngle(heading,eye.eulerAngles.y),Is.EqualTo(rotation).Within(.01f));
            Assert.That(eye.position.y,Is.EqualTo(h - (zoom ? 2.5f : 0)).Within(.005f));
        }

        [Test] public void RidgeRaisesSightlineWithoutMovingTheEyeSideways()
        {
            Call("SetCombatMode",true); var flatEye = eye.position;
            var pivot = player.position + Vector3.up;
            int n = data.heightmapResolution;
            int ridge = Mathf.RoundToInt(((pivot.z+flatEye.z)*.5f-Origin.z) / data.size.z * (n-1));
            var heights = new float[n,n];
            for (int z=ridge-1; z<=ridge+1; z++) for (int x=0; x<n; x++) heights[z,x] = .8f;
            data.SetHeights(0,0,heights); Frame();
            var raised = eye.position;
            Assert.That(raised.y,Is.GreaterThan(flatEye.y+1));
            Near(new Vector3(raised.x,flatEye.y,raised.z),flatEye);
            Assert.That(Vector3.Angle(eye.forward,pivot-raised),Is.LessThan(.05f));
            for (int i=1; i<=8; i++) {
                var sight = Vector3.Lerp(pivot,raised,i/8f);
                Assert.That(sight.y-(Origin.y + terrain.SampleHeight(sight)),Is.GreaterThanOrEqualTo(.799f));
            }
        }
    }
}
