namespace VocabularyManager.BlazorApp.Models;

public class DashboardTopWordItem
{
    public int WordId { get; set; }
    public string WordContent { get; set; } = string.Empty;
    public string VocabularyName { get; set; } = string.Empty;
    public int DefinitionCount { get; set; }
}
