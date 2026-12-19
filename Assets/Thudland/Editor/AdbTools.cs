// Engine Simulator: Turbo Sound — device-test runner for the editor bridge.
// exec:Vibeskill.Thudland.EditorTools.AdbTools.Run reads Bridge/adb.txt and runs it on a background thread,
// writing everything to Bridge/adb_out.txt and "== done" at the end. Only three tools can be run:
//   adb <args>          the Android SDK's adb (the phone on USB)
//   bundletool <args>   the bundletool jar that ships with Unity's Android module, on Unity's JDK
//   keytool <args>      Unity's JDK keytool (test keystore for the sideload APK only; never the upload key)
//   emulator <args>, emulator-check <args>, avdmanager <args>, sdkmanager <args>   the Android SDK's emulator tools
// A line starting with "& " starts the tool without waiting (e.g. a screen recording while taps run).
// "wait=<seconds> " before the tool raises the 300 s limit for one long command (an SDK download).
// "sleep <ms>" waits. Lines starting with # are skipped.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace Vibeskill.Thudland.EditorTools
{
    public static class AdbTools
    {
        static readonly object gate = new object();
        static volatile bool busy;
        static string outFile;

        static string BridgeDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge"));

        public static string Busy() => busy ? "busy" : "idle";

        public static string Tools()
        {
            var t = Resolve();
            return string.Join(" | ", t.Select(kv => kv.Key + "=" + kv.Value + (kv.Key == "sdk" || kv.Key == "jdk" ? "" : File.Exists(kv.Value) ? "" : " (missing)")));
        }

        public static string Run()
        {
            if (busy) return "busy";
            string inF = Path.Combine(BridgeDir, "adb.txt");
            if (!File.Exists(inF)) return "no adb.txt";
            string[] lines = File.ReadAllLines(inF);
            File.Delete(inF);
            outFile = Path.Combine(BridgeDir, "adb_out.txt");
            File.WriteAllText(outFile, "");
            var tools = Resolve();
            busy = true;
            var th = new Thread(() =>
            {
                try { foreach (var l in lines) Line(l.Trim(), tools); }
                catch (Exception ex) { Append("ERROR " + ex); }
                finally { Append("== done " + DateTime.Now.ToString("HH:mm:ss")); busy = false; }
            }) { IsBackground = true };
            th.Start();
            return "started " + lines.Length + " lines";
        }

        static void Line(string l, Dictionary<string, string> tools)
        {
            if (l.Length == 0 || l.StartsWith("#")) return;
            bool detach = l.StartsWith("& ");
            if (detach) l = l.Substring(2).Trim();
            int limitMs = 300000;
            if (l.StartsWith("wait="))
            {
                int e = l.IndexOf(' ');
                limitMs = Mathf.Clamp(int.Parse(l.Substring(5, e - 5)), 1, 7200) * 1000;
                l = l.Substring(e + 1).Trim();
            }
            if (l.StartsWith("sleep "))
            {
                Thread.Sleep(int.Parse(l.Substring(6).Trim()));
                return;
            }
            int sp = l.IndexOf(' ');
            string tool = sp < 0 ? l : l.Substring(0, sp), args = sp < 0 ? "" : l.Substring(sp + 1);
            string exe;
            switch (tool)
            {
                case "adb": exe = tools["adb"]; break;
                case "keytool": exe = tools["keytool"]; break;
                case "bundletool": exe = tools["java"]; args = "-jar \"" + tools["bundletool"] + "\" " + args; break;
                case "emulator": exe = tools["emulator"]; break;
                case "emulator-check": exe = tools["emulator-check"]; break;
                case "avdmanager": exe = tools["avdmanager"]; break;
                case "sdkmanager": exe = tools["sdkmanager"]; break;
                default: Append("$ " + l + "\nrefused: only adb, bundletool, keytool and the SDK emulator tools"); return;
            }
            Append("$ " + l);
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) { Append("tool not found for " + tool); return; }
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false, RedirectStandardOutput = !detach, RedirectStandardError = !detach, CreateNoWindow = true
            };
            psi.EnvironmentVariables["JAVA_HOME"] = tools["jdk"];
            psi.EnvironmentVariables["ANDROID_HOME"] = tools["sdk"];
            psi.EnvironmentVariables["ANDROID_SDK_ROOT"] = tools["sdk"];
            var sw = Stopwatch.StartNew();
            using (var p = Process.Start(psi))
            {
                if (detach) { Append("[started pid " + p.Id + "]"); return; }
                var o = p.StandardOutput.ReadToEndAsync();
                var e = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(limitMs)) { try { p.Kill(); } catch { } Append("TIMEOUT after " + limitMs / 1000 + " s"); return; }
                p.WaitForExit();
                string so = o.Result, se = e.Result;
                if (so.Length > 200000) so = so.Substring(so.Length - 200000);
                Append(so.TrimEnd() + (se.Trim().Length > 0 ? "\n[stderr] " + se.Trim() : "") + "\n[exit " + p.ExitCode + ", " + sw.ElapsedMilliseconds + " ms]");
            }
        }

        static void Append(string s)
        {
            lock (gate) { try { File.AppendAllText(outFile, s + "\n"); } catch { } }
        }

        static Dictionary<string, string> Resolve()
        {
            var d = new Dictionary<string, string>();
            string sdk = EditorPrefs.GetString("AndroidSdkRoot", "");
            string[] adbs = { Path.Combine(sdk, "platform-tools", "adb.exe"), @"D:\Android\sdk\platform-tools\adb.exe" };
            d["adb"] = adbs.FirstOrDefault(File.Exists) ?? "";
            string root = d["adb"].Length > 0 ? Path.GetDirectoryName(Path.GetDirectoryName(d["adb"])) : sdk;
            d["sdk"] = root;
            d["emulator"] = Path.Combine(root, "emulator", "emulator.exe");
            d["emulator-check"] = Path.Combine(root, "emulator", "emulator-check.exe");
            d["avdmanager"] = Path.Combine(root, "cmdline-tools", "latest", "bin", "avdmanager.bat");
            d["sdkmanager"] = Path.Combine(root, "cmdline-tools", "latest", "bin", "sdkmanager.bat");
            string android = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string jdk = EditorPrefs.GetString("JdkPath", "");
            if (string.IsNullOrEmpty(jdk) || !Directory.Exists(jdk)) jdk = Path.Combine(android, "OpenJDK");
            d["jdk"] = jdk;
            d["java"] = Path.Combine(jdk, "bin", "java.exe");
            d["keytool"] = Path.Combine(jdk, "bin", "keytool.exe");
            string tools = Path.Combine(android, "Tools");
            d["bundletool"] = Directory.Exists(tools)
                ? Directory.GetFiles(tools, "bundletool*.jar", SearchOption.AllDirectories).OrderByDescending(f => f).FirstOrDefault() ?? ""
                : "";
            return d;
        }
    }
}
