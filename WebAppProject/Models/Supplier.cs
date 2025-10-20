using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    public class Supplier
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; }

        [Required, StringLength(200)]
        public string Address { get; set; }

        [Required, StringLength(20)]
        [Phone]
        public string ContactNumber { get; set; }

        public ICollection<Purchase> Purchases { get; set; }

        // ERP-style computed fields
        [NotMapped]
        public decimal TotalPurchases => Purchases?.Sum(p => p.TotalAmount) ?? 0;

        

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountPaid { get; set; } = 0;

        [NotMapped]
        public decimal Balance => TotalPurchases - AmountPaid;

        [NotMapped]
        public string Status
        {
            get
            {
                if (Balance <= 0) return "Paid";
                return "Unpaid";
            }
        }
    }
}
