using System.Text.Json;
using System.Text.Json.Serialization;
using CompanyPortal.Api;
using CompanyPortal.Application;
using CompanyPortal.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

var builder = WebApplication.CreateBuilder(args);

// Validation errors use the JSON names ("websiteUrl"), not the C# ones.
builder.Services
    .AddControllers(options =>
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidRequestResponse.Create)
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));

// The OpenAPI generator reads these options.
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

builder.Services.AddOpenApi(options =>
{
    options.AddSchemaTransformer<EnumSchemaTransformer>();

    // The generated client sends the last content type listed, and "application/*+json" isn't a real one.
    options.AddOperationTransformer((operation, _, _) =>
    {
        operation.RequestBody?.Content?.Remove("application/*+json");
        return Task.CompletedTask;
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

// Browsers only: CORS limits which websites can call the API. It is not access control.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Delete)
    .WithHeaders("Content-Type")));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

if (app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Company API v1"));
}

app.MapControllers();

app.Run();

// Strict numbers keep the contract from typing them as "number or string";
// the enum converter makes it list "name", "domain" and so on instead of integers.
static void ConfigureJson(JsonSerializerOptions options)
{
    options.NumberHandling = JsonNumberHandling.Strict;
    options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
}
