namespace FinanceTracker.Models;

/// <summary>
/// A single payable instance of a bill for a given month.
/// Monthly bills produce one per month; BiWeekly may produce two or three.
/// </summary>
public class BillOccurrence
{
    public required Bill Bill { get; init; }
    public DateTime DueDate { get; init; }

    public bool IsBiWeekly => Bill.RecurrenceType == RecurrenceType.BiWeekly;

    public decimal PaidAmount => IsBiWeekly
        ? Bill.GetPaidAmountForOccurrence(DueDate)
        : Bill.GetPaidAmountForMonth(DueDate.Month, DueDate.Year);

    public decimal Remaining => Math.Max(0, Bill.MonthlyAmount - PaidAmount);
    public bool IsFullyPaid => PaidAmount >= Bill.MonthlyAmount;

    // Stable key used for the pay-amount input dictionary
    public string Key => IsBiWeekly
        ? $"{Bill.Id}_{DueDate:yyyy-MM-dd}"
        : $"{Bill.Id}_{DueDate.Year}-{DueDate.Month}";
}
