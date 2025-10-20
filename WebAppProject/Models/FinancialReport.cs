using System.ComponentModel.DataAnnotations;

namespace WebAppProject.Models
{
    public class FinancialReport
    {
        public int FinancialReportId { get; set; }

        [Required]
        public DateTime ReportDate { get; set; } = DateTime.Now;

        [Required, StringLength(50)]
        public string ReportType { get; set; } // e.g., "Trial Balance", "Income Statement", "Balance Sheet"

        [Required]
        public string DataJson { get; set; } // Store report data in JSON format

        [StringLength(255)]
        public string Description { get; set; }
    }
}
