using EasyNetQ;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.Messaging
{
    public class EnrichmentPublisher : IEnrichmentPublisher
    {
        private readonly IBus _bus;

        public EnrichmentPublisher(IBus bus)
        {
            _bus = bus;
        }

        public async Task PublishAsync(EnrichMeaningMessage message, CancellationToken ct)
        {
            await _bus.PubSub.PublishAsync(message, ct);
        }

        public async Task PublishAsync(EnrichWordMessage message, CancellationToken ct)
        {
            await _bus.PubSub.PublishAsync(message, ct);
        }

        public async Task PublishAsync(EnrichMeaningWithImageMessage message, CancellationToken ct)
        {
            await _bus.PubSub.PublishAsync(message, ct);
        }
    }
}
