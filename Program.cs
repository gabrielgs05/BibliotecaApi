using BibliotecaApi.Infrastructure.Auth;
using BibliotecaApi.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi.Models;
using MinimalApplication.Infrastructure.IOC;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Biblioteca API",
        Version = "v1"
    });

    // Respeita o <Nullable>enable</Nullable>: string sem "?" aparece como obrigatória (não nullable) no Swagger
    c.SupportNonNullableReferenceTypes();

    // Botão "Authorize" no Swagger: informe apenas o token, o prefixo "Bearer" é adicionado sozinho.
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Token da API (Auth:ApiToken).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// Autenticação por API Token (Authorization: Bearer <token>)
builder.Services
    .AddAuthentication(ApiTokenAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationHandler>(ApiTokenAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Aplica ajustes de schema pendentes (ex.: coluna Usuarios.possui_atraso)
DatabaseInitializer.Initialize(app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer"));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Biblioteca API v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
