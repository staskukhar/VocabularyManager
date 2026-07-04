using FluentValidation;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Validators;

public class UpdateMeaningRequestValidator : AbstractValidator<UpdateMeaningRequest>
{
    public UpdateMeaningRequestValidator()
    {
        RuleFor(r => r.Id).GreaterThan(0);

        RuleFor(r => r.LexemeType)
            .MaximumLength(100)
            .WithMessage("Lexeme type must not exceed 100 characters.");

        RuleFor(r => r.Definition)
            .MaximumLength(2000)
            .WithMessage("Definition must not exceed 2000 characters.");

        RuleFor(r => r.Level)
            .MaximumLength(50)
            .WithMessage("Level must not exceed 50 characters.");
    }
}
