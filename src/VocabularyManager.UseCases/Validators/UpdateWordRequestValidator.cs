using FluentValidation;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Validators;

public class UpdateWordRequestValidator : AbstractValidator<UpdateWordRequest>
{
    public UpdateWordRequestValidator()
    {
        RuleFor(r => r.Id).GreaterThan(0);

        RuleFor(r => r.WordContent)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Word content is required.")
            .NotEmpty()
            .MaximumLength(200)
            .WithMessage("Word content must not exceed 200 characters.");
    }
}
