namespace VocabularyManager.UseCases.DTOs;

public class UpdateMeaningRequest
{
    public int Id { get; init; }
    public string? LexemeType { get; init; }
    public string? Definition { get; init; }
    public string? Level { get; init; }
    public int WordId { get; init; }
    public byte[]? Image { get; init; }
    public bool GenerateImage { get; init; } = false;
}
