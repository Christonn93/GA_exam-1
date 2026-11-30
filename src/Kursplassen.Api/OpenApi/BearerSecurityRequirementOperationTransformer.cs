using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Kursplassen.Api.OpenApi;

/// <summary>
/// Applies the "Bearer" security requirement to every operation whose endpoint
/// requires authorization (and is not explicitly anonymous). Public endpoints
/// (register, login, course catalogue, health) stay unlocked.
/// </summary>
public sealed class BearerSecurityRequirementOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        var requiresAuthorization = metadata.Any(m => m is IAuthorizeData);
        var allowsAnonymous = metadata.Any(m => m is IAllowAnonymous);

        if (requiresAuthorization && !allowsAnonymous)
        {
            // Pass the host document so the scheme reference can resolve and
            // serialize as "Bearer" (an empty host document serializes as "{}").
            var schemeReference = new OpenApiSecuritySchemeReference(
                "Bearer", context.Document, null);

            var requirement = new OpenApiSecurityRequirement
            {
                [schemeReference] = new List<string>()
            };

            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(requirement);
        }

        return Task.CompletedTask;
    }
}
