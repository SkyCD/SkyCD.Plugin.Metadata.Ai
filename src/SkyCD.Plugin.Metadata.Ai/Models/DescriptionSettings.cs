using System.Collections.Generic;
using System.Text.Json.Serialization;
using SkyCD.SDK.Database.Collections;

namespace SkyCD.Plugin.Metadata.Ai.Models;

internal sealed record DescriptionSettings([property: JsonPropertyName("service")] string? ServiceId, string Language, string Prompt,
    [property: JsonPropertyName("allow-metadata-only")] bool AllowMetadataOnly, bool Filename, bool Metadata, bool Text, bool Images, bool Audio) : IModel<string>
{
    public DescriptionSettings() : this(null, "English", "Write a concise, factual description of the catalog entry.", false, true, false, false, false, false) { }
    public string Id => "settings";

    internal IReadOnlyDictionary<string, string?> ToDictionary() => new Dictionary<string, string?>
    {
        ["service"] = ServiceId,
        ["language"] = Language,
        ["prompt"] = Prompt,
        ["allow-metadata-only"] = AllowMetadataOnly.ToString(),
        ["filename"] = Filename.ToString(),
        ["metadata"] = Metadata.ToString(),
        ["text"] = Text.ToString(),
        ["images"] = Images.ToString(),
        ["audio"] = Audio.ToString()
    };

    internal static DescriptionSettings From(IReadOnlyDictionary<string, string?> settings) => new(
        string.IsNullOrWhiteSpace(settings.GetValueOrDefault("service")) ? null : settings.GetValueOrDefault("service"),
        ReadText(settings, "language", "English"),
        ReadText(settings, "prompt", "Write a concise, factual description of the catalog entry."),
        ReadFlag(settings, "allow-metadata-only"),
        Filename: ReadFlag(settings, "filename", true),
        Metadata: ReadFlag(settings, "metadata"),
        Text: ReadFlag(settings, "text"),
        Images: ReadFlag(settings, "images"),
        Audio: ReadFlag(settings, "audio"));

    internal const int MaxArtifactBytes = 4 * 1024 * 1024;
    internal const int MaxTextCharacters = 12_000;

    private static bool ReadFlag(IReadOnlyDictionary<string, string?> settings, string key, bool fallback = false) =>
        bool.TryParse(settings.GetValueOrDefault(key), out var value) ? value : fallback;

    private static string ReadText(IReadOnlyDictionary<string, string?> settings, string key, string fallback) =>
        settings.GetValueOrDefault(key) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : fallback;
}
