using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sin.BattleCore.Tests
{
    // Opt-in unattended run in the already open Editor, never launch a second project instance.
    internal sealed class EditorAcceptance : ICallbacks
    {
        static string Output(string name) => Path.Combine(Path.GetDirectoryName(Application.dataPath),"Library","Sin.BattleCore."+name);
        static string Ticket => Output("run");
        [InitializeOnLoadMethod]
        static void OnReload() { if (File.Exists(Ticket)) { Debug.Log("BattleCore: EditMode run requested."); EditorApplication.delayCall += RunRequested; } }
        static void RunRequested() { if (File.Exists(Ticket)) Run(); }
        [MenuItem("Window/General/Run BattleCore EditMode Tests")]
        static void Run()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += RunRequested; return; }
            File.Delete(Ticket);
            for (int i=0;i<SceneManager.sceneCount;i++) if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogWarning("BattleCore: save or discard scene edits yourself before requesting tests."); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("BattleCore: EditMode tests refused because the Editor is playing or switching play mode."); return; }
            Debug.Log("BattleCore: starting TestRunnerApi in EditMode.");
            var api=ScriptableObject.CreateInstance<TestRunnerApi>();
            var receiver=new EditorAcceptance();
            api.RegisterCallbacks(receiver);
            try { api.Execute(new ExecutionSettings(new Filter { testMode=TestMode.EditMode, assemblyNames=new[]{"Sin.BattleCore.Tests"} }) { runSynchronously=true }); }
            finally { api.UnregisterCallbacks(receiver); Object.DestroyImmediate(api); }
        }
        public void RunStarted(ITestAdaptor suite) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor test) { }
        public void RunFinished(ITestResultAdaptor suite) => TestRunnerApi.SaveResultToFile(suite,Output("EditMode.xml"));
    }
}
