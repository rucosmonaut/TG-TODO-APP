using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;

namespace Api.Extensions;

internal static class ServiceCollectionExtensions
{
    internal static IServiceCollection AddSwaggerGenWithAuth(
        this IServiceCollection services)
    {
        services.AddSwaggerGen(
            setupAction: options =>
            {
                options.SwaggerDoc(
                    name: "v1",
                    info: new OpenApiInfo
                    {
                        Title = "Todo API",
                        Version = "v1"
                    });

                options.CustomSchemaIds(
                    schemaIdSelector: id => id
                        .FullName
                        !.Replace('+', '-'));

                var securityScheme = new OpenApiSecurityScheme
                {
                    Name = "JWT Authentication",
                    Description = "Enter your JWT token in this field",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = JwtBearerDefaults.AuthenticationScheme,
                    BearerFormat = "JWT"
                };

                options.AddSecurityDefinition(
                    name: JwtBearerDefaults.AuthenticationScheme,
                    securityScheme: securityScheme);

                options.AddSecurityRequirement(
                    securityRequirement: _ =>
                    {
                        OpenApiSecuritySchemeReference schemeRef = new(JwtBearerDefaults.AuthenticationScheme);
                        OpenApiSecurityRequirement requirement = new()
                        {
                            [schemeRef] = []
                        };
                        return requirement;
                    });
            });

        return services;
    }
}