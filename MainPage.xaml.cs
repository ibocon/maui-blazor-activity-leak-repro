#if ANDROID && APPLY_WORKAROUND
using System.Collections.Specialized;
using System.Reflection;
using Microsoft.AspNetCore.Components.WebView.Maui;
#endif

namespace LeakRepro;

public partial class MainPage : ContentPage
{
#if ANDROID && APPLY_WORKAROUND
	public const bool WorkaroundEnabled = true;

	private static readonly MethodInfo? RootComponentsChanged =
		typeof(BlazorWebViewHandler).GetMethod("OnRootComponentsCollectionChanged", BindingFlags.Instance | BindingFlags.NonPublic);
#else
	public const bool WorkaroundEnabled = false;
#endif

	public MainPage()
	{
		InitializeComponent();

#if ANDROID
		// Always on (both variants): destroys the replaced Android WebView, which is a separate known leak
		// (BlazorWebViewHandler does not destroy it). Without this, the WebView's Context keeps the old Activity
		// alive and masks the RootComponents.CollectionChanged retention this repro is about.
		Android.Webkit.WebView? replacedWebView = null;
		blazorWebView.HandlerChanging += (_, e) =>
			replacedWebView = e.NewHandler is not null ? e.OldHandler?.PlatformView as Android.Webkit.WebView : null;
		blazorWebView.HandlerChanged += (_, _) =>
		{
			Android.Webkit.WebView? webView = replacedWebView;
			replacedWebView = null;
			if (webView is not null)
			{
				new Android.OS.Handler(Android.OS.Looper.MainLooper!).PostDelayed(webView.Destroy, 3000);
			}
		};
#endif

#if ANDROID && APPLY_WORKAROUND
		blazorWebView.HandlerChanging += (_, e) =>
		{
			if (e.OldHandler is not null
				&& RootComponentsChanged is not null
				&& Delegate.CreateDelegate(typeof(NotifyCollectionChangedEventHandler), e.OldHandler, RootComponentsChanged, throwOnBindFailure: false)
					is NotifyCollectionChangedEventHandler handler)
			{
				blazorWebView.RootComponents.CollectionChanged -= handler;
			}
		};
#endif
	}
}
