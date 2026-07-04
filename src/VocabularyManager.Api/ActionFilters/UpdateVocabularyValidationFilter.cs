using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class UpdateVocabularyValidationFilter : IActionFilter
{
    private readonly IValidator<UpdateVocabularyRequest> _validator;

    public UpdateVocabularyValidationFilter(IValidator<UpdateVocabularyRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.SingleOrDefault(p => p.Value is UpdateVocabularyRequest);
        if (param.Value is UpdateVocabularyRequest request)
        {
            ValidationResult result = _validator.Validate(request);
            if (!result.IsValid)
                context.Result = new BadRequestObjectResult(result.Errors);
        }
    }
}
