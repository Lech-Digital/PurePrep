namespace PurePrep.Domain;

/// <summary>What the review prompt remembers between launches.</summary>
/// <param name="FinishedCooks">Times the cook finished Focus Mode and marked the recipe cooked.</param>
/// <param name="LastAskedVersion">The version code that last asked, or null if never.</param>
/// <param name="LastAskedAt">When it last asked, or null if never.</param>
public sealed record ReviewPromptState(int FinishedCooks, int? LastAskedVersion, DateTimeOffset? LastAskedAt);

/// <summary>
/// When to ask for a Google Play review: only right after a recipe was cooked to the end and marked cooked (the moment PurePrep
/// did its job), from the second such cook on, at most once per app version and never within 90 days of the
/// last ask. Play also limits how often its dialog really shows, and never says whether it did.
/// There is deliberately no "do you like the app?" pre-question: Play forbids filtering by sentiment.
/// </summary>
public static class ReviewPromptPolicy
{
    public const int MinimumFinishedCooks = 2;
    public static readonly TimeSpan BetweenAsks = TimeSpan.FromDays(90);

    public static bool ShouldAsk(ReviewPromptState state, int versionCode, DateTimeOffset now) =>
        state.FinishedCooks >= MinimumFinishedCooks
        && state.LastAskedVersion != versionCode
        // A clock that went backwards (now before the last ask) waits too, rather than asking again early.
        && (state.LastAskedAt is not { } last || (now >= last && now - last >= BetweenAsks));
}
