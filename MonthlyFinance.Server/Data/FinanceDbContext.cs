using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Data;

public class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Income> Incomes { get; set; }
    public DbSet<Expense> Expenses { get; set; }
    public DbSet<Investment> Investments { get; set; }
    public DbSet<ExchangeRate> ExchangeRates { get; set; }
    public DbSet<ExpenseCategory> ExpenseCategories { get; set; }
    public DbSet<IncomeCategory> IncomeCategories { get; set; }
    public DbSet<CategoryRuleEntity> CategoryRules { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Income>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RonAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ExchangeRate).HasColumnType("decimal(18,6)");
            entity.Property(e => e.Source).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("RON");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsReceived).HasDefaultValue(false);
            entity.HasIndex(e => new { e.Year, e.Month });
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RonAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ExchangeRate).HasColumnType("decimal(18,6)");
            entity.Property(e => e.Category).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("RON");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsPaid).HasDefaultValue(false);
            entity.HasIndex(e => new { e.Year, e.Month });
        });

        modelBuilder.Entity<Investment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.CurrentValue).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RonAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RonCurrentValue).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ProfitAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RonProfitAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ProfitPercentage).HasColumnType("decimal(18,4)");
            entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("RON");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.HasIndex(e => e.OnPlatform);
        });

        modelBuilder.Entity<ExchangeRate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Rate).HasColumnType("decimal(18,6)");
            entity.Property(e => e.FromCurrency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ToCurrency).HasMaxLength(3).HasDefaultValue("RON");
            entity.HasIndex(e => e.Date);
        });

        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<IncomeCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<CategoryRuleEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Pattern).HasMaxLength(500).IsRequired();
            entity.Property(e => e.BankSource).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Priority).HasDefaultValue(0);
            entity.Property(e => e.MatchCount).HasDefaultValue(0);

            // Relationship to ExpenseCategory
            entity.HasOne(e => e.Category)
                .WithMany()
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index for faster pattern lookups
            entity.HasIndex(e => e.Pattern);
            entity.HasIndex(e => e.BankSource);
            entity.HasIndex(e => new { e.IsActive, e.Priority });
        });

        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        // Use fixed date for seed data to avoid migration issues
        var seedDate = new DateTime(2025, 1, 1);

        modelBuilder.Entity<ExchangeRate>().HasData(
            new ExchangeRate { Id = 1, FromCurrency = "EUR", ToCurrency = "RON", Rate = 4.97m, Date = seedDate },
            new ExchangeRate { Id = 2, FromCurrency = "USD", ToCurrency = "RON", Rate = 4.56m, Date = seedDate },
            new ExchangeRate { Id = 3, FromCurrency = "GBP", ToCurrency = "RON", Rate = 5.82m, Date = seedDate }
        );

        modelBuilder.Entity<Income>().HasData(
            new Income { Id = 1, Source = "Salariu", Amount = 8000, Currency = "RON", RonAmount = 8000, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = true, IsReceived = false },
            new Income { Id = 2, Source = "Freelance", Amount = 2000, Currency = "RON", RonAmount = 2000, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = false, IsReceived = true, PaymentDate = seedDate }
        );

        modelBuilder.Entity<Expense>().HasData(
            new Expense { Id = 1, Category = "Chirie", Amount = 2500, Currency = "RON", RonAmount = 2500, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = true, IsMandatory = true, IsPaid = false },
            new Expense { Id = 2, Category = "Utilități", Amount = 500, Currency = "RON", RonAmount = 500, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = true, IsMandatory = true, IsPaid = false },
            new Expense { Id = 3, Category = "Mâncare", Amount = 1500, Currency = "RON", RonAmount = 1500, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = true, IsMandatory = true, IsPaid = false },
            new Expense { Id = 4, Category = "Entertainment", Amount = 800, Currency = "RON", RonAmount = 800, ExchangeRate = 1, Date = seedDate, Month = 1, Year = 2025, IsRecurring = false, IsMandatory = false, IsPaid = true, PaymentDate = seedDate }
        );

        modelBuilder.Entity<Investment>().HasData(
            new Investment { Id = 1, Type = "ETF", Name = "VWCE", Amount = 1000, CurrentValue = 1050, Currency = "EUR", OnPlatform = Enums.PlatformaInvestitie.XTB, RonAmount = 4970, RonCurrentValue = 5218.50m, ProfitAmount = 50, RonProfitAmount = 248.50m, ProfitPercentage = 5m, LastSyncDate = seedDate },
            new Investment { Id = 2, Type = "Crypto", Name = "Bitcoin", Amount = 500, CurrentValue = 550, Currency = "USD", OnPlatform = Enums.PlatformaInvestitie.Revolut, RonAmount = 2280, RonCurrentValue = 2508, ProfitAmount = 50, RonProfitAmount = 228, ProfitPercentage = 10m, LastSyncDate = seedDate }
        );

        // Seed Expense Categories
        modelBuilder.Entity<ExpenseCategory>().HasData(
            new ExpenseCategory { Id = 1, Name = "Supermarket", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 2, Name = "Combustibil", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 3, Name = "Transport", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 4, Name = "Restaurant", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 5, Name = "Utilitati", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 6, Name = "Chirie", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 7, Name = "Sanatate", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 8, Name = "Farmacie", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 9, Name = "Cumparaturi Online", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 10, Name = "Asigurari", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 11, Name = "Telecomunicatii", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 12, Name = "Divertisment", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 13, Name = "Import", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 14, Name = "Parcare", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 15, Name = "Transfer", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 16, Name = "Donatii", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 17, Name = "Livrare Mancare", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 18, Name = "Leasing", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 19, Name = "Servicii Bancare", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 20, Name = "Comisioane Bancare", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 21, Name = "Service Auto", IsDefault = true, CreatedAt = seedDate },
            new ExpenseCategory { Id = 22, Name = "Wellness", IsDefault = true, CreatedAt = seedDate }
        );

        // Seed Category Rules (from BCR and BT hardcoded rules)
        modelBuilder.Entity<CategoryRuleEntity>().HasData(
            // Supermarket
            new CategoryRuleEntity { Id = 1, Pattern = "MEGAIMAGE", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 2, Pattern = "KAUFLAND", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 3, Pattern = "LIDL", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 4, Pattern = "CARREFOUR", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 5, Pattern = "AUCHAN", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 6, Pattern = "PENNY", CategoryId = 1, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 7, Pattern = "PROFI", CategoryId = 1, IsActive = true, CreatedAt = seedDate },

            // Combustibil
            new CategoryRuleEntity { Id = 8, Pattern = "OMV", CategoryId = 2, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 9, Pattern = "PETROM", CategoryId = 2, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 10, Pattern = "MOL", CategoryId = 2, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 11, Pattern = "ROMPETROL", CategoryId = 2, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 12, Pattern = "LUKOIL", CategoryId = 2, IsActive = true, CreatedAt = seedDate },

            // Transport
            new CategoryRuleEntity { Id = 13, Pattern = "Bolt", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 14, Pattern = "UBER", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 15, Pattern = "STB", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 16, Pattern = "METROREX", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 17, Pattern = "TICKETNET", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 18, Pattern = "RYANAIR", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 19, Pattern = "WIZZ", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 20, Pattern = "TAROM", CategoryId = 3, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 21, Pattern = "CFR", CategoryId = 3, IsActive = true, CreatedAt = seedDate },

            // Parcare
            new CategoryRuleEntity { Id = 22, Pattern = "PARCHEZINS", CategoryId = 14, IsActive = true, CreatedAt = seedDate },

            // Farmacie
            new CategoryRuleEntity { Id = 23, Pattern = "CATENA", CategoryId = 8, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 24, Pattern = "FARM", CategoryId = 8, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 25, Pattern = "SENSIBLU", CategoryId = 8, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 26, Pattern = "DONA", CategoryId = 8, IsActive = true, CreatedAt = seedDate },

            // Sanatate
            new CategoryRuleEntity { Id = 27, Pattern = "CLINICA", CategoryId = 7, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 28, Pattern = "INFOSAN", CategoryId = 7, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 29, Pattern = "REGINA MARIA", CategoryId = 7, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 30, Pattern = "MEDLIFE", CategoryId = 7, IsActive = true, CreatedAt = seedDate },

            // Cumparaturi Online
            new CategoryRuleEntity { Id = 31, Pattern = "eMAG", CategoryId = 9, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 32, Pattern = "PayU", CategoryId = 9, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 33, Pattern = "ALTEX", CategoryId = 9, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 34, Pattern = "EMAG", CategoryId = 9, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 35, Pattern = "ISTYLE", CategoryId = 9, IsActive = true, CreatedAt = seedDate },

            // Restaurant
            new CategoryRuleEntity { Id = 36, Pattern = "RESTAURANT", CategoryId = 4, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 37, Pattern = "ZEPELIN", CategoryId = 4, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 38, Pattern = "MCDONALD", CategoryId = 4, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 39, Pattern = "KFC", CategoryId = 4, IsActive = true, CreatedAt = seedDate },

            // Transfer
            new CategoryRuleEntity { Id = 40, Pattern = "Revolut", CategoryId = 15, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 41, Pattern = "Transfer", CategoryId = 15, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 42, Pattern = "Dividente", CategoryId = 15, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 43, Pattern = "Plata OP", CategoryId = 15, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 44, Pattern = "Plata Instant", CategoryId = 15, IsActive = true, CreatedAt = seedDate },

            // Asigurari (IsMandatory)
            new CategoryRuleEntity { Id = 45, Pattern = "OMNIASIG", CategoryId = 10, IsMandatory = true, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 46, Pattern = "ALLIANZ", CategoryId = 10, IsMandatory = true, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 47, Pattern = "asigurare", CategoryId = 10, IsMandatory = true, IsActive = true, CreatedAt = seedDate },

            // Donatii
            new CategoryRuleEntity { Id = 48, Pattern = "helpautism", CategoryId = 16, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 49, Pattern = "donatie", CategoryId = 16, IsActive = true, CreatedAt = seedDate },

            // Telecomunicatii (IsMandatory)
            new CategoryRuleEntity { Id = 50, Pattern = "DIGI", CategoryId = 11, IsMandatory = true, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 51, Pattern = "ORANGE", CategoryId = 11, IsMandatory = true, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 52, Pattern = "VODAFONE", CategoryId = 11, IsMandatory = true, IsActive = true, CreatedAt = seedDate },

            // Leasing (IsMandatory)
            new CategoryRuleEntity { Id = 53, Pattern = "LEASING", CategoryId = 18, IsMandatory = true, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 54, Pattern = "BT LEASING", CategoryId = 18, IsMandatory = true, Priority = 10, IsActive = true, CreatedAt = seedDate },

            // Livrare Mancare
            new CategoryRuleEntity { Id = 55, Pattern = "DELIVERY SOLUTIONS", CategoryId = 17, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 56, Pattern = "GLOVO", CategoryId = 17, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 57, Pattern = "TAZZ", CategoryId = 17, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 58, Pattern = "FOODPANDA", CategoryId = 17, IsActive = true, CreatedAt = seedDate },

            // Servicii Bancare (IsMandatory)
            new CategoryRuleEntity { Id = 59, Pattern = "Pachet IZI", CategoryId = 19, IsMandatory = true, IsActive = true, CreatedAt = seedDate },

            // Comisioane Bancare
            new CategoryRuleEntity { Id = 60, Pattern = "Comision", CategoryId = 20, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 61, Pattern = "Taxa rapoarte", CategoryId = 20, IsActive = true, CreatedAt = seedDate },

            // Service Auto
            new CategoryRuleEntity { Id = 62, Pattern = "BMW AUTO", CategoryId = 21, IsActive = true, CreatedAt = seedDate },
            new CategoryRuleEntity { Id = 63, Pattern = "SERVICE", CategoryId = 21, IsActive = true, CreatedAt = seedDate },

            // Wellness
            new CategoryRuleEntity { Id = 64, Pattern = "KAYA HOLISTIC", CategoryId = 22, IsActive = true, CreatedAt = seedDate }
        );

        // Seed Income Categories
        modelBuilder.Entity<IncomeCategory>().HasData(
            new IncomeCategory { Id = 1, Name = "Salariu", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 2, Name = "Freelance", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 3, Name = "Dividende", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 4, Name = "Investitii", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 5, Name = "Chirie", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 6, Name = "Bonus", IsDefault = true, CreatedAt = seedDate },
            new IncomeCategory { Id = 7, Name = "Alte Venituri", IsDefault = true, CreatedAt = seedDate }
        );
    }
}
