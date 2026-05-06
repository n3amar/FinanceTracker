namespace FinanceTracker.Models;

public class BillPayment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BillId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidDate { get; set; } = DateTime.Today;
    public int Month { get; set; }
    public int Year { get; set; }
    // Set for BiWeekly occurrences to distinguish each payment within a month
    public DateTime? OccurrenceDate { get; set; }
    public string Notes { get; set; } = "";
}
