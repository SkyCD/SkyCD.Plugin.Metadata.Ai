using SkyCD.SDK.ArtificialIntelligence.Exceptions;

namespace SkyCD.Plugin.Metadata.Ai.Exceptions;

internal sealed class AiEmptyResultException()
    : AiGenerationException("The AI service returned no usable text.");
