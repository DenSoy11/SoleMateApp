namespace WebAppProject.ViewModels
{
    public class FinancialReportVm
    {
        public DateTime AsOf { get; set; }
        public IncomeStatementVm? IncomeStatement { get; set; }
        public BalanceSheetVm? BalanceSheet { get; set; }
    }
}
