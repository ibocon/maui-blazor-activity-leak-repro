# BlazorWebViewHandler keeps finished Activities alive (Android)

Minimal repro for: the old `BlazorWebViewHandler` stays subscribed to
`BlazorWebView.RootComponents.CollectionChanged` after it is replaced, so it retains its `MauiContext`
and the finished `MainActivity`.

- MAUI / `Microsoft.AspNetCore.Components.WebView.Maui` **9.0.120**, `net10.0-android`
- `App.CreateWindow` caches the `Window` (and so the singleton `MainPage` / `BlazorWebView`).
  Recreating the Activity in the same process re-attaches that Window to a new handler.
- `MainActivity.OnCreate` tracks every instance with a `WeakReference`, forces a full GC 5 s later and logs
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
