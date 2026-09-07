using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using SDKPro.Core.Utilities;
using UnityEngine;

namespace SDKPro.Core.Firebase
{
    public struct TokenResult
    {
        public bool fetched;
        public string value;
    }

    public class FirebaseManager : Singleton<FirebaseManager>
    {
        public FirebaseServiceProxyBase ServiceProxy;

        private IFirebaseService m_Service;
        private readonly Queue<Action<IFirebaseService>> m_PendingOperations = new();
        private bool m_IsInitializing;

        public bool IsInitialized { get; private set; }

        public Action onStartFetchingConfig;
        public event IFirebaseService.OnFetchFailHandler onFetchFail;
        public event IFirebaseService.OnFetchSuccessHandler onFetchSuccess;
        public ReactiveProperty<TokenResult> TokenResult
        {
            get
            {
                if (!IsInitialized || m_Service == null)
                {
                    throw new InvalidOperationException(
                        "FirebaseManager.TokenResult is unavailable before Firebase initialization completes.");
                }

                return m_Service.TokenResult;
            }
        }

        public Action onInit;
        public Action onLoggingEvent;

        public async UniTask Init(IRemoteConfigVariableProvider remoteConfigVariableProvider, CancellationToken token)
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

            if (ServiceProxy == null)
            {
                throw new InvalidOperationException(
                    "FirebaseManager requires a FirebaseServiceProxyBase.");
            }

            m_IsInitializing = true;
            try
            {
                m_Service = ServiceProxy.Get();
                if (m_Service == null)
                {
                    throw new InvalidOperationException(
                        "FirebaseManager service proxy returned null.");
                }

                m_Service.OnFetchFail -= ForwardFetchFail;
                m_Service.OnFetchSuccess -= ForwardFetchSuccess;
                m_Service.OnFetchFail += ForwardFetchFail;
                m_Service.OnFetchSuccess += ForwardFetchSuccess;
                m_Service.OnInit = ForwardInit;
                m_Service.OnStartFetchingConfig = ForwardStartFetchingConfig;

                await m_Service.Init(remoteConfigVariableProvider, token);
                IsInitialized = true;
                FlushPendingOperations();
            }
            finally
            {
                m_IsInitializing = false;
            }
        }

        public void LogEvent(string eventName, params EventParameter[] parameters)
        {
            ExecuteOrDefer(service => service.LogEvent(eventName, parameters));
        }

        public void LogEvent(string eventName)
        {
            ExecuteOrDefer(service => service.LogEvent(eventName));
        }

        public void LogUniqueEvent(string eventName, params EventParameter[] parameters)
        {
            ExecuteOrDefer(service => service.LogUniqueEvent(eventName, parameters));
        }

        public void LogUniqueEvent(string eventName)
        {
            ExecuteOrDefer(service => service.LogUniqueEvent(eventName));
        }

        private void ExecuteOrDefer(Action<IFirebaseService> operation)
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

        private void ExecuteSafely(Action<IFirebaseService> operation)
        {
            try
            {
                operation(m_Service);
                onLoggingEvent?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void ForwardFetchFail(string error) => onFetchFail?.Invoke(error);
        private void ForwardFetchSuccess() => onFetchSuccess?.Invoke();
        private void ForwardInit() => onInit?.Invoke();
        private void ForwardStartFetchingConfig() => onStartFetchingConfig?.Invoke();
    }
}
