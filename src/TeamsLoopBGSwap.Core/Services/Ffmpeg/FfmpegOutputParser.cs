using System.Globalization;
using System.Text.RegularExpressions;

namespace TeamsLoopBGSwap.Core.Services.Ffmpeg;

public static class FfmpegOutputParser
{
    private static readonly Regex VersionLine = new(@"^ffmpeg version (\S+)", RegexOptions.Multiline | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex NumericVersion = new(@"^n?(\d+)\.(\d+)(?:\.(\d+))?", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static (string Text, Version? Version) ParseVersion(string versionOutput)
    {
        var match = VersionLine.Match(versionOutput);
        if (!match.Success)
        {
            return ("unknown", null);
        }

        var text = match.Groups[1].Value;
        var numeric = NumericVersion.Match(text);
        if (!numeric.Success)
        {
            return (text, null);
        }

        var major = int.Parse(numeric.Groups[1].Value, CultureInfo.InvariantCulture);
        var minor = int.Parse(numeric.Groups[2].Value, CultureInfo.InvariantCulture);
        var build = numeric.Groups[3].Success ? int.Parse(numeric.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
        return (text, new Version(major, minor, build));
    }

    public static IReadOnlyCollection<string> ParseEncoders(string encodersOutput)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var listStarted = false;
        foreach (var line in SplitLines(encodersOutput))
        {
            if (!listStarted)
            {
                listStarted = line.TrimStart().StartsWith("------", StringComparison.Ordinal);
                continue;
            }

            var tokens = Tokenize(line);
            if (tokens.Length >= 2)
            {
                names.Add(tokens[1]);
            }
        }

        return names;
    }

    public static IReadOnlyCollection<string> ParseFilters(string filtersOutput)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in SplitLines(filtersOutput))
        {
            var tokens = Tokenize(line);
            if (tokens.Length >= 3 && tokens[2].Contains("->"))
            {
                names.Add(tokens[1]);
            }
        }

        return names;
    }

    private static string[] SplitLines(string text) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    private static string[] Tokenize(string line) => line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
}
