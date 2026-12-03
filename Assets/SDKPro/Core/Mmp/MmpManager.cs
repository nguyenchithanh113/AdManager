using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SDKPro.Core.Ads;
using SDKPro.Core.Utilities;
using UnityEngine;

namespace SDKPro.Core.Mmp
{
    public class MmpManager : Singleton<MmpManager>
    {
        [SerializeField] private MmpServiceProxy m_ServiceProxy;

        private IMmpService m_Service;
        private readonly Queue<Action<IMmpService>> m_PendingOperations = new();
        private bool m_IsInitializing;

        public bool IsInitialized { get; private set; }

        public void OnPreShowGDPR() => GetService().OnPreShowGDPR();

        private IMmpService GetService()
        {
            if (m_ServiceProxy == null)
                throw new InvalidOperationException("MmpManager requires an MmpServiceProxy.");

            return m_ServiceProxy.Get() ??
                throw new InvalidOperationException("MmpManager service proxy returned null.");
        }

        public async UniTask Init(CancellationToken token)
        {
            if (IsInitialized)
            {
                return;
            }

            if (m_IsInitializing)
            {
                await UniTask.WaitUntil(() => !m_IsInitializing, cancellationToken: token);
                if (IsInitialized)
                {
                    return;
                }
            }

            m_IsInitializing = true;
            try
            {
                m_Service = GetService();
                await m_Service.Init();
                IsInitialized = true;
                FlushPendingOperations();
            }
            finally
            {
                m_IsInitializing = false;
            }
        }

        public string GetUserID() => IsInitialized && m_Service != null
            ? m_Service.GetUserID()
            : string.Empty;

        public void TrackAdEvent(AdsValue adsValue) =>
            ExecuteOrDefer(service => service.TrackAdEvent(adsValue));

        public void TrackCustomEvent(string eventKey, Dictionary<string, string> eventValues) =>
            ExecuteOrDefer(service => service.TrackCustomEvent(eventKey, eventValues));

        public void TrackTokenReceived(string token) =>
            ExecuteOrDefer(service => service.TrackUninstallToken(token));

        private void ExecuteOrDefer(Action<IMmpService> operation)
        {
            if (!IsInitialized || m_Service == null)
            {
                m_PendingOperations.Enqueue(operation);
                return;
            }

            ExecuteSafely(operation);
        }

        private void FlushPendingOperations()
        {
            while (m_PendingOperations.Count > 0)
            {
                ExecuteSafely(m_PendingOperations.Dequeue());
            }
        }

        private void ExecuteSafely(Action<IMmpService> operation)
        {
            try
            {
                operation(m_Service);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
