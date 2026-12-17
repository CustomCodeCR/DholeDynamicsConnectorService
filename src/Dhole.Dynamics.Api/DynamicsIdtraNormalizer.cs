using System.Text.RegularExpressions;

namespace Dhole.Dynamics.Api;

/// <summary>Canonical incident lookup at the Dataverse boundary. Never modifies Dhole case numbers.</summary>
public static class DynamicsIdtraNormalizer
{
    private static readonly Regex Format = new(
        @"^(?:IDTRA\s*[-:]?\s*)?(?:999\.)?([0-9]+(?:-[0-9]+)*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string Normalize(string? value)
    {
        var match = Format.Match(value?.Trim() ?? "");
        if (!match.Success || match.Groups[1].Value.Length > 90)
            throw new ReadRejected(400, "invalid_idtra_format");
        return "IDTRA999." + match.Groups[1].Value;
    }
}
