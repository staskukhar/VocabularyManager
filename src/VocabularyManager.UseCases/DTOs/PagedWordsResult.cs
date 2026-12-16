namespace VocabularyManager.UseCases.DTOs
{
    public class PagedWordsResult
    {
        public IReadOnlyList<WordDTO> Words { get; init; } = [];
        public int TotalCount { get; init; }
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalPages => (int)Math.Ceiling(TotalCount * 1m / PageSize);
    }
}
