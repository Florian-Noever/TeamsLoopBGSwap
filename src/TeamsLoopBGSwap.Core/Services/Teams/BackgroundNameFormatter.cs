using System.Globalization;
using System.Text.RegularExpressions;

namespace TeamsLoopBGSwap.Core.Services.Teams;

public static class BackgroundNameFormatter
{
    private static readonly Regex VersionSuffix = new(@"[_\-\s]*v=?\d+(?:\.\d+)*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex AnimatedWord = new(@"(?:(?<=[a-z0-9_\-\s])|^)(?:Animated|animated)(?=$|[A-Z0-9_\-\s])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex WordBoundary = new(@"(?<=[a-z])(?=[A-Z])|(?<=[A-Za-z])(?=\d)|(?<=\d)(?=[A-Za-z])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex Separators = new(@"[_\-\s]+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static string ToDisplayName(string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var name = VersionSuffix.Replace(baseName, string.Empty);
        name = AnimatedWord.Replace(name, " ");
        name = WordBoundary.Replace(name, " ");
        name = Separators.Replace(name, " ").Trim();
        if (name.Length == 0)
        {
            return baseName;
        }

        var lower = name.ToLower(CultureInfo.CurrentCulture);
        return char.ToUpper(lower[0], CultureInfo.CurrentCulture) + lower.Substring(1);
    }
}
