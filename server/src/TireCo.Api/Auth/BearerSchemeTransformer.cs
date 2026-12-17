using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace TireCo.Api.Auth;

// Adds the "Authorize" button to the Scalar page so tokens can be tried per role.
public class BearerSchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        var scheme = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" };
        document.Components ??= new();
        document.Components.SecuritySchemes["Bearer"] = scheme;
        document.SecurityRequirements.Add(new() { [new OpenApiSecurityScheme { Reference = new() { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = [] });
        return Task.CompletedTask;
    }
}
