using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebAppProject.Models
{
    public class JobPosition
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Title { get; set; }

        [StringLength(100)]
        public string Department { get; set; }

        [Precision(18, 2)]
        [Range(0, double.MaxValue)]
        public decimal SalaryGrade { get; set; }

        [StringLength(500)]
        public string Description { get; set; }
    }
}
