using FinanceTracker.Models;

namespace FinanceTracker.Services;

public class PaymentStrategyService
{
    /// <summary>
    /// Builds a pay-in-full plan: each bill is paid entirely from the paycheck before its due date.
    /// Bills that can't be covered in full are deferred to the next paycheck instead of partially paid.
    /// </summary>
    public PaymentScheduleResult ComputePlan(
        List<Income> incomes,
        List<BillOccurrence> occurrences,
        decimal livingReservePerPaycheck,
        decimal dailySpendingRate,
        DateTime windowEnd,
        decimal initialBalance = 0)
    {
        var totalIncome = incomes.Sum(i => i.Amount);
        var totalBills = occurrences.Sum(o => o.Remaining);
        var sortedIncomes = incomes.OrderBy(i => i.Date).ToList();

        var result = new PaymentScheduleResult
        {
            TotalIncome = totalIncome,
            TotalBills = totalBills
        };

        // Track mutable remaining balance per bill occurrence
        var occStatus = occurrences
            .Select(o => new OccurrenceStatus(o))
            .OrderBy(s => (int)s.Occurrence.Bill.Priority)
            .ThenBy(s => s.DueDate)
            .ToList();

        // initialBalance is current cash on hand — may be negative (deficit)
        decimal carryOver = initialBalance;

        for (int i = 0; i < sortedIncomes.Count; i++)
        {
            var income = sortedIncomes[i];
            var nextDate = i < sortedIncomes.Count - 1
                ? sortedIncomes[i + 1].Date
                : windowEnd.AddDays(1);

            var alloc = new PaycheckAllocation
            {
                PaycheckDate = income.Date,
                PaycheckSource = income.Source,
                PaycheckAmount = income.Amount,
                CarryOver = carryOver
            };

            decimal available = income.Amount + carryOver;

            // Two-pass payment: High priority bills get first claim on all funds.
            // Medium/Low bills only receive what remains after High priority is satisfied.
            // This prevents earlier-due Medium/Low bills from starving a later-due High priority bill.
            decimal afterBills = available;

            var dueBills = occStatus
                .Where(s => s.DueDate < nextDate && s.Remaining > 0)
                .ToList();

            var highDue  = dueBills.Where(s => s.Occurrence.Bill.Priority == BillPriority.High).ToList();
            var otherDue = dueBills.Where(s => s.Occurrence.Bill.Priority != BillPriority.High).ToList();

            // Pass 1 — High priority
            foreach (var os in highDue)
            {
                var displayName = os.Occurrence.IsBiWeekly
                    ? $"{os.Occurrence.Bill.Name} ({os.DueDate:MMM d})"
                    : os.Occurrence.Bill.Name;

                if (os.Remaining <= afterBills)
                {
                    alloc.BillPayments.Add(new BillAllocation
                    {
                        OccurrenceKey = os.Occurrence.Key,
                        BillName = displayName,
                        BillCategory = os.Occurrence.Bill.Category,
                        BillTotal = os.Occurrence.Remaining,
                        AllocatedAmount = os.Remaining,
                        IsFullPayment = true
                    });
                    afterBills -= os.Remaining;
                    os.Remaining = 0;
                }
                else
                {
                    // Genuinely can't cover this even before spending on anything else — critical shortfall
                    alloc.CriticalBills.Add(new BillAllocation
                    {
                        OccurrenceKey = os.Occurrence.Key,
                        BillName = displayName,
                        BillCategory = os.Occurrence.Bill.Category,
                        BillTotal = os.Remaining,
                        AllocatedAmount = 0,
                        IsFullPayment = false
                    });
                }
            }

            // Pass 2 — Medium / Low priority (sorted by priority then due date within this group)
            foreach (var os in otherDue)
            {
                var displayName = os.Occurrence.IsBiWeekly
                    ? $"{os.Occurrence.Bill.Name} ({os.DueDate:MMM d})"
                    : os.Occurrence.Bill.Name;

                if (os.Remaining <= afterBills)
                {
                    alloc.BillPayments.Add(new BillAllocation
                    {
                        OccurrenceKey = os.Occurrence.Key,
                        BillName = displayName,
                        BillCategory = os.Occurrence.Bill.Category,
                        BillTotal = os.Occurrence.Remaining,
                        AllocatedAmount = os.Remaining,
                        IsFullPayment = true
                    });
                    afterBills -= os.Remaining;
                    os.Remaining = 0;
                }
                else
                {
                    alloc.DeferredBills.Add(new BillAllocation
                    {
                        OccurrenceKey = os.Occurrence.Key,
                        BillName = displayName,
                        BillCategory = os.Occurrence.Bill.Category,
                        BillTotal = os.Remaining,
                        AllocatedAmount = 0,
                        IsFullPayment = false
                    });
                }
            }

            alloc.TotalAllocated = alloc.BillPayments.Sum(bp => bp.AllocatedAmount);

            // Reserve comes out of what remains after bills
            decimal actualReserve = Math.Min(livingReservePerPaycheck, Math.Max(0, afterBills));
            alloc.LivingReserve = actualReserve;
            alloc.Remaining = Math.Max(0, afterBills - actualReserve);

            // Spending forecast: daily rate (last 7 days avg) × days until next paycheck
            if (dailySpendingRate > 0)
            {
                var days = Math.Max(1, (nextDate.Date - income.Date.Date).Days);
                alloc.ForecastDays = days;
                alloc.DailySpendingRate = dailySpendingRate;
                alloc.SpendingForecast = Math.Round(dailySpendingRate * days, 2);
            }

            carryOver = Math.Max(0, alloc.Remaining - alloc.SpendingForecast);
            result.Allocations.Add(alloc);
        }

        // Insufficient funds if any High priority bill couldn't be covered (critical) or any bill remains unpaid
        result.HasInsufficientFunds = result.Allocations.Any(a => a.CriticalBills.Any())
            || occStatus.Any(s => s.Remaining > 0);

        return result;
    }

    private class OccurrenceStatus(BillOccurrence occurrence)
    {
        public BillOccurrence Occurrence { get; } = occurrence;
        public DateTime DueDate { get; } = occurrence.DueDate;
        public decimal Remaining { get; set; } = occurrence.Remaining;
    }
}
