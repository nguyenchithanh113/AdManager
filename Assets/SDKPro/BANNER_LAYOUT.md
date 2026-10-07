# Banner layout

Cast an IAdsService to IBannerLayoutService and query BannerLayout on Unity's main thread.
The optional contract preserves existing third-party IAdsService implementations.
The rectangle uses physical screen pixels and a bottom-left origin. Empty means no visible,
loaded banner. Poll while UI is visible to pick up orientation/size/show/hide changes.

AppLovin uses MAX GetBannerLayout and screen density to convert its top-left native rectangle.
AdMob uses measured BannerView pixel dimensions and its configured named safe-area anchor;
it cannot report a separate collapsible overlay's expanded bounds or external native repositioning.
Fake returns the exact rectangle drawn by its overlay (72px standard, 120px collapsible).
MAX's Editor stub returns zero: use Fake for Editor layout validation.

Do not use banner fullscreen expansion/collapse callbacks as banner visibility events:
closing banner click-through content does not hide the banner itself.
Hidden pending fake/AdMob show requests are cancelled to prevent reappearance after load.

Device QA: verify Android/iOS density, safe-area insets, adaptive resize, rotation and
show/hide/destroy with the selected mediation provider. Editor tests are not native ad proof.
