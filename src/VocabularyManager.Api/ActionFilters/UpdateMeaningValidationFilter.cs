using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class UpdateMeaningValidationFilter : IActionFilter
{
    private readonly IValidator<UpdateMeaningRequest> _validator;

    public UpdateMeaningValidationFilter(IValidator<UpdateMeaningRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.SingleOrDefault(p => p.Value is UpdateMeaningRequest);
        if (param.Value is UpdateMeaningRequest request)
        {
            ValidationResult result = _validator.Validate(request);
            if (!result.IsValid)
                context.Result = new BadRequestObjectResult(result.Errors);
        }
    }
}
