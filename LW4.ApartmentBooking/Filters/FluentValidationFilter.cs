using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace LW4.ApartmentBooking.Filters
{
    // Автоматично валідує кожен аргумент дії, для якого зареєстровано IValidator<T>.
    // Завдяки цьому контролери не містять коду перевірки — лише виклик сервісу.
    public class FluentValidationFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            IServiceProvider services = context.HttpContext.RequestServices;

            foreach (object argument in context.ActionArguments.Values)
            {
                if (argument == null)
                    continue;

                Type validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
                if (services.GetService(validatorType) is not IValidator validator)
                    continue;

                ValidationResult result = await validator.ValidateAsync(new ValidationContext<object>(argument));
                foreach (ValidationFailure error in result.Errors)
                    context.ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            if (!context.ModelState.IsValid)
            {
                ProblemDetailsFactory factory = services.GetRequiredService<ProblemDetailsFactory>();
                ValidationProblemDetails problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState);
                context.Result = new BadRequestObjectResult(problem);
                return;
            }

            await next();
        }
    }
}
