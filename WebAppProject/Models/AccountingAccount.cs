using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    public class AccountingAccount
    {
        public int AccountingAccountId { get; set; }

        [Required, StringLength(20)]
        public string AccountCode { get; set; } // e.g., 1010, 4010

        [Required, StringLength(100)]
        public string AccountName { get; set; } // e.g., Cash, Sales Revenue

        [Required, StringLength(50)]
        public string AccountType { get; set; } // Asset, Liability, Revenue, Expense, Equity

        public int? ParentAccountId { get; set; }
        [ForeignKey("ParentAccountId")]
        public virtual AccountingAccount ParentAccount { get; set; }

        public virtual ICollection<TransactionDetail> TransactionDetails { get; set; }
    }
}
