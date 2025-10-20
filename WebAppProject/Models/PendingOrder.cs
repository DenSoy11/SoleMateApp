using System.ComponentModel.DataAnnotations;

namespace WebAppProject.Models
{
    public class PendingOrder
    {
        public int Id { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required, EmailAddress]
        public string CustomerEmail { get; set; }

        [Required]
        public string CartJson { get; set; } // Stores cart as JSON

        public DateTime DatePlaced { get; set; } = DateTime.Now;

        public bool IsApproved { get; set; } = false;

        public string? PayMongoReference { get; set; }

        public bool IsPaid { get; set; } = false;
    }
}
