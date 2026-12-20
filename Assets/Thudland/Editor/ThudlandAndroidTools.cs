// Thudland — report / repair the editor's Android tool paths through the bridge (local emulator builds only;
// release AABs are built in GitHub Actions). Reflection keeps this compiling where the Android module is absent.
using System.IO;
using System.Linq;
using UnityEditor;

namespace Vibeskill.Thudland.EditorTools
{
    public static class ThudlandAndroidTools
    {
        static System.Type Settings => System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.Android.AndroidExternalToolsSettings")).FirstOrDefault(t => t != null);

        static object Get(string p) => Settings?.GetProperty(p, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)?.GetValue(null);
        static void Set(string p, object v) => Settings?.GetProperty(p, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)?.SetValue(null, v);

        public static string Report()
        {
            if (Settings == null) return "no AndroidExternalToolsSettings";
            string sdk = Get("sdkRootPath") as string;
            return $"sdk={sdk} jdk={Get("jdkRootPath")} ndk={Get("ndkRootPath")} gradle={Get("gradlePath")} " +
                   $"prefs.sdk={EditorPrefs.GetString("AndroidSdkRoot", "-")} prefs.useEmbedded={EditorPrefs.GetBool("SdkUseEmbedded", true)} " +
                   $"sdk_has_platform_tools={(sdk != null && Directory.Exists(Path.Combine(sdk, "platform-tools")))} sdk_has_android36={(sdk != null && Directory.Exists(Path.Combine(sdk, "platforms", "android-36")))}";
        }

        /// <summary>Point the editor at the full SDK on D: (it has platform-tools 37, platforms;android-36, build-tools 36).</summary>
        public static string UseLaptopSdk()
        {
            const string sdk = @"D:\Android\sdk";
            if (!Directory.Exists(Path.Combine(sdk, "platform-tools"))) return "missing " + sdk;
            Set("sdkRootPath", sdk);
            return Report();
        }
    }
}
