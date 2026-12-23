using EasyNetQ;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VocabularyManager.Infrastructure.Messaging;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Infrastructure
{
    public class EnrichmentBackgroundService : BackgroundService
    {
        private readonly IBus _bus;
        private readonly IServiceProvider _serviceProvider;

        public EnrichmentBackgroundService(IBus bus, IServiceProvider serviceProvider)
        {
            _bus = bus;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await using SubscriptionResult subscription = await _bus.PubSub.SubscribeAsync<EnrichMeaningMessage>(
                "word-enrichment",
                async (message, ct) =>
                {
                    using IServiceScope scope = _serviceProvider.CreateScope();
                    EnrichmentConsumer consumer = scope.ServiceProvider.GetRequiredService<EnrichmentConsumer>();
                    await consumer.HandleAsync(message, ct);
                },
                _ => { },
                stoppingToken);

            await using SubscriptionResult wordSubscription = await _bus.PubSub.SubscribeAsync<EnrichWordMessage>(
                "word-enrichment",
                async (message, ct) =>
                {
                    using IServiceScope scope = _serviceProvider.CreateScope();
                    WordEnrichmentConsumer consumer = scope.ServiceProvider.GetRequiredService<WordEnrichmentConsumer>();
                    await consumer.HandleAsync(message, ct);
                },
                _ => { },
                stoppingToken);

            await using SubscriptionResult imageSubscription = await _bus.PubSub.SubscribeAsync<EnrichMeaningWithImageMessage>(
                "word-enrichment",
                async (message, ct) =>
                {
                    using IServiceScope scope = _serviceProvider.CreateScope();
                    ImageEnrichmentConsumer consumer = scope.ServiceProvider.GetRequiredService<ImageEnrichmentConsumer>();
                    await consumer.HandleAsync(message, ct);
                },
                _ => { },
                stoppingToken);

            await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
        }
    }
}
