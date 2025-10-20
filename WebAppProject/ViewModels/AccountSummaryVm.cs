namespace WebAppProject.ViewModels
{
    public class AccountSummaryVm
    {
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal Balance => TotalDebit - TotalCredit;
    }
}
