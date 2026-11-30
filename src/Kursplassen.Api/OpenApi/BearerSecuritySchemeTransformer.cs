using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Kursplassen.Api.OpenApi;

/// <summary>
/// Adds the JWT bearer security scheme to the generated OpenAPI document so
/// Swagger UI and Scalar expose an "Authorize"/auth field and attach the
/// <c>Authorization: Bearer &lt;token&gt;</c> header to requests.
/// </summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the JWT returned by POST /api/auth/login (without the 'Bearer ' prefix)."
        };

        return Task.CompletedTask;
    }
}
