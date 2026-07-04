namespace VocabularyManager.UseCases.DTOs;

public class AddWordRequest
{
    public string WordContent { get; init; } = string.Empty;
    public List<AddMeaningRequest> Meanings { get; init; } = [];
}
