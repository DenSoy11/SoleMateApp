using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } // e.g. Nike Air Max

        [Required]
        [StringLength(50)]
        public string SKU { get; set; } // Stock Keeping Unit

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; } // Buying price

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; } // Selling price

        
        public int Stock { get; set; }

        [Range(0, int.MaxValue)]
        public int ReorderLevel { get; set; }

        [StringLength(50)]
        public string Size { get; set; } // e.g. 8, 9, 10

        [StringLength(50)]
        public string Color { get; set; } // e.g. Red, White

        [StringLength(100)]
        public string Brand { get; set; } // e.g. Nike, Adidas
    }
}
