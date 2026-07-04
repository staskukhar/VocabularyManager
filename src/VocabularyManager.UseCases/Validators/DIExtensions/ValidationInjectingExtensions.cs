using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Validators.DIExtensions
{
    public static class ValidationInjectingExtensions
    {
        public static IServiceCollection AddCreateVocabularyRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<CreateVocabularyRequest>, CreateVocabularyRequestValidator>();

        public static IServiceCollection AddUpdateVocabularyRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<UpdateVocabularyRequest>, UpdateVocabularyRequestValidator>();

        public static IServiceCollection AddAddWordRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<AddWordRequest>, AddWordRequestValidator>();

        public static IServiceCollection AddUpdateWordRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<UpdateWordRequest>, UpdateWordRequestValidator>();

        public static IServiceCollection AddAddMeaningRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<AddMeaningRequest>, AddMeaningRequestValidator>();

        public static IServiceCollection AddUpdateMeaningRequestValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<UpdateMeaningRequest>, UpdateMeaningRequestValidator>();

        public static IServiceCollection AddWordDtoValidator(this IServiceCollection services) =>
            services.AddScoped<IValidator<WordDTO>, OxfordParsingWordDTOValidator>();
    }
}
