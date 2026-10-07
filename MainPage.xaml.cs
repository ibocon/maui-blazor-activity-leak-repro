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
