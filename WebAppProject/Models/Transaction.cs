using System.ComponentModel.DataAnnotations;


namespace WebAppProject.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }

        [Required]
        public DateTime TransactionDate { get; set; } = DateTime.Now;  // Date of the transaction

        [StringLength(255)]
        public string Description { get; set; } // e.g., "Sale #101" or "Supplier Payment"

        [StringLength(50)]
        public string Reference { get; set; }


        [StringLength(100)]
        public string? PayMongoReference { get; set; }

        public int? SaleId { get; set; }
        public virtual Sale Sale { get; set; }
        public virtual List<TransactionDetail> TransactionDetails { get; set; } = new List<TransactionDetail>();
    }
}
