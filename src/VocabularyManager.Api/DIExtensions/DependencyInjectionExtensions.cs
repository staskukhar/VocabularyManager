using FluentValidation;
using Microsoft.Extensions.Configuration;
using VocabularyManager.Api.ActionFilters;
using VocabularyManager.Infrastructure;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;
using VocabularyManager.UseCases.Services;
using VocabularyManager.UseCases.Services.StoreManagers;
using VocabularyManager.UseCases.Validators;

namespace VocabularyManager.Api.DIExtensions
{
    public static class DependencyInjectionExtensions
    {
        public static IServiceCollection InjectDependencies(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddInfrastructure(configuration);
            services.AddValidators();
            services.AddStorageManagers();
            services.AddSecondaryServices();
            return services;
        }

        public static IServiceCollection AddValidators(this IServiceCollection services)
        {
            services.AddScoped<IValidator<CreateVocabularyRequest>, CreateVocabularyRequestValidator>();
            services.AddScoped<IValidator<UpdateVocabularyRequest>, UpdateVocabularyRequestValidator>();
            services.AddScoped<IValidator<AddWordRequest>, AddWordRequestValidator>();
            services.AddScoped<IValidator<UpdateWordRequest>, UpdateWordRequestValidator>();
            services.AddScoped<IValidator<AddMeaningRequest>, AddMeaningRequestValidator>();
            services.AddScoped<IValidator<UpdateMeaningRequest>, UpdateMeaningRequestValidator>();
            services.AddScoped<IValidator<WordDTO>, OxfordParsingWordDTOValidator>();
            return services;
        }

        public static IServiceCollection AddStorageManagers(this IServiceCollection services)
        {
            services.AddScoped<IVocabularyStorageManager, VocabularyStorageManager>();
            services.AddScoped<IWordStorageManager, WordStorageManager>();
            services.AddScoped<IMeaningStorageManager, MeaningStorageManager>();
            return services;
        }

        public static IServiceCollection AddSecondaryServices(this IServiceCollection services)
        {
            services.AddScoped<IAnkiExportService, AnkiExportService>();
            return services;
        }

        public static IServiceCollection AddValidationFilters(this IServiceCollection services)
        {
            services.AddScoped<CreateVocabularyValidationFilter>();
            services.AddScoped<UpdateVocabularyValidationFilter>();
            services.AddScoped<AddWordsValidationFilter>();
            services.AddScoped<UpdateWordValidationFilter>();
            services.AddScoped<AddMeaningValidationFilter>();
            services.AddScoped<UpdateMeaningValidationFilter>();
            return services;
        }
    }
}
