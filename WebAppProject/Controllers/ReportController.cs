using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.ViewModels;
using WebAppProject.ViewModels.Reports;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        private readonly AppDbContext _context;
        public ReportController(AppDbContext context)
        {
            _context = context;
        }

        // Sales Over Time
        public async Task<IActionResult> SalesOverTime(DateTime? startDate, DateTime? endDate)
        {
            var query = _context.Sales.AsQueryable();

            if (startDate.HasValue)
                query = query.Where(s => s.Date >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(s => s.Date <= endDate.Value);

            var data = await query
                .GroupBy(s => s.Date.Date)
                .Select(g => new SalesOverTimeVM
                {
                    Date = g.Key,
                    Total = g.Sum(s => s.TotalAmount)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            ViewBag.TotalSales = data.Sum(d => d.Total);
            return View(data);
        }

        // Top Products
        public async Task<IActionResult> TopProducts(int top = 10)
        {
            var data = await _context.SaleItems
                .Include(si => si.Product)
                .GroupBy(si => si.Product.Name)
                .Select(g => new TopProductVM
                {
                    Product = g.Key,
                    Quantity = g.Sum(si => si.Quantity)
                })
                .OrderByDescending(d => d.Quantity)
                .Take(top)
                .ToListAsync();

            return View(data);
        }

        // Inventory Levels
        public async Task<IActionResult> InventoryLevels()
        {
            var data = await _context.Products
                .Select(p => new InventoryLevelVM
                {
                    Name = p.Name,
                    Stock = p.Stock
                })
                .OrderBy(p => p.Stock)
                .ToListAsync();

            ViewBag.TotalProducts = data.Count;
            ViewBag.LowStock = data.Count(p => p.Stock < 10); // threshold
            return View(data);
        }

        // Profit & Loss (using Purchases instead of Expenses)
        public async Task<IActionResult> ProfitAndLoss(DateTime? startDate, DateTime? endDate)
        {
            var sales = _context.Sales.AsQueryable();
            var purchases = _context.Purchases.AsQueryable();

            if (startDate.HasValue)
            {
                sales = sales.Where(s => s.Date >= startDate.Value);
                purchases = purchases.Where(p => p.Date >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                sales = sales.Where(s => s.Date <= endDate.Value);
                purchases = purchases.Where(p => p.Date <= endDate.Value);
            }

            var totalSales = await sales.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
            var totalPurchases = await purchases.SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

            ViewBag.TotalSales = totalSales;
            ViewBag.TotalPurchases = totalPurchases;
            ViewBag.Profit = totalSales - totalPurchases;

            return View();
        }

        // Supplier Performance
        public async Task<IActionResult> SupplierPerformance()
        {
            var data = await _context.Purchases
                .Include(p => p.Supplier)
                .GroupBy(p => p.Supplier.Name)
                .Select(g => new
                {
                    Supplier = g.Key,
                    TotalPurchases = g.Count(),
                    TotalAmount = g.Sum(p => p.TotalAmount)
                })
                .OrderByDescending(s => s.TotalAmount)
                .ToListAsync();

            return View(data);
        }

        // Monthly Sales Comparison
        public async Task<IActionResult> MonthlySalesComparison()
        {
            var data = await _context.Sales
                .GroupBy(s => new { s.Date.Year, s.Date.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Sum(s => s.TotalAmount)
                })
                .OrderBy(g => g.Year).ThenBy(g => g.Month)
                .ToListAsync();

            return View(data);
        }

        // Expense Breakdown (actually Purchases by Supplier)
        public async Task<IActionResult> ExpenseBreakdown()
        {
            var data = await _context.Purchases
                .Include(p => p.Supplier)
                .GroupBy(p => p.Supplier.Name)
                .Select(g => new
                {
                    Supplier = g.Key,
                    Total = g.Sum(p => p.TotalAmount)
                })
                .ToListAsync();

            return View(data);
        }

        [Authorize]
        public async Task<IActionResult> Dashboard(DateTime? startDate, DateTime? endDate)
        {
            var vm = new ReportsDashboardVM
            {
                StartDate = startDate,
                EndDate = endDate
            };

            // Sales Over Time
            var salesQuery = _context.Sales.AsQueryable();
            if (startDate.HasValue) salesQuery = salesQuery.Where(s => s.Date >= startDate.Value);
            if (endDate.HasValue) salesQuery = salesQuery.Where(s => s.Date <= endDate.Value);

            vm.SalesOverTime = await salesQuery
                .GroupBy(s => s.Date.Date)
                .Select(g => new SalesOverTimeVM
                {
                    Date = g.Key,
                    Total = g.Sum(s => s.TotalAmount)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            vm.TotalSales = vm.SalesOverTime.Sum(d => d.Total);

            // Top Products
            vm.TopProducts = await _context.SaleItems
                .Include(si => si.Product)
                .GroupBy(si => si.Product.Name)
                .Select(g => new TopProductVM
                {
                    Product = g.Key,
                    Quantity = g.Sum(si => si.Quantity)
                })
                .OrderByDescending(d => d.Quantity)
                .Take(10)
                .ToListAsync();

            // Inventory Levels
            vm.InventoryLevels = await _context.Products
                .Select(p => new InventoryLevelVM
                {
                    Name = p.Name,
                    Stock = p.Stock
                })
                .OrderBy(p => p.Stock)
                .ToListAsync();

            vm.TotalProducts = vm.InventoryLevels.Count;
            vm.LowStockCount = vm.InventoryLevels.Count(p => p.Stock < 10);

            // Profit & Loss
            var purchasesQuery = _context.Purchases.AsQueryable();
            if (startDate.HasValue) purchasesQuery = purchasesQuery.Where(p => p.Date >= startDate.Value);
            if (endDate.HasValue) purchasesQuery = purchasesQuery.Where(p => p.Date <= endDate.Value);

            var totalPurchases = await purchasesQuery.SumAsync(p => (decimal?)p.TotalAmount) ?? 0;
            vm.TotalPurchases = totalPurchases;
            vm.Profit = vm.TotalSales - totalPurchases;

            // Supplier Performance
            vm.SupplierPerformance = await _context.Purchases
                .Include(p => p.Supplier)
                .GroupBy(p => p.Supplier.Name)
                .Select(g => new SupplierPerformanceVM
                {
                    Supplier = g.Key,
                    TotalPurchases = g.Count(),
                    TotalAmount = g.Sum(p => p.TotalAmount)
                })
                .OrderByDescending(s => s.TotalAmount)
                .ToListAsync();

            // Monthly Sales Comparison
            vm.MonthlySales = await _context.Sales
                .GroupBy(s => new { s.Date.Year, s.Date.Month })
                .Select(g => new MonthlySalesComparisonVM
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Sum(s => s.TotalAmount)
                })
                .OrderBy(g => g.Year).ThenBy(g => g.Month)
                .ToListAsync();

            // Expense Breakdown
            vm.ExpenseBreakdown = await _context.Purchases
                .Include(p => p.Supplier)
                .GroupBy(p => p.Supplier.Name)
                .Select(g => new ExpenseBreakdownVM
                {
                    Supplier = g.Key,
                    Total = g.Sum(p => p.TotalAmount)
                })
                .ToListAsync();

            return View(vm);
        }
    }
}
