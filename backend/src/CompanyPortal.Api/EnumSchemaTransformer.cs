using System.Text.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CompanyPortal.Api;

/// <summary>
/// Describes enums as plain string values. An optional enum parameter would otherwise add null to the
/// list, and the null would end up in the generated TypeScript type.
/// </summary>
internal sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;

        if (type.IsEnum && schema.Enum is { } values)
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum = values.Where(value => value?.GetValueKind() == JsonValueKind.String).ToList();
        }

        return Task.CompletedTask;
    }
}
