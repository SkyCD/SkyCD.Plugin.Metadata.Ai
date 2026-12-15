using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Ai.Exceptions;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;

namespace SkyCD.Plugin.Metadata.Ai.Sources;

internal static class OriginalDescriptionInput
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    internal static async Task<(string? Text, AttachedFile? Attachment)> ReadAsync(Stream stream,
        string fileName, int maximumBytes, CancellationToken cancellationToken)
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

        var bytes = buffer.ToArray();
        var mediaType = Path.GetExtension(fileName).ToLowerInvariant() switch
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
