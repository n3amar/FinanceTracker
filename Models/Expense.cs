namespace FinanceTracker.Models;

public class Expense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public decimal Amount { get; set; }
    public string Category { get; set; } = "Other";
    public string Description { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public string Notes { get; set; } = "";
}
