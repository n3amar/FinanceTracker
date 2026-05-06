namespace FinanceTracker.Models;

public enum RecurrenceType { Monthly, BiWeekly, OneTime }
public enum BillPriority { High, Medium, Low }

public class Bill
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Other";
    public decimal MonthlyAmount { get; set; }    // amount per occurrence
    public RecurrenceType RecurrenceType { get; set; } = RecurrenceType.Monthly;

    // Monthly: day of month (1–31)
    public int DueDay { get; set; } = 1;

    // BiWeekly: anchor date — occurrences every 14 days from this date
    public DateTime? BiWeeklyStartDate { get; set; }

    // OneTime: explicit due date
    public DateTime? OneTimeDueDate { get; set; }

    // First month this bill should appear (null = always, for legacy data)
    public DateTime? StartDate { get; set; }

    public BillPriority Priority { get; set; } = BillPriority.Medium;
    public bool AllowPartialPayment { get; set; } = true;
    public string Notes { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<BillPayment> Payments { get; set; } = new();

    // Backward-compat: old data stored bool IsRecurring — setter migrates to RecurrenceType
    public bool IsRecurring
    {
        get => RecurrenceType != RecurrenceType.OneTime;
        set { if (!value && RecurrenceType == RecurrenceType.Monthly) RecurrenceType = RecurrenceType.OneTime; }
    }

    public DateTime GetDueDate(int month, int year)
    {
        if (RecurrenceType == RecurrenceType.OneTime && OneTimeDueDate.HasValue)
            return OneTimeDueDate.Value;
        var day = Math.Min(DueDay, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, day);
    }

    public IEnumerable<DateTime> GetOccurrencesInMonth(int month, int year)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = new DateTime(year, month, DateTime.DaysInMonth(year, month));

        if (StartDate.HasValue && monthStart < new DateTime(StartDate.Value.Year, StartDate.Value.Month, 1))
            yield break;

        switch (RecurrenceType)
        {
            case RecurrenceType.Monthly:
                yield return GetDueDate(month, year);
                break;

            case RecurrenceType.BiWeekly when BiWeeklyStartDate.HasValue:
                var cur = BiWeeklyStartDate.Value.Date;
                while (cur < monthStart) cur = cur.AddDays(14);
                while (cur <= monthEnd) { yield return cur; cur = cur.AddDays(14); }
                break;

            case RecurrenceType.OneTime when OneTimeDueDate.HasValue:
                if (OneTimeDueDate.Value.Month == month && OneTimeDueDate.Value.Year == year)
                    yield return OneTimeDueDate.Value;
                break;
        }
    }

    // Monthly payment helpers (keyed by month+year, no OccurrenceDate)
    public decimal GetPaidAmountForMonth(int month, int year)
        => Payments.Where(p => p.Month == month && p.Year == year && p.OccurrenceDate == null).Sum(p => p.Amount);

    public decimal GetRemainingForMonth(int month, int year)
        => Math.Max(0, MonthlyAmount - GetPaidAmountForMonth(month, year));

    public bool IsFullyPaidForMonth(int month, int year)
        => GetPaidAmountForMonth(month, year) >= MonthlyAmount;

    // BiWeekly payment helpers (keyed by occurrence date)
    public decimal GetPaidAmountForOccurrence(DateTime occurrenceDate)
        => Payments.Where(p => p.OccurrenceDate?.Date == occurrenceDate.Date).Sum(p => p.Amount);

    public decimal GetRemainingForOccurrence(DateTime occurrenceDate)
        => Math.Max(0, MonthlyAmount - GetPaidAmountForOccurrence(occurrenceDate));

    public bool IsFullyPaidForOccurrence(DateTime occurrenceDate)
        => GetPaidAmountForOccurrence(occurrenceDate) >= MonthlyAmount;

    public static readonly string[] Categories =
        ["Housing", "Utilities", "Insurance", "Subscriptions", "Loans", "Healthcare", "Other"];
}
