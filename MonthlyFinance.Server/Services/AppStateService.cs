namespace MonthlyFinance.Server.Services;

public class AppStateService
{
    public int SelectedMonth { get; private set; } = DateTime.Now.Month;
    public int SelectedYear { get; private set; } = DateTime.Now.Year;
    public int[] Years { get; } = { 2023, 2024, 2025, 2026 };
    public string[] Months { get; } = { "Ianuarie", "Februarie", "Martie", "Aprilie", "Mai", "Iunie",
                                         "Iulie", "August", "Septembrie", "Octombrie", "Noiembrie", "Decembrie" };

    public event Action? OnChange;

    public void SetMonth(int month)
    {
        SelectedMonth = month;
        NotifyStateChanged();
    }

    public void SetYear(int year)
    {
        SelectedYear = year;
        NotifyStateChanged();
    }

    public DateTime GetSelectedDate()
    {
        var day = Math.Min(DateTime.Now.Day, DateTime.DaysInMonth(SelectedYear, SelectedMonth));
        return new DateTime(SelectedYear, SelectedMonth, day);
    }

    public string GetMonthName() => Months[SelectedMonth - 1];

    private void NotifyStateChanged() => OnChange?.Invoke();
}
