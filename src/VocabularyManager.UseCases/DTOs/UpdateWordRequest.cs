namespace VocabularyManager.UseCases.DTOs;

public class UpdateWordRequest
{
    public int Id { get; init; }
    public string WordContent { get; init; } = string.Empty;
    public int VocabularyId { get; init; }
    public List<UpdateMeaningRequest> Meanings { get; init; } = [];
}
