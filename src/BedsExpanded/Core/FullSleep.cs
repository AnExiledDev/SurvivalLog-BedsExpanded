namespace BedsExpanded.Core;

/// <summary>
/// Whether a sleep ran its whole length. The game ends a sleep the same way when its time is up and when Stamina fills
/// early, and other mods can end one early too, so the time left on the sleep's timer is what tells them apart.
/// </summary>
public static class FullSleep
{
    /// <summary>The share of a sleep that may be left when it still counts as full: 15 minutes of 6 hours.</summary>
    private const float Slack = 1f / 24f;

    public static bool IsFull(float length, float left) => length > 0f && left <= length * Slack;
}
