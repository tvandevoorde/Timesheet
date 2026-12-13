using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Timesheet.Core.Data;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Toegang;

namespace Timesheet.Web.Toegang;

/// <summary>
/// Aanmelden met Google voor de toegelaten e-mailadressen, een login-cookie van 30 dagen (glijdend),
/// de test-login voor de end-to-end tests en het publieke /health-eindpunt.
/// </summary>
public static class Aanmelding
{
    public const string AanmeldPad = "/aanmelden";
    public const string GeenToegangPad = "/geen-toegang";
    private static readonly TimeSpan SessieDuur = TimeSpan.FromDays(30);

    public static ToegangsConfiguratie LeesConfiguratie(IConfiguration configuratie, IHostEnvironment omgeving) => new(
        omgeving.IsDevelopment(),
        configuratie.GetValue<bool>("Authenticatie:TestLogin"),
        configuratie["Authenticatie:Google:ClientId"],
        configuratie["Authenticatie:Google:ClientSecret"],
        configuratie.GetSection("Authenticatie:ToegelatenEmails").Get<string[]>() ?? []);

    /// <param name="sleutelMap">Waar de sleutels van de login-cookie bewaard worden, zodat je aangemeld blijft na een herstart.</param>
    public static WebApplicationBuilder VoegAanmeldingToe(this WebApplicationBuilder builder, string sleutelMap)
    {
        var toegang = LeesConfiguratie(builder.Configuration, builder.Environment);
        if (ToegangsRegels.Valideer(toegang) is { Count: > 0 } fouten)
            throw new InvalidOperationException("Ongeldige aanmeldconfiguratie: " + string.Join(" ", fouten));
        builder.Services.AddSingleton(toegang);

        Directory.CreateDirectory(sleutelMap);
        builder.Services.AddDataProtection()
            .SetApplicationName("Timesheet")
            .PersistKeysToFileSystem(new DirectoryInfo(sleutelMap));

        // Caddy staat op dezelfde machine; standaard vertrouwt dit alleen loopback-proxies.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

        var authenticatie = builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.Cookie.Name = ".Timesheet.Aanmelding";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = SessieDuur;
                o.SlidingExpiration = true;
                o.LoginPath = AanmeldPad;
                o.AccessDeniedPath = GeenToegangPad;
            });

        if (toegang.HeeftGoogle)
        {
            authenticatie.AddGoogle(o =>
            {
                o.ClientId = toegang.GoogleClientId!;
                o.ClientSecret = toegang.GoogleClientSecret!;
                o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.ClaimActions.MapJsonKey("email_verified", "email_verified");
                o.ClaimActions.MapJsonKey("email_verified", "verified_email");
                o.Events.OnTicketReceived = async context =>
                {
                    var geverifieerd = !string.Equals(context.Principal?.FindFirstValue("email_verified"), "false", StringComparison.OrdinalIgnoreCase);
                    var email = context.Principal?.FindFirstValue(ClaimTypes.Email);
                    if (geverifieerd && ToegangsRegels.IsToegelaten(email, toegang.ToegelatenEmails))
                    {
                        await context.HttpContext.RequestServices.GetRequiredService<GebruikerDienst>().OpzoekenOfAanmakenAsync(email);
                        return;
                    }
                    context.Response.Redirect(GeenToegangPad);
                    context.HandleResponse(); // geen cookie: niet aangemeld
                };
            });
        }

        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddScoped<IHuidigeGebruiker, AangemeldeGebruiker>();

        builder.Services.AddHealthChecks().AddCheck<DatabankGezondheid>("databank");
        return builder;
    }

    public static WebApplication MapAanmelding(this WebApplication app)
    {
        var toegang = app.Services.GetRequiredService<ToegangsConfiguratie>();

        // Statuscode blijft het standaardgedrag (200 als gezond): timesheet-activeer.sh en de E2E-fixture kijken daarnaar.
        var versie = app.Services.GetRequiredService<AppVersie>();
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = (context, rapport) =>
                context.Response.WriteAsJsonAsync(new { status = rapport.Status.ToString(), versie = versie.Tekst }),
        }).AllowAnonymous();

        if (toegang.HeeftGoogle)
        {
            app.MapGet("/aanmelden/google", (string? returnUrl) =>
                    Results.Challenge(new AuthenticationProperties { RedirectUri = LokaleUrl(returnUrl) }, [GoogleDefaults.AuthenticationScheme]))
                .AllowAnonymous();
        }

        if (toegang.TestLogin) // LeesConfiguratie + Valideer garanderen: alleen in Development
        {
            app.MapGet("/aanmelden/test", async (HttpContext context, GebruikerDienst gebruikers, string email, string? returnUrl) =>
                {
                    if (!ToegangsRegels.IsToegelaten(email, toegang.ToegelatenEmails))
                        return Results.Redirect(GeenToegangPad);
                    await gebruikers.OpzoekenOfAanmakenAsync(email);
                    var identiteit = new ClaimsIdentity(
                        [new Claim(ClaimTypes.Email, email), new Claim(ClaimTypes.Name, email)], "Test");
                    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identiteit));
                    return Results.LocalRedirect(LokaleUrl(returnUrl));
                })
                .AllowAnonymous();
        }

        app.MapPost("/afmelden", async (HttpContext context, IAntiforgery antiforgery) =>
        {
            await antiforgery.ValidateRequestAsync(context);
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.LocalRedirect(AanmeldPad);
        });

        return app;
    }

    /// <summary>Alleen terugkeren naar een adres binnen de app (geen open redirect).</summary>
    private static string LokaleUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\")
            ? returnUrl
            : "/";
}

/// <summary>Gezond als de databank bereikbaar is.</summary>
internal sealed class DatabankGezondheid(IDbContextFactory<TimesheetDbContext> contextFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
