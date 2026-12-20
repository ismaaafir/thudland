// Thudland — AdMob + UMP (Google test IDs until the owner sends real ones) and the remove-ads product.
// Compiled only with THUD_ADS / THUD_IAP (CI release builds). Build 0.0.1 initialises the SDKs but shows no ad.
// Ad rules (owner brief §2): no banner over play; interstitials only on map changes, ≥ 90 s apart, never in the
// first 3 minutes; items and skins unlock with rewarded ads.
#if THUD_ADS
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif
#if THUD_IAP
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif
using UnityEngine;

namespace Vibeskill.Thudland
{
    /// <summary>Runs callbacks from SDK threads on the Unity main thread.</summary>
    public sealed class MainThread : MonoBehaviour
    {
        static readonly System.Collections.Concurrent.ConcurrentQueue<System.Action> queue = new System.Collections.Concurrent.ConcurrentQueue<System.Action>();
        static MainThread runner;
        public static void Post(System.Action a) { queue.Enqueue(a); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (runner != null) return;
            var go = new GameObject("MainThread"); DontDestroyOnLoad(go); runner = go.AddComponent<MainThread>();
        }
        void Update() { while (queue.TryDequeue(out var a)) { try { a(); } catch (System.Exception e) { Debug.LogException(e); } } }
    }

    [System.Serializable] public sealed class AdIds { public string appId, interstitial, rewarded; }

    public static class AdConfig
    {
        // Google's public sample units — replaced through Resources/AdIds.json (CI secret ADMOB_IDS_JSON) later.
        public const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
        public static AdIds Load()
        {
            var ta = Resources.Load<TextAsset>("AdIds");
            var ids = ta != null ? JsonUtility.FromJson<AdIds>(ta.text) : null;
            if (ids == null || string.IsNullOrEmpty(ids.interstitial)) ids = new AdIds { interstitial = TestInterstitial, rewarded = TestRewarded };
            return ids;
        }
    }

#if THUD_ADS
    public static class AdsService
    {
        public static bool Ready { get; private set; }
        /// <summary>Teens (13–17) only get non-personalized ads; add this extra to every AdRequest.</summary>
        public static bool NonPersonalized { get; private set; }
        public static AdRequest NewRequest()
        {
            var r = new AdRequest();
            if (NonPersonalized) r.Extras.Add("npa", "1");
            return r;
        }
        public static void Init(int ageGroup)
        {
            bool child = ageGroup == 0;
            NonPersonalized = ageGroup != 2;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            var rc = new RequestConfiguration
            {
                TagForChildDirectedTreatment = child ? TagForChildDirectedTreatment.True : TagForChildDirectedTreatment.Unspecified,
                TagForUnderAgeOfConsent = child ? TagForUnderAgeOfConsent.True : TagForUnderAgeOfConsent.Unspecified,
                MaxAdContentRating = child ? MaxAdContentRating.G : MaxAdContentRating.PG,
            };
            MobileAds.SetRequestConfiguration(rc);
            if (child) { MobileAds.Initialize(_ => Ready = true); return; }   // no consent form for child-directed users
            var p = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            // UMP callbacks can arrive off the Unity main thread: hop back before touching the SDKs.
            ConsentInformation.Update(p, err => MainThread.Post(() =>
            {
                if (err != null) Debug.Log("[Thudland] UMP update: " + err.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formErr => MainThread.Post(() =>
                {
                    if (formErr != null) Debug.Log("[Thudland] UMP form: " + formErr.Message);
                    if (ConsentInformation.CanRequestAds()) MobileAds.Initialize(_ => Ready = true);
                }));
            }));
        }

        /// <summary>Privacy options entry point for the settings screen (required when UMP says so).</summary>
        public static bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public static void ShowPrivacyOptions() => ConsentForm.ShowPrivacyOptionsForm(e => { });
    }
#endif

#if THUD_IAP
    public sealed class Store : IDetailedStoreListener
    {
        public const string RemoveAds = "remove_ads";
        static Store instance;
        IStoreController controller;
        public static bool AdsRemoved => PlayerPrefs.GetInt("ads_removed", 0) == 1;

        public static void Init()
        {
            if (instance != null) return;
            instance = new Store();
            var b = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            b.AddProduct(RemoveAds, ProductType.NonConsumable);
            UnityPurchasing.Initialize(instance, b);
        }
        public void OnInitialized(IStoreController c, IExtensionProvider e)
        {
            controller = c;
            var p = c.products.WithID(RemoveAds);
            if (p != null && p.hasReceipt) { PlayerPrefs.SetInt("ads_removed", 1); PlayerPrefs.Save(); }
        }
        public void OnInitializeFailed(InitializationFailureReason r) { Debug.Log("[Thudland] IAP init failed: " + r); }
        public void OnInitializeFailed(InitializationFailureReason r, string m) { Debug.Log("[Thudland] IAP init failed: " + r + " " + m); }
        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs a)
        {
            if (a.purchasedProduct.definition.id == RemoveAds) { PlayerPrefs.SetInt("ads_removed", 1); PlayerPrefs.Save(); }
            return PurchaseProcessingResult.Complete;
        }
        public void OnPurchaseFailed(Product p, PurchaseFailureReason r) { }
        public void OnPurchaseFailed(Product p, PurchaseFailureDescription d) { }
    }
#endif
}
