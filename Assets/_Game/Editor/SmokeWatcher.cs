using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    [InitializeOnLoad]
    public static class SmokeWatcher
    {
        static TestRunnerApi api;
        static bool testsRunning;

        static SmokeWatcher()
        {
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            StopPlay();
            RunPlay();
            RunCheckIn();
            RunDawn();
            RunGenerate();
            RunValidate();
            RunTests();
            DumpStatus();
        }

        static void StopPlay()
        {
            var path = Full("cad-stop-play.txt");
            if (!File.Exists(path) || !EditorApplication.isPlaying)
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }

            EditorApplication.isPlaying = false;
        }

        static void RunCheckIn()
        {
            var path = Full("cad-checkin.txt");
            if (!File.Exists(path) || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Hotel.unity");
            EditorApplication.isPlaying = true;
        }

        static void RunDawn()
        {
            var path = Full("cad-dawn.txt");
            if (!File.Exists(path) || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Hotel.unity");
            EditorApplication.isPlaying = true;
        }

        static void RunPlay()
        {
            var path = Full("cad-play.txt");
            if (!File.Exists(path) || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            string scene;
            try
            {
                scene = File.ReadAllText(path).Trim();
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }
            if (scene == "hotel")
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Hotel.unity");
            }
            else
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Menu.unity");
            }

            EditorApplication.isPlaying = true;
        }

        static void RunGenerate()
        {
            var path = Full("cad-generate.txt");
            if (!File.Exists(path) || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }

            HotelGenerator.Generate();
            var report = M1Validator.Validate();
            File.WriteAllText(Full("cad-generate-result.txt"), report.Passed ? "generate passed\n" + report.Summary : "generate failed\n" + report.Summary);
        }

        static void RunValidate()
        {
            var path = Full("cad-validate.txt");
            if (!File.Exists(path) || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }

            var m1 = M1Validator.Validate();
            var m5 = M5Validator.Validate();
            var m4 = M4Validator.Validate();
            var m6 = M6Validator.Validate();
            File.WriteAllText(Full("cad-validate-result.txt"), m1.Summary + "\n" + m4.Summary + "\n" + m5.Summary + "\n" + m6.Summary);
        }

        static void DumpStatus()
        {
            var path = Full("cad-status.txt");
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }

            var session = CheckoutAtDawn.Core.RunSession.Instance;
            var manager = CheckoutAtDawn.Net.GameNetwork.Manager;
            var night = CheckoutAtDawn.Economy.NightDirector.Instance;
            var stove = UnityEngine.Object.FindAnyObjectByType<CheckoutAtDawn.Items.StoveStation>();
            var text = "playing=" + EditorApplication.isPlaying
                + " status=" + CheckoutAtDawn.Net.GameNetwork.Status
                + " mode=" + (session != null ? session.Mode.ToString() : "none")
                + " code=" + (session != null ? session.LobbyCode : "")
                + " listening=" + (manager != null && manager.IsListening)
                + " clients=" + (manager != null ? manager.ConnectedClientsIds.Count.ToString() : "0")
                + " lobby=" + (night != null && night.InLobby)
                + " stove=" + (stove != null && stove.cooking != null ? stove.cooking.itemId + "@" + stove.cookTimer.ToString("0.00") : "empty");
            File.WriteAllText(Full("cad-status-result.txt"), text);
        }

        static void RunTests()
        {
            var path = Full("cad-tests.txt");
            if (!File.Exists(path) || testsRunning || EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                return;
            }

            if (File.Exists(Full("cad-tests-fails.txt"))) File.Delete(Full("cad-tests-fails.txt"));
            testsRunning = true;
            api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new TestSink());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }

        static string Full(string name)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", name));
        }

        sealed class TestSink : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                testsRunning = false;
                var fails = File.Exists(Full("cad-tests-fails.txt")) ? File.ReadAllText(Full("cad-tests-fails.txt")) : string.Empty;
                File.WriteAllText(Full("cad-tests-result.txt"), result.PassCount + " passed, " + result.FailCount + " failed, " + result.SkipCount + " skipped\n" + result.ResultState + fails);
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.FailCount > 0 && !result.HasChildren)
                {
                    File.AppendAllText(Full("cad-tests-fails.txt"), "\nFAIL " + result.FullName + " " + result.Message);
                }
            }
        }
    }
}
