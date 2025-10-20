using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    
    public enum ReceivableStatus
    {
        Unpaid,
        Partial,
        Paid
    }

    [Table("AccountsReceivables")] 
    public class AccountsReceivable
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Customer name is required.")]
        [StringLength(100, ErrorMessage = "Customer name cannot exceed 100 characters.")]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; } = string.Empty; 

        

        [Required(ErrorMessage = "Invoice number is required.")]
        [StringLength(50, ErrorMessage = "Invoice number cannot exceed 50 characters.")]
        [Display(Name = "Invoice Number")]
        public string InvoiceNumber { get; set; } = string.Empty; // New: Unique invoice ID

        [Required(ErrorMessage = "Amount is required.")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        [Display(Name = "Invoice Amount", Prompt = "$0.00")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Invoice date is required.")]
        [Display(Name = "Invoice Date")]
        public DateTime InvoiceDate { get; set; } = DateTime.Now; // Default to today

        [Display(Name = "Due Date")]
        public DateTime? DueDate { get; set; } // Optional; can auto-calculate in controller (e.g., InvoiceDate + 30 days)

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue, ErrorMessage = "Amount paid cannot be negative.")]
        [Display(Name = "Amount Paid", Prompt = "$0.00")]
        public decimal AmountPaid { get; set; } = 0m; // Default to 0

        [Display(Name = "Status")]
        public ReceivableStatus Status { get; set; } = ReceivableStatus.Unpaid; // Now uses enum

        // Optional: Foreign key to SalesOrder for ERP integration (links to sales/inventory)
        // [ForeignKey("SalesOrder")]
        // public int? SalesOrderId { get; set; }
        // [Display(Name = "Sales Order")]
        // public virtual SalesOrder? SalesOrder { get; set; } // Navigation property

        [StringLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; } // New: For additional context (e.g., disputes)

        // Computed property for balance (outstanding amount) - useful for reports/views
        [Display(Name = "Balance")]
        public decimal Balance => Amount - AmountPaid;

        // Optional: Method to check if overdue (for use in views or queries)
        public bool IsOverdue => Status != ReceivableStatus.Paid && DueDate.HasValue && DueDate.Value < DateTime.Now;
    }





    public class AccountsPayable
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string SupplierName { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public DateTime BillDate { get; set; }

        public DateTime? DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountPaid { get; set; } = 0;

        public string Status { get; set; } = "Unpaid"; // or "Paid" / "Partial"
    }
}
