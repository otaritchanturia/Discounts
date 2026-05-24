using System.Globalization;
using System.Reflection;
using System.Text;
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
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;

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
    builder.Services.AddControllersWithViews();

    builder.Services.AddServices();
    builder.Services.AddRepoServices();
    builder.Services.RegisterMaps();

    builder.Services.Configure<JWTConfiguration>(builder.Configuration.GetSection("JwtSettings"));

    builder.Services.AddDbContext<DiscountsContext>(options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString(nameof(ConnectionStrings.DefaultConnection))
        )
    );

    builder.Services.AddIdentity<AppUser, IdentityRole<int>>(option =>
    {
        option.Password.RequireDigit = true;
        option.Password.RequireUppercase = true;
        option.Password.RequireNonAlphanumeric = false;
        option.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<DiscountsContext>()
    .AddDefaultTokenProviders();

    var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JWTConfiguration>();
    if (jwtSettings is null)
    {
        throw new InvalidOperationException("JwtSettings configuration is missing or invalid.");
    }

    builder.Services.AddValidatorsFromAssembly(Assembly.Load("Discounts.Application"));
    builder.Services.AddFluentValidationAutoValidation()
                    .AddFluentValidationClientsideAdapters();

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.ContainsKey("JWTToken"))
                {
                    context.Token = context.Request.Cookies["JWTToken"];
                }
                return Task.CompletedTask;
            }
        };
    });

    var app = builder.Build();

    // Logs MVC/HTTP requests (method/path/status/elapsed)
    app.UseSerilogRequestLogging();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}");

    await DiscountsManagementSeed.InitializeAsync(app.Services).ConfigureAwait(false);

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "MVC application failed during startup");
}
finally
{
    Log.CloseAndFlush();
}
