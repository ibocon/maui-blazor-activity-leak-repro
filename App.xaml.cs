namespace LeakRepro;

public partial class App : Application
{
	private readonly MainPage _mainPage = new();
	private Window? _window;

	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// The Window (and its singleton MainPage + BlazorWebView) is cached for the lifetime of the process.
		// When the Activity is recreated in the same process, MAUI re-attaches this Window to a new
		// MauiContext, which connects a new BlazorWebViewHandler to the same BlazorWebView.
		return _window ??= new Window(_mainPage) { Title = "LeakRepro" };
	}
}
