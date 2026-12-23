using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Interfaces;

public interface IEnrichmentPublisher
{
    Task PublishAsync(EnrichMeaningMessage message, CancellationToken ct);

    Task PublishAsync(EnrichWordMessage message, CancellationToken ct);

    Task PublishAsync(EnrichMeaningWithImageMessage message, CancellationToken ct);
}
