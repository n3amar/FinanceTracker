namespace FinanceTracker.Models;

public enum IncomeFrequency { Weekly, BiWeekly, Monthly }

public class RecurringIncome
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Source { get; set; } = "";
    public decimal Amount { get; set; }
    public IncomeFrequency Frequency { get; set; } = IncomeFrequency.BiWeekly;
    public DateTime StartDate { get; set; } = DateTime.Today;
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}
