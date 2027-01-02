// Thudland — plays DevTest suites in an editor without a screen (GitHub Actions, editortest.yml), so nobody's laptop is needed.
// -thudSuites "a,b": sets the project up, runs the suites one after the other and leaves with exit code 0 when all had 0 errors.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vibeskill.Thudland.EditorTools
{
    public static class CiPlay
    {
        const string Left = "ci_suites", Now = "ci_now", Bad = "ci_bad", Since = "ci_since";
        static string Out => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "build", "editor"));

        public static void Run()
        {
            Directory.CreateDirectory(Out); var a = System.Environment.GetCommandLineArgs(); string suites = "night";
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-thudSuites") suites = a[i + 1];
            string setup = ThudlandSetup.Setup(); File.WriteAllText(Path.Combine(Out, "setup.txt"), setup + "\n" + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsDeviceType);
            EditorSceneManager.OpenScene("Assets/Thudland/Scenes/Main.unity"); SessionState.SetString(Left, suites); SessionState.SetBool(Bad, false); Hook(); Next();
        }

        static void Next()
        {
            var left = SessionState.GetString(Left, "").Split(new[] { ',', ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (left.Length == 0) { SessionState.SetString(Now, ""); EditorApplication.Exit(SessionState.GetBool(Bad, false) ? 5 : 0); return; }
            SessionState.SetString(Now, left[0]); SessionState.SetString(Left, string.Join(",", left, 1, left.Length - 1)); SessionState.SetFloat(Since, (float)EditorApplication.timeSinceStartup);
            string old = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge", "devtest.txt")); if (File.Exists(old)) File.Delete(old);
            typeof(DevTest).GetMethod("StartSuite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { left[0] });
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (!Application.isBatchMode) return;
            EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed; EditorApplication.update -= Watch; EditorApplication.update += Watch;
        }

        static void Changed(PlayModeStateChange s)
        {
            string now = SessionState.GetString(Now, ""); if (s != PlayModeStateChange.EnteredEditMode || now.Length == 0) return;
            string r = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge", "devtest.txt")); string t = File.Exists(r) ? File.ReadAllText(r) : "no report";
            File.WriteAllText(Path.Combine(Out, now + ".txt"), t); if (!t.Contains("errors: 0") || t.Contains("FAILED") || t.Contains("ABORTED")) SessionState.SetBool(Bad, true);
            EditorApplication.delayCall += Next;
        }

        static void Watch()
        {
            string now = SessionState.GetString(Now, ""); if (now.Length == 0 || EditorApplication.timeSinceStartup - SessionState.GetFloat(Since, 0f) < 2400f) return;
            File.WriteAllText(Path.Combine(Out, now + ".txt"), "TIMEOUT"); EditorApplication.Exit(6);
        }
    }
}
