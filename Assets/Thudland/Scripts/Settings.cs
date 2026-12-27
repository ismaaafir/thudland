// Thudland — MENU panel (save, load, sound, vibration, privacy options, privacy policy, rate) and the one-time
// "having fun?" review ask. Settings are stored locally. Privacy options open Google's consent form (UMP).
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class Settings
    {
        const string PrivacyUrl = "https://vibeskill.online/apps/thudland/privacy";
        const string Package = "online.vibeskill.ragdoll.sandbox";

        public static bool Sound { get => PlayerPrefs.GetInt("sound", 1) == 1; set { PlayerPrefs.SetInt("sound", value ? 1 : 0); Apply(); } }
        public static bool Vibration { get => PlayerPrefs.GetInt("vibration", 1) == 1; set { PlayerPrefs.SetInt("vibration", value ? 1 : 0); Apply(); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Apply()
        {
            AudioListener.volume = Sound ? 1f : 0f;
            Fx.Volume = Sound ? 1f : 0f;
            Haptics.Enabled = Vibration;
            PlayerPrefs.Save();
        }

        static RectTransform Layer(Transform canvas, string name, out GameObject go)
        {
            go = new GameObject(name, typeof(RectTransform));
            var lt = (RectTransform)go.transform; lt.SetParent(canvas, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = lt.offsetMax = Vector2.zero;
            var g = go;
            var dim = UiKit.Rect("Dim", lt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(900, 900)).gameObject.AddComponent<Image>();
            dim.color = new Color(UiKit.Navy.r, UiKit.Navy.g, UiKit.Navy.b, 0.6f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(g));
            return lt;
        }

        public static System.Action OpenSkins;

        public static void Show(Transform canvas, System.Action<string> toast)
        {
            var lt = Layer(canvas, "Menu", out var layer);
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(860, 1520));
            var ct = card.transform;
            UiKit.Label(ct, "MENU", UiKit.Display, 60, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(760, 100));
            float y = -230;
            void Row(string label, Color c, System.Action a, int size = 40) { UiKit.Button(ct, label, c, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(680, 132), a, size); y -= 160; }
            Row("SKINS", UiKit.Orange, () => { Object.Destroy(layer); OpenSkins?.Invoke(); });
            Row("SAVE SCENE", UiKit.Yellow, () => { Object.Destroy(layer); SceneStore.ShowPicker(canvas, true, toast); });
            Row("LOAD SCENE", UiKit.Yellow, () => { Object.Destroy(layer); SceneStore.ShowPicker(canvas, false, toast); });
            Text soundLabel = null, vibeLabel = null;
            Row(Sound ? "SOUND: ON" : "SOUND: OFF", UiKit.Teal, () => { Sound = !Sound; soundLabel.text = Sound ? "SOUND: ON" : "SOUND: OFF"; Fx.PlayUi("ui_tap"); });
            soundLabel = ct.GetChild(ct.childCount - 1).GetComponentInChildren<Text>();
            Row(Vibration ? "VIBRATION: ON" : "VIBRATION: OFF", UiKit.Teal, () => { Vibration = !Vibration; vibeLabel.text = Vibration ? "VIBRATION: ON" : "VIBRATION: OFF"; Haptics.Tap(false); });
            vibeLabel = ct.GetChild(ct.childCount - 1).GetComponentInChildren<Text>();
            if (!Services.Child)
                Row("PRIVACY OPTIONS", UiKit.Hex("#FFFFFF"), () => { System.Action none = () => { if (layer != null) Object.Destroy(layer); toast?.Invoke("No ad choices to set here"); }; if (Ads.I != null) Ads.I.ShowPrivacyOptions(none); else none(); }, 34);
            Row("PRIVACY POLICY", UiKit.Hex("#FFFFFF"), () => Application.OpenURL(PrivacyUrl), 34);
            Row("CLOSE", UiKit.Orange, () => Object.Destroy(layer));
            UiKit.Label(ct, "Thudland v" + Application.version + "  ·  ★ " + Goals.Stars, UiKit.Ui, 28, UiKit.Navy, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(760, 50));
        }

        /// <summary>One-time, neutral ask from the 3rd session (no sentiment question first, so no review gating):
        /// RATE opens the store page, LATER just closes.</summary>
        public static void AskReview(Transform canvas)
        {
            var lt = Layer(canvas, "Review", out var layer);
            var card = UiKit.Panel(lt, UiKit.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(820, 620));
            var ct = card.transform;
            UiKit.Label(ct, "Rate Thudland", UiKit.Display, 50, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(760, 90));
            UiKit.Label(ct, "Tell us what you think on Google Play.", UiKit.UiBlack, 34, UiKit.Navy, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(740, 70));
            UiKit.Button(ct, "RATE", UiKit.Yellow, new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(620, 150), () =>
            {
                Object.Destroy(layer);
                Application.OpenURL("market://details?id=" + Package);
            }, 42);
            UiKit.Button(ct, "LATER", UiKit.Hex("#FFFFFF"), new Vector2(0.5f, 1), new Vector2(0, -470), new Vector2(480, 120), () => Object.Destroy(layer), 34);
        }
    }
}
