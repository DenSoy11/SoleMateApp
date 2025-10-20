namespace WebAppProject.ViewModels
{
    public class TrialBalanceVm
    {
        public List<TrialBalanceRowVm> Rows { get; set; } = new List<TrialBalanceRowVm>();
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public bool IsBalanced => TotalDebit == TotalCredit;

        // UI state
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public bool NonZeroOnly { get; set; }
        public string? Search { get; set; }
    }
}
