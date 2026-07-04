using FluentValidation;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Validators;

public class CreateVocabularyRequestValidator : AbstractValidator<CreateVocabularyRequest>
{
    public CreateVocabularyRequestValidator()
    {
        RuleFor(r => r.Name)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("List's name is required.")
            .NotEmpty();
    }
}
