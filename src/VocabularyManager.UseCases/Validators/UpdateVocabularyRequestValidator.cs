using FluentValidation;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Validators;

public class UpdateVocabularyRequestValidator : AbstractValidator<UpdateVocabularyRequest>
{
    public UpdateVocabularyRequestValidator()
    {
        RuleFor(r => r.Id).GreaterThan(0);

        RuleFor(r => r.Name)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("List's name is required.")
            .NotEmpty();
    }
}
