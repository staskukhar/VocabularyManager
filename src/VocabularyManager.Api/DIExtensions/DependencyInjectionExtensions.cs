using Microsoft.Extensions.Configuration;
using VocabularyManager.Api.ActionFilters;
using VocabularyManager.Infrastructure;
using VocabularyManager.UseCases.Services.DIExtensions;
using VocabularyManager.UseCases.Validators.DIExtensions;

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
            services.AddCreateVocabularyRequestValidator();
            services.AddUpdateVocabularyRequestValidator();
            services.AddAddWordRequestValidator();
            services.AddUpdateWordRequestValidator();
            services.AddAddMeaningRequestValidator();
            services.AddUpdateMeaningRequestValidator();
            services.AddWordDtoValidator();
            return services;
        }

        public static IServiceCollection AddStorageManagers(this IServiceCollection services)
        {
            services.AddVocabularyStorageManager();
            services.AddWordStorageManager();
            services.AddMeaningStorageManager();
            return services;
        }

        public static IServiceCollection AddSecondaryServices(this IServiceCollection services)
        {
            services.AddAnkiExportService();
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
