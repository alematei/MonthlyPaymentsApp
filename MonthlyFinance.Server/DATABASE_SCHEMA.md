# Monthly Finance Database Schema

## Overview

This document describes the database schema for the Monthly Finance application. The application uses **SQLite** as the database engine with **Entity Framework Core** as the ORM.

## Entity Relationship Diagram

```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│                          MONTHLY FINANCE DATABASE SCHEMA                            │
│                                   (SQLite)                                          │
└─────────────────────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────┐          ┌─────────────────────────────┐
│         Incomes             │          │         Expenses            │
├─────────────────────────────┤          ├─────────────────────────────┤
│ PK  Id          INT         │          │ PK  Id          INT         │
│     Source      VARCHAR(100)│          │     Category    VARCHAR(100)│
│     Amount      DECIMAL(18,2)          │     Amount      DECIMAL(18,2)
│     Currency    VARCHAR(3)  │          │     Currency    VARCHAR(3)  │
│     Date        DATETIME    │          │     Date        DATETIME    │
│     Description TEXT NULL   │          │     Description TEXT NULL   │
│     IsRecurring BIT         │          │     IsRecurring BIT         │
│     Month       INT         │          │     IsMandatory BIT         │
│     Year        INT         │          │     Month       INT         │
├─────────────────────────────┤          │     Year        INT         │
│ IDX (Year, Month)           │          ├─────────────────────────────┤
└─────────────────────────────┘          │ IDX (Year, Month)           │
                                         └─────────────────────────────┘

┌─────────────────────────────┐          ┌─────────────────────────────┐
│       Investments           │          │      ExchangeRates          │
├─────────────────────────────┤          ├─────────────────────────────┤
│ PK  Id          INT         │          │ PK  Id          INT         │
│     Type        VARCHAR(50) │          │     FromCurrency VARCHAR(3) │
│     Name        VARCHAR(100)│          │     ToCurrency  VARCHAR(3)  │
│     Amount      DECIMAL(18,2)          │     Rate        DECIMAL(18,6)
│     Currency    VARCHAR(3)  │          │     Date        DATETIME    │
│     CurrentValue DECIMAL    │          ├─────────────────────────────┤
│     Date        DATETIME    │          │ IDX (Date)                  │
│     Description TEXT NULL   │          └─────────────────────────────┘
│     Month       INT         │
│     Year        INT         │
├─────────────────────────────┤
│ IDX (Year, Month)           │
└─────────────────────────────┘

┌─────────────────────────────┐          ┌─────────────────────────────┐
│     ExpenseCategories       │          │     IncomeCategories        │
├─────────────────────────────┤          ├─────────────────────────────┤
│ PK  Id          INT         │          │ PK  Id          INT         │
│     Name        VARCHAR(100)│          │     Name        VARCHAR(100)│
│     Description VARCHAR(255)│          │     Description VARCHAR(255)│
│     IsDefault   BIT         │          │     IsDefault   BIT         │
│     CreatedAt   DATETIME    │          │     CreatedAt   DATETIME    │
├─────────────────────────────┤          ├─────────────────────────────┤
│ UNQ (Name)                  │          │ UNQ (Name)                  │
└─────────────────────────────┘          └─────────────────────────────┘
```

## Tables

### Incomes

Stores income records for tracking revenue sources.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| Source | VARCHAR(100) | Required | Income source name |
| Amount | DECIMAL(18,2) | Required | Income amount |
| Currency | VARCHAR(3) | Default: "RON" | Currency code |
| Date | DATETIME | Required | Transaction date |
| Description | TEXT | Nullable | Optional description |
| IsRecurring | BIT | Required | Whether income repeats monthly |
| Month | INT | Required | Month of the record |
| Year | INT | Required | Year of the record |

**Indexes:** Composite index on (Year, Month)

---

### Expenses

Stores expense records for tracking spending.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| Category | VARCHAR(100) | Required | Expense category name |
| Amount | DECIMAL(18,2) | Required | Expense amount |
| Currency | VARCHAR(3) | Default: "RON" | Currency code |
| Date | DATETIME | Required | Transaction date |
| Description | TEXT | Nullable | Optional description |
| IsRecurring | BIT | Required | Whether expense repeats monthly |
| IsMandatory | BIT | Required | Whether expense is mandatory |
| Month | INT | Required | Month of the record |
| Year | INT | Required | Year of the record |

**Indexes:** Composite index on (Year, Month)

---

### Investments

Stores investment records for tracking portfolio.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| Type | VARCHAR(50) | Required | Investment type (ETF, Crypto, etc.) |
| Name | VARCHAR(100) | Required | Investment name/symbol |
| Amount | DECIMAL(18,2) | Required | Initial investment amount |
| Currency | VARCHAR(3) | Default: "RON" | Currency code |
| CurrentValue | DECIMAL(18,2) | Nullable | Current market value |
| Date | DATETIME | Required | Investment date |
| Description | TEXT | Nullable | Optional description |
| Month | INT | Required | Month of the record |
| Year | INT | Required | Year of the record |

**Indexes:** Composite index on (Year, Month)

---

### ExchangeRates

Stores currency exchange rates.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| FromCurrency | VARCHAR(3) | Required | Source currency code |
| ToCurrency | VARCHAR(3) | Default: "RON" | Target currency code |
| Rate | DECIMAL(18,6) | Required | Exchange rate |
| Date | DATETIME | Required | Rate date |

**Indexes:** Index on (Date)

---

### ExpenseCategories

Stores expense category definitions.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| Name | VARCHAR(100) | Required, Unique | Category name |
| Description | VARCHAR(255) | Nullable | Category description |
| IsDefault | BIT | Required | System default category flag |
| CreatedAt | DATETIME | Required | Creation timestamp |

**Indexes:** Unique index on (Name)

---

### IncomeCategories

Stores income category definitions.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | INT | PK, Auto-increment | Unique identifier |
| Name | VARCHAR(100) | Required, Unique | Category name |
| Description | VARCHAR(255) | Nullable | Category description |
| IsDefault | BIT | Required | System default category flag |
| CreatedAt | DATETIME | Required | Creation timestamp |

**Indexes:** Unique index on (Name)

---

## Non-Persisted Models

These models are used for API communication and calculations but are not stored in the database:

| Model | Purpose |
|-------|---------|
| MonthlyBalance | Calculated balance summary for a given month |
| BnrExchangeRates | BNR (National Bank of Romania) API response |
| BankStatementTemplate | CSV import template definitions |
| Tradeville Models | WebSocket API communication (Portfolio, Orders, Activity) |
| Trading212 Models | REST API communication |
| XTB Models | Excel import models |

## Seed Data

The database is seeded with default data on creation:

### Default Exchange Rates
- EUR/RON: 4.97
- USD/RON: 4.56
- GBP/RON: 5.82

### Default Expense Categories
Supermarket, Combustibil, Transport, Restaurant, Utilitati, Chirie, Sanatate, Farmacie, Cumparaturi Online, Asigurari, Telecomunicatii, Divertisment, Import

### Default Income Categories
Salariu, Freelance, Dividende, Investitii, Chirie, Bonus, Alte Venituri

## Notes

- **No Foreign Keys**: Tables are independent; Category is stored as a string in Expenses rather than as a foreign key reference
- **Currency Default**: All currency fields default to "RON" (Romanian Leu)
- **Period Indexing**: Financial tables (Incomes, Expenses, Investments) are indexed by (Year, Month) for efficient period-based queries
