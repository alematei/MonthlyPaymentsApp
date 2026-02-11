# CSV Import Service Documentation

## Overview

The CSV Import Service allows importing bank statements in CSV format and automatically converting them to expense records. It uses a template-based system that supports multiple bank formats.

## Architecture

```
┌─────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│  Expenses.razor │────>│ ImportController │────>│ CsvImportService│
│  (UI Dialog)    │     │  (API Endpoints) │     │  (Parser)       │
└─────────────────┘     └──────────────────┘     └─────────────────┘
                                                          │
                                                          v
                                                 ┌─────────────────┐
                                                 │ ExpenseService  │
                                                 │ (Database)      │
                                                 └─────────────────┘
```

## API Endpoints

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/import/templates` | GET | Get all available bank templates |
| `/api/import/templates/{id}` | GET | Get a specific template by ID |
| `/api/import/preview` | POST | Parse CSV and return preview (no database changes) |
| `/api/import/expenses` | POST | Parse and import expenses to database |

## Available Templates

### 1. Generic CSV (comma)
- **ID:** `generic`
- **Delimiter:** `,`
- **Date Format:** `yyyy-MM-dd`
- **Columns:** Date (0), Description (1), Amount (2)

### 2. Generic CSV (semicolon)
- **ID:** `generic-semicolon`
- **Delimiter:** `;`
- **Date Format:** `dd.MM.yyyy`
- **Decimal Separator:** `,`

### 3. BCR (Banca Comerciala Romana)
- **ID:** `bcr`
- **Delimiter:** `,`
- **Date Format:** `dd.MM.yyyy`
- **Columns:**
  - Date: Column 10 (Transaction completion date)
  - Description: Column 12 (Transaction's details)
  - Debit: Column 14 (expenses)
  - Credit: Column 15 (income)
  - Currency: Column 4

### 4. BT (Banca Transilvania)
- **ID:** `bt`
- **Delimiter:** `,`
- **Date Format:** `dd/MM/yyyy`
- **Skip Rows:** 18 (metadata before header)
- **Columns:**
  - Date: Column 0 (Data tranzactie)
  - Description: Column 4 (Descriere)
  - Debit: Column 5 (expenses)
  - Credit: Column 6 (income)

## Template Configuration

### BankStatementTemplate Properties

```csharp
public class BankStatementTemplate
{
    // Identification
    public string Id { get; set; }
    public string BankName { get; set; }
    public string Description { get; set; }

    // CSV Format
    public string Delimiter { get; set; } = ",";
    public string Encoding { get; set; } = "UTF-8";
    public int SkipRows { get; set; } = 0;
    public bool HasHeaderRow { get; set; } = true;

    // Column Mappings (0-based index or column name)
    public ColumnMapping DateColumn { get; set; }
    public ColumnMapping DescriptionColumn { get; set; }
    public ColumnMapping AmountColumn { get; set; }        // Single amount column
    public ColumnMapping? DebitColumn { get; set; }        // OR separate debit/credit
    public ColumnMapping? CreditColumn { get; set; }
    public ColumnMapping? CurrencyColumn { get; set; }

    // Parsing Options
    public string DateFormat { get; set; } = "yyyy-MM-dd";
    public string DecimalSeparator { get; set; } = ".";
    public string ThousandsSeparator { get; set; } = ",";
    public string DefaultCurrency { get; set; } = "RON";
    public bool NegativeAmountsAreExpenses { get; set; } = true;

    // Filtering & Categorization
    public TransactionFilter? Filter { get; set; }
    public List<CategoryRule> CategoryRules { get; set; }
}
```

### Column Mapping

Columns can be referenced by index (0-based) or by header name:

```csharp
// By index
DateColumn = new ColumnMapping { Index = 0 }

// By name (requires HasHeaderRow = true)
DateColumn = new ColumnMapping { Name = "Transaction Date" }
```

### Transaction Filter

```csharp
public class TransactionFilter
{
    public bool ExpensesOnly { get; set; } = true;
    public List<string> ExcludeDescriptions { get; set; } = new();
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
}
```

### Category Rules

Automatically assign categories based on description patterns:

```csharp
public class CategoryRule
{
    public string Pattern { get; set; }      // Text to match
    public bool IsRegex { get; set; }        // Use regex matching
    public string Category { get; set; }     // Category to assign
    public bool? IsMandatory { get; set; }   // Override mandatory flag
}
```

## Import Workflow

### Step 1: Select Template and Upload CSV File

1. User selects a bank format from the dropdown
2. User clicks the file input to browse and select a CSV file
3. The file is read and validated (max 10 MB, must be .csv extension)
4. Selected file name and size are displayed

### Step 2: Preview

The system parses the CSV and shows:
- Total rows found
- Number of transactions parsed
- Errors encountered
- Preview of first 10 transactions with auto-assigned categories

### Step 3: Import

User confirms and the system:
1. Creates expense records for each transaction
2. Assigns categories based on rules
3. Sets the transaction date and amount
4. Reports success/failure counts

## Adding a New Bank Template

To add a new bank template, edit `CsvImportService.cs` and add to the `InitializeTemplates()` method:

```csharp
["my-bank"] = new BankStatementTemplate
{
    Id = "my-bank",
    BankName = "My Bank Name",
    Description = "Description shown in dropdown",
    Delimiter = ",",
    HasHeaderRow = true,
    DateColumn = new ColumnMapping { Index = 0 },
    DescriptionColumn = new ColumnMapping { Index = 1 },
    AmountColumn = new ColumnMapping { Index = 2 },
    DateFormat = "dd.MM.yyyy",
    CategoryRules = new List<CategoryRule>
    {
        new() { Pattern = "PATTERN", Category = "Category Name" }
    }
}
```

## Template Category Rules

### BCR Template Categories

| Pattern | Category | Notes |
|---------|----------|-------|
| MEGAIMAGE, KAUFLAND, LIDL, etc. | Supermarket | |
| OMV, PETROM, MOL | Combustibil | |
| Bolt, UBER, STB, METROREX | Transport | |
| CATENA, FARM, SENSIBLU | Farmacie | |
| CLINICA, INFOSAN, REGINA MARIA | Sanatate | |
| eMAG, PayU, ALTEX | Cumparaturi Online | |
| RESTAURANT, ZEPELIN, MCDONALD | Restaurant | |
| Revolut | Transfer | |
| OMNIASIG, ALLIANZ, asigurare | Asigurari | Marked as mandatory |
| helpautism, donatie | Donatii | |

### BT Template Categories

| Pattern | Category | Notes |
|---------|----------|-------|
| MEGAIMAGE, KAUFLAND, LIDL, etc. | Supermarket | |
| OMV, PETROM, MOL | Combustibil | |
| Bolt, UBER, RYANAIR, WIZZ | Transport | |
| DIGI, ORANGE, VODAFONE | Telecomunicatii | Marked as mandatory |
| eMAG, PayU, ISTYLE | Cumparaturi Online | |
| BT LEASING, LEASING | Leasing / Leasing Auto | Marked as mandatory |
| DELIVERY SOLUTIONS, GLOVO, TAZZ | Livrare Mancare | |
| Pachet IZI | Servicii Bancare | Marked as mandatory |
| Comision, Taxa rapoarte | Comisioane Bancare | |
| Dividente, Plata OP, Plata Instant | Transfer | |
| BMW AUTO, SERVICE | Service Auto | |
| KAYA HOLISTIC | Wellness | |

## Error Handling

The service handles various error conditions:
- Invalid date formats (tries multiple fallback formats)
- Missing required columns
- Invalid amount values
- Malformed CSV rows

Errors are collected and reported without stopping the entire import.

## Files

| File | Description |
|------|-------------|
| `Models/BankStatementTemplate.cs` | Template and result models |
| `Services/ICsvImportService.cs` | Service interface |
| `Services/CsvImportService.cs` | Service implementation with templates |
| `Controllers/ImportController.cs` | API endpoints |
| `Services/FinanceApiClient.cs` | Client methods for Blazor UI |
| `Components/Pages/Expenses.razor` | Import dialog UI |
