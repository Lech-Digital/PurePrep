using PurePrep.Domain;
#if ANDROID
using Android.Gms.Extensions;
using Google.Android.Play.Core.Review;
#endif

namespace PurePrep.Services;

/// <summary>
/// Google Play's in-app review, at the moments <see cref="ReviewPromptPolicy"/> allows: after a recipe was cooked
/// to the end in Focus Mode, marked cooked, and the cook is back on the recipe. Play draws its own dialog (or quietly doesn't);
/// the app adds no question of its own before it and offers nothing for a review. Every failure is silent.
/// </summary>
public static class ReviewPrompter
{
    private const string FinishedCooksKey = "review_finished_cooks";
    private const string LastAskedVersionKey = "review_last_asked_version";
    private const string LastAskedAtKey = "review_last_asked_at";

    private static bool _asking;

    /// <summary>Counts a cook finished in Focus Mode and marked cooked, then asks for a review if the policy allows it.</summary>
    public static async Task CookFinishedAsync()
    {
        if (_asking)
            return;
        _asking = true;
        try
        {
            var prefs = Preferences.Default;
            var finished = prefs.Get(FinishedCooksKey, 0) + 1;
            prefs.Set(FinishedCooksKey, finished);

            if (!int.TryParse(AppInfo.Current.BuildString, out var versionCode))
                return;
            var now = DateTimeOffset.UtcNow;
            var state = new ReviewPromptState(
                finished,
                prefs.ContainsKey(LastAskedVersionKey) ? prefs.Get(LastAskedVersionKey, 0) : null,
                prefs.ContainsKey(LastAskedAtKey) ? DateTimeOffset.FromUnixTimeSeconds(prefs.Get(LastAskedAtKey, 0L)) : null);
            if (!ReviewPromptPolicy.ShouldAsk(state, versionCode, now))
                return;

#if ANDROID
            var activity = Platform.CurrentActivity;
            if (activity is null)
                return;

            // Counted before Play is asked: Play may decide not to show its dialog, and it never says.
            prefs.Set(LastAskedVersionKey, versionCode);
            prefs.Set(LastAskedAtKey, now.ToUnixTimeSeconds());

            // A moment after Focus Mode has closed, not on top of its exit.
            await Task.Delay(TimeSpan.FromSeconds(1.5));
            var manager = ReviewManagerFactory.Create(activity);
            var info = (ReviewInfo)await manager.RequestReviewFlow().AsAsync<Java.Lang.Object>();
            await manager.LaunchReviewFlow(activity, info).AsAsync<Java.Lang.Object>();
#endif
        }
        catch (Exception ex)
        {
            // No Play Store, no Play services, or a copy not installed from Play: never bother the cook with it.
            System.Diagnostics.Debug.WriteLine($"Review prompt failed: {ex}");
        }
        finally
        {
            _asking = false;
        }
    }
}
