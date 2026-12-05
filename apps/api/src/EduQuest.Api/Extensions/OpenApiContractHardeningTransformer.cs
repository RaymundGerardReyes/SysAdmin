using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EduQuest.Api.Extensions;

public static class OpenApiContractHardeningTransformer
{
    public static Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken ct)
    {
        if (operation.Parameters is not null)
        {
            foreach (var param in operation.Parameters)
            {
                if (param is OpenApiParameter concrete &&
                    string.Equals(concrete.Name, "Idempotency-Key", StringComparison.OrdinalIgnoreCase))
                {
                    concrete.Required = true;
                }
            }
        }

        var path = "/" + (context.Description.RelativePath ?? string.Empty).TrimStart('/');
        if (!path.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("400", new OpenApiResponse { Description = "Bad Request (ProblemDetails)" });
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized (ProblemDetails)" });

        if (!path.StartsWith("/api/v1/auth/google/", StringComparison.OrdinalIgnoreCase))
        {
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden (ProblemDetails)" });
        }

        return Task.CompletedTask;
    }
}
