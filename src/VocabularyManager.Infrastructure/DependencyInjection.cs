using Ardalis.Specification;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VocabularyManager.Core.Entities;
using VocabularyManager.Infrastructure.Data;
using VocabularyManager.Infrastructure.Data.Repositories;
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
        services.AddScoped<IDashboardMetricsProvider, DashboardMetricsProvider>();
        services.AddScoped<IWordParser<string>, SimpleOxfordDictionaryParser>();
        return services;
    }

    public static async Task MigrateAsync(this IServiceProvider serviceProvider)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        VocabularyContext context = scope.ServiceProvider.GetRequiredService<VocabularyContext>();
        await context.Database.MigrateAsync();
    }
}
