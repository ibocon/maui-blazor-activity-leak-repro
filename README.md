# BlazorWebViewHandler keeps finished Activities alive (Android)

Minimal repro for: the old `BlazorWebViewHandler` stays subscribed to
`BlazorWebView.RootComponents.CollectionChanged` after it is replaced, so it retains its `MauiContext`
and the finished `MainActivity`.

- MAUI / `Microsoft.AspNetCore.Components.WebView.Maui` **9.0.120**, `net10.0-android`
- `App.CreateWindow` caches the `Window` (and so the singleton `MainPage` / `BlazorWebView`).
  Recreating the Activity in the same process re-attaches that Window to a new handler.
- `MainActivity.OnCreate` tracks every instance with a `WeakReference`, forces a full GC 8 s later and logs
  `LEAKREPRO created=N aliveAfterFullGC=M` to logcat.

## Run

```powershell
./repro.ps1 -Serial <adb-serial>            # buggy build
./repro.ps1 -Serial <adb-serial> -Workaround # HandlerChanging workaround (-p:ApplyWorkaround=true)
```

The script builds Release, installs, then repeats 5 times: back on the root page (finishes the Activity), then
relaunch from the launcher, and prints the `LEAKREPRO` line and the `Activities` count from `dumpsys meminfo`.

## Expected / actual

Expected: `aliveAfterFullGC` stays 1 and `Activities` returns to 1.
Actual (without workaround): `aliveAfterFullGC` grows with `created`.

## Result (Galaxy S22 Ultra, Android, MAUI 9.0.120, 6 launches / 5 back-presses, same process)

| Variant | `aliveAfterFullGC` (last 3 logs) | `dumpsys meminfo` Activities |
| --- | --- | --- |
| buggy | 4/4, 5/5, 6/6 (every created Activity retained) | 6 |
| `-Workaround` | 1/4, 1/5, 2/6 (2 = current + the one just finished) | 2 |

The replaced `WebView` is destroyed in both variants (see `MainPage`), so the difference comes only from
unsubscribing the old handler's `OnRootComponentsCollectionChanged`. Without the WebView destroy the old
Activity stays alive through the WebView context even with the workaround (a separate leak).
