using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

/// <summary>
/// The game runs the same last step for a sleep that ran its 6 hours and for one it, or another mod, ended early. The
/// Canopy Bed's Morale is only for the first. Times are in the sleep's own timer, here with 6 hours lasting 360.
/// </summary>
public class FullSleepTests
{
    [Theory]
    [InlineData(0f)]
    [InlineData(-3f)]
    public void ASleepWithNoTimeLeftIsFull(float left) => Assert.True(FullSleep.IsFull(360f, left));

    // The game's last half-hour check can end the sleep a moment before its timer runs out.
    [Fact]
    public void ASleepEndedAMomentBeforeItsTimerRunsOutIsFull() => Assert.True(FullSleep.IsFull(360f, 1f));

    [Theory]
    [InlineData(330f)]
    [InlineData(180f)]
    [InlineData(30f)]
    public void ASleepEndedHalfAnHourOrMoreEarlyIsNotFull(float left) => Assert.False(FullSleep.IsFull(360f, left));

    [Fact]
    public void ASleepWithNoLengthIsNotFull() => Assert.False(FullSleep.IsFull(0f, 0f));
}
