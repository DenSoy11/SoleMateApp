using WebAppProject.ViewModels.Reports;

namespace WebAppProject.ViewModels
{
    public class ReportsDashboardVM
    {
        public List<SalesOverTimeVM> SalesOverTime { get; set; } = new();
        public decimal TotalSales { get; set; }

        public List<TopProductVM> TopProducts { get; set; } = new();

        public List<InventoryLevelVM> InventoryLevels { get; set; } = new();
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }

        public decimal TotalPurchases { get; set; }
        public decimal Profit { get; set; }

        public List<SupplierPerformanceVM> SupplierPerformance { get; set; } = new();

        public List<MonthlySalesComparisonVM> MonthlySales { get; set; } = new();

        public List<ExpenseBreakdownVM> ExpenseBreakdown { get; set; } = new();

        // Optional: filter fields
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
