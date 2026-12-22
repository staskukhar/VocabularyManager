namespace VocabularyManager.BlazorApp.Models.Views
{
    public class ExampleView
    {
        public int Id { get; init; }
        public string Sentence { get; set; } = string.Empty;
        public bool IsAiGenerated { get; set; }
        public int MeaningId { get; set; }
    }
}
