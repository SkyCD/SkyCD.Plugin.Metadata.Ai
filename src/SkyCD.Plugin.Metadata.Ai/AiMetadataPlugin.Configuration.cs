using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Ai.Views;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Services;
using SkyCD.SDK.Collections;
using SkyCD.Plugin.Metadata.Ai.Models;

namespace SkyCD.Plugin.Metadata.Ai;

public sealed partial class AiMetadataPlugin : IPluginConfigurationCapability
{
    private const string ConfigurationId = "ai-media-descriptions";
    private static readonly EmbeddedTranslationCatalog Catalog = new(typeof(AiMetadataPlugin).Assembly,
        "SkyCD.Plugin.Metadata.Ai.Translations.");
    private readonly ITranslationService? translations;
    private readonly IPluginSettingsCollection<DescriptionSettings, string>? storedSettings;

    public AiMetadataPlugin(IArtifactIntelligentService services, ITranslationService? translations = null, IPluginDatabaseService? database = null, IUserInterfaceService? userInterface = null)
    {
        this.services = services ?? throw new ArgumentNullException(nameof(services));
        this.translations = translations;
        translations?.RegisterCatalog(Catalog);
        if (database is not null)
        {
            storedSettings = database.GetSettingsCollection<DescriptionSettings, string>();
            OnSettingsChanged(this, storedSettings.Get());
            storedSettings.Changed += OnSettingsChanged;
        }
        ConfigurationPages = storedSettings is null ? new Dictionary<string, IPluginConfigurationPage>() :
            new Dictionary<string, IPluginConfigurationPage> { [ConfigurationId] = new OptionsPage(this, storedSettings, userInterface) };
    }

    private string Translate(string key) =>
        translations?.Get(key) ?? key;

    public IReadOnlyDictionary<string, IPluginConfigurationPage> ConfigurationPages { get; }
    private void OnSettingsChanged(object? sender, DescriptionSettings value) => settings = value;
    public void Dispose()
    {
        if (storedSettings is not null) storedSettings.Changed -= OnSettingsChanged;
    }

    private sealed class OptionsPage(AiMetadataPlugin plugin, IPluginSettingsCollection<DescriptionSettings, string> storage,
        IUserInterfaceService? userInterface) : IPluginConfigurationPage
    {
        public string Title => plugin.Translate("window.options.title");
        public Task OpenAsync(CancellationToken cancellationToken = default) =>
            userInterface?.AvailableConfigurationPages.TryGetValue($"plugin:skycd.metadata-ai/{ConfigurationId}", out var page) == true
                ? page.OpenAsync(cancellationToken) : Task.CompletedTask;

        public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var available = plugin.services.AvailableServices.Values
                .Select(service => new ServiceChoice(service.Id, $"{service.Name} ({plugin.Translate("window.options.location")} · {service.ProcessingLocation})"))
                .Prepend(new ServiceChoice(string.Empty, plugin.Translate("window.options.no_service")))
                .ToArray();
            return Task.FromResult<IPluginConfigurationPageInstance>(new Instance(storage, available, plugin.Translate));
        }
    }

    private sealed class Instance : IPluginConfigurationPageInstance
    {
        private readonly IPluginSettingsCollection<DescriptionSettings, string> storage;
        private readonly ServiceChoice[] available;
        private readonly Func<string, string> translate;
        private readonly Dictionary<string, string?> draft;
        private DescriptionSettings saved;
        private DescriptionSettingsView? view;

        internal Instance(IPluginSettingsCollection<DescriptionSettings, string> storage, ServiceChoice[] available, Func<string, string> translate)
        {
            this.storage = storage;
            this.available = available;
            this.translate = translate;
            saved = storage.Get();
            draft = new Dictionary<string, string?>(saved.ToDictionary(), StringComparer.OrdinalIgnoreCase);
        }

        public object Content => view ??= new DescriptionSettingsView(available, draft, translate);
        public bool IsChanged => saved != ReadSettings();
        public Task<bool> ValidateAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(true);
        }
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = ReadSettings();
            if (saved != current)
            {
                storage.Save(current);
                saved = current;
            }
            return Task.CompletedTask;
        }
        private DescriptionSettings ReadSettings()
        {
            view?.Update(draft);
            return DescriptionSettings.From(draft);
        }
    }
}
