using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sin.BattleHud.Tests
{
    internal sealed class HudEditModeRunner : ICallbacks
    {
        const string Pending = "Sin.BattleHud.Tests.RunWhenEditing";

        [InitializeOnLoadMethod]
        static void WatchEditMode() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.EraseBool(Pending);
            EditorApplication.delayCall += Run;
        };

        [MenuItem("Sin/UI/Run HUD Acceptance Tests")]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(Pending, true);
                Debug.Log("HUD EditMode 验收已排队，将在本次试玩结束后运行。");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogWarning("请保存当前场景后再运行 EditMode 验收。");
                    return;
                }
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var receiver = new HudEditModeRunner();
            api.RegisterCallbacks(receiver);
            try
            {
                api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode,
                    testNames = new[] { "Sin.BattleHud.Tests.ClassSelectTests", "Sin.BattleHud.Tests.VellumTests", "Sin.BattleUnity.Tests.BattleHudInputTests" }
                }) { runSynchronously = true });
            }
            finally { api.UnregisterCallbacks(receiver); Object.DestroyImmediate(api); }
        }

        public void RunStarted(ITestAdaptor suite) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor test) { }
        public void RunFinished(ITestResultAdaptor suite)
        {
            const string folder = "Assets/_Project/UI/VerificationRenders";
            Directory.CreateDirectory(folder);
            TestRunnerApi.SaveResultToFile(suite, Path.GetFullPath(Path.Combine(folder, "HudEditMode.xml")));
        }
    }
}