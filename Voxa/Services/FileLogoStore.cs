using System.Globalization;
using Microsoft.Extensions.Options;
using Voxa.Abstractions.Models;
using Voxa.Abstractions.Services;

namespace Voxa.Services;

/// <summary>Where the API keeps files. Production mounts a volume there (docker-compose-production.yml).</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>The folder for stored files; a relative path is relative to the API's working directory.</summary>
    public string Path { get; set; } = "data";
}

/// <summary>
/// The logo as <c>logo.png</c>, <c>logo.jpg</c>, <c>logo.svg</c> or <c>logo.webp</c> in the storage folder. Its version
/// is the file's last write time, so asking for the version never reads the image.
/// </summary>
public sealed class FileLogoStore(IOptions<StorageOptions> options) : ILogoStore
{
    private static readonly Dictionary<string, string> s_extensions = new(StringComparer.Ordinal)
    {
        ["image/png"] = ".png",
        ["image/jpeg"] = ".jpg",
        ["image/svg+xml"] = ".svg",
        ["image/webp"] = ".webp",
    };

    private readonly string _folder = Path.GetFullPath(options.Value.Path);

    public string? Version() => Find() is { } file ? VersionOf(file) : null;

    public async Task<ClubLogoModel?> GetAsync(CancellationToken cancellationToken)
    {
        if (Find() is not { } file)
        {
            return null;
        }

        var contentType = s_extensions.First(e => e.Value == file.Extension).Key;
        try
        {
            var data = await File.ReadAllBytesAsync(file.FullName, cancellationToken);
            return new ClubLogoModel { ContentType = contentType, Data = data, Version = VersionOf(file) };
        }
        catch (FileNotFoundException)
        {
            // Replaced or removed while it was being read.
            return null;
        }
    }

    public async Task SaveAsync(string contentType, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        var extension = s_extensions.GetValueOrDefault(contentType) ?? throw new ArgumentException($"Unsupported logo type {contentType}.", nameof(contentType));
        var current = Find();
        if (current?.Extension == extension && (await File.ReadAllBytesAsync(current.FullName, cancellationToken)).AsSpan().SequenceEqual(data.Span))
        {
            return;
        }

        _ = Directory.CreateDirectory(_folder);
        // Written aside and moved into place, so a reader never sees half an image.
        var temporary = Path.Combine(_folder, $"logo-{Guid.NewGuid():N}.tmp");
        await File.WriteAllBytesAsync(temporary, data.ToArray(), cancellationToken);
        var target = Path.Combine(_folder, "logo" + extension);
        File.Move(temporary, target, overwrite: true);
        File.SetLastWriteTimeUtc(target, DateTime.UtcNow);
        RemoveExcept(target);
    }

    public void Delete() => RemoveExcept(null);

    private static string VersionOf(FileInfo file) => file.LastWriteTimeUtc.Ticks.ToString("x", CultureInfo.InvariantCulture);

    private FileInfo? Find() =>
        s_extensions.Values.Select(e => new FileInfo(Path.Combine(_folder, "logo" + e))).Where(static f => f.Exists)
                    .OrderByDescending(static f => f.LastWriteTimeUtc).FirstOrDefault();

    private void RemoveExcept(string? keep)
    {
        if (!Directory.Exists(_folder))
        {
            return;
        }

        foreach (var extension in s_extensions.Values)
        {
            var path = Path.Combine(_folder, "logo" + extension);
            if (!string.Equals(path, keep, StringComparison.Ordinal))
            {
                File.Delete(path);
            }
        }
    }
}
