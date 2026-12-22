using Ardalis.Specification;
using VocabularyManager.Core.Entities;
using VocabularyManager.Core.Specifications;
using VocabularyManager.Infrastructure.AI;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.Messaging
{
    public class WordEnrichmentConsumer
    {
        private const int LexemeTypeMaxLength = 100;
        private const int DefinitionMaxLength = 2000;
        private const int SentenceMaxLength = 2000;
        private static readonly string[] CefrLevels = ["A1", "A2", "B1", "B2", "C1", "C2"];

        private readonly IWordEnrichmentService _enrichmentService;
        private readonly IWordRepository _wordRepository;
        private readonly IRepositoryBase<Meaning> _meaningRepository;
        private readonly EnrichmentOptions _options;

        public WordEnrichmentConsumer(
            IWordEnrichmentService enrichmentService,
            IWordRepository wordRepository,
            IRepositoryBase<Meaning> meaningRepository,
            EnrichmentOptions options)
        {
            _enrichmentService = enrichmentService;
            _wordRepository = wordRepository;
            _meaningRepository = meaningRepository;
            _options = options;
        }

        public async Task HandleAsync(EnrichWordMessage message, CancellationToken ct)
        {
            Word? word = await _wordRepository.FirstOrDefaultAsync(
                new WordByIdWithMeaningsSpecification(message.WordId), ct);
            if (word is null || word.Meanings.Count > 0) return;

            IReadOnlyList<GeneratedMeaning> generated = await _enrichmentService.GenerateMeaningsAsync(
                message.WordContent, _options.MaxMeaningsPerWord, ct);

            List<Meaning> meanings = generated
                .Where(g => !string.IsNullOrWhiteSpace(g.Definition) && !string.IsNullOrWhiteSpace(g.Example))
                .Take(_options.MaxMeaningsPerWord)
                .Select(g => ToMeaning(g, message.WordId))
                .ToList();

            if (meanings.Count == 0)
            {
                throw new InvalidOperationException($"No usable meaning was generated for word '{message.WordContent}'.");
            }

            await _meaningRepository.AddRangeAsync(meanings, ct);
        }

        private static Meaning ToMeaning(GeneratedMeaning generated, int wordId)
        {
            Meaning meaning = new Meaning(
                Truncate(generated.LexemeType, LexemeTypeMaxLength),
                Truncate(generated.Definition, DefinitionMaxLength),
                NormalizeLevel(generated.Level))
            {
                WordId = wordId
            };
            meaning.Examples.Add(new Example
            {
                Sentence = Truncate(generated.Example, SentenceMaxLength)!,
                IsAiGenerated = true
            });
            return meaning;
        }

        private static string? NormalizeLevel(string? level)
        {
            string? normalized = level?.Trim().ToUpperInvariant();
            return CefrLevels.Contains(normalized) ? normalized : null;
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            string trimmed = value.Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }
    }
}
