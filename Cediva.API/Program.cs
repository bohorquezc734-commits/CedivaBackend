using System;
using System.Linq;
using System.Text;
using Cediva.API.Constantes;
using Cediva.API.Middleware;
using Cediva.Application;
using Cediva.Infrastructure;
using Cediva.Infrastructure.Persistencia.Inicializador;
using Cediva.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// =========================================================================
// 0. Validaciones Fail-Fast de Configuración para Producción
// =========================================================================
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException("CRÍTICO (Producción): 'ConnectionStrings:DefaultConnection' no ha sido configurado o está vacío. Configure la variable de entorno 'ConnectionStrings__DefaultConnection'.");
}

var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var secretKey = jwtSection["SecretKey"];

if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Contains("REEMPLAZAR"))
{
    if (builder.Environment.IsProduction())
    {
        throw new InvalidOperationException("CRÍTICO (Producción): 'JwtSettings:SecretKey' no ha sido configurado. En producción debe suministrarse a través de la variable de entorno 'JwtSettings__SecretKey'.");
    }
    secretKey = "CedivaSuperSecretKeyForJwtAuthenticationWarehouseLogistics2026*";
}

if (Encoding.UTF8.GetByteCount(secretKey) < 32)
{
    throw new InvalidOperationException("CRÍTICO: 'JwtSettings:SecretKey' debe tener al menos 32 caracteres (256 bits) para garantizar la seguridad de HMAC-SHA256.");
}

var issuer = jwtSection["Issuer"] ?? "Cediva.API";
var audience = jwtSection["Audience"] ?? "Cediva.Frontend";

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (builder.Environment.IsProduction() && (allowedOrigins.Length == 0 || allowedOrigins.All(string.IsNullOrWhiteSpace)))
{
    throw new InvalidOperationException("CRÍTICO (Producción): 'Cors:AllowedOrigins' no ha sido configurado o está vacío. Debe especificar al menos un dominio autorizado en producción (ej. 'https://app.cediva.com').");
}

// =========================================================================
// 1. Configurar Swagger con soporte JWT Bearer
// =========================================================================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc(ConfiguracionApiConstantes.VersionSwagger, new OpenApiInfo
    {
        Title = ConfiguracionApiConstantes.TituloSwagger,
        Version = ConfiguracionApiConstantes.VersionSwagger,
        Description = "API REST de CEDIVA con autenticación basada en JWT y control de acceso por roles (RBAC)."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header utilizando el esquema Bearer. \r\n\r\n" +
                      "Escribe 'Bearer' [espacio] y luego tu token.\r\n\r\n" +
                      "Ejemplo: \"Bearer eyJhbGciOiJIUzI1NiIsIn...\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// =========================================================================
// 2. Inyección de dependencias de las capas de Aplicación e Infraestructura
// =========================================================================
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// =========================================================================
// 3. Configuración de Autenticación JWT Bearer
// =========================================================================
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// =========================================================================
// 4. Configurar manejo global de excepciones y ProblemDetails (RFC 7807)
// =========================================================================
builder.Services.AddExceptionHandler<MiddlewareManejoExcepciones>();
builder.Services.AddProblemDetails();

// =========================================================================
// 5. Agregar controladores con soporte para serialización de Enums (Texto y Numérico)
// =========================================================================
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// =========================================================================
// 6. Política CORS diferenciada por Entorno
// =========================================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy(ConfiguracionApiConstantes.PoliticaCorsReact, policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // Entorno de desarrollo: soporte para localhost, red local y túneles móviles
            policy.SetIsOriginAllowed(_ => true)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
        else
        {
            // Entorno de producción: lista blanca estricta desde configuración
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

var app = builder.Build();

// =========================================================================
// 7. Data Seeder condicionado por Entorno y Configuración
// =========================================================================
var seederHabilitado = builder.Configuration.GetValue<bool>("Seeding:Habilitado", builder.Environment.IsDevelopment());
await DataSeeder.InicializarAsync(app.Services, builder.Environment.IsDevelopment(), seederHabilitado);

// =========================================================================
// 8. Pipeline de Middlewares
// =========================================================================
app.UseCors(ConfiguracionApiConstantes.PoliticaCorsReact);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseExceptionHandler();

// Autenticación antes de Autorización
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
