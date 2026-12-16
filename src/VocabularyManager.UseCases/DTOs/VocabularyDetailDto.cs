namespace VocabularyManager.UseCases.DTOs
{
    public class VocabularyDetailDto
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? SourceUrl { get; init; }
        public int WordCount { get; init; }
    }
}
