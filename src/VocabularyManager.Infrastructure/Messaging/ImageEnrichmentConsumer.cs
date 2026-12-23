using Ardalis.Specification;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.Messaging
{
    public class ImageEnrichmentConsumer
    {
        private readonly IImageEnrichmentService _imageEnrichmentService;
        private readonly IRepositoryBase<Meaning> _meaningRepository;

        public ImageEnrichmentConsumer(
            IImageEnrichmentService imageEnrichmentService,
            IRepositoryBase<Meaning> meaningRepository)
        {
            _imageEnrichmentService = imageEnrichmentService;
            _meaningRepository = meaningRepository;
        }

        public async Task HandleAsync(EnrichMeaningWithImageMessage message, CancellationToken ct)
        {
            Meaning? meaning = await _meaningRepository.GetByIdAsync(message.MeaningId);
            if (meaning is null) return;

            meaning.Image = await _imageEnrichmentService.GenerateImageAsync(
                message.WordContent, message.LexemeType, message.Definition, ct);

            await _meaningRepository.UpdateAsync(meaning);
            await _meaningRepository.SaveChangesAsync();
        }
    }
}
