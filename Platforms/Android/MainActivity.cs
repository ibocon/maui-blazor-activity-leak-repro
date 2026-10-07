using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Util;

namespace LeakRepro;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	private const string Tag = "LeakRepro";

	private static readonly List<WeakReference<MainActivity>> Created = [];

	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);

		lock (Created)
		{
			Created.Add(new WeakReference<MainActivity>(this));
		}

		// Give the previous (finished) activity time to be released, then force a full GC and count
		// how many MainActivity instances are still reachable from managed roots.
		_ = Task.Run(async () =>
		{
			await Task.Delay(TimeSpan.FromSeconds(5));
			for (int i = 0; i < 3; i++)
			{
				GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
				GC.WaitForPendingFinalizers();
				await Task.Delay(500);
			}

			int total;
			int alive;
			lock (Created)
			{
				total = Created.Count;
				alive = Created.Count(r => r.TryGetTarget(out _));
			}

			Log.Info(Tag, $"LEAKREPRO created={total} aliveAfterFullGC={alive} workaround={MainPage.WorkaroundEnabled}");
		});
	}
}
