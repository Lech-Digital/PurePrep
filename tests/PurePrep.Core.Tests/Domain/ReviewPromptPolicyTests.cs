using FluentAssertions;
using PurePrep.Domain;

namespace PurePrep.Core.Tests.Domain;

public sealed class ReviewPromptPolicyTests
{
    private const int Version = 26;
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ShouldAsk_WhenSecondCookFinishedAndNeverAsked_ShouldAsk()
    {
        // Arrange
        var state = new ReviewPromptState(FinishedCooks: 2, LastAskedVersion: null, LastAskedAt: null);

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ShouldAsk_BeforeTheSecondFinishedCook_ShouldNotAsk(int finishedCooks)
    {
        // Arrange — the first cook (or a launch with none) is too early to ask.
        var state = new ReviewPromptState(finishedCooks, null, null);

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeFalse();
    }

    [Fact]
    public void ShouldAsk_WhenThisVersionAlreadyAsked_ShouldNotAskAgain()
    {
        // Arrange — even long after, the same version never asks twice.
        var state = new ReviewPromptState(10, Version, Now.AddDays(-200));

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeFalse();
    }

    [Fact]
    public void ShouldAsk_WhenANewerVersionWithinTheCoolDown_ShouldNotAsk()
    {
        // Arrange
        var state = new ReviewPromptState(10, Version - 1, Now.AddDays(-89));

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeFalse();
    }

    [Fact]
    public void ShouldAsk_WhenANewerVersionAfterTheCoolDown_ShouldAsk()
    {
        // Arrange
        var state = new ReviewPromptState(10, Version - 1, Now - ReviewPromptPolicy.BetweenAsks);

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeTrue();
    }

    [Fact]
    public void ShouldAsk_WhenTheClockWentBackBeforeTheLastAsk_ShouldNotAsk()
    {
        // Arrange
        var state = new ReviewPromptState(10, Version - 1, Now.AddDays(30));

        // Act & Assert
        ReviewPromptPolicy.ShouldAsk(state, Version, Now).Should().BeFalse();
    }
}
