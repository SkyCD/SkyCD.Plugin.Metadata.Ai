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
        Assert.False(plugin.GetPlan().IsEnabled);
        plugin.ApplySettings(new Dictionary<string, string?>
        {
            ["service"] = service.Id,
            ["language"] = "English",
            ["text"] = "true",
            ["images"] = "true"
        });

        var plan = plugin.GetPlan();
        Assert.True(plan.IsEnabled);
        Assert.Equal(service.ProcessingLocation, plan.ProcessingDestination);
        var context = new DescriptionContext("entry", "source", "snapshot", plan.ContextOptions,
        [
            new("content-text", "text/plain", "permitted content"),
            new("metadata", "text/plain", "private metadata"),
            new("image", "image/png", Data: [1, 2, 3]),
            new("audio", "audio/wav", Data: [4, 5, 6])
        ]);

        var description = await plugin.GenerateAsync(context, CancellationToken.None);

        Assert.Equal("A test description", description.Text);
        Assert.Contains("permitted content", service.Text);
        Assert.DoesNotContain("private metadata", service.Text);
        Assert.Equal("image/png", Assert.Single(service.Files!).MediaType);
    }

    [Fact]
    public async Task OriginalTextIsSentWithoutItsLocalPath()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, "original content");
            var file = new FileInfo(path);
            var service = new RecordingService();
            var plugin = new AiMetadataPlugin(service);
            plugin.ApplySettings(new Dictionary<string, string?> { ["service"] = service.Id });
            var context = new DescriptionContext("entry", "source", "snapshot", plugin.GetPlan().ContextOptions, [])
            {
                OriginalFile = new DescriptionOriginalFile(path, "sample.txt", file.Length, file.LastWriteTimeUtc)
            };

            var description = await plugin.GenerateAsync(context, CancellationToken.None);

            Assert.Equal("A test description", description.Text);
            Assert.Contains("original content", service.Text);
            Assert.DoesNotContain(path, service.Text);
        }
        finally
        {
            File.Delete(path);
        }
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
