using System;
using System.Collections;
using System.Linq;
using Sin.BattleUnity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace Birchfold
{
    // Only this side knows about Assembly-CSharp. Nothing is attached to the saved exploration scene.
    [DisallowMultipleComponent]
    internal sealed class ChapterOneBattleBridge : MonoBehaviour
    {
        BattleDirector encounter;
        void OnEnable() => StartCoroutine(Connect());
        IEnumerator Connect()
        {
            yield return null; // Let the baked NavMeshSurface and both UIDocument trees finish enabling.
            var session = GetComponentInParent<BirchfoldExplorationSession>();
            var prefab = Resources.Load<BattleDirector>("Chapter1_TestEncounter");
            if (!prefab || !session || !session.tactical) { Debug.LogError("麦田遭遇挂接失败：缺少遭遇 Prefab 或探索相机。",this); yield break; }
            var player = GetComponentInChildren<PlayerExplorationController>(); var journal = GetComponentInChildren<InvestigationHUD>();
            var cameraRig = session.tactical.GetComponent<BirchfoldTacticalCamera>();
            var world = session.GetComponentInParent<BirchfoldGeneratedWorld>();
            var roofs = world.GetComponentsInChildren<EnterableBuilding>().SelectMany(b => b.roofColliders);
            encounter = Instantiate(prefab,transform);
            try {
                encounter.Bind(player.GetComponent<NavMeshAgent>(),world.GetComponentInChildren<Terrain>(),roofs,
                    journal.GetComponent<UIDocument>(),session.tactical,
                    active => { if (player) player.SetCombatInputLocked(active); if (cameraRig) cameraRig.SetCombatMode(active); },
                    cameraRig.RequestAutoFocus,journal.BlocksWorldInput,() => journal.IsOpen);
            } catch (Exception ex) { Debug.LogException(ex,this); encounter.gameObject.SetActive(false); Destroy(encounter.gameObject); }
        }
        void OnDisable() { StopAllCoroutines(); if (encounter) Destroy(encounter.gameObject); }
    }
}
