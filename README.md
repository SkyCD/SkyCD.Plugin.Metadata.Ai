# AI Media Descriptions

Install **AI Media Descriptions** from the SkyCD Marketplace. SkyCD 3.0.0 or later is required.

Configure an AI service using the ACP AI Provider or the OpenAI-Compatible AI Provider.
In **Options → AI Media Descriptions**, select the service, choose a language, and allow the
context it may receive. The **Location** shown for each service identifies where it processes
your prompts and attachments.

Use **Generate** from the catalog entry’s Properties dialog. Generation can use permitted cached
text, images, and audio. For imports that explicitly supply the original file, the plugin accepts
up to 4 MiB of UTF-8 text or image and audio formats supported by the selected service.

Build and test with .NET 10 using `dotnet test SkyCD.Plugin.Metadata.Ai.slnx -c Release`.
