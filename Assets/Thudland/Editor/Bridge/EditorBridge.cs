// Editor-only file bridge so the project can be driven without keyboard focus.
// Lives in its own assembly so it keeps working even when game code fails to compile.
// Commands: write lines into <project>/Bridge/cmd.txt
//   refresh | play | stop | menu:<Menu/Path> | exec:<Namespace.Type.Method> | shot:<file.png> | clearlog
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Vibeskill.EditorBridge
{
    [InitializeOnLoad]
    public static class EditorBridge
    {
        static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge"));
        static double nextPoll;
        static readonly object LogLock = new object();

        static EditorBridge()
        {
            Directory.CreateDirectory(Root);
            EditorApplication.update += Poll;
            CompilationPipeline.compilationStarted += _ => File.WriteAllText(P("compile.txt"), "compiling " + DateTime.Now.ToString("HH:mm:ss") + "\n");
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            Application.logMessageReceivedThreaded += OnLog;
            EditorApplication.playModeStateChanged += s => Append("console.txt", "[PlayMode] " + s);
            WriteStatus("loaded");
        }

        static string P(string f) => Path.Combine(Root, f);

        static void OnAssemblyCompiled(string asm, CompilerMessage[] msgs)
        {
            var sb = new StringBuilder();
            int errors = msgs.Count(m => m.type == CompilerMessageType.Error);
            sb.AppendLine($"[{Path.GetFileName(asm)}] errors={errors} warnings={msgs.Length - errors}");
            foreach (var m in msgs.Where(m => m.type == CompilerMessageType.Error).Take(60))
                sb.AppendLine("  E " + m.message);
            foreach (var m in msgs.Where(m => m.type == CompilerMessageType.Warning).Take(15))
                sb.AppendLine("  W " + m.message);
            Append("compile.txt", sb.ToString().TrimEnd());
        }

        static void OnLog(string condition, string stack, LogType type)
        {
            string line = $"{DateTime.Now:HH:mm:ss} [{type}] {condition}";
            if (type == LogType.Exception || type == LogType.Error)
                line += "\n    " + (stack ?? "").Replace("\n", "\n    ").TrimEnd();
            Append("console.txt", line);
        }

        static void Append(string file, string text)
        {
            lock (LogLock)
            {
                try
                {
                    string path = P(file);
                    if (File.Exists(path) && new FileInfo(path).Length > 2_000_000) File.WriteAllText(path, "(truncated)\n");
                    File.AppendAllText(path, text + "\n");
                }
                catch { }
            }
        }

        static void WriteStatus(string note)
        {
            try
            {
                File.WriteAllText(P("status.txt"),
                    $"time={DateTime.Now:HH:mm:ss}\ncompiling={EditorApplication.isCompiling}\nupdating={EditorApplication.isUpdating}\nplaying={EditorApplication.isPlaying}\nnote={note}\n");
            }
            catch { }
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.5;
            WriteStatus("poll");
            string cmdPath = P("cmd.txt");
            if (!File.Exists(cmdPath)) return;
            string[] lines;
            try { lines = File.ReadAllLines(cmdPath); File.Delete(cmdPath); }
            catch { return; }
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                string result;
                try { result = Run(line); }
                catch (Exception e) { result = "EXCEPTION " + e; }
                Append("result.txt", $"{DateTime.Now:HH:mm:ss} {line} -> {result}");
            }
        }

        static string Run(string line)
        {
            if (line == "refresh") { AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); return "ok"; }
            if (line == "play") { EditorApplication.isPlaying = true; return "ok"; }
            if (line == "stop") { EditorApplication.isPlaying = false; return "ok"; }
            if (line == "clearlog") { File.WriteAllText(P("console.txt"), ""); return "ok"; }
            if (line.StartsWith("menu:")) return EditorApplication.ExecuteMenuItem(line.Substring(5)) ? "ok" : "menu not found";
            if (line.StartsWith("shot:"))
            {
                string file = Path.Combine(Root, line.Substring(5));
                ScreenCapture.CaptureScreenshot(file, 1);
                return "queued " + file;
            }
            if (line.StartsWith("exec:"))
            {
                string full = line.Substring(5);
                int dot = full.LastIndexOf('.');
                string typeName = full.Substring(0, dot), method = full.Substring(dot + 1);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(typeName);
                    if (t == null) continue;
                    var m = t.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m == null) return "method not found";
                    var r = m.Invoke(null, null);
                    return "ok " + (r ?? "");
                }
                return "type not found";
            }
            return "unknown command";
        }
    }
}
