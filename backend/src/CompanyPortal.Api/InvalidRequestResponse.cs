using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CompanyPortal.Api;

/// <summary>The 400 response for requests rejected before they reach a controller action.</summary>
internal static partial class InvalidRequestResponse
{
    private const string BodyField = "body";

    public static IActionResult Create(ActionContext context)
    {
        var errors = IsUnreadableBody(context.ModelState) ? DescribeBodyErrors(context.ModelState) : context.ModelState;

        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(InvalidRequestResponse));
        var invalidFields = errors.Where(e => e.Value?.Errors.Count > 0).Select(e => e.Key).ToList();
        LogRequestRejected(logger, invalidFields);

        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(context.HttpContext, errors);

        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }

    // The JSON reader reports problems under "$" paths, and an empty body under "".
    private static bool IsJsonKey(string key) => key.Length == 0 || key.StartsWith('$');

    private static bool IsUnreadableBody(ModelStateDictionary modelState) =>
        modelState.Any(e => e.Value?.Errors.Count > 0 && IsJsonKey(e.Key));

    // Replaces the reader's messages, which mention .NET types, with ones keyed by JSON field name.
    private static ModelStateDictionary DescribeBodyErrors(ModelStateDictionary modelState)
    {
        var described = new ModelStateDictionary();

        foreach (var key in modelState.Keys.Where(IsJsonKey))
        {
            if (key.StartsWith("$.", StringComparison.Ordinal))
            {
                var field = key[2..];
                described.TryAddModelError(field, $"The value of '{field}' is not valid JSON or has the wrong type.");
            }
            else
            {
                described.TryAddModelError(BodyField, "The request body must be a valid JSON object.");
            }
        }

        return described;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request rejected. Invalid fields: {Fields}")]
    private static partial void LogRequestRejected(ILogger logger, IEnumerable<string> fields);
}
