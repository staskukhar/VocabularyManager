namespace VocabularyManager.UseCases.DTOs;

public record EnrichMeaningMessage(int MeaningId, string WordContent, string? LexemeType, string? Level);
