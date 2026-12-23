using Ardalis.Specification;
using EasyNetQ;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using VocabularyManager.Core.Entities;
using VocabularyManager.Infrastructure.AI;
using VocabularyManager.Infrastructure.Data;
using VocabularyManager.Infrastructure.Data.Repositories;
using VocabularyManager.Infrastructure.Messaging;
using VocabularyManager.Infrastructure.Parsers;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<VocabularyContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("VocabularyDbConnection")));
        services.AddScoped<IRepositoryBase<Vocabulary>, GenericRepository<Vocabulary>>();
        services.AddScoped<IWordRepository, WordRepository>();
        services.AddScoped<IRepositoryBase<Meaning>, GenericRepository<Meaning>>();
        services.AddScoped<IRepositoryBase<Example>, GenericRepository<Example>>();
        services.AddScoped<IDashboardMetricsProvider, DashboardMetricsProvider>();
        services.AddScoped<IWordParser<string>, SimpleOxfordDictionaryParser>();

        string rabbitmqConnection = configuration["RabbitMQ:ConnectionString"]
            ?? throw new InvalidOperationException("RabbitMQ:ConnectionString is required.");
        RabbitHutch.AddEasyNetQ(services, rabbitmqConnection);
        services.AddSingleton<IEnrichmentPublisher, EnrichmentPublisher>();

        string deploymentName = configuration["AzureOpenAI:DeploymentName"]
            ?? throw new InvalidOperationException("AzureOpenAI:DeploymentName is required.");
        string azureEndpoint = configuration["AzureOpenAI:Endpoint"]
            ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is required.");
        string apiKey = configuration["AzureOpenAI:ApiKey"]
            ?? throw new InvalidOperationException("AzureOpenAI:ApiKey is required.");

        Kernel kernel = Kernel.CreateBuilder()
            .AddAzureOpenAIChatCompletion(deploymentName, azureEndpoint, apiKey)
            .Build();
        services.AddSingleton(kernel);
        services.AddScoped<IWordEnrichmentService, AzureWordEnrichmentService>();
        services.AddScoped<EnrichmentConsumer>();
        services.AddSingleton(EnrichmentOptions.FromConfiguration(configuration));
        services.AddScoped<WordEnrichmentConsumer>();

        string imageDeploymentName = configuration["AzureOpenAI:ImageDeploymentName"] ?? "gpt-image-2";
        services.AddSingleton<IImageEnrichmentService>(
            new AzureImageGenerationService(azureEndpoint, apiKey, imageDeploymentName));
        services.AddScoped<ImageEnrichmentConsumer>();

        return services;
    }

    public static async Task MigrateAsync(this IServiceProvider serviceProvider)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        VocabularyContext context = scope.ServiceProvider.GetRequiredService<VocabularyContext>();
        await context.Database.MigrateAsync();
    }
}
