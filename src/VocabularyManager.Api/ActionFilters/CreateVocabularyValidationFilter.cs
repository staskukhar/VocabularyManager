using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class CreateVocabularyValidationFilter : IActionFilter
{
    private readonly IValidator<CreateVocabularyRequest> _validator;

    public CreateVocabularyValidationFilter(IValidator<CreateVocabularyRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.SingleOrDefault(p => p.Value is CreateVocabularyRequest);
        if (param.Value is CreateVocabularyRequest request)
        {
            ValidationResult result = _validator.Validate(request);
            if (!result.IsValid)
                context.Result = new BadRequestObjectResult(result.Errors);
        }
    }
}
