using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class AddWordsValidationFilter : IActionFilter
{
    private readonly IValidator<AddWordRequest> _validator;

    public AddWordsValidationFilter(IValidator<AddWordRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.FirstOrDefault(p => p.Value is IEnumerable<AddWordRequest>);
        if (param.Value is not IEnumerable<AddWordRequest> words) return;

        foreach (AddWordRequest word in words)
        {
            ValidationResult result = _validator.Validate(word);
            if (!result.IsValid)
            {
                context.Result = new BadRequestObjectResult(result);
                return;
            }
        }
    }
}
