using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NexusBank.Data;
using NexusBank.Data.Context;
using NexusBank.Data.Repositories;
using NexusBank.Services;
using NexusBank.Web.Components;
using NexusBank.Web.Services;

var builder = WebApplication.CreateBuilder(args);

CultureInfo.DefaultThreadCurrentCulture   = new CultureInfo("ru-RU") { NumberFormat = CultureInfo.InvariantCulture.NumberFormat };
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("ru-RU") { NumberFormat = CultureInfo.InvariantCulture.NumberFormat };

var conn = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=nexusbank_db;Username=nexusbank;Password=nexusbank_pass";

builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(conn));

builder.Services.AddScoped<IUserRepository,         UserRepository>();
builder.Services.AddScoped<ICardRepository,          CardRepository>();
builder.Services.AddScoped<ITransactionRepository,   TransactionRepository>();
builder.Services.AddScoped<ILoanRepository,          LoanRepository>();
builder.Services.AddScoped<IDepositRepository,       DepositRepository>();
builder.Services.AddScoped<IInvestmentRepository,    InvestmentRepository>();
builder.Services.AddScoped<ITicketRepository,        TicketRepository>();
builder.Services.AddScoped<INotificationRepository,  NotificationRepository>();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CardService>();
builder.Services.AddScoped<LoanService>();
builder.Services.AddScoped<DepositService>();
builder.Services.AddScoped<InvestmentService>();

builder.Services.AddScoped<SessionService>();

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", o => {
        o.LoginPath         = "/login";
        o.ExpireTimeSpan    = TimeSpan.FromDays(30);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(db);
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
