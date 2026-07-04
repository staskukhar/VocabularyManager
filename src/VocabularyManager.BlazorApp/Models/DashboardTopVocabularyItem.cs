namespace VocabularyManager.BlazorApp.Models;

public class DashboardTopVocabularyItem
{
    public int VocabularyId { get; set; }
    public string VocabularyName { get; set; } = string.Empty;
    public int WordCount { get; set; }
}
