namespace WebAppProject.ViewModels
{
    public class AccountPayable
    {
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public string Contact { get; set; }
        public decimal TotalPurchases { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; }
    }
}
