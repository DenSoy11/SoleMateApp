using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace WebAppProject.Models
{
    public class TransactionDetail
    {
        public int TransactionDetailId { get; set; }

        [Required]
        public int TransactionId { get; set; }
        public virtual Transaction Transaction { get; set; }

        [Required]
        public int AccountingAccountId { get; set; } // Use AccountingAccount
        public virtual AccountingAccount AccountingAccount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Debit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Credit { get; set; }
    }
}
