using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TeamsLoopBGSwap.Core.Infrastructure;

internal static class HexString
{
    public static string From(byte[] bytes)
    {
        var builder = new StringBuilder(bytes.Length * 2);
        foreach (var value in bytes)
        {
            builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    public static string Sha256Of(string text)
    {
        using var sha = SHA256.Create();
        return From(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }
}
