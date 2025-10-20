using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebAppProject.Models
{
    public class Payment
    {
        public int PaymentId { get; set; }

        [Required]
        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [Required]
        [Precision(18, 2)]
        public decimal Amount { get; set; }


        [Required]
        public int AccountingAccountId { get; set; }
        public virtual AccountingAccount AccountingAccount { get; set; }


        public int? SupplierId { get; set; }
        public virtual Supplier Supplier { get; set; }


        public int? TransactionId { get; set; }
        public virtual Transaction Transaction { get; set; }

        [StringLength(255)]
        public string Description { get; set; }
    }
}
