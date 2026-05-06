namespace FinanceTracker.Models;

public class PaymentScheduleResult
{
    public List<PaycheckAllocation> Allocations { get; set; } = new();
    public decimal TotalBills { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal SurplusDeficit => TotalIncome - TotalBills;
    public decimal TotalSpendingForecast => Allocations.Sum(a => a.SpendingForecast);
    public decimal TotalForecastedNet => SurplusDeficit - TotalSpendingForecast;
    public bool HasInsufficientFunds { get; set; }
}

public class PaycheckAllocation
{
    public DateTime PaycheckDate { get; set; }
    public string PaycheckSource { get; set; } = "";
    public decimal PaycheckAmount { get; set; }
    public decimal CarryOver { get; set; }
    public List<BillAllocation> BillPayments { get; set; } = new();
    public List<BillAllocation> DeferredBills { get; set; } = new();
    public List<BillAllocation> CriticalBills { get; set; } = new();
    public decimal TotalAllocated { get; set; }
    public decimal LivingReserve { get; set; }
    public decimal Remaining { get; set; }
    public decimal SpendingForecast { get; set; }
    public int ForecastDays { get; set; }
    public decimal DailySpendingRate { get; set; }
    public decimal CarryForward => Math.Max(0, Remaining - SpendingForecast);
    public decimal AdjustedRemaining => Remaining - SpendingForecast;
}

public class BillAllocation
{
    public string OccurrenceKey { get; set; } = "";
    public string BillName { get; set; } = "";
    public string BillCategory { get; set; } = "";
    public decimal BillTotal { get; set; }
    public decimal AllocatedAmount { get; set; }
    public bool IsFullPayment { get; set; }
}
