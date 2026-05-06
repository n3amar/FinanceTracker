using FinanceTracker.Models;

namespace FinanceTracker.Services;

public class FinanceService(LocalStorageService storage)
{
    private bool _loaded;
    public event Action? OnChanged;

    public List<Income> Incomes { get; private set; } = [];
    public List<Bill> Bills { get; private set; } = [];
    public List<Expense> Expenses { get; private set; } = [];
    public List<Budget> Budgets { get; private set; } = [];
    public List<RecurringIncome> RecurringIncomes { get; private set; } = [];
    public List<SpendingCategory> Categories { get; private set; } = [];

    private static readonly SpendingCategory[] DefaultCategories =
    [
        new() { Name = "Food & Dining",   Icon = "🍔" },
        new() { Name = "Transportation",  Icon = "🚗" },
        new() { Name = "Shopping",        Icon = "🛍️" },
        new() { Name = "Entertainment",   Icon = "🎮" },
        new() { Name = "Healthcare",      Icon = "💊" },
        new() { Name = "Personal Care",   Icon = "💅" },
        new() { Name = "Education",       Icon = "📚" },
        new() { Name = "Housing",         Icon = "🏠" },
        new() { Name = "Utilities",       Icon = "⚡" },
        new() { Name = "Other",           Icon = "💳" },
    ];

    public async Task ForceReloadAsync()
    {
        _loaded = false;
        await EnsureLoadedAsync();
        OnChanged?.Invoke();
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        Incomes = await storage.GetAsync<List<Income>>("ft_incomes") ?? [];
        Bills = await storage.GetAsync<List<Bill>>("ft_bills") ?? [];
        Expenses = await storage.GetAsync<List<Expense>>("ft_expenses") ?? [];
        Budgets = await storage.GetAsync<List<Budget>>("ft_budgets") ?? [];
        RecurringIncomes = await storage.GetAsync<List<RecurringIncome>>("ft_recurring_incomes") ?? [];
        var savedCats = await storage.GetAsync<List<SpendingCategory>>("ft_expense_categories");
        Categories = savedCats is { Count: > 0 }
            ? savedCats
            : DefaultCategories.Select(c => new SpendingCategory { Name = c.Name, Icon = c.Icon }).ToList();
        _loaded = true;
    }

    // ── Income ────────────────────────────────────────────────────────────────

    public async Task AddIncomeAsync(Income income)
    {
        Incomes.Add(income);
        await storage.SetAsync("ft_incomes", Incomes);
        OnChanged?.Invoke();
    }

    public async Task DeleteIncomeAsync(Guid id)
    {
        Incomes.RemoveAll(i => i.Id == id);
        await storage.SetAsync("ft_incomes", Incomes);
        OnChanged?.Invoke();
    }

    // ── Bills ─────────────────────────────────────────────────────────────────

    public async Task AddBillAsync(Bill bill)
    {
        Bills.Add(bill);
        await storage.SetAsync("ft_bills", Bills);
        OnChanged?.Invoke();
    }

    public async Task UpdateBillAsync(Bill bill)
    {
        var idx = Bills.FindIndex(b => b.Id == bill.Id);
        if (idx >= 0) Bills[idx] = bill;
        await storage.SetAsync("ft_bills", Bills);
        OnChanged?.Invoke();
    }

    public async Task DeleteBillAsync(Guid id)
    {
        Bills.RemoveAll(b => b.Id == id);
        await storage.SetAsync("ft_bills", Bills);
        OnChanged?.Invoke();
    }

    public async Task AddBillPaymentAsync(Guid billId, BillPayment payment)
    {
        var bill = Bills.FirstOrDefault(b => b.Id == billId);
        if (bill is null) return;
        bill.Payments.Add(payment);
        await storage.SetAsync("ft_bills", Bills);
        OnChanged?.Invoke();
    }

    public async Task DeleteBillPaymentAsync(Guid billId, Guid paymentId)
    {
        var bill = Bills.FirstOrDefault(b => b.Id == billId);
        if (bill is null) return;
        bill.Payments.RemoveAll(p => p.Id == paymentId);
        await storage.SetAsync("ft_bills", Bills);
        OnChanged?.Invoke();
    }

    // ── Expenses ──────────────────────────────────────────────────────────────

    public async Task AddExpenseAsync(Expense expense)
    {
        Expenses.Add(expense);
        await storage.SetAsync("ft_expenses", Expenses);
        OnChanged?.Invoke();
    }

    public async Task DeleteExpenseAsync(Guid id)
    {
        Expenses.RemoveAll(e => e.Id == id);
        await storage.SetAsync("ft_expenses", Expenses);
        OnChanged?.Invoke();
    }

    public async Task UpdateExpenseAsync(Expense expense)
    {
        var idx = Expenses.FindIndex(e => e.Id == expense.Id);
        if (idx >= 0) Expenses[idx] = expense;
        await storage.SetAsync("ft_expenses", Expenses);
        OnChanged?.Invoke();
    }

    // ── Budgets ───────────────────────────────────────────────────────────────

    public async Task SetBudgetAsync(string category, decimal limit)
    {
        var existing = Budgets.FirstOrDefault(b => b.Category == category);
        if (existing is not null)
            existing.MonthlyLimit = limit;
        else
            Budgets.Add(new Budget { Category = category, MonthlyLimit = limit });
        await storage.SetAsync("ft_budgets", Budgets);
        OnChanged?.Invoke();
    }

    public async Task DeleteBudgetAsync(string category)
    {
        Budgets.RemoveAll(b => b.Category == category);
        await storage.SetAsync("ft_budgets", Budgets);
        OnChanged?.Invoke();
    }

    // ── Categories ────────────────────────────────────────────────────────────

    public async Task AddCategoryAsync(SpendingCategory category)
    {
        Categories.Add(category);
        await storage.SetAsync("ft_expense_categories", Categories);
        OnChanged?.Invoke();
    }

    public async Task UpdateCategoryAsync(Guid id, string newName, string newIcon)
    {
        var cat = Categories.FirstOrDefault(c => c.Id == id);
        if (cat is null) return;
        var oldName = cat.Name;
        cat.Name = newName;
        cat.Icon = newIcon;
        if (oldName != newName)
        {
            foreach (var e in Expenses.Where(e => e.Category == oldName))
                e.Category = newName;
            await storage.SetAsync("ft_expenses", Expenses);
            var budget = Budgets.FirstOrDefault(b => b.Category == oldName);
            if (budget is not null)
            {
                budget.Category = newName;
                await storage.SetAsync("ft_budgets", Budgets);
            }
        }
        await storage.SetAsync("ft_expense_categories", Categories);
        OnChanged?.Invoke();
    }

    public async Task DeleteCategoryAsync(Guid id)
    {
        Categories.RemoveAll(c => c.Id == id);
        await storage.SetAsync("ft_expense_categories", Categories);
        OnChanged?.Invoke();
    }

    public async Task ResetCategoriesToDefaultAsync()
    {
        Categories = DefaultCategories.Select(c => new SpendingCategory { Name = c.Name, Icon = c.Icon }).ToList();
        await storage.SetAsync("ft_expense_categories", Categories);
        OnChanged?.Invoke();
    }

    // ── Recurring Income ──────────────────────────────────────────────────────

    public async Task AddRecurringIncomeAsync(RecurringIncome ri)
    {
        RecurringIncomes.Add(ri);
        await storage.SetAsync("ft_recurring_incomes", RecurringIncomes);
        OnChanged?.Invoke();
    }

    public async Task UpdateRecurringIncomeAsync(RecurringIncome ri)
    {
        var idx = RecurringIncomes.FindIndex(r => r.Id == ri.Id);
        if (idx >= 0) RecurringIncomes[idx] = ri;
        await storage.SetAsync("ft_recurring_incomes", RecurringIncomes);
        OnChanged?.Invoke();
    }

    public async Task DeleteRecurringIncomeAsync(Guid id)
    {
        RecurringIncomes.RemoveAll(r => r.Id == id);
        await storage.SetAsync("ft_recurring_incomes", RecurringIncomes);
        OnChanged?.Invoke();
    }

    public List<(RecurringIncome Schedule, DateTime Date)> GetUpcomingRecurringOccurrences(int lookAheadDays = 45)
    {
        var today = DateTime.Today;
        var end = today.AddDays(lookAheadDays);
        var result = new List<(RecurringIncome, DateTime)>();

        foreach (var ri in RecurringIncomes.Where(r => r.IsActive))
        {
            foreach (var date in GenerateRecurringDates(ri, today, end))
            {
                var alreadyLogged = Incomes.Any(i =>
                    string.Equals(i.Source, ri.Source, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs((i.Date.Date - date).TotalDays) <= 2);
                if (!alreadyLogged)
                    result.Add((ri, date));
            }
        }

        return result.OrderBy(x => x.Item2).ToList();
    }

    private static IEnumerable<DateTime> GenerateRecurringDates(RecurringIncome ri, DateTime from, DateTime to)
    {
        var date = ri.StartDate.Date;

        if (ri.Frequency == IncomeFrequency.Monthly)
        {
            if (date < from)
            {
                var months = (from.Year - date.Year) * 12 + from.Month - date.Month;
                date = date.AddMonths(Math.Max(0, months - 1));
            }
            while (date < from) date = date.AddMonths(1);
            while (date <= to) { yield return date; date = date.AddMonths(1); }
        }
        else
        {
            var step = ri.Frequency == IncomeFrequency.Weekly ? 7 : 14;
            if (date < from)
            {
                var skip = (int)(from - date).TotalDays / step;
                date = date.AddDays(skip * step);
            }
            while (date < from) date = date.AddDays(step);
            while (date <= to) { yield return date; date = date.AddDays(step); }
        }
    }

    // ── Calculations ──────────────────────────────────────────────────────────

    public List<BillOccurrence> GetOccurrencesForMonth(int month, int year)
        => Bills.Where(b => b.IsActive)
            .SelectMany(b => b.GetOccurrencesInMonth(month, year)
                .Select(date => new BillOccurrence { Bill = b, DueDate = date }))
            .OrderBy(o => o.DueDate)
            .ToList();

    public List<Bill> GetActiveBillsForMonth(int month, int year)
        => Bills.Where(b => b.IsActive && (b.IsRecurring ||
                (b.OneTimeDueDate.HasValue &&
                 b.OneTimeDueDate.Value.Month == month &&
                 b.OneTimeDueDate.Value.Year == year)))
            .ToList();

    public decimal GetTotalIncome(int month, int year)
        => Incomes.Where(i => i.Date.Month == month && i.Date.Year == year).Sum(i => i.Amount);

    public decimal GetReceivedIncome(int month, int year)
        => Incomes.Where(i => i.Date.Month == month && i.Date.Year == year && i.Date.Date <= DateTime.Today).Sum(i => i.Amount);

    public decimal GetTotalBillsOwed(int month, int year)
        => GetOccurrencesForMonth(month, year).Sum(o => o.Bill.MonthlyAmount);

    public decimal GetTotalBillsPaid(int month, int year)
        => Bills.Sum(b => b.Payments.Where(p => p.Month == month && p.Year == year).Sum(p => p.Amount));

    public decimal GetTotalExpenses(int month, int year)
        => Expenses.Where(e => e.Date.Month == month && e.Date.Year == year).Sum(e => e.Amount);

    public decimal GetCurrentBalance()
        => Incomes.Where(i => i.Date.Date <= DateTime.Today.AddDays(1)).Sum(i => i.Amount)
         + GetPastRecurringIncomeTotal()
         - Expenses.Where(e => e.Date.Date <= DateTime.Today).Sum(e => e.Amount)
         - Bills.SelectMany(b => b.Payments).Sum(p => p.Amount);

    private decimal GetPastRecurringIncomeTotal()
    {
        var today = DateTime.Today;
        var total = 0m;
        foreach (var ri in RecurringIncomes.Where(r => r.IsActive))
        {
            foreach (var date in GenerateRecurringDates(ri, ri.StartDate.Date, today))
            {
                var alreadyLogged = Incomes.Any(i =>
                    string.Equals(i.Source, ri.Source, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs((i.Date.Date - date).TotalDays) <= 2);
                if (!alreadyLogged)
                    total += ri.Amount;
            }
        }
        return total;
    }

    public decimal GetTotalPaymentsAllTime()
        => Bills.SelectMany(b => b.Payments).Sum(p => p.Amount);

    public decimal GetMonthlyNet(int month, int year)
        => GetReceivedIncome(month, year) - GetTotalBillsPaid(month, year) - GetTotalExpenses(month, year);

    public decimal GetAvailableAfterBills(int month, int year)
    {
        var balance = GetCurrentBalance();
        var unpaid = GetOccurrencesForMonth(month, year).Sum(o => o.Remaining);
        return balance - unpaid;
    }

    public (decimal Projected, decimal DailyRate, int DaysElapsed, int DaysInMonth) GetSpendingPaceProjection(int month, int year)
    {
        var total = GetTotalExpenses(month, year);
        var today = DateTime.Today;
        var daysInMonth = DateTime.DaysInMonth(year, month);
        if (today.Month != month || today.Year != year)
            return (total, 0, daysInMonth, daysInMonth);
        var daysElapsed = Math.Max(1, today.Day);
        var dailyRate = total / daysElapsed;
        return (Math.Round(dailyRate * daysInMonth, 2), Math.Round(dailyRate, 2), daysElapsed, daysInMonth);
    }

    public decimal GetDailySpendingForecast(int lookbackDays = 30)
    {
        var cutoff = DateTime.Today.AddDays(-lookbackDays);
        var recent = Expenses.Where(e => e.Date.Date >= cutoff && e.Date.Date <= DateTime.Today).ToList();
        if (!recent.Any()) return 0;
        var earliest = recent.Min(e => e.Date.Date);
        var actualDays = (DateTime.Today - earliest).Days + 1;
        // Use at least 7 days as denominator to avoid spikes from very limited data
        var divisor = Math.Max(actualDays, 7);
        return Math.Round(recent.Sum(e => e.Amount) / divisor, 2);
    }

public Dictionary<string, decimal> GetExpensesByCategory(int month, int year)
        => Expenses
            .Where(e => e.Date.Month == month && e.Date.Year == year)
            .GroupBy(e => e.Category)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

    public List<MonthlyTrend> GetMonthlyTrend(int months = 4)
    {
        var result = new List<MonthlyTrend>();
        var now = DateTime.Today;
        for (int i = months - 1; i >= 0; i--)
        {
            var d = now.AddMonths(-i);
            result.Add(new MonthlyTrend
            {
                Month = d.Month,
                Year = d.Year,
                Label = d.ToString("MMM yy"),
                Income = GetTotalIncome(d.Month, d.Year),
                Bills = GetTotalBillsOwed(d.Month, d.Year),
                Expenses = GetTotalExpenses(d.Month, d.Year)
            });
        }
        return result;
    }

    public List<UpcomingBill> GetUpcomingBills(int month, int year, int days = 14)
    {
        var cutoff = DateTime.Today.AddDays(days);
        return GetOccurrencesForMonth(month, year)
            .Where(o => !o.IsFullyPaid && o.DueDate.Date <= cutoff.Date)
            .Select(o => new UpcomingBill { Bill = o.Bill, DueDate = o.DueDate, Remaining = o.Remaining })
            .OrderBy(x => x.DueDate)
            .ToList();
    }

    public string BuildExportMarkdown(int month, int year)
    {
        var sb = new System.Text.StringBuilder();
        var monthName = new DateTime(year, month, 1).ToString("MMMM yyyy");
        var totalIncome = GetTotalIncome(month, year);
        var receivedIncome = GetReceivedIncome(month, year);
        var totalBills = GetTotalBillsOwed(month, year);
        var billsPaid = GetTotalBillsPaid(month, year);
        var allPaymentsAllTime = GetTotalPaymentsAllTime();
        var crossMonthPayments = allPaymentsAllTime - billsPaid;
        var totalExpenses = GetTotalExpenses(month, year);
        var allExpensesToDate = Expenses.Where(e => e.Date.Date <= DateTime.Today).Sum(e => e.Amount);
        var balance = GetCurrentBalance();
        var available = GetAvailableAfterBills(month, year);
        var byCategory = GetExpensesByCategory(month, year);
        var trend = GetMonthlyTrend(4);
        var occurrences = GetOccurrencesForMonth(month, year);
        var monthIncomes = Incomes.Where(i => i.Date.Month == month && i.Date.Year == year).OrderBy(i => i.Date).ToList();
        var monthExpenses = Expenses.Where(e => e.Date.Month == month && e.Date.Year == year).OrderBy(e => e.Date).ToList();

        sb.AppendLine($"# Finance Tracker — Data Export");
        sb.AppendLine($"**Generated:** {DateTime.Now:MMMM d, yyyy h:mm tt}");
        sb.AppendLine($"**Export Period:** {monthName}");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("## Current Financial Snapshot");
        sb.AppendLine();
        sb.AppendLine("| Metric | Amount |");
        sb.AppendLine("|--------|--------|");
        sb.AppendLine($"| Monthly Income ({monthName}) | {totalIncome:C} |");
        sb.AppendLine($"| &nbsp;&nbsp;↳ Received So Far | {receivedIncome:C} |");
        sb.AppendLine($"| &nbsp;&nbsp;↳ Still Incoming | {(totalIncome - receivedIncome):C} |");
        sb.AppendLine($"| Monthly Bills Owed | {totalBills:C} |");
        sb.AppendLine($"| &nbsp;&nbsp;↳ Paid This Month | {billsPaid:C} |");
        sb.AppendLine($"| &nbsp;&nbsp;↳ Remaining | {(totalBills - billsPaid):C} |");
        sb.AppendLine($"| Monthly Expenses | {totalExpenses:C} |");
        sb.AppendLine($"| Available After Remaining Bills | {available:C} |");
        sb.AppendLine();
        sb.AppendLine("### Balance Reconciliation (Running Total)");
        sb.AppendLine();
        sb.AppendLine("| | Amount |");
        sb.AppendLine("|---|--------|");
        sb.AppendLine($"| Income received to date | {receivedIncome:C} |");
        sb.AppendLine($"| − Expenses to date | ({allExpensesToDate:C}) |");
        sb.AppendLine($"| − Bills paid this month | ({billsPaid:C}) |");
        if (crossMonthPayments > 0)
            sb.AppendLine($"| − Payments toward other months | ({crossMonthPayments:C}) |");
        sb.AppendLine($"| **= Current Balance** | **{balance:C}** |");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        // Income
        sb.AppendLine($"## Income — {monthName}");
        sb.AppendLine();
        if (monthIncomes.Any())
        {
            sb.AppendLine("| Date | Source | Amount | Notes |");
            sb.AppendLine("|------|--------|--------|-------|");
            foreach (var inc in monthIncomes)
                sb.AppendLine($"| {inc.Date:MM/dd/yyyy} | {inc.Source} | {inc.Amount:C} | {inc.Notes} |");
        }
        else sb.AppendLine("*No income recorded for this month.*");
        sb.AppendLine();

        // All-time income summary
        if (Incomes.Count > monthIncomes.Count)
        {
            sb.AppendLine("### All-Time Income (Prior Months)");
            sb.AppendLine();
            sb.AppendLine("| Date | Source | Amount |");
            sb.AppendLine("|------|--------|--------|");
            foreach (var inc in Incomes.Where(i => !(i.Date.Month == month && i.Date.Year == year)).OrderByDescending(i => i.Date))
                sb.AppendLine($"| {inc.Date:MM/dd/yyyy} | {inc.Source} | {inc.Amount:C} |");
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine();

        // Bills
        sb.AppendLine("## Bills");
        sb.AppendLine();
        sb.AppendLine($"| Bill | Category | Per Occurrence | Due Date | Type | Paid | Remaining |");
        sb.AppendLine($"|------|----------|---------------|----------|------|------|-----------|");
        foreach (var occ in occurrences)
        {
            var typeLabel = occ.Bill.RecurrenceType switch
            {
                RecurrenceType.BiWeekly => "Bi-Weekly",
                RecurrenceType.OneTime => "One-Time",
                _ => "Monthly"
            };
            sb.AppendLine($"| {occ.Bill.Name} | {occ.Bill.Category} | {occ.Bill.MonthlyAmount:C} | {occ.DueDate:MM/dd} | {typeLabel} | {occ.PaidAmount:C} | {occ.Remaining:C} |");
        }
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        // Expenses
        sb.AppendLine($"## Daily Expenses — {monthName}");
        sb.AppendLine();
        if (monthExpenses.Any())
        {
            sb.AppendLine("| Date | Category | Description | Amount |");
            sb.AppendLine("|------|----------|-------------|--------|");
            foreach (var e in monthExpenses)
                sb.AppendLine($"| {e.Date:MM/dd/yyyy} | {e.Category} | {e.Description} | {e.Amount:C} |");
        }
        else sb.AppendLine("*No expenses recorded for this month.*");
        sb.AppendLine();

        // By category
        sb.AppendLine("### Spending by Category");
        sb.AppendLine();
        if (byCategory.Any())
        {
            sb.AppendLine("| Category | Amount | % of Total |");
            sb.AppendLine("|----------|--------|-----------|");
            foreach (var kv in byCategory.OrderByDescending(x => x.Value))
                sb.AppendLine($"| {kv.Key} | {kv.Value:C} | {(totalExpenses > 0 ? kv.Value / totalExpenses * 100 : 0):F1}% |");
        }
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        // Trend
        sb.AppendLine("## 4-Month Financial Trend");
        sb.AppendLine();
        sb.AppendLine("| Month | Income | Bills Owed | Expenses | Net (Income - Bills - Expenses) |");
        sb.AppendLine("|-------|--------|-----------|----------|--------------------------------|");
        foreach (var t in trend)
        {
            var net = t.Income - t.Bills - t.Expenses;
            sb.AppendLine($"| {t.Label} | {t.Income:C} | {t.Bills:C} | {t.Expenses:C} | {net:C} |");
        }
        sb.AppendLine();

        // Key metrics
        var avgIncome = trend.Where(t => t.Income > 0).Select(t => t.Income).DefaultIfEmpty(0).Average();
        var avgBills = trend.Where(t => t.Bills > 0).Select(t => t.Bills).DefaultIfEmpty(0).Average();
        var avgExpenses = trend.Where(t => t.Expenses > 0).Select(t => t.Expenses).DefaultIfEmpty(0).Average();
        var largestCat = byCategory.OrderByDescending(x => x.Value).FirstOrDefault();

        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("## Key Metrics");
        sb.AppendLine();
        sb.AppendLine($"- **Avg monthly income (last 4 mo):** {avgIncome:C}");
        sb.AppendLine($"- **Avg monthly bills:** {avgBills:C}");
        sb.AppendLine($"- **Avg monthly discretionary spending:** {avgExpenses:C}");
        sb.AppendLine($"- **Bills-to-income ratio:** {(totalIncome > 0 ? totalBills / totalIncome * 100 : 0):F1}%");
        sb.AppendLine($"- **Spending-to-income ratio:** {(totalIncome > 0 ? totalExpenses / totalIncome * 100 : 0):F1}%");
        sb.AppendLine($"- **Largest expense category:** {(largestCat.Key ?? "N/A")} ({largestCat.Value:C})");
        sb.AppendLine($"- **Recurring bills count:** {Bills.Count(b => b.IsActive && b.IsRecurring)}");
        sb.AppendLine($"- **Total income entries tracked:** {Incomes.Count}");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("> *Paste this file into Claude Code and ask for personalized financial insights, a spending analysis, or a savings plan.*");

        return sb.ToString();
    }
}

public class MonthlyTrend
{
    public int Month { get; set; }
    public int Year { get; set; }
    public string Label { get; set; } = "";
    public decimal Income { get; set; }
    public decimal Bills { get; set; }
    public decimal Expenses { get; set; }
}

public class UpcomingBill
{
    public Bill Bill { get; set; } = null!;
    public DateTime DueDate { get; set; }
    public decimal Remaining { get; set; }
}
