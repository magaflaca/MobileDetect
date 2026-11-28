using System;
using TShockAPI;

namespace MobileDetect;

public enum Platform
{
    Unknown,
    Mobile,
    PC
}

public sealed class PlatformDetectedEventArgs(TSPlayer player, Platform platform) : EventArgs
{
    public TSPlayer Player { get; } = player;
    public Platform Platform { get; } = platform;
}

public static class Platforms
{
    public static event EventHandler<PlatformDetectedEventArgs> Detected;

    public static Platform Get(TSPlayer player) => Plugin.Instance?.Get(player) ?? Platform.Unknown;

    public static bool IsMobile(TSPlayer player) => Get(player) == Platform.Mobile;

    public static void Recheck(TSPlayer player) => Plugin.Instance?.Recheck(player);

    internal static void Raise(TSPlayer player, Platform platform) =>
        Detected?.Invoke(null, new PlatformDetectedEventArgs(player, platform));
}
