namespace WebAppProject.ViewModels
{
    public class AccountLedgerVm
    {
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public List<LedgerEntryVm> Entries { get; set; } = new List<LedgerEntryVm>();
        public decimal TotalDebit => Entries.Sum(e => e.Debit);
        public decimal TotalCredit => Entries.Sum(e => e.Credit);
        public decimal ClosingBalance => OpeningBalance + TotalDebit - TotalCredit;
    }
}
