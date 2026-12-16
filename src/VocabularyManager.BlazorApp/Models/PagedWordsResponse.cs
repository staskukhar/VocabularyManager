using VocabularyManager.BlazorApp.Models.Views;

namespace VocabularyManager.BlazorApp.Models
{
    public class PagedWordsResponse
    {
        public List<WordView> Words { get; init; } = [];
        public int TotalCount { get; init; }
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalPages { get; init; }
    }
}
