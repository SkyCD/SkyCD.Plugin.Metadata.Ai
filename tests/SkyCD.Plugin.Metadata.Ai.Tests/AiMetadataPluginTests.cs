using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Attributes;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.Media;
using Xunit;
using SkyCD.SDK.Services;
using SkyCD.SDK.Properties;

namespace SkyCD.Plugin.Metadata.Ai.Tests;

public sealed class AiMetadataPluginTests
{
    [Fact]
    public void PackageDeclaresTheHostVersionThatProvidesArtificialIntelligence()
    {
        Assert.Equal("3.0.0", Assert.Single(typeof(AiMetadataPlugin).Assembly
            .GetCustomAttributes(typeof(MinHostVersionAttribute), inherit: false)
            .Cast<MinHostVersionAttribute>()).Version);
    }

    [Fact]
    public async Task ConfiguredServiceReceivesOnlyPermittedMedia()
    {
        var service = new RecordingService();
        var plugin = new AiMetadataPlugin(service);
        using var input = new MetadataGatheringInput();
        Assert.False(plugin.IsSupported(input));
        plugin.ApplySettings(new Dictionary<string, string?>
        {
            ["service"] = service.Id,
            ["language"] = "English",
            ["text"] = "true",
            ["images"] = "true"
        });

        Assert.True(plugin.IsSupported(input));
        Assert.True(plugin.IsOptIn);
        var properties = new Dictionary<string, object>
        {
            ["Excerpt"] = "permitted content",
            ["Album"] = "private metadata",
            ["FileName"] = "sample.png",
            [KnownPropertyKeys.Thumbnail] = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 },
            [KnownPropertyKeys.CoverImage] = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 1 }
        };

        var outcome = await plugin.GatherAsync(MetadataTarget.Text("sample"), properties, input, CancellationToken.None);

        Assert.False(outcome.Skipped);
        Assert.Equal("A test description", properties[KnownPropertyKeys.Description]);
        Assert.Contains("permitted content", service.Text);
        Assert.DoesNotContain("private metadata", service.Text);
        Assert.Equal(2, service.Files!.Length);
        Assert.All(service.Files, file => Assert.Equal("image/png", file.MediaType));
    }

    [Fact]
    public async Task OriginalTextIsSentWithoutItsLocalPath()
    {
        const string path = "/home/user/private/sample.txt";
        using var stream = new MemoryStream("original content"u8.ToArray());
        using var input = new MetadataGatheringInput(path, stream)
        {
            Path = path
        };
        var service = new RecordingService();
        var plugin = new AiMetadataPlugin(service);
        plugin.ApplySettings(new Dictionary<string, string?> { ["service"] = service.Id });
        var properties = new Dictionary<string, object> { [KnownPropertyKeys.FullName] = path, ["FileName"] = "sample.txt" };

        var outcome = await plugin.GatherAsync(MetadataTarget.Text("sample"), properties, input, CancellationToken.None);

        Assert.False(outcome.Skipped);
        Assert.Equal("A test description", properties[KnownPropertyKeys.Description]);
        Assert.Contains("original content", service.Text);
        Assert.DoesNotContain(path, service.Text);
    }

    [Fact]
    public async Task OriginalAudioUsesABoundedStreamRange()
    {
        const int maxBytes = 4 * 1024 * 1024;
        using var stream = new MemoryStream(new byte[maxBytes + 1]);
        using var input = new MetadataGatheringInput("sample.mp3", stream);
        var service = new RecordingService();
        var plugin = new AiMetadataPlugin(service);
        plugin.ApplySettings(new Dictionary<string, string?> { ["service"] = service.Id, ["audio"] = "true" });
        var properties = new Dictionary<string, object> { ["FileName"] = "sample.mp3" };

        var outcome = await plugin.GatherAsync(MetadataTarget.Text("sample"), properties, input, CancellationToken.None);

        Assert.False(outcome.Skipped);
        var attachment = Assert.Single(service.Files!);
        Assert.Equal("audio/mpeg", attachment.MediaType);
        Assert.Equal(maxBytes, attachment.Data.Length);
        Assert.Equal(0, stream.Position);
    }

    private sealed class RecordingService : IArtifactIntelligentService, IArtificialIntelligenceService
    {
        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices =>
            new Dictionary<string, IArtificialIntelligenceService> { [Id] = this };
        public string Id => "test/model";
        public string Name => "Test service";
        public string Model => "test";
        public AIReasoningLevel Reasoning => AIReasoningLevel.None;
        public bool? IsThinking => null;
        public long ContextWindow => 0;
        public byte[] Icon => [];
        public string ProcessingLocation => "local-inference";
        public IReadOnlyList<string> AttachmentMediaTypes => ["image/png", "audio/mpeg"];
        public string Text { get; private set; } = string.Empty;
        public AttachedFile[]? Files { get; private set; }

        public Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            Assert.Equal(Id, aiServiceId);
            return AskAsync(text, instructions, files, cancellationToken);
        }

        public Task<AIResponse> AskAsync(string text, string? instructions = null, AttachedFile[]? files = null,
            CancellationToken cancellationToken = default)
        {
            Text = text;
            Files = files;
            return Task.FromResult(new AIResponse("A test description"));
        }
    }
}
