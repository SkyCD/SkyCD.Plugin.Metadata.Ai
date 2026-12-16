[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Ai?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Ai?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Ai/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Ai/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Ai/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Ai/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Ai/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# AI Media Descriptions

This plugin writes a short description for each item in your SkyCD catalog using an AI
service you choose. It can read only what you allow (the file name, metadata, extracted
text, or cached images and audio), and never shares anything you did not permit. The
generated text is saved to the item's Description field, so you get a readable summary of
every file without opening it.

![The AI Media Descriptions page in SkyCD Options, with AI service, language, instructions and allowed-information settings](.github/images/SkyCD.Plugin.Metadata.Ai-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "AI Media Descriptions" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Ai.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Ai/releases).
2. Rename it to `.zip`, extract it, and copy the plugin files into a new folder under your
   SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Quick start

1. Configure an AI service in SkyCD first, either the ACP AI Provider or the OpenAI-Compatible AI
   Provider. The plugin sends everything through the service you set up there.
2. Open **Options → Plugins → AI Media Descriptions** and select your service from the
   **AI service** list. Each service shows its processing location so you know where your
   prompts go.
3. Tick the information the service may receive: at minimum **File name**, which is enabled
   by default. Leave **Allow descriptions based on file name or metadata alone** off if you
   want the AI to see actual content only.
4. Choose an **Output language** and, if you like, adjust the **Description instructions**.
5. Open a catalog entry's Properties dialog and use **Generate** next to the Description
   field. The AI writes a concise, factual summary of up to 2000 characters, which appears in
   the entry's Description field.

If no AI service is selected (or the selected service is unavailable), the plugin stays
inactive: catalog entries are simply skipped and nothing is sent anywhere. The plugin itself
never contacts a service directly. Credentials and connectivity are handled by the AI
provider you configured in SkyCD.

## Configuration

All settings live under **Options → Plugins → AI Media Descriptions**:

| Setting | What it does |
| --- | --- |
| AI service | Picks the SkyCD AI service that generates the descriptions. "No service selected" disables generation. |
| Output language | The language of the generated description (default: English). |
| Description instructions | The prompt guiding the AI (default: "Write a concise, factual description of the catalog entry."). |
| File name | Lets the service see the item's file name (on by default). |
| Metadata | Lets the service see the item's metadata fields. |
| Extracted text | Lets the service see text extracted from the file. |
| Cached images | Sends cached thumbnails/cover images when the service supports image attachments. |
| Cached audio | Sends cached audio when the service supports audio attachments. |
| Allow descriptions based on file name or metadata alone | When off, generation requires real content (text or attachments); when on, the AI may describe an item from its name/metadata alone. |

Files sent to the service are capped at 4 MiB per item and 12,000 characters of text.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Ai/issues).
- To contribute, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at `main`
  under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout);
  restore requires access to the SkyCD GitHub Packages feed.
- Build and test: `dotnet build SkyCD.Plugin.Metadata.Ai.slnx -c Release` and
  `dotnet test SkyCD.Plugin.Metadata.Ai.slnx -c Release --no-build`.

This plugin is licensed under the BSD 2-Clause License (see [LICENSE](LICENSE)).