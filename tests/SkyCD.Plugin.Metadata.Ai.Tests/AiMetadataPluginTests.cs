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
        Assert.Equal("3.0.3", Assert.Single(typeof(AiMetadataPlugin).Assembly
            .GetCustomAttributes(typeof(MinHostVersionAttribute), inherit: false)
            .Cast<MinHostVersionAttribute>()).Version);
    }

    [Fact]
    public async Task ConfiguredServiceReceivesOnlyPermittedMedia()
    {
        var service = new RecordingService();
        var plugin = new AiMetadataPlugin(service);
        using var input = new MetadataGatheringInput
        {
            RequestedPropertyKeys = [KnownPropertyKeys.Description],
            Artifacts = new Dictionary<string, IReadOnlyList<ReadOnlyMemory<byte>>>
            {
                ["image/png"] = [new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, new byte[] { 1, 2, 3 }],
                ["audio/wav"] = ["RIFF0000WAVE"u8.ToArray()]
            }
        };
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
            ["Album"] = "private metadata"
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
            Path = path,
            RequestedPropertyKeys = [KnownPropertyKeys.Description]
        };
        var service = new RecordingService();
        var plugin = new AiMetadataPlugin(service);
        plugin.ApplySettings(new Dictionary<string, string?> { ["service"] = service.Id });
        var properties = new Dictionary<string, object> { [KnownPropertyKeys.FullName] = path };

        var outcome = await plugin.GatherAsync(MetadataTarget.Text("sample"), properties, input, CancellationToken.None);

        Assert.False(outcome.Skipped);
        Assert.Equal("A test description", properties[KnownPropertyKeys.Description]);
        Assert.Contains("original content", service.Text);
        Assert.DoesNotContain(path, service.Text);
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
        public IReadOnlyList<string> AttachmentMediaTypes => ["image/png"];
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
