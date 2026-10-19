using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Api.AdManager;
using GoogleMobileAds.Common;
using SDKPro.Core.Ads;
using SDKPro.Core.Utilities;
using UnityEngine;

namespace SDKPro.Admob
{
    public class AdmobAdsService : AdsServiceBase
    {
        private readonly AdmobConfig _admobConfig;
        
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private BannerView _bannerView;
        private bool _bannerLoaded, _bannerVisible;

        public override Rect BannerLayout
        {
            get
            {
                if (_bannerView == null || !_bannerLoaded || !_bannerVisible) return Rect.zero;
                float width = _bannerView.GetWidthInPixels(), height = _bannerView.GetHeightInPixels();
                if (width <= 0 || height <= 0) return Rect.zero;
                // BannerView exposes measured pixel size, but no native screen-position getter.
                // This provider creates banners at named anchors, relative to the safe area.
                Rect area = Screen.safeArea;
                float x = area.center.x - width * .5f, y = area.center.y - height * .5f;
                switch (_admobConfig.bannerPosition)
                {
                    case AdPosition.Top: y = area.yMax - height; break;
                    case AdPosition.Bottom: y = area.yMin; break;
                    case AdPosition.TopLeft: x = area.xMin; y = area.yMax - height; break;
                    case AdPosition.TopRight: x = area.xMax - width; y = area.yMax - height; break;
                    case AdPosition.BottomLeft: x = area.xMin; y = area.yMin; break;
                    case AdPosition.BottomRight: x = area.xMax - width; y = area.yMin; break;
                }
                return new Rect(x, y, width, height);
            }
        }
        private BannerView _mrecView;
        private AppOpenAd _appOpenAd;

        private bool m_IsInitialized;
        private bool _loadingInterstitial, _loadingReward, _loadingAoa;
        private bool _showingInterstitial, _showingReward;
        
        private bool _isMrecLoaded;
        private bool _showBannerAfterLoad;

        public override string Mediation { get; } = "Admob";
        public override AdsServiceCapabilities Capabilities =>
            AdsServiceCapabilities.Interstitial |
            AdsServiceCapabilities.Rewarded |
            AdsServiceCapabilities.Banner |
            AdsServiceCapabilities.CollapsibleBanner |
            AdsServiceCapabilities.Mrec |
            AdsServiceCapabilities.AppOpen;

        public AdmobAdsService(
            AdmobConfig admobConfig)
        {
            _admobConfig = admobConfig;
        }

        public override void Dispose()
        {
            if (IsDisposed) return;
            base.Dispose();
            DestroyInterstitial();
            DestroyRewarded();
            DestroyBanner();
            _mrecView?.Destroy();
            _mrecView = null;
            _appOpenAd?.Destroy();
            _appOpenAd = null;
            _isMrecLoaded = false;
        }

        public override void UpdateUserID(string id)
        {
            
        }

        protected override async UniTask InitInternal(CancellationToken token)
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            List<String> deviceIds = new List<String>() { AdRequest.TestDeviceSimulator };
            
            RequestConfiguration requestConfiguration = new RequestConfiguration();
            requestConfiguration.TagForChildDirectedTreatment = TagForChildDirectedTreatment.Unspecified;
            requestConfiguration.TestDeviceIds = deviceIds;
            
            MobileAds.SetRequestConfiguration(requestConfiguration);
            
            MobileAds.Initialize(OnInitComplete);

            await UniTask.WaitUntil(() => m_IsInitialized, cancellationToken: token);
        }
        
        void OnInitComplete(InitializationStatus initializationStatus)
        {
            MobileAdsEventExecutor.ExecuteInUpdate((() =>
            {
                if (IsDisposed) return;
                m_IsInitialized = true;
                Debug.Log("Initialization Admob Complete");

                Dictionary<string, AdapterStatus> map = initializationStatus.getAdapterStatusMap();
                foreach (KeyValuePair<string, AdapterStatus> keyValuePair in map)
                {
                    string className = keyValuePair.Key;
                    AdapterStatus status = keyValuePair.Value;
                    switch (status.InitializationState)
                    {
                        case AdapterState.NotReady:
                            // The adapter initialization did not complete.
                            MonoBehaviour.print("Adapter: " + className + " not ready.");
                            break;
                        case AdapterState.Ready:
                            // The adapter was successfully initialized.
                            MonoBehaviour.print("Adapter: " + className + " is initialized.");
                            break;
                    }
                }
                
                OnAdServiceInitializeFinished?.Invoke();
                m_IsInitialized = true;
            }));
        }

        #region Interstitial Ad

        public override void LoadInterstitial()
        {
            if (IsDisposed || _loadingInterstitial || _showingInterstitial || IsInterstitialReady()) return;
            if(string.IsNullOrEmpty(_admobConfig.interID)) return;
            
            var adRequest = new AdRequest();
            var id = _admobConfig.interID;

            if (_interstitialAd != null)
            {
                DestroyInterstitial();
            }
            
            _loadingInterstitial = true;
            InterstitialAd.Load(id, adRequest, (InterstitialAd ad, LoadAdError error) =>
            {
                _loadingInterstitial = false;
                if (IsDisposed) { ad?.Destroy(); return; }
                // If the operation failed with a reason.
                if (error != null)
                {
                    ScheduleReloadInterstitial(m_SessionToken.Token).Forget();
                    Debug.LogError("Interstitial ad failed to load an ad with error : " + error);
                    OnInterLoadedFail?.Invoke(error.GetMessage());
                    return;
                }
                
                if (ad == null)
                {
                    ScheduleReloadInterstitial(m_SessionToken.Token).Forget();
                    Debug.LogError("Unexpected error: Interstitial load event fired with null ad and null error.");
                    OnInterLoadedFail?.Invoke("Unexpected error");
                    return;
                }

                // The operation completed successfully.
                Debug.Log("Interstitial ad loaded with response : " + ad.GetResponseInfo());
                _interRetryAttempt = 0;
                _interstitialAd = ad;
                RegisterEventHandlersInterstitial(ad);
                OnInterLoadedSuccess?.Invoke();
            });
            
            OnInterLoadRequest?.Invoke();
        }

        public override bool IsInterstitialReady()
        {
            return !IsDisposed && _interstitialAd != null && _interstitialAd.CanShowAd();
        }

        public override void ShowInterstitial()
        {
            if (IsInterstitialReady())
            {
                _showingInterstitial = true;
                try { _interstitialAd.Show(); }
                catch { _showingInterstitial = false; throw; }
            }
            else { OnInterDisplayedFail?.Invoke("Interstitial is not ready."); }
        }
        
        public void DestroyInterstitial()
        {
            if (_interstitialAd != null)
            {
                Debug.Log("Destroying interstitial ad.");
                _interstitialAd.Destroy();
                _interstitialAd = null;
            }
        }

        private void RegisterEventHandlersInterstitial(InterstitialAd ad)
        {
            // Raised when the ad is estimated to have earned money.
            ad.OnAdPaid += (adValue) =>
            {
                Debug.Log(String.Format("Interstitial ad paid {0} {1}.",
                    adValue.Value,
                    adValue.CurrencyCode));
                
                OnAdsPaid?.Invoke(adValue.ConvertToBaseAdValue(AdType.Interstitial, _admobConfig.interID));
            };
            // Raised when an impression is recorded for an ad.
            ad.OnAdImpressionRecorded += () =>
            {
                
            };
            // Raised when a click is recorded for an ad.
            ad.OnAdClicked += () =>
            {
                OnInterClicked?.Invoke();
                Debug.Log("Interstitial ad was clicked.");
            };
            // Raised when an ad opened full screen content.
            ad.OnAdFullScreenContentOpened += () =>
            {
                Debug.Log("Admob: inters displayed");
                OnInterDisplayed?.Invoke();
            };
            // Raised when the ad closed full screen content.
            ad.OnAdFullScreenContentClosed += () =>
            {
                _showingInterstitial = false;
                Debug.Log("Interstitial ad full screen content closed.");
                ReloadAfterDelay(LoadInterstitial).Forget();
                OnInterHidden?.Invoke();
            };
            // Raised when the ad failed to open full screen content.
            ad.OnAdFullScreenContentFailed += (AdError error) =>
            {
                _showingInterstitial = false;
                Debug.LogError("Interstitial ad failed to open full screen content with error : "
                               + error);
                ReloadAfterDelay(LoadInterstitial).Forget();
                OnInterDisplayedFail?.Invoke(error.GetMessage());
            };
        }

        #endregion
        
        #region Reward ad

        public override void LoadReward()
        {
            if (IsDisposed || _loadingReward || _showingReward || IsRewardReady()) return;
            if (string.IsNullOrEmpty(_admobConfig.rewardID)) return;
            
            // Clean up the old ad before loading a new one.
            if (_rewardedAd != null)
            {
                DestroyRewarded();
            }

            Debug.Log("Loading rewarded ad.");

            // Create our request used to load the ad.
            var adRequest = new AdRequest();
            var id = _admobConfig.rewardID;

            // Send the request to load the ad.
            _loadingReward = true;
            RewardedAd.Load(id, adRequest, (RewardedAd ad, LoadAdError error) =>
            {
                _loadingReward = false;
                if (IsDisposed) { ad?.Destroy(); return; }
                // If the operation failed with a reason.
                if (error != null)
                {
                    ScheduleReloadReward(m_SessionToken.Token).Forget();
                    Debug.LogError("Rewarded ad failed to load an ad with error : " + error);
                    OnRewardLoadedFail?.Invoke(error.GetMessage());
                    return;
                }

                // If the operation failed for unknown reasons.
                // This is an unexpected error, please report this bug if it happens.
                if (ad == null)
                {
                    ScheduleReloadReward(m_SessionToken.Token).Forget();
                    Debug.LogError("Unexpected error: Rewarded load event fired with null ad and null error.");
                    OnRewardLoadedFail?.Invoke("Unexpected error");
                    return;
                }

                // The operation completed successfully.
                Debug.Log("Rewarded ad loaded with response : " + ad.GetResponseInfo());
                _rewardRetryAttempt = 0;
                _rewardedAd = ad;
                // Wire before notifying: a subscriber may show the ad immediately.
                RegisterEventHandlersRewarded(ad);
                OnRewardLoadedSuccess?.Invoke();
            });
        }

        public override bool IsRewardReady()
        {
            return !IsDisposed && _rewardedAd != null && _rewardedAd.CanShowAd();
        }

        public override void ShowReward()
        {
            if (IsRewardReady())
            {
                _showingReward = true;
                try { _rewardedAd.Show(OnRewardReceiveCallback); }
                catch { _showingReward = false; throw; }
            }
            else { OnRewardDisplayedFail?.Invoke("Rewarded ad is not ready."); }
        }

        void OnRewardReceiveCallback(Reward reward)
        {
            OnRewardReceive?.Invoke();
        }
        
        public void DestroyRewarded()
        {
            if (_rewardedAd != null)
            {
                Debug.Log("Destroying rewarded ad.");
                _rewardedAd.Destroy();
                _rewardedAd = null;
            }
        }
        
        private void RegisterEventHandlersRewarded(RewardedAd ad)
        {
            // Raised when the ad is estimated to have earned money.
            ad.OnAdPaid += (adValue) =>
            {
                Debug.Log(String.Format("Rewarded ad paid {0} {1}.",
                    adValue.Value,
                    adValue.CurrencyCode));
                
                OnAdsPaid?.Invoke(adValue.ConvertToBaseAdValue(AdType.Reward, _admobConfig.rewardID));
            };
            // Raised when an impression is recorded for an ad.
            ad.OnAdImpressionRecorded += () => { Debug.Log("Rewarded ad recorded an impression."); };
            // Raised when a click is recorded for an ad.
            ad.OnAdClicked += () =>
            {
                OnRewardClicked?.Invoke();
                Debug.Log("Rewarded ad was clicked.");
            };
            // Raised when the ad opened full screen content.
            ad.OnAdFullScreenContentOpened += () =>
            {
                OnRewardDisplayed?.Invoke();
                Debug.Log("Rewarded ad full screen content opened.");
            };
            // Raised when the ad closed full screen content.
            ad.OnAdFullScreenContentClosed += () =>
            {
                _showingReward = false;
                Debug.Log("Rewarded ad full screen content closed.");
                ReloadAfterDelay(LoadReward).Forget();
                OnRewardAdClose?.Invoke();
            };
            // Raised when the ad failed to open full screen content.
            ad.OnAdFullScreenContentFailed += (AdError error) =>
            {
                _showingReward = false;
                ReloadAfterDelay(LoadReward).Forget();
                OnRewardDisplayedFail?.Invoke(error.GetMessage());
            };
        }

        #endregion

        #region Banner

        public override void LoadBanner()
        {
            LoadBanner(BannerRequest.Standard);
        }

        public override void LoadBanner(BannerRequest request)
        {
            if (_admobConfig.shouldDestroyBannerWhenLoad)
            {
                bool preserveHidden = _bannerView != null && !_bannerVisible;
                CreateBanner();
                if (preserveHidden) HideBanner();
            }
            
            if (_bannerView == null)
            {
                CreateBanner();
            }
            
            var adRequest = new AdRequest();
            if (request.collapsible)
            {
                adRequest.Extras["collapsible"] =
                    request.collapsiblePlacement == CollapsibleBannerPlacement.Top
                        ? "top"
                        : "bottom";
            }
            
            Debug.Log("Loading banner ad.");
            _bannerView.LoadAd(adRequest);
        }

        public override void ShowBanner()
        {
            if (_bannerView != null)
            {
                _bannerVisible = true;
                _bannerView.Show();
            }
        }

        public override void ShowBanner(BannerRequest request)
        {
            if (!request.collapsible)
            {
                ShowBanner();
                return;
            }

            LoadBanner(request);
            _showBannerAfterLoad = true;
            ShowBanner();
        }

        public override void HideBanner()
        {
            _showBannerAfterLoad = false;
            _bannerVisible = false;
            if (_bannerView != null)
            {
                _bannerView.Hide();
            }
        }

        public override void DestroyBanner()
        {
            _showBannerAfterLoad = false;
            _bannerLoaded = _bannerVisible = false;
            if (_bannerView != null)
            {
                Debug.Log("Destroying banner view.");
                _bannerView.Destroy();
                _bannerView = null;
            }
        }
        
        public override void CreateBanner()
        {
            DestroyBanner();
            
            var id = _admobConfig.bannerID;
            _bannerView = new AdManagerBannerView(id, AdSize.Banner, _admobConfig.bannerPosition);
            
            _bannerVisible = true;
            RegisterEventHandlersBanner(_bannerView);
        }

        bool IsBannerCollapsible()
        {
            return _bannerView != null && _bannerView.IsCollapsible();
        }
        
        private void RegisterEventHandlersBanner(BannerView ad)
        {
            // Raised when an ad is loaded into the banner view.
            ad.OnBannerAdLoaded += (() =>
            {
                if (ad != _bannerView) return;
                _bannerLoaded = true;
                OnBannerLoadedSuccess?.Invoke(IsBannerCollapsible());
                if (_showBannerAfterLoad)
                {
                    _showBannerAfterLoad = false;
                    ShowBanner();
                }
                Debug.Log("Ad Banner Loaded Success");
            });
            // Raised when an ad fails to load into the banner view.
            ad.OnBannerAdLoadFailed += (error =>
            {
                if (ad != _bannerView) return;
                _showBannerAfterLoad = false;
                OnBannerLoadedFail?.Invoke(IsBannerCollapsible(), error.GetMessage());
                Debug.Log("Ad Banner Loaded Failed with error: "+error);
            });
            // Raised when the ad is estimated to have earned money.
            ad.OnAdPaid += (adValue =>
            {
                OnAdsPaid?.Invoke(adValue.ConvertToBaseAdValue(IsBannerCollapsible() ? AdType.BannerCollapsible : AdType.Banner, _admobConfig.bannerID));
            });
            // Raised when an impression is recorded for an ad.
            ad.OnAdImpressionRecorded += (() =>
            {
                
            });
            // Raised when a click is recorded for an ad.
            ad.OnAdClicked += () =>
            {
                OnBannerClicked?.Invoke(IsBannerCollapsible());
                //_firebaseService.LogEvent("banner_collap_click", AdManager.GetInternetEvent(), GetCheckBannerCollapsibleEvent());
            };
            // Raised when an ad opened full screen content.
            ad.OnAdFullScreenContentOpened += () =>
            {
                OnBannerDisplayed?.Invoke(IsBannerCollapsible());
            };
            // Raised when the ad closed full screen content.
            ad.OnAdFullScreenContentClosed += () =>
            {
                OnBannerHidden?.Invoke(IsBannerCollapsible());
            };
        }

        #endregion

        #region Mrec

        public override void ShowMrec()
        {
            if (_mrecView!=null)
            {
                _mrecView.Show();
            }
        }

        public override void HideMrec()
        {
            if (_mrecView!=null)
            {
                _mrecView.Hide();
            }
        }

        public override void SetMrecPosition(Vector2 dpPos)
        {
            if (_mrecView!=null)
            {
                _mrecView.SetPosition((int)dpPos.x, (int)dpPos.y);
            }
        }

        public override bool IsMrecReady()
        {
            return _isMrecLoaded;
        }

        public override void LoadMrec()
        {
            if (_mrecView == null)
            {
                CreateMrec();
            }

            var adRequest = new AdRequest();
            
            _mrecView.LoadAd(adRequest);
        }

        public void DestroyMrecView()
        {
            if (_mrecView != null)
            {
                Debug.Log("Destroy mrec view");
                _mrecView.Destroy();
                _isMrecLoaded = false;
                _mrecView = null;
            }
        }
        
        public override void CreateMrec()
        {
            DestroyMrecView();
            var id = _admobConfig.mrecID;
            
            _mrecView = new AdManagerBannerView(id, AdSize.MediumRectangle, _admobConfig.mrecAdPosition);
            
            RegisterEventHandlersMrec(_mrecView);
        }
        
        private void RegisterEventHandlersMrec(BannerView ad)
        {
            // Raised when an ad is loaded into the banner view.
            ad.OnBannerAdLoaded += (() =>
            {
                OnMrecLoadedSuccess?.Invoke();
                _isMrecLoaded = true;
                Debug.Log("Ad Mrec Loaded Success");
            });
            // Raised when an ad fails to load into the banner view.
            ad.OnBannerAdLoadFailed += (error =>
            {
                OnMrecLoadedFail?.Invoke(error.GetMessage());
                Debug.Log("Ad Mrec Loaded Failed with error: "+error);
            });
            // Raised when the ad is estimated to have earned money.
            ad.OnAdPaid += (adValue =>
            {
                OnAdsPaid?.Invoke(adValue.ConvertToBaseAdValue(AdType.Mrec, _admobConfig.mrecID));
            });
            // Raised when an impression is recorded for an ad.
            ad.OnAdImpressionRecorded += (() =>
            {
                
            });
            // Raised when a click is recorded for an ad.
            ad.OnAdClicked += () =>
            {
                OnMrecClicked?.Invoke();   
            };
            // Raised when an ad opened full screen content.
            ad.OnAdFullScreenContentOpened += () =>
            {
                OnMrecDisplayed?.Invoke();
            };
            // Raised when the ad closed full screen content.
            ad.OnAdFullScreenContentClosed += () =>
            {
                
            };
        }

        #endregion
        
        public override void LoadAOA()
        {
            if (IsDisposed || _loadingAoa) return;
            if(string.IsNullOrEmpty(_admobConfig.aoaID)) return;
            var adRequest = new AdRequest();
            var id = _admobConfig.aoaID;
            
            _loadingAoa = true;
            AppOpenAd.Load(id, adRequest, (ad, error) =>
            {
                _loadingAoa = false;
                if (IsDisposed) { ad?.Destroy(); return; }
                if (error != null)
                {
                    ScheduleReloadAOA().Forget();
                    Debug.LogError("App open ad failed to load an ad with error : "
                                   + error);
                    OnAOALoadedFail?.Invoke(error.GetMessage());
                    return;
                }
                
                if (ad == null)
                {
                    ScheduleReloadAOA().Forget();
                    Debug.LogError("Unexpected error: App open ad load event fired with " +
                                   " null ad and null error.");
                    OnAOALoadedFail?.Invoke("Unexpected error");
                    return;
                }

                // The operation completed successfully.
                Debug.Log("App open ad loaded with response : " + ad.GetResponseInfo());
                _appOpenAd?.Destroy();
                _appOpenAd = ad;
                RegisterEventHandlersAOA(ad);
                OnAOALoadedSuccess?.Invoke();
            });
        }

        async UniTaskVoid ScheduleReloadAOA()
        {
            await UniTask.WaitForSeconds(15f, ignoreTimeScale: true, cancellationToken: SessionToken);
            if (!IsDisposed) LoadAOA();
        }

        public override void ShowAOA()
        {
            if (_appOpenAd != null && _appOpenAd.CanShowAd())
            {
                Debug.Log("Showing app open ad.");
                _appOpenAd.Show();
            }
            else
            {
                Debug.LogError("App open ad is not ready yet.");
            }
        }

        public override bool IsAOAReady()
        {
            return _appOpenAd != null && _appOpenAd.CanShowAd();
        }

        private void RegisterEventHandlersAOA(AppOpenAd ad)
        {
            // Raised when the ad is estimated to have earned money.
            ad.OnAdPaid += (adValue) =>
            {
                OnAdsPaid?.Invoke(adValue.ConvertToBaseAdValue(AdType.AOA, _admobConfig.aoaID));
            };
            // Raised when an impression is recorded for an ad.
            ad.OnAdImpressionRecorded += () => { Debug.Log("App open ad recorded an impression."); };
            // Raised when a click is recorded for an ad.
            ad.OnAdClicked += () =>
            {
                OnAOAClicked?.Invoke();
                Debug.Log("App open ad was clicked.");
            };
            // Raised when an ad opened full screen content.
            ad.OnAdFullScreenContentOpened += () =>
            {
                Debug.Log("App open ad full screen content opened.");
                OnAOADisplayed?.Invoke();
            };
            // Raised when the ad closed full screen content.
            ad.OnAdFullScreenContentClosed += () =>
            {
                Debug.Log("App open ad full screen content closed.");

                // It may be useful to load a new ad when the current one is complete.
                if (!_admobConfig.onlyShowAoaOnce)
                {
                    LoadAOA();
                }
                
                OnAOAHidden?.Invoke();
            };
            // Raised when the ad failed to open full screen content.
            ad.OnAdFullScreenContentFailed += (AdError error) =>
            {
                Debug.LogError("App open ad failed to open full screen content with error : "
                               + error);
                ReloadAfterDelay(LoadAOA).Forget();
                OnAOADisplayedFail?.Invoke(error.GetMessage());
            };
        }
    }
}
