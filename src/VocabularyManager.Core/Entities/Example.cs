namespace VocabularyManager.Core.Entities
{
    public class Example
    {
        public int Id { get; init; }

        public string Sentence { get; set; } = string.Empty;

        public bool IsAiGenerated { get; set; }

        public int MeaningId { get; set; }

        public Meaning? Meaning { get; set; }

        public Example() { }
    }
}
