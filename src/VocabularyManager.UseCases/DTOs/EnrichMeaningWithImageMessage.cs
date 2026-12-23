namespace VocabularyManager.UseCases.DTOs;

public record EnrichMeaningWithImageMessage(int MeaningId, string WordContent, string? LexemeType, string? Definition);
