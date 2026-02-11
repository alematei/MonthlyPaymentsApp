# MonthlyFinance - Application Specifications

## Overview

MonthlyFinance is a personal finance tracking application built with .NET 9.0 Blazor Server. It provides comprehensive tracking of income, expenses, and investments with multi-currency support and integration with Romanian banks and international trading platforms.

---

## Table of Contents

1. [Technology Stack](#technology-stack)
2. [Architecture](#architecture)
3. [Data Models](#data-models)
4. [Services](#services)
5. [API Endpoints](#api-endpoints)
6. [Pages & Components](#pages--components)
7. [External Integrations](#external-integrations)
8. [Background Services](#background-services)
9. [Database Schema](#database-schema)
10. [Key Features](#key-features)

---

## Technology Stack

| Component | Technology |
|-----------|------------|
| Framework | .NET 9.0 |
| UI | Blazor Server |
| Database | SQLite with Entity Framework Core 9.0 |
| Excel Parsing | ClosedXML 0.104.2 |
| CSV Parsing | CsvHelper 33.1.0 |
| API Documentation | Swashbuckle (Swagger) 6.6.2 |

---

## Architecture

```
MonthlyFinance.Server/
├── BackgroundServices/          # Scheduled background tasks
│   ├── BnrExchangeRateSyncService.cs
│   └── RecurringTransactionSyncService.cs
├── Components/
│   ├── Layout/                  # Main layout components
│   └── Pages/                   # Blazor pages
├── Controllers/                 # REST API controllers
├── Data/                        # Database context
├── Enums/                       # Enumeration types
├── Models/                      # Data models
└── Services/
    ├── ImportingExternalData/   # Bank & broker integrations
    └── [Core Services]          # Business logic services
```

---

## Data Models

### Core Financial Models

#### Income
| Property | Type | Description |
|----------|------|-------------|
| Id | int | Primary key |
| Source | string | Income source name |
| Amount | decimal | Original amount |
| Currency | string | Currency code (EUR, USD, RON, etc.) |
| RonAmount | decimal? | Converted RON amount |
| ExchangeRate | decimal? | Applied exchange rate |
| Date | DateTime | Transaction date |
| Description | string? | Optional description |
| IsRecurring | bool | Recurring income flag |
| IsReceived | bool | Payment received status |
| PaymentDate | DateTime? | Actual payment date |
| Month | int | Auto-calculated from Date |
| Year | int | Auto-calculated from Date |

#### Expense
| Property | Type | Description |
|----------|------|-------------|
| Id | int | Primary key |
| Category | string | Expense category |
| Amount | decimal | Original amount |
| Currency | string | Currency code |
| RonAmount | decimal? | Converted RON amount |
| ExchangeRate | decimal? | Applied exchange rate |
| Date | DateTime | Transaction date |
| Description | string? | Optional description |
| IsRecurring | bool | Recurring expense flag |
| IsMandatory | bool | Mandatory expense flag |
| IsPaid | bool | Payment status |
| PaymentDate | DateTime? | Actual payment date |
| Month | int | Auto-calculated from Date |
| Year | int | Auto-calculated from Date |

#### Investment
| Property | Type | Description |
|----------|------|-------------|
| Id | int | Primary key |
| Type | string | Investment type (ETF, Stocks, Crypto, etc.) |
| Name | string | Investment name |
| Amount | decimal | Invested amount |
| Currency | string | Currency code |
| CurrentValue | decimal? | Current market value |
| Description | string? | Optional description |
| OnPlatform | PlatformaInvestitie | Trading platform enum |
| RonAmount | decimal? | Invested amount in RON |
| RonCurrentValue | decimal? | Current value in RON |
| ProfitAmount | decimal? | Profit/loss amount |
| RonProfitAmount | decimal? | Profit/loss in RON |
| ProfitPercentage | decimal? | Profit/loss percentage |
| LastSyncDate | DateTime? | Last synchronization date |

#### MonthlyBalance (Calculated)
| Property | Type | Description |
|----------|------|-------------|
| TotalIncome | decimal | Sum of all income |
| TotalExpenses | decimal | Sum of all expenses |
| TotalMandatoryExpenses | decimal | Sum of mandatory expenses |
| TotalOptionalExpenses | decimal | Sum of non-mandatory expenses |
| TotalInvestments | decimal | Portfolio value |
| NetBalance | decimal | Income - Expenses |
| Savings | decimal | Available savings |
| AvailableForInvestment | decimal | Free cash for investing |
| SavingsRate | decimal | Savings / Income * 100 |
| DebtRatio | decimal | Mandatory / Income * 100 |

### Platform Enums

```csharp
public enum PlatformaInvestitie
{
    XTB,
    Tradeville,
    Revolut,
    InteractiveBrokers,
    Trading212
}
```

### Bank Import Models

#### RevolutOperationType
```csharp
public enum RevolutOperationType
{
    Unknown, Transfer, CardPayment, Exchange, ATM, Topup, Charge
}
```

#### XtbCashOperationType
```csharp
public enum XtbCashOperationType
{
    Unknown, Deposit, Withdrawal, StockPurchase, StockSale,
    SubaccountTransfer, FreeFundsInterest, Dividend, Commission, Fee
}
```

---

## Services

### Core Business Services

| Service | Interface | Description |
|---------|-----------|-------------|
| IncomeService | IIncomeService | CRUD operations for income records |
| ExpenseService | IExpenseService | CRUD operations for expense records |
| InvestmentService | IInvestmentService | CRUD operations for investments |
| ExchangeRateService | IExchangeRateService | Currency exchange rates management |
| CalculationService | ICalculationService | Financial calculations and analytics |
| CategoryService | ICategoryService | Expense/Income category management |
| CategoryRuleService | ICategoryRuleService | Automatic categorization rules for imports |
| AppStateService | - | Shared UI state (selected month/year) |
| FinanceApiClient | - | Blazor HTTP client for API calls |

### Import Services

| Service | Interface | Description |
|---------|-----------|-------------|
| BaseCsvParserService | - | Abstract base for CSV parsing |
| CsvImportService | ICsvImportService | Generic CSV import with templates |
| RevolutService | IRevolutService | Revolut CSV statement import |
| BcrStatementService | IBcrStatementService | BCR (George) CSV import |
| BtStatementService | IBtStatementService | BT (Banca Transilvania) CSV import |
| XTBService | IXTBService | XTB Excel statement import |

### External API Services

| Service | Interface | Description |
|---------|-----------|-------------|
| Trading212Service | ITrading212Service | Trading212 REST API client |
| TradevilleWebSocketService | ITradevilleWebSocketService | Tradeville WebSocket client |
| BnrExchangeRateService | IBnrExchangeRateService | BNR exchange rate fetcher |
| CachedExchangeRateService | ICachedExchangeRateService | In-memory rate caching |

### Service Inheritance

```
BaseCsvParserService (abstract)
├── CsvImportService        (generic templates)
├── BcrStatementService     (BCR-specific template)
├── BtStatementService      (BT-specific template)
└── RevolutService          (Revolut-specific parsing)
```

---

## API Endpoints

### Incomes `/api/incomes`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | / | Get all incomes |
| GET | /{year}/{month} | Get monthly incomes |
| GET | /{id} | Get income by ID |
| POST | / | Create income |
| PUT | /{id} | Update income |
| DELETE | /{id} | Delete income |
| GET | /{year}/{month}/total | Get monthly total |
| PUT | /{id}/receive | Mark as received |

### Expenses `/api/expenses`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | / | Get all expenses |
| GET | /{year}/{month} | Get monthly expenses |
| GET | /{id} | Get expense by ID |
| POST | / | Create expense |
| PUT | /{id} | Update expense |
| DELETE | /{id} | Delete expense |
| GET | /{year}/{month}/total | Get monthly total |
| GET | /{year}/{month}/mandatory | Get mandatory total |
| PUT | /{id}/pay | Mark as paid |

### Investments `/api/investments`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | / | Get all investments |
| GET | /{id} | Get investment by ID |
| POST | / | Create investment |
| PUT | /{id} | Update investment |
| DELETE | /{id} | Delete investment |
| GET | /portfolio | Get portfolio total |
| GET | /portfolio/ron | Get portfolio total in RON |

### Balance `/api/balance`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /{year}/{month} | Get monthly balance |
| GET | /{year} | Get yearly balances (all 12 months) |
| GET | /{year}/average-expense | Average monthly expense |
| GET | /{year}/average-income | Average monthly income |
| GET | /{year}/total-savings | Total yearly savings |
| GET | /{year}/{month}/expenses-by-category | Expenses grouped by category |
| GET | /{year}/{month}/income-by-source | Income grouped by source |

### Exchange Rates `/api/exchangerates`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | / | Get all rates |
| GET | /{id} | Get rate by ID |
| GET | /{from}/{to} | Get specific rate pair |
| POST | / | Create rate |
| PUT | /{id} | Update rate |
| DELETE | /{id} | Delete rate |
| GET | /convert?amount&from&to | Convert amount |
| GET | /bnr | Fetch current BNR rates |

### Categories `/api/categories`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /expense | Get expense categories |
| GET | /expense/{id} | Get expense category by ID |
| POST | /expense | Create expense category |
| PUT | /expense/{id} | Update expense category |
| DELETE | /expense/{id} | Delete expense category |
| GET | /income | Get income categories |
| GET | /income/{id} | Get income category by ID |
| POST | /income | Create income category |
| PUT | /income/{id} | Update income category |
| DELETE | /income/{id} | Delete income category |

### Import `/api/import`
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /templates | List all bank templates |
| GET | /templates/{id} | Get specific template |
| POST | /preview | Preview CSV parsing |
| POST | /expenses | Import CSV as expenses |

---

## Pages & Components

| Route | Page | Description |
|-------|------|-------------|
| `/` | Dashboard | Monthly overview with calculations |
| `/incomes` | Incomes | Income management |
| `/expenses` | Expenses | Expense management + Bank import popup (Revolut, BCR, BT) |
| `/investments` | Investments | Investment portfolio & platform integrations |
| `/exchange-rates` | ExchangeRates | Exchange rate management |
| `/nomenclatoare` | Nomenclatoare | Category management |
| `/xtb` | XTB | XTB Excel statement import |

---

## External Integrations

### Trading Platforms

| Platform | Integration Type | Features |
|----------|-----------------|----------|
| **XTB** | Excel Import | Cash operations, stock trades, dividends, interest |
| **Trading212** | REST API | Account summary, positions, orders, dividends |
| **Tradeville** | WebSocket | Real-time portfolio, quotes, orders |

### Banks

| Bank | Format | Features |
|------|--------|----------|
| **Revolut** | CSV | Transfers, card payments, exchanges, ATM, topups |
| **BCR** | CSV | George Banking exports, 40+ category rules |
| **BT** | CSV | BT24 exports, 50+ category rules |

### Exchange Rates

| Source | Type | Currencies |
|--------|------|------------|
| **BNR** | XML Feed | EUR, USD, GBP → RON |

---

## Background Services

### BnrExchangeRateSyncService
- **Schedule**: Every 24 hours (starts immediately)
- **Function**: Fetches BNR exchange rates, updates database and cache
- **URL**: `https://www.bnr.ro/nbrfxrates.xml`

### RecurringTransactionSyncService
- **Schedule**: Every 24 hours (starts immediately)
- **Function**: Updates RON amounts for recurring foreign currency transactions
- **Logic**: Matches by day-of-month, recalculates using cached BNR rates

---

## Database Schema

### Tables

```sql
-- Incomes
CREATE TABLE Incomes (
    Id INTEGER PRIMARY KEY,
    Source VARCHAR(100) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Currency VARCHAR(10) NOT NULL,
    RonAmount DECIMAL(18,2),
    ExchangeRate DECIMAL(18,6),
    Date DATETIME NOT NULL,
    Description TEXT,
    IsRecurring BIT DEFAULT 0,
    IsReceived BIT DEFAULT 0,
    PaymentDate DATETIME,
    Month INT NOT NULL,
    Year INT NOT NULL
);
CREATE INDEX IX_Incomes_YearMonth ON Incomes(Year, Month);

-- Expenses
CREATE TABLE Expenses (
    Id INTEGER PRIMARY KEY,
    Category VARCHAR(100) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Currency VARCHAR(10) NOT NULL,
    RonAmount DECIMAL(18,2),
    ExchangeRate DECIMAL(18,6),
    Date DATETIME NOT NULL,
    Description TEXT,
    IsRecurring BIT DEFAULT 0,
    IsMandatory BIT DEFAULT 0,
    IsPaid BIT DEFAULT 0,
    PaymentDate DATETIME,
    Month INT NOT NULL,
    Year INT NOT NULL
);
CREATE INDEX IX_Expenses_YearMonth ON Expenses(Year, Month);

-- Investments
CREATE TABLE Investments (
    Id INTEGER PRIMARY KEY,
    Type VARCHAR(50) NOT NULL,
    Name VARCHAR(200) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Currency VARCHAR(10) NOT NULL,
    CurrentValue DECIMAL(18,2),
    Description TEXT,
    OnPlatform INT NOT NULL,
    RonAmount DECIMAL(18,2),
    RonCurrentValue DECIMAL(18,2),
    ProfitAmount DECIMAL(18,2),
    RonProfitAmount DECIMAL(18,2),
    ProfitPercentage DECIMAL(18,4),
    LastSyncDate DATETIME
);
CREATE INDEX IX_Investments_Platform ON Investments(OnPlatform);

-- ExchangeRates
CREATE TABLE ExchangeRates (
    Id INTEGER PRIMARY KEY,
    FromCurrency VARCHAR(10) NOT NULL,
    ToCurrency VARCHAR(10) DEFAULT 'RON',
    Rate DECIMAL(18,6) NOT NULL,
    Date DATETIME NOT NULL
);
CREATE INDEX IX_ExchangeRates_Date ON ExchangeRates(Date);

-- ExpenseCategories
CREATE TABLE ExpenseCategories (
    Id INTEGER PRIMARY KEY,
    Name VARCHAR(100) NOT NULL UNIQUE,
    Description TEXT,
    IsDefault BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- IncomeCategories
CREATE TABLE IncomeCategories (
    Id INTEGER PRIMARY KEY,
    Name VARCHAR(100) NOT NULL UNIQUE,
    Description TEXT,
    IsDefault BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- CategoryRules (automatic categorization for bank imports)
CREATE TABLE CategoryRules (
    Id INTEGER PRIMARY KEY,
    Pattern VARCHAR(500) NOT NULL,
    IsRegex BIT DEFAULT 0,
    CategoryId INT NOT NULL,
    IsMandatory BIT DEFAULT 0,
    BankSource VARCHAR(50),
    Priority INT DEFAULT 0,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    LastUsedAt DATETIME,
    MatchCount INT DEFAULT 0,
    FOREIGN KEY (CategoryId) REFERENCES ExpenseCategories(Id) ON DELETE CASCADE
);
CREATE INDEX IX_CategoryRules_Pattern ON CategoryRules(Pattern);
CREATE INDEX IX_CategoryRules_BankSource ON CategoryRules(BankSource);
CREATE INDEX IX_CategoryRules_Active_Priority ON CategoryRules(IsActive, Priority);
```

### Default Categories

**Expense Categories (22):**
Supermarket, Combustibil, Transport, Restaurant, Utilitati, Chirie, Sanatate, Farmacie, Cumparaturi Online, Asigurari, Telecomunicatii, Divertisment, Import, Parcare, Transfer, Donatii, Livrare Mancare, Leasing, Servicii Bancare, Comisioane Bancare, Service Auto, Wellness

**Income Categories (7):**
Salariu, Freelance, Dividende, Investitii, Chirie, Bonus, Alte Venituri

### Default Category Rules (64 rules)

Rules are seeded for common Romanian merchants and services:

| Category | Example Patterns |
|----------|-----------------|
| Supermarket | MEGAIMAGE, KAUFLAND, LIDL, CARREFOUR, AUCHAN, PENNY, PROFI |
| Combustibil | OMV, PETROM, MOL, ROMPETROL, LUKOIL |
| Transport | Bolt, UBER, STB, METROREX, RYANAIR, WIZZ, TAROM, CFR |
| Farmacie | CATENA, FARM, SENSIBLU, DONA |
| Sanatate | CLINICA, INFOSAN, REGINA MARIA, MEDLIFE |
| Cumparaturi Online | eMAG, PayU, ALTEX, ISTYLE |
| Restaurant | RESTAURANT, ZEPELIN, MCDONALD, KFC |
| Telecomunicatii | DIGI, ORANGE, VODAFONE (mandatory) |
| Asigurari | OMNIASIG, ALLIANZ, asigurare (mandatory) |
| Livrare Mancare | GLOVO, TAZZ, FOODPANDA, DELIVERY SOLUTIONS |
| Leasing | LEASING, BT LEASING (mandatory) |
| Servicii Bancare | Pachet IZI (mandatory) |
| Comisioane Bancare | Comision, Taxa rapoarte |
| Transfer | Revolut, Transfer, Dividente, Plata OP, Plata Instant |
| Donatii | helpautism, donatie |
| Parcare | PARCHEZINS |
| Service Auto | BMW AUTO, SERVICE |
| Wellness | KAYA HOLISTIC |

---

## Key Features

1. **Multi-Currency Support**
   - All transactions tracked in original currency + RON equivalent
   - Automatic daily exchange rate updates from BNR
   - Manual rate entry for other currency pairs

2. **Recurring Transactions**
   - Flag for recurring income/expenses
   - Daily RON amount synchronization with current exchange rates

3. **Investment Portfolio Tracking**
   - Multi-platform support (XTB, Trading212, Tradeville, Revolut, Interactive Brokers)
   - Profit/loss calculations with percentage
   - Platform-specific API integrations

4. **Smart Bank Import**
   - Template-based CSV parsing
   - Configurable column mappings
   - Database-driven automatic categorization (64 seeded rules)
   - Pattern matching (substring + regex support)
   - Self-learning: saves new rules from user categorizations
   - Support for BCR, BT, Revolut statements
   - Import popup integrated into Expenses page

5. **Financial Analytics**
   - Monthly balance calculations
   - Category breakdowns
   - Savings rate and debt ratio metrics
   - Yearly comparisons

6. **Real-Time Integrations**
   - WebSocket streaming for Tradeville
   - REST API for Trading212
   - Excel import for XTB

7. **Background Automation**
   - Daily BNR exchange rate sync
   - Recurring transaction RON amount updates

8. **Category Management**
   - User-configurable expense and income categories
   - Default categories seeded on first run

9. **Payment Tracking**
   - Separate tracking of received/paid status
   - Payment date recording

---

## Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=finance.db"
  }
}
```

### Program.cs Service Registration
```csharp
// Database
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseSqlite(connectionString));

// Core Services
builder.Services.AddScoped<IIncomeService, IncomeService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IInvestmentService, InvestmentService>();
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();
builder.Services.AddScoped<ICalculationService, CalculationService>();
builder.Services.AddScoped<ICsvImportService, CsvImportService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ICategoryRuleService, CategoryRuleService>();

// Platform Services
builder.Services.AddSingleton<ITradevilleWebSocketService, TradevilleWebSocketService>();
builder.Services.AddSingleton<ITrading212Service, Trading212Service>();
builder.Services.AddScoped<IXTBService, XTBService>();
builder.Services.AddScoped<IRevolutService, RevolutService>();
builder.Services.AddScoped<IBcrStatementService, BcrStatementService>();
builder.Services.AddScoped<IBtStatementService, BtStatementService>();

// Exchange Rate Services
builder.Services.AddHttpClient<IBnrExchangeRateService, BnrExchangeRateService>();
builder.Services.AddSingleton<ICachedExchangeRateService, CachedExchangeRateService>();

// Background Services
builder.Services.AddHostedService<BnrExchangeRateSyncService>();
builder.Services.AddHostedService<RecurringTransactionSyncService>();

// UI Services
builder.Services.AddScoped<AppStateService>();
builder.Services.AddScoped<FinanceApiClient>();
```

---

## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2025 | Initial release with core features |
| 1.1 | 2025 | Added Trading212, Tradeville integrations |
| 1.2 | 2025 | Added XTB Excel import |
| 1.3 | 2026 | Added Revolut, BCR, BT bank imports |
| 1.4 | 2026 | Refactored CSV services with base class |
| 1.5 | 2026 | Added CategoryRules table for automatic categorization |
| 1.6 | 2026 | Merged bank import into Expenses popup, removed separate page |

---

*Generated: January 2026*
