using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class FinancialReportsController : Controller
    {
        private readonly AppDbContext _context;

        public FinancialReportsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Top 5 Products
            var topProducts = await _context.SaleItems
                .Include(si => si.Product)
                .GroupBy(si => si.Product.Name)
                .Select(g => new { Product = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Quantity)
                .Take(5)
                .ToListAsync();

            // Inventory Levels
            var inventoryLevels = await _context.Products
                .Select(p => new { p.Name, p.Stock })
                .ToListAsync();

            // KPIs
            var totalSales = await _context.Sales.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
            var totalPurchases = await _context.Purchases.SumAsync(p => (decimal?)p.TotalAmount) ?? 0;
            var totalPayments = await _context.Purchases.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;

            var netProfit = totalSales - totalPurchases;

            // Pass to View
            ViewBag.TopProducts = topProducts;
            ViewBag.InventoryLevels = inventoryLevels;
            ViewBag.TotalSales = totalSales;
            ViewBag.TotalPurchases = totalPurchases;
            ViewBag.TotalPayments = totalPayments;
            ViewBag.NetProfit = netProfit;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SalesChartData()
        {
            var monthlySales = await _context.Sales
                .GroupBy(s => new { s.Date.Year, s.Date.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    MonthName = System.Globalization.CultureInfo.CurrentCulture
                        .DateTimeFormat.GetMonthName(g.Key.Month),
                    Total = g.Sum(x => x.TotalAmount)
                })
                .OrderBy(g => g.Year)
                .ThenBy(g => g.Month)
                .ToListAsync();

            return Json(monthlySales);
        }

        // 🔹 Top Products Chart Data
        [HttpGet]
        public async Task<IActionResult> TopProductsChartData()
        {
            var topProducts = await _context.SaleItems
                .Include(si => si.Product)
                .GroupBy(si => si.Product.Name)
                .Select(g => new
                {
                    Product = g.Key,
                    Quantity = g.Sum(x => x.Quantity)
                })
                .OrderByDescending(x => x.Quantity)
                .Take(5)
                .ToListAsync();

            return Json(topProducts);
        }

        // 🔹 Inventory Levels Chart Data
        [HttpGet]
        public async Task<IActionResult> InventoryLevelsChartData()
        {
            var inventory = await _context.Products
                .Select(p => new
                {
                    p.Name,
                    p.Stock
                })
                .ToListAsync();

            return Json(inventory);
        }
    }
}
