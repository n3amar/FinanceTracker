namespace FinanceTracker.Models;

public class Budget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Category { get; set; } = "";
    public decimal MonthlyLimit { get; set; }
}
