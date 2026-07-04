namespace VocabularyManager.UseCases.DTOs;

public class UpdateVocabularyRequest
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? SourceUrl { get; init; }
    public List<UpdateWordRequest> Words { get; init; } = [];
}
