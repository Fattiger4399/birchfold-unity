using System.Collections;
using UnityEngine;

namespace Sin.BattleVfx
{
    [RequireComponent(typeof(BattleVfxPlayer))]
    public sealed class BattleVfxSandbox : MonoBehaviour
    {
        public Transform origin, cameraOffset;
        public Transform[] targets;
        public DeploySolver spirit;
        public SkillPresentationSO[] beatProfiles;
        BattleVfxPlayer player;
        Vector3 kick;
        float pulseTime, lastHit = float.NegativeInfinity;
        bool autoCamera = true, testingHold, testingBeats;
        int nextSurface;
        string readout = "Ready", holdReadout = "";

        void OnEnable()
        {
            player = GetComponent<BattleVfxPlayer>();
            player.CameraPulse += Kick;
            player.ImpactShown += RecordHit;
        }
        void OnDisable()
        {
            player.CameraPulse -= Kick;
            player.ImpactShown -= RecordHit;
            if (cameraOffset) cameraOffset.localPosition = Vector3.zero;
            StopAllCoroutines();
            testingHold = testingBeats = false;
        }
        void Kick(Vector3 direction, float strength)
        {
            if (!autoCamera) return;
            kick = direction.normalized * strength;
            pulseTime = .16f;
        }
        void LateUpdate()
        {
            if (!cameraOffset || pulseTime <= 0) return;
            pulseTime = Mathf.Max(0, pulseTime - Time.unscaledDeltaTime);
            float t = 1 - pulseTime / .16f;
            cameraOffset.localPosition = autoCamera ? kick * ((1-t)*(1-t)*Mathf.Cos(8*t)) : Vector3.zero;
        }
        void RecordHit(string id)
        {
            float now = Time.unscaledTime;
            readout = id + (now-lastHit < .6f ? $"  +{(now-lastHit)*1000:0} ms" : "");
            lastHit = now;
        }
        IEnumerator HoldTest()
        {
            testingHold = true;
            float start = Time.unscaledTime;
            GetComponent<HitstopController>().Request(80);
            while (HitstopController.IsHolding) yield return null;
            holdReadout = $"Last hold: {(Time.unscaledTime-start)*1000:0} ms  /  scale {Time.timeScale:0.###}";
            testingHold = false;
        }
        IEnumerator BeatTest()
        {
            testingBeats = true;
            float due = Time.unscaledTime;
            for (int i = 0; i < beatProfiles.Length; i++)
            {
                while (Time.unscaledTime < due) yield return null;
                var target = targets[i % targets.Length];
                player.ShowImpact(beatProfiles[i], target.position, target);
                due += beatProfiles[i].aftermathDelay;
            }
            testingBeats = false;
        }
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 242, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("SIN  /  Battle VFX Lab");
            foreach (var skill in player.registry.skills)
            {
                if (!GUILayout.Button(skill.presentationId)) continue;
                if (skill.prefab.kind == SpellKind.ChainLightning) player.Cast(skill.presentationId, origin.position, targets);
                else player.Cast(skill.presentationId, origin.position, targets[0]);
            }
            GUILayout.Space(5);
            if (GUILayout.Button("Hitstop  /  80 ms") && !testingHold) StartCoroutine(HoldTest());
            if (GUILayout.Button($"Element beats  /  {beatProfiles[0].aftermathDelay:0.00} s") && !testingBeats) StartCoroutine(BeatTest());
            var surface = player.registry.surfaces[nextSurface];
            if (GUILayout.Button("Stamp  /  " + surface.kind))
            {
                player.Stamp(surface.kind, Vector3.Lerp(origin.position, targets[0].position, .55f));
                nextSurface = (nextSurface+1) % player.registry.surfaces.Length;
            }
            if (GUILayout.Button(spirit.IsDeployed ? "Dismiss spirit" : "Deploy spirit")) spirit.SetDeployed(!spirit.IsDeployed);
            autoCamera = GUILayout.Toggle(autoCamera, "Camera pulse");
            GUILayout.Label(readout);
            GUILayout.Label(HitstopController.IsHolding ? "Holding global time..." : holdReadout);
            GUILayout.EndArea();
        }
    }
}
