using Microsoft.EntityFrameworkCore;

namespace WebAppProject.Models
{
    public class Payroll
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }


        [Precision(18, 2)]
        public decimal BasicPay { get; set; }

        [Precision(18, 2)]
        public decimal Allowances { get; set; }

        [Precision(18, 2)]
        public decimal Deductions { get; set; }
        public decimal NetPay => BasicPay + Allowances - Deductions;
        public DateTime PayDate { get; set; } = DateTime.Now;
    }
}
