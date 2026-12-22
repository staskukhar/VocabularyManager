using Ardalis.Specification;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.Messaging
{
    public class EnrichmentConsumer
    {
        private readonly IWordEnrichmentService _enrichmentService;
        private readonly IRepositoryBase<Meaning> _meaningRepository;
        private readonly IRepositoryBase<Example> _exampleRepository;

        public EnrichmentConsumer(
            IWordEnrichmentService enrichmentService,
            IRepositoryBase<Meaning> meaningRepository,
            IRepositoryBase<Example> exampleRepository)
        {
            _enrichmentService = enrichmentService;
            _meaningRepository = meaningRepository;
            _exampleRepository = exampleRepository;
        }

        public async Task HandleAsync(EnrichMeaningMessage message, CancellationToken ct)
        {
            Meaning? meaning = await _meaningRepository.GetByIdAsync(message.MeaningId);
            if (meaning is null) return;

            string sentence = await _enrichmentService.GenerateExampleAsync(
                message.WordContent, message.LexemeType, message.Level, ct);

            Example example = new Example
            {
                Sentence = sentence,
                IsAiGenerated = true,
                MeaningId = message.MeaningId
            };

            await _exampleRepository.AddAsync(example);
        }
    }
}
