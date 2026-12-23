namespace VocabularyManager.UseCases.Interfaces;

public interface IImageEnrichmentService
{
    Task<byte[]> GenerateImageAsync(string wordContent, string? lexemeType, string? definition, CancellationToken ct);
}
