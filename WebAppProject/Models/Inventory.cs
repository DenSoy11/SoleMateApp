using System.ComponentModel.DataAnnotations;

namespace WebAppProject.Models
{
    public class Inventory
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }   // Foreign key to Product

        public Product Product { get; set; } // Navigation property

        [Required]
        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }    // Quantity available

        [Required]
        [StringLength(50)]
        public string TransactionType { get; set; } // "In" or "Out"

        [Required]
        public DateTime Date { get; set; } = DateTime.Now;
    }
}
