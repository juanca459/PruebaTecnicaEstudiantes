using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace University.Api.Services;

public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controllerRequiresAuthorization = context.MethodInfo.DeclaringType?
            .IsDefined(typeof(AuthorizeAttribute), inherit: true) is true;
        var actionRequiresAuthorization = context.MethodInfo
            .IsDefined(typeof(AuthorizeAttribute), inherit: true);
        var allowsAnonymous = context.MethodInfo
            .IsDefined(typeof(AllowAnonymousAttribute), inherit: true);

        if ((!controllerRequiresAuthorization && !actionRequiresAuthorization) || allowsAnonymous)
            return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [],
        });
        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "No autenticado." });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Sin permisos para esta operación." });
    }
}
