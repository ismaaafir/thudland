// Thudland — AdMob + UMP (real IDs from the CI secret, Google test units otherwise) and the (paused) remove-ads product.
// The SDK paths compile only with THUD_ADS / THUD_IAP (CI release builds); the editor uses the stub in Ads.
// Ad rules (owner brief §2): no banner over play; interstitials only at a break (map change, a goal that has
// ended), ≥ 90 s apart, never in the first 3 minutes; items, skins, boosts, double stars and extra time are rewarded ads.
#if THUD_ADS
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityAdsPrivacy = GoogleMobileAds.Mediation.UnityAds.Api.UnityAds;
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

    [System.Serializable]
    public sealed class AdIds
    {
        // Google's sample units; real IDs come from Resources/AdIds.json (CI secret ADMOB_IDS_JSON, never committed).
        public string appId = "ca-app-pub-3940256099942544~3347511713";
        public string rewarded = "ca-app-pub-3940256099942544/5224354917";
        public string interstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestPrefix = "ca-app-pub-3940256099942544";
        public bool IsTest => rewarded.StartsWith(TestPrefix);
        /// <summary>A real build never requests a test unit: an empty or test ID disables that format.</summary>
        public bool Usable(string id) => !string.IsNullOrEmpty(id) && (IsTest || !id.StartsWith(TestPrefix));
    }

    /// <summary>When a full-screen ad may show (owner brief §2): interstitials only at a break (map change, goal over), never in the
    /// first 3 minutes, at least 90 s after any full-screen ad; rewarded only when the player taps an offer.
    /// Pure logic (unity-admob-ads skill, AdRules).</summary>
    public sealed class AdRules
    {
        public float minSessionSeconds = 180f, minGapSeconds = 90f, warmLeadSeconds = 45f, reviewMinSecondsAfterAd = 30f;
        public float sessionSeconds, lastFullscreenAdAt = -1e9f;
        public int breaksSinceAd;
        public string lastDecision = "";
        public void Tick(float dt) { sessionSeconds += dt; }
        public void OnBreak() { breaksSinceAd++; }
        public void OnInterstitialShown() { lastFullscreenAdAt = sessionSeconds; breaksSinceAd = 0; }
        public void OnRewardedShown() { lastFullscreenAdAt = sessionSeconds; }
        public void OnFullscreenClosed() { lastFullscreenAdAt = sessionSeconds; }      // the quiet time counts from the moment the player is back in the game
        public bool ShouldShowInterstitial()
        {
            if (breaksSinceAd < 1) return Deny("no_break");
            if (sessionSeconds < minSessionSeconds) return Deny($"session_{sessionSeconds:0}s");
            if (sessionSeconds - lastFullscreenAdAt < minGapSeconds) return Deny($"gap_{sessionSeconds - lastFullscreenAdAt:0}s");
            lastDecision = "allowed"; return true;
        }
        /// <summary>Just in time: an interstitial could be allowed within warmLeadSeconds (the caller knows that a break is near).</summary>
        public bool InterstitialSoon() =>
            sessionSeconds + warmLeadSeconds >= minSessionSeconds && sessionSeconds + warmLeadSeconds - lastFullscreenAdAt >= minGapSeconds;
        public bool ReviewAllowed() => sessionSeconds - lastFullscreenAdAt >= reviewMinSecondsAfterAd;
        bool Deny(string why) { lastDecision = why; return false; }
    }

    /// <summary>AdMob rewarded + interstitial with UMP consent (unity-admob-ads skill reference AdsService, adapted):
    /// consent → SDK → just-in-time loads, one load in flight per format, backoff 2..64 s, 55-min expiry, every
    /// callback on the main thread, "[Thudland] ad ..." log lines as test evidence. Under-13 answers skip the consent
    /// form and get child-directed, G-rated requests; 13–17 get non-personalised requests. Without THUD_ADS (editor,
    /// local builds) a stub with the same API grants rewards at once so flows stay testable.</summary>
    public sealed class Ads : MonoBehaviour
    {
        public static Ads I { get; private set; }
        public readonly AdRules Rules = new AdRules();
        public bool RewardedReady { get; private set; }
        public bool PrivacyOptionsRequired { get; private set; }
        /// <summary>A full-screen ad is over the game (the engine may keep running behind it): a night waits.</summary>
        public static bool Covering => I != null && I.coverUntil > Time.realtimeSinceStartup;
        float coverUntil; void Cover(bool on) => coverUntil = on ? Time.realtimeSinceStartup + 150f : 0f;
        int ageGroup = 2;
        AdIds ids;
        bool sdkStarted, initInFlight, rewardedLoading, interstitialLoading, pendingRewardedWarm;
        float rewardedLoadedAt = -1f, interstitialLoadedAt = -1f, consentRetryIn = -1f;
        int consentTries;
        const float MaxAdAgeSeconds = 55f * 60f;
        sealed class Backoff { public int attempt; public bool pending; public float Next() { attempt = Mathf.Min(attempt + 1, 6); return Mathf.Pow(2f, attempt); } public void Reset() { attempt = 0; } }
        readonly Backoff retryRewarded = new Backoff(), retryInterstitial = new Backoff();
        readonly System.Collections.Concurrent.ConcurrentQueue<System.Action> mainQueue = new System.Collections.Concurrent.ConcurrentQueue<System.Action>();
        void OnMain(System.Action a) { if (a != null) mainQueue.Enqueue(a); }
        float Now => Time.realtimeSinceStartup;

        public static void Begin(int age)
        {
            if (I == null) { var go = new GameObject("Ads"); DontDestroyOnLoad(go); I = go.AddComponent<Ads>(); }
            I.ageGroup = age;
            I.StartConsentAndSdk();
        }

        void Awake()
        {
            var ta = Resources.Load<TextAsset>("AdIds");
            ids = ta != null && !Debug.isDebugBuild ? JsonUtility.FromJson<AdIds>(ta.text) : new AdIds();
#if THUD_LOOP
            if (LoopTest.Running) ids = new AdIds();      // self-playing test on Google's phones: Google's sample units only
#endif
            Emit(ids.IsTest ? "using_test_units" : "using_real_units");
        }
#if THUD_LOOP && THUD_ADS
        /// <summary>Test builds only: Google's Ad Inspector (shows every ad source, can force one of them on a test device).</summary>
        public static void Inspector() => MobileAds.OpenAdInspector(e => I.OnMain(() => Emit("inspector_closed " + e?.GetMessage())));
        public bool InterstitialReady => interstitial != null;
#endif

        void Update()
        {
            while (mainQueue.TryDequeue(out var a)) { try { a(); } catch (System.Exception e) { Debug.LogWarning("[Thudland] ad callback failed " + e.Message); } }
            Rules.Tick(Time.unscaledDeltaTime);
            if (consentRetryIn > 0f && (consentRetryIn -= Time.unscaledDeltaTime) <= 0f) { consentRetryIn = -1f; StartConsentAndSdk(); }
        }

        static void Emit(string e) { Debug.Log("[Thudland] ad " + e); }

        // ---------- countries without ads ----------
        // A phone that never got an ad and is told "no fill" twice in a row asks again only a day later.
        static int NowUnix => (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static bool NoAdsHere => PlayerPrefs.GetInt("ad_ever", 0) == 0 && PlayerPrefs.GetInt("ad_pause_until", 0) > NowUnix && PlayerPrefs.GetInt("ad_pause_until", 0) - NowUnix <= 86400;
        static void NoteFill() { PlayerPrefs.SetInt("ad_nofill", 0); if (PlayerPrefs.GetInt("ad_ever", 0) == 0) { PlayerPrefs.SetInt("ad_ever", 1); PlayerPrefs.Save(); } }
        static void NoteNoFill()
        {
            if (PlayerPrefs.GetInt("ad_ever", 0) == 1) return;
            int n = PlayerPrefs.GetInt("ad_nofill", 0) + 1; PlayerPrefs.SetInt("ad_nofill", n);
            if (n >= 2) { PlayerPrefs.SetInt("ad_nofill", 0); PlayerPrefs.SetInt("ad_pause_until", NowUnix + 86400); Emit("no_ads_here pause_24h"); }
            PlayerPrefs.Save();
        }

        // ---------- rewarded: one path for every offer ----------
        System.Action shownDone, shownCancel; bool earned, closed;
        /// <summary>Timers, cards and spawns wait here until the ad is off the screen AND the reward was given (their order differs per network).</summary>
        void Settle() { if (!earned || !closed) return; var d = shownDone; shownDone = shownCancel = null; earned = closed = false; d?.Invoke(); }
        /// <summary>Closed before the end, or never shown: the card that asked becomes usable again.</summary>
        void Unpaid() { if (earned) return; var c = shownCancel; shownDone = shownCancel = null; c?.Invoke(); }

        /// <summary>Shows a rewarded video, waiting up to 10 s for one that is still loading. onReward saves the reward at once; onDone runs when
        /// the player is back in the game; alive = the card that asked is still open.</summary>
        public static void Watch(string placement, System.Action onReward, System.Action onDone, System.Action onFail, System.Action onCancel, System.Func<bool> alive)
        {
            if (I == null || NoAdsHere || Application.internetReachability == NetworkReachability.NotReachable) { Emit("rewarded_unavailable " + placement); onFail?.Invoke(); return; }
            I.StartCoroutine(I.WatchWhenReady(placement, onReward, onDone, onFail, onCancel, alive));
        }

        System.Collections.IEnumerator WatchWhenReady(string placement, System.Action onReward, System.Action onDone, System.Action onFail, System.Action onCancel, System.Func<bool> alive)
        {
            float until = Now + 10f; WarmRewarded("tap_" + placement);
            while (true)
            {
                if (alive != null && !alive()) { Emit("rewarded_wait_cancelled " + placement); yield break; }
                if (RewardedReady && ShowRewarded(placement, onReward, onDone)) { if (!closed && !earned && shownDone == onDone) shownCancel = onCancel; yield break; }
                if (Now > until || NoAdsHere) { Emit("rewarded_wait_over " + placement); onFail?.Invoke(); yield break; }
                yield return null;
            }
        }

#if THUD_ADS
        RewardedAd rewarded; InterstitialAd interstitial;

        AdRequest Request()
        {
            var r = new AdRequest();
            if (ageGroup != 2) r.Extras.Add("npa", "1");   // under 18: non-personalised
            return r;
        }

        void StartConsentAndSdk()
        {
            if (sdkStarted || initInFlight) return;
            if (ageGroup == 0) { StartSdk(); return; }      // child-directed: no consent form, contextual G-rated ads only
            initInFlight = true;
            // RaiseAdEventsOnUnityMainThread is set only right before Initialize (skill §3.2): with it on, UMP's
            // callback waits for an executor that exists only after Initialize, and consent never finishes.
            ConsentInformation.Update(new ConsentRequestParameters { TagForUnderAgeOfConsent = false }, updateError => OnMain(() =>
            {
                if (updateError != null) Emit("consent_update_error " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    if (formError != null) Emit("consent_form_error " + formError.Message);
                    initInFlight = false;
                    PrivacyOptionsRequired = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    else { Emit("consent_no_ads"); if (++consentTries <= 3) consentRetryIn = 20f * consentTries; }
                }));
            }));
        }

        public void ShowPrivacyOptions(System.Action none) => ConsentForm.ShowPrivacyOptionsForm(e => OnMain(() => { if (e != null) { Emit("privacy_form_error " + e.Message); none?.Invoke(); } }));

        void StartSdk()
        {
            if (sdkStarted) return;
            sdkStarted = true;
            bool child = ageGroup == 0;
            if (ageGroup != 2)      // 13–17: Unity Ads stays contextual, like the npa flag does for Google
            {
                try { UnityAdsPrivacy.SetConsentMetaData("gdpr.consent", false); UnityAdsPrivacy.SetConsentMetaData("privacy.consent", false); UnityAdsPrivacy.SetConsentMetaData("user.nonbehavioral", true); Emit("unity_nonbehavioral"); }
                catch (System.Exception e) { Emit("unity_privacy_failed " + e.Message); }
            }
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                TagForChildDirectedTreatment = child ? TagForChildDirectedTreatment.True : TagForChildDirectedTreatment.Unspecified,
                TagForUnderAgeOfConsent = child ? TagForUnderAgeOfConsent.True : TagForUnderAgeOfConsent.Unspecified,
                MaxAdContentRating = child ? MaxAdContentRating.G : MaxAdContentRating.PG,
#if THUD_LOOP
                TestDeviceIds = LoopTest.TestDevices(),      // a test build gets test ads on every phone
#endif
            });
            MobileAds.Initialize(status => OnMain(() =>
            {
                Emit("sdk_initialized");
                try { var map = status?.getAdapterStatusMap(); if (map != null) foreach (var kv in map) Emit($"adapter {kv.Key} {kv.Value.InitializationState}"); }
                catch (System.Exception e) { Emit("adapter_status_unavailable " + e.Message); }
                if (pendingRewardedWarm) WarmRewarded("pending");
#if THUD_LOOP
                if (LoopTest.Extra("thud_inspector") == 1) Inspector();
#endif
            }));
        }

        public void WarmRewarded(string reason)
        {
            if (!sdkStarted) { pendingRewardedWarm = true; StartConsentAndSdk(); return; }
            pendingRewardedWarm = false;
            if (!ids.Usable(ids.rewarded) || NoAdsHere) return;
            if (rewarded != null && Now - rewardedLoadedAt > MaxAdAgeSeconds) { rewarded.Destroy(); rewarded = null; RewardedReady = false; Emit("rewarded_expired"); }
            if (rewarded == null && !rewardedLoading && !retryRewarded.pending) { Emit("rewarded_warm " + reason); LoadRewarded(); }
        }

        void LoadRewarded()
        {
            if (rewardedLoading) return;
            rewardedLoading = true; RewardedReady = false;
            Emit("rewarded_request");
            RewardedAd.Load(ids.rewarded, Request(), (ad, err) => OnMain(() =>
            {
                rewardedLoading = false;
                if (err != null || ad == null) { Emit("rewarded_load_failed " + err?.GetMessage()); if (NoFill(err)) NoteNoFill(); Retry(retryRewarded, "rewarded", LoadRewarded); return; }
                NoteFill(); retryRewarded.Reset(); rewarded = ad; rewardedLoadedAt = Now; RewardedReady = true; Emit("rewarded_loaded");
                ad.OnAdImpressionRecorded += () => Emit("rewarded_impression");
                ad.OnAdPaid += v => Emit($"rewarded_paid {v.Value} {v.CurrencyCode}");
                ad.OnAdFullScreenContentClosed += () => OnMain(() => { Emit("rewarded_closed"); Cover(false); Rules.OnFullscreenClosed(); closed = true; Settle(); if (shownCancel != null) StartCoroutine(After(1.5f, Unpaid)); WarmRewarded("after_close"); });
                ad.OnAdFullScreenContentFailed += e => OnMain(() => { Emit("rewarded_show_failed " + e?.GetMessage()); Cover(false); Unpaid(); WarmRewarded("after_fail"); });
            }));
        }

        /// <summary>Error 3 and 9 are "no ad for this request" from AdMob and from mediation; everything else is a network or set-up problem.</summary>
        static bool NoFill(LoadAdError e) { int c = e != null ? e.GetCode() : 0; return c == 3 || c == 9; }

        public bool ShowRewarded(string placement, System.Action onReward, System.Action onDone = null)
        {
            if (rewarded == null || !rewarded.CanShowAd() || Now - rewardedLoadedAt > MaxAdAgeSeconds)
            { Emit("rewarded_not_ready " + placement); WarmRewarded("tap_" + placement); return false; }
            Emit("rewarded_show " + placement);
            Rules.OnRewardedShown();
            var ad = rewarded; rewarded = null; RewardedReady = false; shownDone = onDone; earned = closed = false;
            Cover(true); ad.Show(_ => OnMain(() => { Emit("rewarded_reward " + placement); onReward?.Invoke(); earned = true; Settle(); }));
            return true;
        }

        public void WarmInterstitialIfSoon()
        {
            if (!sdkStarted || !ids.Usable(ids.interstitial) || NoAdsHere || !Rules.InterstitialSoon()) return;
            if (interstitial != null && Now - interstitialLoadedAt > MaxAdAgeSeconds) { interstitial.Destroy(); interstitial = null; Emit("interstitial_expired"); }
            if (interstitial == null && !interstitialLoading && !retryInterstitial.pending) LoadInterstitial();
        }

        void LoadInterstitial()
        {
            if (interstitialLoading) return;
            interstitialLoading = true;
            Emit("interstitial_request");
            InterstitialAd.Load(ids.interstitial, Request(), (ad, err) => OnMain(() =>
            {
                interstitialLoading = false;
                if (err != null || ad == null) { Emit("interstitial_load_failed " + err?.GetMessage()); if (NoFill(err)) NoteNoFill(); Retry(retryInterstitial, "interstitial", LoadInterstitial); return; }
                NoteFill(); retryInterstitial.Reset(); interstitial = ad; interstitialLoadedAt = Now; Emit("interstitial_loaded");
                ad.OnAdImpressionRecorded += () => Emit("interstitial_impression");
                ad.OnAdPaid += v => Emit($"interstitial_paid {v.Value} {v.CurrencyCode}");
                ad.OnAdFullScreenContentClosed += () => OnMain(() => { Emit("interstitial_closed"); Cover(false); Rules.OnFullscreenClosed(); });
                ad.OnAdFullScreenContentFailed += e => OnMain(() => { Emit("interstitial_show_failed " + e?.GetMessage()); Cover(false); });
            }));
        }

        public bool TryInterstitial(string placement)
        {
            if (!Rules.ShouldShowInterstitial()) { Emit("interstitial_skip " + Rules.lastDecision); return false; }
            if (interstitial == null || !interstitial.CanShowAd() || Now - interstitialLoadedAt > MaxAdAgeSeconds)
            { Emit("interstitial_not_ready " + placement); WarmInterstitialIfSoon(); return false; }
            Emit("interstitial_show " + placement);
            Rules.OnInterstitialShown();
            var ad = interstitial; interstitial = null;
            Cover(true); ad.Show();
            return true;
        }

        void Retry(Backoff b, string format, System.Action load)
        {
            if (b.pending) return;
            float delay = b.Next(); b.pending = true;
            Emit($"{format}_retry_in {delay:0}s");
            StartCoroutine(After(delay, () => { b.pending = false; if (!NoAdsHere) load(); }));
        }
        System.Collections.IEnumerator After(float s, System.Action a) { yield return new WaitForSecondsRealtime(s); a(); }
#else
        void StartConsentAndSdk() { sdkStarted = true; RewardedReady = true; Emit("sdk_stub_initialized"); }
        public void ShowPrivacyOptions(System.Action none) { Emit("privacy_stub"); none?.Invoke(); }
        public void WarmRewarded(string reason) => Emit("rewarded_warm " + reason + " (stub)");
        public void WarmInterstitialIfSoon() { if (Rules.InterstitialSoon()) Emit("interstitial_warm (stub)"); }
        public bool ShowRewarded(string placement, System.Action onReward, System.Action onDone = null) { Emit("rewarded_show " + placement + " (stub)"); Rules.OnRewardedShown(); shownDone = onDone; closed = false; onReward?.Invoke(); earned = true; closed = true; Settle(); return true; }
        public bool TryInterstitial(string placement)
        {
            if (!Rules.ShouldShowInterstitial()) { Emit("interstitial_skip " + Rules.lastDecision); return false; }
            Emit("interstitial_show " + placement + " (stub)"); Rules.OnInterstitialShown(); return true;
        }
#endif
    }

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
