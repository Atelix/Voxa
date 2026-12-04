using System.Text.RegularExpressions;

namespace Voxa.WebApi;

/// <summary>Removes voting codes, personal data and credentials from log text before it leaves the server.</summary>
public static partial class LogRedactor
{
    public static string? Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        text = BearerToken().Replace(text, "Bearer [redacted]");
        text = Jwt().Replace(text, "[redacted-token]");
        text = SecretParameter().Replace(text, "$1[redacted]");
        text = WrittenVotingCode().Replace(text, "[redacted-code]");
        text = BareVotingCode().Replace(text, "[redacted-code]");
        text = OpaqueToken().Replace(text, "[redacted-token]");
        text = EmailAddress().Replace(text, "[redacted-email]");
        text = IpV4Address().Replace(text, "[redacted-ip]");
        text = IpV6Address().Replace(text, static match => IsIpV6(match.Value) ? "[redacted-ip]" : match.Value);
        text = PhoneNumber().Replace(text, "[redacted-phone]");
        return text;
    }

    // Clock times such as 12:34:56 look like IPv6 too; an address has a hex letter or a "::" somewhere.
    private static bool IsIpV6(string value) =>
        value.Contains("::", StringComparison.Ordinal) || value.Any(static c => char.IsAsciiLetter(c));

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase)]
    private static partial Regex BearerToken();

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*")]
    private static partial Regex Jwt();

    /// <summary>
    /// Query, hash and form values that carry a code, token or secret, such as the voting link's <c>#code=...</c>.
    /// </summary>
    [GeneratedRegex(@"\b((?:[A-Za-z_]*(?:token|secret|password|signature|pepper)|code|key)=)[^&\s""'<>]+", RegexOptions.IgnoreCase)]
    private static partial Regex SecretParameter();

    /// <summary>A voting code as it is printed and typed: XXXX-XXXX-XXXX in the code alphabet, in either case.</summary>
    [GeneratedRegex(@"(?<![A-Za-z0-9-])[A-HJ-NP-Za-hj-np-z2-9]{4}-[A-HJ-NP-Za-hj-np-z2-9]{4}-[A-HJ-NP-Za-hj-np-z2-9]{4}(?![A-Za-z0-9-])")]
    private static partial Regex WrittenVotingCode();

    /// <summary>A normalized voting code: twelve capitals and digits from the code alphabet.</summary>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-HJ-NP-Z2-9]{12}(?![A-Za-z0-9])")]
    private static partial Regex BareVotingCode();

    /// <summary>
    /// Long random strings with digits and both letter cases, as tokens and keys are. Code identifiers in stack traces
    /// have no digits or are shorter.
    /// </summary>
    [GeneratedRegex(@"(?<![A-Za-z0-9+/_-])(?=[A-Za-z0-9+/_-]*[0-9])(?=[A-Za-z0-9+/_-]*[a-z])(?=[A-Za-z0-9+/_-]*[A-Z])[A-Za-z0-9+/_-]{32,}={0,2}")]
    private static partial Regex OpaqueToken();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b")]
    private static partial Regex IpV4Address();

    [GeneratedRegex(@"(?<![\w:.])(?:[0-9A-Fa-f]{0,4}:){2,7}[0-9A-Fa-f]{0,4}(?![\w:])")]
    private static partial Regex IpV6Address();

    /// <summary>
    /// International numbers (<c>+31 6 12345678</c>, <c>0031 6 12345678</c>) and Dutch ten-digit numbers
    /// (<c>06-12345678</c>, <c>020 123 4567</c>). Clock times, dates, versions and line numbers have other separators
    /// or too few digits.
    /// </summary>
    [GeneratedRegex(@"(?<![\w.:/+-])(?:(?:\+|00)[1-9]\d{0,2}(?:[ .-]?(?:\(0\))?[ .-]?\d){6,12}|0[1-9](?:[ -]?\d){8})(?![\w:/]|[ .-]?\d)")]
    private static partial Regex PhoneNumber();
}
