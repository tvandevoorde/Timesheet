using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Timesheet.Core;
using Timesheet.Core.Data;
using Timesheet.Web.Components;

var cultuur = CultureInfo.GetCultureInfo("nl-BE");
CultureInfo.DefaultThreadCurrentCulture = cultuur;
CultureInfo.DefaultThreadCurrentUICulture = cultuur;

var builder = WebApplication.CreateBuilder(args);

var databankPad = builder.Configuration["Timesheet:DatabankPad"]
    ?? TimesheetServiceCollectionExtensions.StandaardDatabankPad();
Directory.CreateDirectory(Path.GetDirectoryName(databankPad)!);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddTimesheetCore(databankPad);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<TimesheetDbContext>>();
    using var db = factory.CreateDbContext();
    db.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
