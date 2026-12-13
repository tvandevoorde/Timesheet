using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Timesheet.Core;
using Timesheet.Core.Data;
using Timesheet.Core.Gebruikers;
using Timesheet.Web;
using Timesheet.Web.Components;
using Timesheet.Web.Toegang;

var cultuur = CultureInfo.GetCultureInfo("nl-BE");
CultureInfo.DefaultThreadCurrentCulture = cultuur;
CultureInfo.DefaultThreadCurrentUICulture = cultuur;

var builder = WebApplication.CreateBuilder(args);

var databankPad = builder.Configuration["Timesheet:DatabankPad"]
    ?? TimesheetServiceCollectionExtensions.StandaardDatabankPad();
var dataMap = Path.GetDirectoryName(databankPad)!;
Directory.CreateDirectory(dataMap);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddTimesheetCore(databankPad);
builder.Services.AddSingleton(AppVersie.Lees(builder.Configuration));
builder.VoegAanmeldingToe(builder.Configuration["Timesheet:SleutelMap"] ?? Path.Combine(dataMap, "keys"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<TimesheetDbContext>>();
    using (var db = factory.CreateDbContext())
        db.Database.Migrate();
    // Gegevens zonder eigenaar (uit v1) gaan naar de ingestelde gebruiker; ontbreekt die instelling, dan start de app niet.
    await scope.ServiceProvider.GetRequiredService<BestaandeGegevensToewijzing>()
        .ToewijzenAsync(builder.Configuration[BestaandeGegevensToewijzing.Instelling]);
}

// Achter Caddy: het echte schema (https) en IP-adres komen uit de X-Forwarded-headers.
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// Geen UseHttpsRedirection: Caddy stuurt http door naar https, en de health check spreekt de app lokaal over http aan.

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapAanmelding();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
