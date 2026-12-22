using Microsoft.Extensions.Configuration;

namespace VocabularyManager.Infrastructure.AI
{
    public record EnrichmentOptions(int MaxMeaningsPerWord)
    {
        public const string MaxMeaningsPerWordKey = "Enrichment:MaxMeaningsPerWord";
        public const int DefaultMaxMeaningsPerWord = 3;

        public static EnrichmentOptions FromConfiguration(IConfiguration configuration)
        {
            string? value = configuration[MaxMeaningsPerWordKey];
            if (string.IsNullOrWhiteSpace(value))
            {
                return new EnrichmentOptions(DefaultMaxMeaningsPerWord);
            }

            if (!int.TryParse(value, out int maxMeanings) || maxMeanings < 1)
            {
                throw new InvalidOperationException($"{MaxMeaningsPerWordKey} must be a positive integer.");
            }

            return new EnrichmentOptions(maxMeanings);
        }
    }
}
