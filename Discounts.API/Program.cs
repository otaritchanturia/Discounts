using System.Globalization;
using System.Reflection;
using System.Text;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Discounts.API.Extensions;
using Discounts.API.Helpers;
using Discounts.API.Middlewares;
using Discounts.Application.Extensions;
using Discounts.Application.Mapster;
using Discounts.Domain.User;
using Discounts.Infrastructure.Extensions;
using Discounts.Persistence;
using Discounts.Persistence.Context;
using Discounts.Persistence.Seed;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using Swashbuckle.AspNetCore.Filters;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();

    builder.Host.UseSerilog((ctx, services, lc) => lc
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
    );

    // Add services to the container.
    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray()
                    );

                var errorResponse = new Discounts.Application.Models.Error.ErrorResponse(
                    message: "Validation failed",
                    statusCode: 400,
                    errorCode: "VALIDATION_ERROR"
                )
                {
                    Details = errors
                };

                return new BadRequestObjectResult(errorResponse);
            };
        });

    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddMemoryCache();
    builder.Services.RegisterMaps();

    builder.Services.AddDbContext<DiscountsContext>(
        options => options.UseSqlServer(
            builder.Configuration.GetConnectionString(nameof(ConnectionStrings.DefaultConnection))
        )
    );

    builder.Services.AddApiVersioning(options =>
    {
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.DefaultApiVersion = new ApiVersion(2, 0);
        options.ReportApiVersions = true;
    }).AddApiExplorer(option =>
    {
        option.GroupNameFormat = "'v'VVV";
        option.SubstituteApiVersionInUrl = true;
    });

    // JWT
    builder.Services.Configure<JWTConfiguration>(builder.Configuration.GetSection("JwtSettings"));

    builder.Services.AddServices();
    builder.Services.AddRepoServices();

    // FluentValidation
    builder.Services.AddValidatorsFromAssembly(Assembly.Load("Discounts.Application"));
    builder.Services.AddFluentValidationAutoValidation();

    builder.Services.AddIdentity<AppUser, IdentityRole<int>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<DiscountsContext>()
    .AddDefaultTokenProviders();

    var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JWTConfiguration>()
        ?? throw new InvalidOperationException("JwtSettings configuration is missing or invalid.");

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.SaveToken = true;
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
        };
    });

    builder.Services.AddSwaggerExamplesFromAssemblies(Assembly.GetExecutingAssembly());

    builder.Services.ExtendSwagger();
    builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();

    builder.Services.AddHealthChecks()
        .AddSqlServer(connectionString: builder.Configuration.GetConnectionString("DefaultConnection")!);

    var app = builder.Build();

    app.UseSerilogRequestLogging();

    app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();

        app.UseSwaggerUI(options =>
        {
            var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
            foreach (var desc in provider.ApiVersionDescriptions.Reverse())
            {
                options.SwaggerEndpoint($"/swagger/{desc.GroupName}/swagger.json", desc.GroupName.ToUpperInvariant());
            }
        });
    }

    app.UseHttpsRedirection();

    app.MapHealthChecks("health");

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    await DiscountsManagementSeed.InitializeAsync(app.Services).ConfigureAwait(false);

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application failed udring startup");
}
finally
{
    Log.CloseAndFlush();
}
