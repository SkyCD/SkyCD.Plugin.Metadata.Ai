using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Ai.Exceptions;
using SkyCD.SDK.ArtificialIntelligence.Models;
using SkyCD.SDK.Scanning.Metadata.Gathering;

namespace SkyCD.Plugin.Metadata.Ai.Sources;

internal static class OriginalDescriptionInput
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    internal static async Task<(string? Text, AttachedFile? Attachment)> ReadAsync(MetadataGatheringInput input,
        string fileName, int maximumBytes, CancellationToken cancellationToken)
    {
        var mediaType = GetMediaType(fileName);
        if (mediaType?.StartsWith("audio/", StringComparison.Ordinal) == true)
        {
            // MPEG streams can be submitted as a prefix. Preserve complete containers for other formats.
            var rangeLength = mediaType == "audio/mpeg" ? maximumBytes : (long)maximumBytes + 1;
            await using var segment = input.OpenFileStream(0, rangeLength);
            var audio = await ReadBytesAsync(segment, maximumBytes, fileName, cancellationToken).ConfigureAwait(false);
            return (null, new AttachedFile(mediaType, audio, fileName));
        }

        var bytes = await ReadBytesAsync(input.Stream, maximumBytes, fileName, cancellationToken).ConfigureAwait(false);
        if (mediaType is not null)
            return (null, new AttachedFile(mediaType, bytes, fileName));

        try
        {
            return (DecodeText(bytes), null);
        }
        catch (DecoderFallbackException)
        {
            throw new OriginalDescriptionInputException(fileName);
        }
    }

    internal static string? GetMediaType(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".wav" => "audio/wav",
            ".mp3" => "audio/mpeg",
            ".flac" => "audio/flac",
            ".ogg" => "audio/ogg",
            _ => null
        };

    private static async Task<byte[]> ReadBytesAsync(Stream stream, int maximumBytes, string fileName,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (buffer.Length <= maximumBytes)
        {
            var count = await stream.ReadAsync(
                chunk.AsMemory(0, Math.Min(chunk.Length, maximumBytes + 1 - (int)buffer.Length)),
                cancellationToken).ConfigureAwait(false);
            if (count == 0)
                break;
            buffer.Write(chunk, 0, count);
        }

        if (buffer.Length == 0 || buffer.Length > maximumBytes)
            throw new OriginalDescriptionInputException(fileName);

        return buffer.ToArray();
    }

    internal static string? DetectThumbnailMediaType(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith<byte>([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a])) return "image/png";
        if (data.StartsWith<byte>([0xff, 0xd8, 0xff])) return "image/jpeg";
        if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8)) return "image/gif";
        if (data.StartsWith("RIFF"u8) && data.Length >= 12 && data[8..].StartsWith("WEBP"u8)) return "image/webp";
        if (data.StartsWith("BM"u8)) return "image/bmp";
        if (data.StartsWith("II*\0"u8) || data.StartsWith("MM\0*"u8)) return "image/tiff";
        if (data.StartsWith<byte>([0x00, 0x00, 0x01, 0x00])) return "image/x-icon";
        return null;
    }

    private static string? DecodeText(ReadOnlySpan<byte> bytes)
    {
        var text = StrictUtf8.GetString(bytes.StartsWith(Encoding.UTF8.Preamble) ? bytes[Encoding.UTF8.Preamble.Length..] : bytes);
        foreach (var character in text)
        {
            if (char.IsControl(character) && character is not ('\t' or '\r' or '\n'))
                return null;
        }
        return text;
    }
}
