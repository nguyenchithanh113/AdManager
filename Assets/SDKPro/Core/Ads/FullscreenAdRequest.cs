using System;

namespace SDKPro.Core.Ads
{
    /// <summary>One request until close/failure; clear delegates before calling game code.</summary>
    public sealed class FullscreenAdRequest
    {
        public bool IsActive { get; private set; }
        private Action _success;
        private Action _failure;
        public bool TryBegin(Action success, Action failure)
        {
            if (IsActive) return false;
            IsActive = true;
            _success = success;
            _failure = failure;
            return true;
        }
        public void GrantReward()
        {
            if (!IsActive) return;
            var callback = _success;
            _success = _failure = null;
            callback?.Invoke();
        }
        public void Complete(bool success)
        {
            if (!IsActive) return;
            var callback = success ? _success : _failure;
            Clear();
            callback?.Invoke();
        }
        public void Clear()
        {
            IsActive = false;
            _success = _failure = null;
        }
    }
}
