namespace VocabularyManager.UseCases.DTOs;

public record AddMeaningRequest(string? LexemeType, string? Definition, string? Level, bool GenerateImage = false);
