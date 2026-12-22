using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Interfaces;

public interface IWordEnrichmentService
{
    Task<string> GenerateExampleAsync(string wordContent, string? lexemeType, string? level, CancellationToken ct);

    Task<IReadOnlyList<GeneratedMeaning>> GenerateMeaningsAsync(string wordContent, int maxMeanings, CancellationToken ct);
}
