using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    public class Sale
    {
        public int Id { get; set; }

        [Required]
        public DateTime Date { get; set; } = DateTime.Now;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountPaid { get; set; } = 0;

        public DateTime? DueDate { get; set; }

        public string PaymentMethod { get; set; } = "Cash";

        public ICollection<SaleItem> SaleItems { get; set; }

        public string? PayMongoReference { get; set; }

        public int? AccountsReceivableId { get; set; }

        [ForeignKey("AccountsReceivableId")]
        public AccountsReceivable? AccountsReceivable { get; set; }

        public string Status
        {
            get
            {
                if (AmountPaid >= TotalAmount) return "Paid";
                if (DueDate.HasValue && DueDate < DateTime.Now) return "Overdue";
                return "Unpaid";
            }
        }
    }
}
