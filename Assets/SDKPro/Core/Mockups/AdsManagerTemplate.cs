using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SDKPro.Core.Ads;
using SDKPro.Core.Ads.Proxy;
using SDKPro.Core.Firebase;
using SDKPro.Core.GDPR;
using SDKPro.Core.Mmp;
using SDKPro.Core.Utilities;
using UnityEngine;

namespace SDKPro.Core.Mockups
{
    public class AdsManagerTemplate : Singleton<AdsManagerTemplate>
    {
        [SerializeField] private AdsServiceProxy m_AdsServiceProxy;
        [SerializeField] private AdsEventFirebaseBuilder m_AdsEventFirebaseBuilder;
        [SerializeField] private AdsEventMmpBuilder m_AdsEventMmpBuilder;

        private IAdsService m_AdsService;
        private bool m_EventsRegistered;
        private bool m_Initialized;
        private readonly List<Action> m_UnregisterEvents = new();
        private readonly FullscreenAdRequest m_InterRequest = new();
        private readonly FullscreenAdRequest m_RewardRequest = new();

        private float m_InterCappingTime = 30f;

        private float _timer;
        private float _lastTimeShowFullScreenAd = -100;
        private float _lastTimeShowInterAd = -100;
        private float _lastTimeShowAoa = -100;
        private float _lastTimeLoadCollapsibleBanner = -100;

        private string _interPlacement = "undefined";
        private string _rewardPlacement = "undefined";
        private string _reward = "undefined";

        private bool _isPause;
        private bool _blockInit = false;
        
        public List<Func<bool>> InterShowRules = new();

        public bool IsGdprFlowCompleted =>
            GetOrCreateAdsService().IsGdprFlowCompleted;

        public bool HandlesGdprDuringInitialization =>
            GetOrCreateAdsService().Capabilities.Supports(
                AdsServiceCapabilities.GdprDuringInitialization);

        public async UniTask Init(
            GDPRProxy defaultGdprProxy,
            CancellationToken token)
        {
            if (m_AdsEventFirebaseBuilder == null || m_AdsEventMmpBuilder == null)
                throw new InvalidOperationException("Assign both ads event builders (dummy builders for fake ads).");
            IAdsService adsService = GetOrCreateAdsService();
            IGDPR defaultGdpr = defaultGdprProxy != null
                ? defaultGdprProxy.Get()
                : null;

            await adsService.Init(
                m_AdsServiceProxy.GetAdsLoadSetting(),
                defaultGdpr,
                token);
            m_Initialized = true;
        }

        private IAdsService GetOrCreateAdsService()
        {
            if (m_AdsService != null)
            {
                return m_AdsService;
            }

            if (m_AdsServiceProxy == null)
            {
                throw new InvalidOperationException(
                    "AdsManagerTemplate requires an AdsServiceProxy.");
            }

            m_AdsService = m_AdsServiceProxy.GetService();
            if (!m_EventsRegistered)
            {
                RegisterAdsBaseEvents(m_AdsService);
                m_EventsRegistered = true;
            }

            return m_AdsService;
        }

        void RegisterAdsBaseEvents(IAdsService adsService)
        {
            Action handler0 = () => SafeInvoke(() => OnInterDisplayed(adsService));
            adsService.OnInterDisplayed += handler0;
            m_UnregisterEvents.Add(() => adsService.OnInterDisplayed -= handler0);
            Action<string> handler1 = error => SafeInvoke(() => OnInterDisplayedFail(error, adsService));
            adsService.OnInterDisplayedFail += handler1;
            m_UnregisterEvents.Add(() => adsService.OnInterDisplayedFail -= handler1);
            Action handler2 = () => SafeInvoke(() => OnInterHidden(adsService));
            adsService.OnInterHidden += handler2;
            m_UnregisterEvents.Add(() => adsService.OnInterHidden -= handler2);
            Action handler3 = () => SafeInvoke(() => OnInterClicked(adsService));
            adsService.OnInterClicked += handler3;
            m_UnregisterEvents.Add(() => adsService.OnInterClicked -= handler3);
            Action handler4 = () => SafeInvoke(() => OnInterLoadRequest(adsService));
            adsService.OnInterLoadRequest += handler4;
            m_UnregisterEvents.Add(() => adsService.OnInterLoadRequest -= handler4);
            Action handler5 = () => SafeInvoke(() => OnInterLoadedSuccess(adsService));
            adsService.OnInterLoadedSuccess += handler5;
            m_UnregisterEvents.Add(() => adsService.OnInterLoadedSuccess -= handler5);
            Action<string> handler6 = error => SafeInvoke(() => OnInterLoadedFail(error, adsService));
            adsService.OnInterLoadedFail += handler6;
            m_UnregisterEvents.Add(() => adsService.OnInterLoadedFail -= handler6);

            Action handler7 = () => SafeInvoke(() => OnRewardDisplayed(adsService));
            adsService.OnRewardDisplayed += handler7;
            m_UnregisterEvents.Add(() => adsService.OnRewardDisplayed -= handler7);
            Action<string> handler8 = error => SafeInvoke(() => OnRewardDisplayedFail(error, adsService));
            adsService.OnRewardDisplayedFail += handler8;
            m_UnregisterEvents.Add(() => adsService.OnRewardDisplayedFail -= handler8);
            Action handler9 = () => SafeInvoke(() => OnRewardReceive(adsService));
            adsService.OnRewardReceive += handler9;
            m_UnregisterEvents.Add(() => adsService.OnRewardReceive -= handler9);
            Action handler10 = () => SafeInvoke(() => OnRewardHidden(adsService));
            adsService.OnRewardAdClose += handler10;
            m_UnregisterEvents.Add(() => adsService.OnRewardAdClose -= handler10);
            Action handler11 = () => SafeInvoke(() => OnRewardClicked(adsService));
            adsService.OnRewardClicked += handler11;
            m_UnregisterEvents.Add(() => adsService.OnRewardClicked -= handler11);
            Action handler12 = () => SafeInvoke(() => OnRewardLoadRequest(adsService));
            adsService.OnRewardLoadRequest += handler12;
            m_UnregisterEvents.Add(() => adsService.OnRewardLoadRequest -= handler12);
            Action handler13 = () => SafeInvoke(() => OnRewardLoadedSuccess(adsService));
            adsService.OnRewardLoadedSuccess += handler13;
            m_UnregisterEvents.Add(() => adsService.OnRewardLoadedSuccess -= handler13);
            Action<string> handler14 = error => SafeInvoke(() => OnRewardLoadedFail(error, adsService));
            adsService.OnRewardLoadedFail += handler14;
            m_UnregisterEvents.Add(() => adsService.OnRewardLoadedFail -= handler14);

            Action<bool> handler15 = collapsible => SafeInvoke(() => OnBannerDisplayed(collapsible, adsService));
            adsService.OnBannerDisplayed += handler15;
            m_UnregisterEvents.Add(() => adsService.OnBannerDisplayed -= handler15);
            Action<bool> handler16 = collapsible => SafeInvoke(() => OnBannerHidden(collapsible, adsService));
            adsService.OnBannerHidden += handler16;
            m_UnregisterEvents.Add(() => adsService.OnBannerHidden -= handler16);
            Action<bool> handler17 = collapsible => SafeInvoke(() => OnBannerClicked(collapsible, adsService));
            adsService.OnBannerClicked += handler17;
            m_UnregisterEvents.Add(() => adsService.OnBannerClicked -= handler17);
            Action<bool, string> handler18 = (collapsible, error) => SafeInvoke(() => OnBannerLoadedFail(error, collapsible, adsService));
            adsService.OnBannerLoadedFail += handler18;
            m_UnregisterEvents.Add(() => adsService.OnBannerLoadedFail -= handler18);
            Action<bool> handler19 = collapsible => SafeInvoke(() => OnBannerLoadedSuccess(collapsible, adsService));
            adsService.OnBannerLoadedSuccess += handler19;
            m_UnregisterEvents.Add(() => adsService.OnBannerLoadedSuccess -= handler19);

            Action handler20 = () => SafeInvoke(() => OnAOADisplayed(adsService));
            adsService.OnAOADisplayed += handler20;
            m_UnregisterEvents.Add(() => adsService.OnAOADisplayed -= handler20);
            Action<string> handler21 = error => SafeInvoke(() => OnAOADisplayedFail(error, adsService));
            adsService.OnAOADisplayedFail += handler21;
            m_UnregisterEvents.Add(() => adsService.OnAOADisplayedFail -= handler21);
            Action handler22 = () => SafeInvoke(() => OnAOAHidden(adsService));
            adsService.OnAOAHidden += handler22;
            m_UnregisterEvents.Add(() => adsService.OnAOAHidden -= handler22);
            Action handler23 = () => SafeInvoke(() => OnAOAClicked(adsService));
            adsService.OnAOAClicked += handler23;
            m_UnregisterEvents.Add(() => adsService.OnAOAClicked -= handler23);
            Action handler24 = () => SafeInvoke(() => OnAOALoadedSuccess(adsService));
            adsService.OnAOALoadedSuccess += handler24;
            m_UnregisterEvents.Add(() => adsService.OnAOALoadedSuccess -= handler24);
            Action<string> handler25 = error => SafeInvoke(() => OnAOALoadedFail(error, adsService));
            adsService.OnAOALoadedFail += handler25;
            m_UnregisterEvents.Add(() => adsService.OnAOALoadedFail -= handler25);

            Action handler26 = () => SafeInvoke(() => OnMrecDisplayed(adsService));
            adsService.OnMrecDisplayed += handler26;
            m_UnregisterEvents.Add(() => adsService.OnMrecDisplayed -= handler26);
            Action handler27 = () => SafeInvoke(() => OnMrecClicked(adsService));
            adsService.OnMrecClicked += handler27;
            m_UnregisterEvents.Add(() => adsService.OnMrecClicked -= handler27);
            Action<string> handler28 = error => SafeInvoke(() => OnMrecLoadedFail(error, adsService));
            adsService.OnMrecLoadedFail += handler28;
            m_UnregisterEvents.Add(() => adsService.OnMrecLoadedFail -= handler28);
            Action handler29 = () => SafeInvoke(() => OnMrecLoadedSuccess(adsService));
            adsService.OnMrecLoadedSuccess += handler29;
            m_UnregisterEvents.Add(() => adsService.OnMrecLoadedSuccess -= handler29);

            Action<AdsValue> handler30 = value => SafeInvoke(() => OnAdPaid(value));
            adsService.OnAdsPaid += handler30;
            m_UnregisterEvents.Add(() => adsService.OnAdsPaid -= handler30);
        }

        private void Update()
        {
            if (_isPause) return;
            _timer += Time.unscaledDeltaTime;
        }

        bool CanShowFullScreenAds()
        {
            return _timer - _lastTimeShowFullScreenAd >= 1.2f;
        }

        public void MarkAsShowFullScreenAds()
        {
            _lastTimeShowFullScreenAd = _timer;
        }

        public bool IsInterstitialPassCapping()
        {
            float cappingTime = m_InterCappingTime;

            return (_timer - _lastTimeShowInterAd) >= cappingTime;
        }

        private static void SafeInvoke(Action action)
        {
            try { action?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        protected override void OnDestroy()
        {
            foreach (var unregister in m_UnregisterEvents) unregister();
            m_UnregisterEvents.Clear();
            m_Initialized = false;
            m_InterRequest.Clear();
            m_RewardRequest.Clear();
            base.OnDestroy();
        }

        public bool ShowInterstitial(Action successCallback, Action failCallback, string placement,
            bool ignoreCapping = false)
        {
            if (!m_Initialized || m_InterRequest.IsActive || m_RewardRequest.IsActive)
            {
                SafeInvoke(failCallback);
                return false;
            }
#if NO_ADS
            SafeInvoke(successCallback);
            return false;
#endif
            foreach (var rule in InterShowRules)
            {
                if (rule != null && !rule())
                {
                    SafeInvoke(successCallback);
                    return false;
                }
            }
            if (!CanShowFullScreenAds())
            {
                SafeInvoke(successCallback);
                return false;
            }
            _interPlacement = placement;
            SafeInvoke(() => OnInterCallShow(m_AdsService));
            if (!IsInterstitialPassCapping() && !ignoreCapping)
            {
                SafeInvoke(() => OnInterCallShowFailCapping(m_AdsService));
                SafeInvoke(successCallback);
                return false;
            }
            SafeInvoke(() => OnInterCallShowPassCapping(m_AdsService));
            if (!m_AdsService.IsInterstitialReady())
            {
                SafeInvoke(() => OnInterCallShowAdsNotReady(m_AdsService));
                m_AdsService.ScheduleReloadInterstitial(gameObject.GetCancellationTokenOnDestroy()).Forget();
                SafeInvoke(successCallback); // Preserve continue-without-interstitial behavior.
                return false;
            }
            m_InterRequest.TryBegin(successCallback, failCallback);
            _lastTimeShowFullScreenAd = _lastTimeShowInterAd = _timer;
            SafeInvoke(() => OnInterCallShowAdsReady(m_AdsService));
            try { m_AdsService.ShowInterstitial(); }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SafeInvoke(() => m_InterRequest.Complete(false));
                m_AdsService.ScheduleReloadInterstitial(gameObject.GetCancellationTokenOnDestroy()).Forget();
                return false;
            }
            return true;
        }

        public void ShowReward(Action successCallback, Action failCallback, string placement, string reward)
        {
            if (!m_Initialized || m_InterRequest.IsActive || m_RewardRequest.IsActive || !CanShowFullScreenAds())
            {
                SafeInvoke(failCallback);
                return;
            }
            _rewardPlacement = placement;
            _reward = reward;
            SafeInvoke(() => OnRewardCallShow(m_AdsService));
            if (!m_AdsService.IsRewardReady())
            {
                SafeInvoke(() => OnRewardCallShowAdsNotReady(m_AdsService));
                m_AdsService.ScheduleReloadReward(gameObject.GetCancellationTokenOnDestroy()).Forget();
                SafeInvoke(failCallback);
                return;
            }
            m_RewardRequest.TryBegin(successCallback, failCallback);
            _lastTimeShowFullScreenAd = _timer;
            SafeInvoke(() => OnRewardCallShowAdsReady(m_AdsService));
            try { m_AdsService.ShowReward(); }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SafeInvoke(() => m_RewardRequest.Complete(false));
                m_AdsService.ScheduleReloadReward(gameObject.GetCancellationTokenOnDestroy()).Forget();
            }
        }

        public void ShowBanner()
        {
            if (m_Initialized) m_AdsService.ShowBanner();
        }

        public void ShowCollapsibleBanner(
            CollapsibleBannerPlacement placement = CollapsibleBannerPlacement.Bottom)
        {
            if (m_Initialized) m_AdsService.ShowBanner(BannerRequest.Collapsible(placement));
        }

        public bool SupportsAdsCapability(AdsServiceCapabilities capability)
        {
            return m_AdsService != null && m_AdsService.Capabilities.Supports(capability);
        }

        public void HideBanner()
        {
            m_AdsService?.HideBanner();
        }

        #region Event Handler API

        void IncrementAccumulateEvent(string key, out int current)
        {
            current = PlayerPrefs.GetInt(key, 1);
            PlayerPrefs.SetInt(key, current + 1);
        }

        Dictionary<string, string> EventParametersToDictionary(EventParameter[] parameters)
        {
            Dictionary<string, string> dictionary = new Dictionary<string, string>(parameters.Length);
            foreach (var eventParameter in parameters)
            {
                dictionary.TryAdd(eventParameter.key, eventParameter.value.ToString());
            }

            return dictionary;
        }

        void HandleLogFirebaseEvent(string eventName, params EventParameter[] parameters)
        {
            if (parameters.Length > 0)
            {
                FirebaseManager.Instance.LogEvent(eventName, parameters);
            }
            else
            {
                FirebaseManager.Instance.LogEvent(eventName);
            }
        }

        void HandleLogMmpEvent(string eventName, params EventParameter[] parameters)
        {
            MmpManager.Instance.TrackCustomEvent(eventName, EventParametersToDictionary(parameters));
        }

        void ProcessEventBuilder<T1>(T1 param, Func<T1, EventBuilderResult> factory,
            Action<string, EventParameter[]> logAction)
        {
            var result = factory(param);
            if (result.fail) return;
            logAction.Invoke(result.eventName, result.parameters);
        }

        void HandleLogIncrementalEvent(string sourceId, string placement, IAdsService adsService,
            Func<EventInfo, EventBuilderResult> firebaseBuilder, Func<EventInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            EventInfo eventInfo = new EventInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                placement = placement,
                mediation = adsService.Mediation,
            };
            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        void HandleLogIncrementalBannerEvent(string sourceId, bool isCollapsible, IAdsService adsService,
            Func<BannerEventInfo, EventBuilderResult> firebaseBuilder, Func<BannerEventInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            BannerEventInfo eventInfo = new BannerEventInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                placement = "",
                mediation = adsService.Mediation,
                isCollapsible = isCollapsible,
            };
            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        void HandleLogIncrementalErrorEvent(string sourceId, string placement, string error, IAdsService adsService,
            Func<EventErrorInfo, EventBuilderResult> firebaseBuilder, Func<EventErrorInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            EventErrorInfo eventInfo = new EventErrorInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                error = error,
                placement = placement,
                mediation = adsService.Mediation
            };

            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        void HandleLogIncrementalErrorBannerEvent(string sourceId, bool isCollapsible, string error,
            IAdsService adsService,
            Func<EventErrorInfo, EventBuilderResult> firebaseBuilder, Func<EventErrorInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            EventErrorInfo eventInfo = new EventErrorInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                error = error,
                mediation = adsService.Mediation,
                isCollapsible = isCollapsible,
            };

            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        void HandleLogIncrementalInterEvent(string sourceId, IAdsService adsService,
            Func<EventInfo, EventBuilderResult> firebaseBuilder, Func<EventInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            EventInfo eventInfo = new EventInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                placement = _interPlacement,
                mediation = adsService.Mediation
            };
            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        void HandleLogIncrementalRewardEvent(string sourceId, IAdsService adsService,
            Func<RewardEventInfo, EventBuilderResult> firebaseBuilder, Func<RewardEventInfo, EventBuilderResult> mmpBuilder)
        {
            IncrementAccumulateEvent(sourceId, out var current);
            RewardEventInfo eventInfo = new RewardEventInfo()
            {
                accumulatedCount = current,
                connectionString = IsConnectToInternetString(),
                placement = _rewardPlacement,
                reward = _reward,
                mediation = adsService.Mediation,
            };
            ProcessEventBuilder(eventInfo, firebaseBuilder, HandleLogFirebaseEvent);
            ProcessEventBuilder(eventInfo, mmpBuilder, HandleLogMmpEvent);
        }

        #endregion

        #region Base Ads events

        void OnInterDisplayed(IAdsService adsService)
        {
            string sourceId = "InterDisplayed";
            HandleLogIncrementalInterEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnInterDisplayed, m_AdsEventMmpBuilder.OnInterDisplayed);
        }

        void OnInterDisplayedFail(string error, IAdsService adsService)
        {
            SafeInvoke(() => m_InterRequest.Complete(false));
            string sourceId = "InterDisplayedFail";
            HandleLogIncrementalErrorEvent(sourceId, _interPlacement, error, adsService,
                m_AdsEventFirebaseBuilder.OnInterDisplayedFailed, m_AdsEventMmpBuilder.OnInterDisplayedFailed);
        }

        void OnInterHidden(IAdsService adsService)
        {
            _lastTimeShowFullScreenAd = _timer;
            SafeInvoke(() => m_InterRequest.Complete(true));
            string sourceId = "InterHidden";
            HandleLogIncrementalInterEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnInterHidden, m_AdsEventMmpBuilder.OnInterHidden);
        }

        void OnInterClicked(IAdsService adsService)
        {
            string sourceId = "InterClicked";
            HandleLogIncrementalInterEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnInterClicked, m_AdsEventMmpBuilder.OnInterClicked);
        }

        void OnInterLoadRequest(IAdsService adsService)
        {
            string sourceId = "InterLoadRequest";
            HandleLogIncrementalInterEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnInterLoadRequest, m_AdsEventMmpBuilder.OnInterLoadRequest);
        }

        void OnInterLoadedSuccess(IAdsService adsService)
        {
            string sourceId = "InterLoadedSuccess";
            HandleLogIncrementalInterEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnInterLoadedSuccess, m_AdsEventMmpBuilder.OnInterLoadedSuccess);
        }

        void OnInterLoadedFail(string error, IAdsService adsService)
        {
            string sourceId = "InterLoadedFail";
            HandleLogIncrementalErrorEvent(sourceId, _interPlacement, error, adsService,
                m_AdsEventFirebaseBuilder.OnInterLoadedFail, m_AdsEventMmpBuilder.OnInterLoadedFail);
        }

        void OnRewardDisplayed(IAdsService adsService)
        {
            string sourceId = "RewardDisplayed";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardDisplayed, m_AdsEventMmpBuilder.OnRewardDisplayed);
        }

        void OnRewardDisplayedFail(string error, IAdsService adsService)
        {
            SafeInvoke(() => m_RewardRequest.Complete(false));

            string sourceId = "RewardDisplayedFail";
            HandleLogIncrementalErrorEvent(sourceId, _rewardPlacement, error, adsService,
                m_AdsEventFirebaseBuilder.OnRewardDisplayedFailed, m_AdsEventMmpBuilder.OnRewardDisplayedFailed);
        }

        void OnRewardReceive(IAdsService adsService)
        {
            SafeInvoke(m_RewardRequest.GrantReward);

            string sourceId = "RewardReceive";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardReceive, m_AdsEventMmpBuilder.OnRewardReceive);
        }

        void OnRewardHidden(IAdsService adsService)
        {
            _lastTimeShowFullScreenAd = _timer;
            SafeInvoke(() => m_RewardRequest.Complete(false));
            string sourceId = "RewardHidden";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardHidden, m_AdsEventMmpBuilder.OnRewardHidden);
        }

        void OnRewardClicked(IAdsService adsService)
        {
            string sourceId = "RewardClicked";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardClicked, m_AdsEventMmpBuilder.OnRewardClicked);
        }

        void OnRewardLoadRequest(IAdsService adsService)
        {
            string sourceId = "RewardLoadRequest";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardLoadRequest, m_AdsEventMmpBuilder.OnRewardLoadRequest);
        }

        void OnRewardLoadedSuccess(IAdsService adsService)
        {
            string sourceId = "RewardLoadedSuccess";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardLoadedSuccess, m_AdsEventMmpBuilder.OnRewardLoadedSuccess);
        }

        void OnRewardLoadedFail(string error, IAdsService adsService)
        {
            string sourceId = "RewardLoadedFail";
            HandleLogIncrementalErrorEvent(sourceId, _rewardPlacement, error, adsService,
                m_AdsEventFirebaseBuilder.OnRewardLoadedFail, m_AdsEventMmpBuilder.OnRewardLoadedFail);
        }

        void OnBannerDisplayed(bool isCollapsible, IAdsService adsService)
        {
            string sourceId = "BannerDisplayed";
            HandleLogIncrementalBannerEvent(sourceId, isCollapsible, adsService,
                m_AdsEventFirebaseBuilder.OnBannerDisplayed, m_AdsEventMmpBuilder.OnBannerDisplayed);
        }

        void OnBannerHidden(bool isCollapsible, IAdsService adsService)
        {
            string sourceId = "BannerHidden";
            HandleLogIncrementalBannerEvent(sourceId, isCollapsible, adsService,
                m_AdsEventFirebaseBuilder.OnBannerHidden, m_AdsEventMmpBuilder.OnBannerHidden);
        }

        void OnBannerClicked(bool isCollapsible, IAdsService adsService)
        {
            string sourceId = "BannerClicked";
            HandleLogIncrementalBannerEvent(sourceId, isCollapsible, adsService,
                m_AdsEventFirebaseBuilder.OnBannerClicked, m_AdsEventMmpBuilder.OnBannerClicked);
        }

        void OnBannerLoadedFail(string error, bool isCollapsible, IAdsService adsService)
        {
            string sourceId = "BannerLoadedFail";
            HandleLogIncrementalErrorBannerEvent(sourceId, isCollapsible, error, adsService,
                m_AdsEventFirebaseBuilder.OnBannerLoadedFail, m_AdsEventMmpBuilder.OnBannerLoadedFail);
        }

        void OnBannerLoadedSuccess(bool isCollapsible, IAdsService adsService)
        {
            string sourceId = "BannerLoadedSuccess";
            HandleLogIncrementalBannerEvent(sourceId, isCollapsible, adsService,
                m_AdsEventFirebaseBuilder.OnBannerLoadedSuccess, m_AdsEventMmpBuilder.OnBannerLoadedSuccess);
        }

        void OnAOADisplayed(IAdsService adsService)
        {
            string sourceId = "AOADisplayed";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnAOADisplayed, m_AdsEventMmpBuilder.OnAOADisplayed);
        }

        void OnAOADisplayedFail(string error, IAdsService adsService)
        {
            string sourceId = "AOADisplayedFail";
            HandleLogIncrementalErrorEvent(
                sourceId,
                "",
                error,
                adsService,
                m_AdsEventFirebaseBuilder.OnAOADisplayedFail,
                m_AdsEventMmpBuilder.OnAOADisplayedFail);
        }

        void OnAOAHidden(IAdsService adsService)
        {
            string sourceId = "AOAHidden";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnAOAHidden, m_AdsEventMmpBuilder.OnAOAHidden);
        }

        void OnAOAClicked(IAdsService adsService)
        {
            string sourceId = "AOAClicked";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnAOAClicked, m_AdsEventMmpBuilder.OnAOAClicked);
        }

        void OnAOALoadedSuccess(IAdsService adsService)
        {
            string sourceId = "AOALoadedSuccess";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnAOALoadedSuccess, m_AdsEventMmpBuilder.OnAOALoadedSuccess);
        }

        void OnAOALoadedFail(string error, IAdsService adsService)
        {
            string sourceId = "AOALoadedFail";
            HandleLogIncrementalErrorEvent(sourceId, "", error, adsService, m_AdsEventFirebaseBuilder.OnAOALoadedFail, m_AdsEventMmpBuilder.OnAOALoadedFail);
        }

        void OnMrecDisplayed(IAdsService adsService)
        {
            string sourceId = "MrecDisplayed";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnMrecDisplayed, m_AdsEventMmpBuilder.OnMrecDisplayed);
        }

        void OnMrecClicked(IAdsService adsService)
        {
            string sourceId = "MrecClicked";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnMrecClicked, m_AdsEventMmpBuilder.OnMrecClicked);
        }

        void OnMrecLoadedFail(string error, IAdsService adsService)
        {
            string sourceId = "MrecLoadedFail";
            HandleLogIncrementalErrorEvent(sourceId, "", error, adsService, m_AdsEventFirebaseBuilder.OnMrecLoadedFail, m_AdsEventMmpBuilder.OnMrecLoadedFail);
        }

        void OnMrecLoadedSuccess(IAdsService adsService)
        {
            string sourceId = "MrecLoadedSuccess";
            HandleLogIncrementalEvent(sourceId, "", adsService, m_AdsEventFirebaseBuilder.OnMrecLoadedSuccess, m_AdsEventMmpBuilder.OnMrecLoadedSuccess);
        }

        void OnAdPaid(AdsValue adsValue)
        {
            var result = m_AdsEventFirebaseBuilder.OnAdPaid(adsValue);
            if (result.fail) return;
            HandleLogFirebaseEvent(result.eventName, result.parameters);
            MmpManager.Instance.TrackAdEvent(adsValue);
            //HandleLogMmpEvent(result.eventName, result.parameters);
        }

        #endregion

        #region Ads logic base events

        void OnInterCallShow(IAdsService adsService)
        {
            string sourceId = "InterCallShow";
            HandleLogIncrementalEvent(sourceId, _interPlacement, adsService, m_AdsEventFirebaseBuilder.OnInterCallShow, m_AdsEventMmpBuilder.OnInterCallShow);
        }

        void OnInterCallShowPassCapping(IAdsService adsService)
        {
            string sourceId = "InterCallShowPassCapping";
            HandleLogIncrementalEvent(sourceId, _interPlacement, adsService,
                m_AdsEventFirebaseBuilder.OnInterCallShowPassCapping, m_AdsEventMmpBuilder.OnInterCallShowPassCapping);
        }

        void OnInterCallShowFailCapping(IAdsService adsService)
        {
            string sourceId = "InterCallShowFailCapping";
            HandleLogIncrementalEvent(sourceId, _interPlacement, adsService,
                m_AdsEventFirebaseBuilder.OnInterCallShowFailCapping, m_AdsEventMmpBuilder.OnInterCallShowFailCapping);
        }

        void OnInterCallShowAdsReady(IAdsService adsService)
        {
            string sourceId = "InterCallShowAdsReady";
            HandleLogIncrementalEvent(sourceId, _interPlacement, adsService,
                m_AdsEventFirebaseBuilder.OnInterCallShowAdsReady, m_AdsEventMmpBuilder.OnInterCallShowAdsReady);
        }

        void OnInterCallShowAdsNotReady(IAdsService adsService)
        {
            string sourceId = "InterCallShowAdsNotReady";
            HandleLogIncrementalEvent(sourceId, _interPlacement, adsService,
                m_AdsEventFirebaseBuilder.OnInterCallShowAdsNotReady, m_AdsEventMmpBuilder.OnInterCallShowAdsNotReady);
        }

        void OnRewardCallShow(IAdsService adsService)
        {
            string sourceId = "RewardCallShow";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardCallShow, m_AdsEventMmpBuilder.OnRewardCallShow);
        }

        void OnRewardCallShowAdsReady(IAdsService adsService)
        {
            string sourceId = "RewardCallShowAdsReady";
            HandleLogIncrementalRewardEvent(sourceId, adsService, m_AdsEventFirebaseBuilder.OnRewardCallShowAdsReady, m_AdsEventMmpBuilder.OnRewardCallShowAdsReady);
        }

        void OnRewardCallShowAdsNotReady(IAdsService adsService)
        {
            string sourceId = "RewardCallShowAdsNotReady";
            HandleLogIncrementalRewardEvent(sourceId, adsService,
                m_AdsEventFirebaseBuilder.OnRewardCallShowAdsNotReady, m_AdsEventMmpBuilder.OnRewardCallShowAdsNotReady);
        }

        #endregion


        static string IsConnectToInternetString()
        {
            return Application.internetReachability != NetworkReachability.NotReachable ? "online" : "offline";
        }

        public static EventParameter GetInternetEvent()
        {
            return new EventParameter("connection", IsConnectToInternetString());
        }
    }
}
