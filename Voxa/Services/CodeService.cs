using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Voxa.Abstractions.Services;

namespace Voxa.Services;

public sealed class CodeOptions
{
    public const string Section = "Codes";

    /// <summary>
    /// The secret key of the code hash. Without it a stolen database cannot be used to try every possible code
    /// offline. Required outside Development.
    /// </summary>
    public string? Pepper { get; set; }
}

public sealed class CodeService(IOptions<CodeOptions> options) : ICodeService
{
    /// <summary>32 characters without 0, O, 1 and I, so a code read aloud or typed over cannot be confused.</summary>
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>
    /// Twelve characters of 5 bits: 60 bits, about 10^18 possible codes. With 500 codes out, a guess hits one in about
    /// 2 * 10^15, so even a million guesses an hour for weeks stays far below one in a million; and a stolen database
    /// together with the pepper still costs years of GPU time to reverse.
    /// </summary>
    public const int Length = 12;

    /// <summary>Characters between the dashes of a written code: XXXX-XXXX-XXXX.</summary>
    public const int GroupLength = 4;

    private const string DevelopmentPepper = "development-only-pepper";

    private readonly byte[] _key = Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(options.Value.Pepper) ? DevelopmentPepper : options.Value.Pepper);

    public string Generate()
    {
        Span<char> code = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            code[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return Format(code);
    }

    /// <summary>Groups of four with dashes between them, as a code is shown and printed.</summary>
    public static string Format(ReadOnlySpan<char> normalized)
    {
        var builder = new StringBuilder(normalized.Length + (normalized.Length / GroupLength));
        for (var i = 0; i < normalized.Length; i += GroupLength)
        {
            _ = builder.Append(i == 0 ? "" : "-").Append(normalized.Slice(i, Math.Min(GroupLength, normalized.Length - i)));
        }

        return builder.ToString();
    }

    public string? Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var builder = new StringBuilder(Length);
        foreach (var character in code)
        {
            if (character is '-' or ' ')
            {
                continue;
            }

            var upper = char.ToUpperInvariant(character);
            if (!Alphabet.Contains(upper, StringComparison.Ordinal))
            {
                return null;
            }

            _ = builder.Append(upper);
        }

        return builder.Length == Length ? builder.ToString() : null;
    }

    public string Hash(string normalizedCode)
    {
        ArgumentNullException.ThrowIfNull(normalizedCode);
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(normalizedCode));
        return Convert.ToHexStringLower(hash);
    }
}
