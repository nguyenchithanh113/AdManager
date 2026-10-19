# SDK lifecycle and repeated-show patch

Release: Core 1.1.2, AppLovin 1.1.2, AdMob 1.1.1. Install Core with the selected updated provider using canonical Git URLs; no local/embedded packages or revision pins.

## Confirmed source defects corrected

- SDKManager template did not persist the services hierarchy. Startup now persists its dedicated root, shares one startup task, and separates a caller's canceled wait from the persistent services' lifetime.
- Reward display failure invoked success. Reward unavailable/cooldown paths had no failure completion. Interstitial close/failure did not complete stored callbacks. Request state now handles success/failure once, rejects overlapping requests, and clears callbacks before invoking game code.
- Retry waits used scaled time and cancellation could strand the scheduling flag. Retries now use unscaled time, session cancellation and finally cleanup; concurrent initialization shares one task. Dispose is terminal.
- Manager subscriptions were never removed. They now unsubscribe on destruction, and consumer/analytics exceptions are logged without skipping request state cleanup.
- MAX retained static callback subscriptions after disposal. Disposal now unsubscribes all registrations and destroys owned banner/MREC views. Callbacks filter disposed instances and unrelated ad-unit IDs. Already-initialized MAX is handled without waiting for a new global initialization callback.
- MAX/AdMob/fake close or failure listeners could throw before the next load was scheduled. Reload scheduling now precedes these notifications and is bound to the service session.
- AdMob registered fullscreen handlers after load-success notification; immediate show from a listener could miss close/failure events. Handlers now attach first. Concurrent loads are gated; late load results after disposal are destroyed. AdMob disposes native ad objects.

## Validation

- Source compilation against this checkout's Unity/vendor assemblies: Core, MAX and AdMob succeeded; existing serialized-field, unused-field and obsolete Google main-thread-property warnings remain. This is not an Android build or Unity runtime test.
- Standalone production request-state tests: 15 checks passed. Run `dotnet run --project Tests/SDKPro.Health/SDKPro.Health.csproj` with .NET 7 SDK. These cover repeat interstitials, reward deduplication, unearned close, failure, overlap, throwing consumers, reentrancy, null callbacks and teardown.
- No Play Mode used. No device/live-ad/consent verification performed.

## Migration and remaining QA

Updating a package cannot rewrite existing project-owned manager copies. Merge the updated templates into those copies, preserve custom behavior, and place all service/proxy objects in the persistent hierarchy. The portable guide is published at repository root and mirrored in D:\Reups.

Test scene transitions and second/third fullscreen shows on devices, including no-fill, display failure, repeated taps, pause/resume, timeScale=0, reward-before-close and close-without-reward. Confirm the 30-second interstitial cap is not mistaken for a failure. Native callback ordering and ad availability are not established by the standalone checks. This patch is a targeted ads/startup health check, not certification of every Firebase/MMP/IAP path.
