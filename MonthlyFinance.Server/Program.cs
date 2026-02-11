using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.BackgroundServices;
using MonthlyFinance.Server.Components;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Services;
using MonthlyFinance.Server.Services.ImportingExternalData;

var builder = WebApplication.CreateBuilder(args);

// Add Blazor Server services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add controllers for API
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Monthly Finance API", Version = "v1" });
});

// Configure SQLite Database
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register Services (for API controllers)
builder.Services.AddScoped<IIncomeService, IncomeService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IInvestmentService, InvestmentService>();
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();
builder.Services.AddScoped<ICalculationService, CalculationService>();
builder.Services.AddScoped<ICsvImportService, CsvImportService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ICategoryRuleService, CategoryRuleService>();

// Register Tradeville WebSocket Service (singleton for shared connection)
builder.Services.AddSingleton<ITradevilleWebSocketService, TradevilleWebSocketService>();

// Register Trading212 Service (singleton for shared configuration)
builder.Services.AddHttpClient("Trading212");
builder.Services.AddSingleton<ITrading212Service, Trading212Service>();

// Register XTB Service for Excel import
builder.Services.AddScoped<IXTBService, XTBService>();

// Register Revolut Service for CSV import
builder.Services.AddScoped<IRevolutService, RevolutService>();

// Register BCR Service for CSV import
builder.Services.AddScoped<IBcrStatementService, BcrStatementService>();

// Register BT Service for CSV import
builder.Services.AddScoped<IBtStatementService, BtStatementService>();

// Register BNR Exchange Rate Service with typed HttpClient
builder.Services.AddHttpClient<IBnrExchangeRateService, BnrExchangeRateService>();

// Register Cached Exchange Rate Service (singleton for in-memory caching)
builder.Services.AddSingleton<ICachedExchangeRateService, CachedExchangeRateService>();

// Register BNR Exchange Rate Sync Background Service (runs daily)
builder.Services.AddHostedService<BnrExchangeRateSyncService>();

// Register Recurring Transaction Sync Service (updates RON amounts daily for recurring foreign currency transactions)
builder.Services.AddHostedService<RecurringTransactionSyncService>();

// Register App State Service (shared state for Blazor components)
builder.Services.AddScoped<AppStateService>();

// Register HttpClient for Blazor UI (calls API endpoints)
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5200/") });
builder.Services.AddScoped<FinanceApiClient>();

var app = builder.Build();

// Apply migrations and seed data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
    db.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Monthly Finance API v1"));
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapControllers();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
