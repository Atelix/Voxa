using Microsoft.EntityFrameworkCore;
using Voxa.Abstractions.Services;

namespace Voxa.Services;

/// <summary>Checks on the logo image, and the move of a logo that was still kept in the database.</summary>
public static class LogoImage
{
    /// <summary>
    /// Whether <paramref name="data"/> is an image of <paramref name="contentType"/>: PNG, JPEG and WebP by their first
    /// bytes, SVG by an svg element near the start.
    /// </summary>
    public static bool IsImage(string? contentType, ReadOnlySpan<byte> data) => contentType switch
    {
        "image/png" => data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]),
        "image/jpeg" => data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]),
        "image/webp" => data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8),
        "image/svg+xml" => System.Text.Encoding.UTF8.GetString(data[..Math.Min(data.Length, 1024)]).Contains("<svg", StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    private static readonly string[] s_prefixes = ["data:image/png;base64,", "data:image/jpeg;base64,", "data:image/svg+xml;base64,", "data:image/webp;base64,"];

    /// <summary>The content type and bytes of an image data URL (<paramref name="image"/>), or null when it is not one of the allowed images.</summary>
    internal static (string ContentType, byte[] Data)? Parse(string image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var prefix = s_prefixes.FirstOrDefault(t => image.StartsWith(t, StringComparison.Ordinal));
        if (prefix is null)
        {
            return null;
        }

        var base64 = image.AsSpan(prefix.Length);
        var data = new byte[base64.Length * 3 / 4];
        if (base64.IsEmpty || !Convert.TryFromBase64Chars(base64, data, out var written))
        {
            return null;
        }

        return (prefix["data:".Length..prefix.IndexOf(';', StringComparison.Ordinal)], data[..written]);
    }

    /// <summary>
    /// Moves a logo still kept in the database (<see cref="Persistence.Entity.ClubSettings.LogoDataUrl"/>) to the logo
    /// file and empties the column. A logo file that already exists wins. Runs on start-up after the migrations.
    /// </summary>
    public static async Task MoveDatabaseLogoAsync(VoxaContext context, ILogoStore logos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(logos);
        var club = await context.ClubSettings.FirstOrDefaultAsync(static c => c.LogoDataUrl != null, cancellationToken);
        if (club is null)
        {
            return;
        }

        if (logos.Version() is null && Parse(club.LogoDataUrl!) is { } image)
        {
            await logos.SaveAsync(image.ContentType, image.Data, cancellationToken);
        }

        club.LogoDataUrl = null;
        _ = await context.SaveChangesAsync(cancellationToken);
    }
}
