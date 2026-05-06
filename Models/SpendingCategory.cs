namespace FinanceTracker.Models;

public class SpendingCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "💳";
}
