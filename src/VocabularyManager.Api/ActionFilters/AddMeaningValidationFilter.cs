using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.ActionFilters;

public class AddMeaningValidationFilter : IActionFilter
{
    private readonly IValidator<AddMeaningRequest> _validator;

    public AddMeaningValidationFilter(IValidator<AddMeaningRequest> validator)
    {
        _validator = validator;
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var param = context.ActionArguments.SingleOrDefault(p => p.Value is AddMeaningRequest);
        if (param.Value is AddMeaningRequest request)
        {
            ValidationResult result = _validator.Validate(request);
            if (!result.IsValid)
                context.Result = new BadRequestObjectResult(result.Errors);
        }
    }
}
