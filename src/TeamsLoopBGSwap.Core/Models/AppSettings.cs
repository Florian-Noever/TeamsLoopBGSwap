namespace TeamsLoopBGSwap.Core.Models;

public enum ThemePreference
{
    System,
    Light,
    Dark
}

public sealed record AppSettings
{
    public ThemePreference Theme { get; init; } = ThemePreference.System;

    public string? FfmpegPath { get; init; }

    public string? BackgroundsFolderOverride { get; init; }

    public ConversionOptions Conversion { get; init; } = new();

    public string? LastSourceFolder { get; init; }

    public string? LastSelectedBackground { get; init; }
}
