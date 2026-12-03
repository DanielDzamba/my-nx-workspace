using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StatsService.AdminStats;
using StatsService.Data;
using StatsService.Messaging;
using StatsService.PersonalStats;
using StatsService.Security;

var builder = WebApplication.CreateBuilder(args);

// ---- Services (the DI container; Spring: @Configuration / @Bean / component scan) ----

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// EF Core with PostgreSQL. AddDbContext registers StatsDbContext as scoped: one per request.
// Snake case: CompletedTodo.OwnerId → table completed_todo, column owner_id (like in the Java services).
// The connection string is read when the first DbContext is created, so tests can replace it.
builder.Services.AddDbContext<StatsDbContext>((services, options) => options
    .UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("StatsDb"))
    .UseSnakeCaseNamingConvention());

// Scoped like the DbContext they use. TimeProvider = the clock (java.time.Clock), replaceable in tests.
builder.Services.AddScoped<PersonalStatsQuery>();
builder.Services.AddScoped<AdminStatsQuery>();
builder.Services.AddScoped<TodoCompletedHandler>();
builder.Services.AddSingleton(TimeProvider.System);

// Runs next to the web server for the app's whole life (Spring: the @RabbitListener container)
builder.Services.AddHostedService<TodoCompletedConsumer>();

// An OAuth2 resource server like java-api and notification-service: the Auth0 access token is
// checked here (signature against Auth0's public keys, issuer, audience, expiry), without asking
// java-api. Spring: spring.security.oauth2.resourceserver.jwt.issuer-uri + audiences.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Auth0:Authority"];
        options.Audience = builder.Configuration["Auth0:Audience"];
        // Keep the claim names of the token ("sub"), instead of .NET's long XML names
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = Auth.UserIdClaim;
        // User.IsInRole / RequireRole read the roles from Auth0's custom claim
        options.TokenValidationParameters.RoleClaimType = Auth.RolesClaim;
    });

builder.Services.AddAuthorizationBuilder()
    // Everything needs a valid token unless marked [AllowAnonymous] (Spring: anyRequest().authenticated())
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    // Spring: hasRole('ADMIN')
    .AddPolicy(Auth.AdminPolicy, policy => policy.RequireRole(Auth.AdminRole));

var app = builder.Build();

// Apply pending migrations at startup, like Flyway in the Spring services.
// A DbContext is scoped, so it needs a scope outside of a request.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<StatsDbContext>().Database.Migrate();
}

// ---- HTTP pipeline (middleware in this order; Spring: the filter chain) ----

if (app.Environment.IsDevelopment())
{
    // The generated OpenAPI document, readable without a token
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

// Who is calling (reads and validates the token), then may they (policies, [Authorize])
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
