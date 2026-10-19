# SDKPro installation and usage — portable agent guide

Give this file to an agent in the target Unity project. No access to the original developer's machine is needed. Source checked 2026-10-19: Core 1.1.2, AppLovin 1.1.2, AdMob 1.1.1. Inspect the installed package source for API changes. Most ASS/SDKPro manifests currently declare Unity 6000.1; check compatibility before installing into older editors.

## First command to your agent

> Follow SDKPRO_AGENT_GUIDE.md. Install the base ASS/SDKPro packages and their dependencies from the canonical Git URLs. Set up project-owned SDKManager, AdsManager and RemoteConfig with FakeAdsServiceProxy, DummyFirebaseServiceProxy and DummyMmpProxy. Wire a single startup owner and the service references, then verify compilation. Do not install production advertising, Firebase, attribution or IAP providers yet. Preserve existing gameplay and unrelated changes. Do not enter Unity Play Mode.

This is an instruction to the agent, not a shell command. The agent should perform the installation and wiring, not merely describe it.

## Base installation

Prerequisites: Git available to Unity, access to both internal GitHub repositories, and a compatible Unity editor. Merge these entries into `Packages/manifest.json` → `dependencies`; preserve other entries:

```json
"com.ass.core": "https://github.com/nguyenchithanh113/All-purposeSystemStacks.git?path=Assets/AllPurposeSystemStacks/Packages/com.ass.core",
"com.sdkpro.core": "https://github.com/nguyenchithanh113/AdManager.git?path=Assets/SDKPro",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
"com.cysharp.r3": "https://github.com/Cysharp/R3.git?path=src/R3.Unity/Assets/R3.Unity",
"com.glitchenzo.nugetforunity": "https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity"
```

R3 also needs the **core NuGet package `R3`**. Install it through Unity's `NuGet → Manage NuGet Packages` and retain the generated `packages.config` and resolved dependencies. The R3.Unity Git package does not contain the core R3 assembly. For a checkout with an existing valid NuGet configuration and NuGetForUnity CLI installed, restore with `dotnet nugetforunity restore <UNITY_PROJECT_PATH>`. Do not invent transitive dependency versions or copy DLLs from another machine.

Let Unity resolve packages and generate `Packages/packages-lock.json`. Internal manifests do not declare every external dependency, so check assembly references and compilation. Keep the canonical internal URLs updateable: no `file:` references, copied/embedded SDK packages, temporary URLs, commit suffixes or PackageCache edits. Resolved revisions belong in the lockfile. Report access failures instead of substituting local copies.

## Base wiring and usage

1. Copy `Core/Mockups/SDKManagerTemplate.cs`, `AdsManagerTemplate.cs` and `RemoteConfigTemplate.cs` from the installed SDKPro Core into the project's own scripts directory. Rename classes/files to `SDKManager`, `AdsManager`, `RemoteConfig`; update their generic self-types and all template references. Keep edits in these project copies.
2. Create one dedicated root service object/prefab with the project managers, `FirebaseManager`, `MmpManager`, `FakeAdsServiceProxy`, `DummyFirebaseServiceProxy` and `DummyMmpProxy` on that root or its children. `SDKManager` must call `base.Awake()`, return if it is not the singleton owner, then `DontDestroyOnLoad(transform.root.gameObject)`. Keep every referenced service/proxy under that same persistent root; do not parent it under scene gameplay/UI. Never create a fresh service hierarchy on each scene load.
3. Assign the fake proxy to AdsManager, dummy Firebase proxy to FirebaseManager and dummy MMP proxy to MmpManager. Wire AdsManager's event builders using `DummyFirebaseEventBuilder` and `DummyMmpEventBuilder` (inspect their component/asset types). Preserve real project analytics contracts when migrating an existing game.
4. Fake ads supports simulated consent and needs no Google Mobile Ads plugin for the base setup. Configure its fake behavior through the proxy. Its default load settings are generated when no asset is assigned.
5. Call and await `SDKManager.Instance.StartAsync(token)` from the project's bootstrap. The current template shares one startup task and uses the persistent owner's destroy token for services; a loading-screen token cancels only that caller's wait. Keep loading UI and gameplay entry gated on completion; handle cancellation/failure explicitly. Startup failure is propagated, not treated as success; fix configuration and restart the service lifetime rather than starting a parallel initialization.

Required startup order:

```text
FirebaseManager.Init(RemoteConfig.Instance, token)
→ AdsManager.Init(defaultGdprProxy, token)
→ project-required delay (template: 0.5 seconds)
→ await MmpManager.Init(owner lifetime token)
→ subscribe Firebase TokenResult and forward fetched tokens to MMP
```

Firebase must precede ads because provider initialization can immediately trigger analytics callbacks. Await MMP initialization before token forwarding and dispose subscriptions with their owner. Attach Remote Config callbacks before Firebase initialization. Early telemetry queuing in the core is defensive, not a replacement for correct ordering.

After startup, project-facing calls follow the copied template APIs:

```csharp
AdsManager.Instance.ShowBanner();
AdsManager.Instance.HideBanner();
AdsManager.Instance.ShowInterstitial(OnContinue, OnContinue, "level_end");
AdsManager.Instance.ShowReward(GrantReward, OnRewardUnavailable, "revive", "revive");
```

The callback names above are game-owned methods. Grant a reward only in the success callback; failure must not grant it. Preserve cancellation/close behavior, placements and timing. Keep the template's interstitial cap of at least 30 seconds unless the project owner explicitly requests another policy. Fake ads simulates behavior; dummy analytics/MMP do not send real data.

## Lifecycle and repeat-show health checks

- Updating UPM packages does NOT update project-owned copies of `SDKManager`/`AdsManager`. Merge current template fixes into existing copies, preserving game-specific analytics, placement values, capping and callbacks. Do not overwrite customized managers wholesale.
- Keep the full service hierarchy alive across scene changes. Do not just persist SDKManager while leaving AdsManager or its proxies on a disposable scene object.
- Core 1.1.2 uses unscaled, cancellable retry delays and one shared initialization. Direct callers of ads service `Init` must pass the service owner's lifetime token, not a transient loading-screen token. Dispose is terminal: obtain a new owner/service for a genuinely new lifetime.
- Only the reward-received callback grants rewards. Not-ready, overlap, cooldown, display failure and close-without-reward invoke failure; earned reward followed by close must not invoke failure. Interstitial close invokes continuation; display failure invokes failure. Capping/not-ready interstitial skips retain the template's continuation behavior.
- Do not overwrite a pending fullscreen request when the player taps again. Clear request callbacks before invoking game code, and unsubscribe manager/provider callbacks during teardown. Keep both event builders assigned (dummy builders are valid); missing builders should fail configuration early.
- Update Core together with the selected provider: MAX 1.1.2 / AdMob 1.1.1 use the Core 1.1.2 lifetime/reload helpers. Resolve through the unchanged canonical Git URLs and check actual resolved package versions; a version bump alone does not refresh a cached Git dependency. Use UPM's Git update operation and commit the resulting lockfile.
- Compile first without Play Mode. Then obtain permitted device QA for: first and second inter/reward shows (respect the 30-second interstitial cap), reward vs close-without-reward, no fill, display failure, repeated taps, timeScale=0 loading, scene transitions, app pause/resume and owner teardown. Fake ads and standalone state-machine tests do not prove native mediation behavior.

## Optional packages — install only when requested

SDKPro packages below all use this URL pattern (path and case are significant):

`https://github.com/nguyenchithanh113/AdManager.git?path=Assets/<folder>`

| Manifest package ID | Folder | Purpose / additional requirements |
|---|---|---|
| `com.sdkpro.core` | `SDKPro` | Base interfaces/managers, templates, fake ads, dummy Firebase/MMP and event builders; included above |
| `com.sdkpro.applovin` | `SDKPro.Applovin` | MAX ads adapter; install AppLovin MAX Unity SDK and the requested mediation adapters separately |
| `com.sdkpro.admob` | `SDKPro.Admob` | Google Mobile Ads adapter and related consent support; requires Google Mobile Ads Unity SDK |
| `com.sdkpro.firebaseruntime` | `SDKPro.Firebase` | Real Firebase service; requires matching Firebase Unity modules and platform configuration |
| `com.sdkpro.appsflyer` | `SDKPro.Appsflyer` | AppsFlyer MMP adapter; requires AppsFlyer Unity plugin and its configuration |
| `com.sdkpro.iap` | `SDKPro.IAP` | Shared purchase engine, catalog, restore, fake store and singleton facade; currently declares Unity Purchasing 5.2.1 |
| `com.sdkpro.iap.mvvm` | `SDKPro.IAP.MVVM` | Optional R3 purchase view models; explicitly install `com.sdkpro.iap` through its canonical Git URL too |
| `com.sdkpro.nativead` | `SDKPro.NativeAd` | Legacy project-specific native-ad adapter boundary; catalog only, not part of normal new installations; requires a project plugin/slot implementation |

ASS companion packages use:

`https://github.com/nguyenchithanh113/All-purposeSystemStacks.git?path=Assets/AllPurposeSystemStacks/Packages/<package-id>`

| Package ID | Purpose |
|---|---|
| `com.ass.core` | ASS foundation and package installer; included above |
| `com.ass.mvvm` | Optional view/MVVM templates; inspect external assembly dependencies before installation |
| `com.ass.vcontainer` | Optional VContainer extensions; requires VContainer and dependencies referenced by its assemblies |

The ASS installer lists most of these packages, but the catalog also includes the legacy native adapter found in the repository. Provider wrappers do not automatically install their vendor SDKs. Use current official vendor instructions and inspect the wrapper's actual API compatibility; do not assume the host repository's `Assets` plugins are included in a UPM subpackage.

## Follow-up commands to your agent

> Continue with AppLovin MAX. Install `com.sdkpro.applovin` through its canonical Git URL, the compatible MAX Unity plugin and my requested mediation adapters. Use the configuration I provide, replace only the fake ads proxy with the production proxy, preserve the project AdsManager API, and validate compilation and Android dependencies.

> Continue with AppsFlyer. Install `com.sdkpro.appsflyer` and a compatible official AppsFlyer Unity plugin. Configure my supplied developer key/app identifiers, replace the dummy MMP proxy, retain the startup/consent ordering, and validate compilation.

> Continue with real Firebase. Install `com.sdkpro.firebaseruntime` and the Firebase Unity modules required by its source. Validate my platform configuration against the application ID, replace the dummy Firebase proxy, preserve Remote Config defaults and analytics events, and validate compilation.

These are independent upgrades: AppLovin does not require enabling AppsFlyer or real Firebase. Leave unrequested services on their dummy implementations.

For production ads, request missing SDK keys, platform app IDs, ad-unit IDs, formats and consent/privacy configuration; never borrow another game's values. MAX may handle consent within its initialization; other providers need the configured fallback GDPR service. Complete consent before ad loading and MMP initialization. AppLovin has no real collapsible banner: use normal banner fallback and preserve only required project callbacks. Do not fabricate rewarded success or provider events.

## Agent completion report

Report installed package URLs/resolved revisions, project scripts and service wiring, selected fake/real providers, compilation outcome and remaining setup. Validate manifest/assemblies, missing script references, duplicate initialization and callback null safety. Resolve Android dependencies when vendor SDKs are installed. Do not enter Play Mode or claim live ads, attribution, revenue, consent or release readiness from compilation alone. Do not commit/push or publish without a separate request.
