using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class UpdateWordValidationFilter : IActionFilter
{
    private readonly IValidator<UpdateWordRequest> _validator;

    public UpdateWordValidationFilter(IValidator<UpdateWordRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.SingleOrDefault(p => p.Value is UpdateWordRequest);
        if (param.Value is UpdateWordRequest request)
        {
            ValidationResult result = _validator.Validate(request);
            if (!result.IsValid)
                context.Result = new BadRequestObjectResult(result.Errors);
        }
    }
}
