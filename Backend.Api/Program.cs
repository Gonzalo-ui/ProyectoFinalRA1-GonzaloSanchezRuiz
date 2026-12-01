using Backend.Core;
using Backend.Api.Repositories;
using Backend.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using Backend.Api;
using Backend.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"] ?? "tu_super_clave_secreta_muy_larga_para_jwt_debe_tener_al_menos_32_caracteres";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// conectar con ollama:
builder.Services.AddHttpClient<OllamaService>();
builder.Services.AddScoped<McpClientService>();

builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Autorización JWT. Escribe 'Bearer {tu_token_aqui}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement{
    {
        new OpenApiSecurityScheme{
            Reference = new OpenApiReference{ Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        },
        new string[]{}
    }});
});

// Patrón Options
builder.Services.Configure<AppConfigOptions>(builder.Configuration.GetSection("AppConfig"));
var appConfig = builder.Configuration.GetSection("AppConfig").Get<AppConfigOptions>() ?? new AppConfigOptions();

// Registrar DbContext (MySQL)
var connString = builder.Configuration.GetConnectionString("MySqlConnection") ?? "";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connString, new MySqlServerVersion(new Version(8, 0, 36))));

// Principio Open/Closed: elegimos implementación sin tocar los controladores
if (appConfig.PersistenceMode.Equals("MySQL", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IDataRepository<Smartphone>, EfRepository>();
}
else
{
    builder.Services.AddSingleton<IDataRepository<Smartphone>, DataSetRepository>();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run("http://localhost:5000");