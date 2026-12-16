using Mapster;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;
using ShinseiTraceabilitySystemApi.Infrastructure.Middlewares;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Extentions;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using System.Text;
using System.Text.Json.Serialization;

using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()

    // Framework logs
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override(
        "Microsoft.EntityFrameworkCore.Database.Command",
        LogEventLevel.Warning)

    // Context
    .Enrich.FromLogContext()

    // Console
    .WriteTo.Console(
        restrictedToMinimumLevel: LogEventLevel.Information)

    // File (yyyy-MM-dd.log)
    .WriteTo.Map(
        evt => evt.Timestamp.ToString("yyyy-MM-dd"),
        (date, wt) => wt.File(
            path: $"logs/{date}.log",
            retainedFileCountLimit: 30,
            outputTemplate:
                "[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}"))

    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddHttpContextAccessor();

// 2. Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    // options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 23)));
});

// 3. JWT Settings
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);

// 4. Authentication Configuration
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var authHeader = context.Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(authHeader))
            {
                string token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    ? authHeader.Substring(7).Trim()
                    : authHeader.Trim();
                token = token.Replace("\"", "");

                context.Token = token;
            }
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = context =>
        {
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            return Task.CompletedTask;
        }
    };
});

// 5. CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 6. Application & Domain Services
builder.Services.AddValidationServices();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddApplicationServices();

// 7. Controllers & API Tools
builder.Services.AddControllers() // Pindah ke sini agar auth ter-register dulu
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Shinsei Traceability System API", Version = "v1" });
    c.UseInlineDefinitionsForEnums();
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Masukkan JWT token saja tanpa kata 'Bearer'."
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// 8. Custom Validations
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value!.Errors.Count > 0)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        return new ObjectResult(new { status = false, message = "Error Validations", errors }) { StatusCode = 422 };
    };
});


// 9. Mapster Configurations
LocationMappingConfig.Register();
PartMappingConfig.Register();
SmtPartFinishMappingConfig.Register();
AssyFinishMappingConfig.Register();
//WhStockInMapping.Register();

var app = builder.Build();

// --- MIDDLEWARE PIPELINE ---
app.UseMiddleware<ErrorHandlingMiddleware>();
DebugHelper.Init(app.Services.GetRequiredService<ILoggerFactory>());

//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}

app.UseSwagger();
app.UseSwaggerUI();


app.UseStaticFiles();
app.UseRouting(); // Tambahkan routing explisit sebelum CORS & Auth
app.UseCors("AllowFrontend");

// // app.UseHttpsRedirection();

app.UseAuthentication(); // WAJIB SEBELUM Authorization
app.UseAuthorization();

app.MapControllers();

app.Run();
