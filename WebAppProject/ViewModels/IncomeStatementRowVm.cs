namespace WebAppProject.ViewModels
{
    public class IncomeStatementRowVm
    {
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class IncomeStatementVm
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public List<IncomeStatementRowVm> Revenues { get; set; } = new();
        public List<IncomeStatementRowVm> Expenses { get; set; } = new();
        public decimal TotalRevenue => Revenues.Sum(r => r.Amount);
        public decimal TotalExpenses => Expenses.Sum(r => r.Amount);
        public decimal NetIncome => TotalRevenue - TotalExpenses;
    }

    public class BalanceSheetRowVm
    {
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class BalanceSheetVm
    {
        public DateTime AsOf { get; set; }
        public List<BalanceSheetRowVm> Assets { get; set; } = new();
        public List<BalanceSheetRowVm> Liabilities { get; set; } = new();
        public List<BalanceSheetRowVm> Equity { get; set; } = new();

        public decimal TotalAssets => Assets.Sum(a => a.Amount);
        public decimal TotalLiabilities => Liabilities.Sum(l => l.Amount);
        public decimal TotalEquity => Equity.Sum(e => e.Amount);
        public decimal LiabilitiesPlusEquity => TotalLiabilities + TotalEquity;
    }
}
