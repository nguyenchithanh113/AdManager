using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using SDKPro.Core.Firebase;
using SDKPro.Core.GDPR;
using SDKPro.Core.Mmp;
using SDKPro.Core.Utilities;
using UnityEngine;
using UnityEngine.Serialization;

namespace SDKPro.Core.Mockups
{
    [DisallowMultipleComponent]
    public class SDKManagerTemplate : Singleton<SDKManagerTemplate>
    {
        [FormerlySerializedAs("m_GdprProxy")]
        [SerializeField]
        [Tooltip("Fallback GDPR flow for ads providers without an integrated flow. Assign GoogleGDPRProxy.")]
        private GDPRProxy m_DefaultGoogleMobileAdsGdprProxy;

        private CompositeDisposable m_Bindings = new();
        private UniTask m_Startup;
        private bool m_StartupRequested;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;
            // Keep the entire dedicated service hierarchy (including proxies) alive.
            DontDestroyOnLoad(transform.root.gameObject);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            
            m_Bindings.Clear();
            m_Bindings.Dispose();
        }

        public UniTask StartAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (!m_StartupRequested)
            {
                m_StartupRequested = true;
                m_Startup = StartInternalAsync(gameObject.GetCancellationTokenOnDestroy()).Preserve();
            }
            // A loading-screen token cancels that caller, not the persistent services.
            return m_Startup.AttachExternalCancellation(token);
        }

        private async UniTask StartInternalAsync(CancellationToken token)
        {
            AdsManagerTemplate adsManager = AdsManagerTemplate.Instance;

            // Providers may emit ad load callbacks from inside Init. Firebase
            // must be ready before those callbacks are forwarded to it.
            await FirebaseManager.Instance.Init(RemoteConfigTemplate.Instance, token);

            // Integrated providers run GDPR inside ads initialization.
            // Other providers await the default Google GDPR flow first.
            MmpManager.Instance.OnPreShowGDPR();
            await adsManager.Init(
                m_DefaultGoogleMobileAdsGdprProxy,
                token);

            await UniTask.WaitForSeconds(0.5f, ignoreTimeScale: true, cancellationToken: token);

            // Ad callbacks raised during ads initialization are deferred by
            // MmpManager and flushed when initialization completes.
            await MmpManager.Instance.Init(gameObject.GetCancellationTokenOnDestroy());

            FirebaseManager.Instance.TokenResult.Subscribe(val =>
            {
                if (val.fetched)
                {
                    MmpManager.Instance.TrackTokenReceived(val.value);
                }
            }).AddTo(m_Bindings);

        }
    }
}
