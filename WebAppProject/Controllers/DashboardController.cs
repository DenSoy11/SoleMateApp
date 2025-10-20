using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(DateTime? startDate, DateTime? endDate, decimal? minPrice, decimal? maxPrice)
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var yearStart = new DateTime(today.Year, 1, 1);

            // Save filters to ViewBag for the view
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.MinPrice = minPrice ?? 0;
            ViewBag.MaxPrice = maxPrice ?? 0;

            // Filtered sales query
            var salesQuery = _context.Sales.AsQueryable();

            if (startDate.HasValue)
                salesQuery = salesQuery.Where(s => s.Date >= startDate.Value);

            if (endDate.HasValue)
                salesQuery = salesQuery.Where(s => s.Date <= endDate.Value);

            if (minPrice.HasValue)
                salesQuery = salesQuery.Where(s => s.TotalAmount >= minPrice.Value);

            if (maxPrice.HasValue && maxPrice.Value > 0)
                salesQuery = salesQuery.Where(s => s.TotalAmount <= maxPrice.Value);

            // Aggregates
            ViewBag.SalesToday = salesQuery.Where(s => s.Date.Date == today).Sum(s => (decimal?)s.TotalAmount) ?? 0;
            ViewBag.SalesMonth = salesQuery.Where(s => s.Date >= monthStart).Sum(s => (decimal?)s.TotalAmount) ?? 0;
            ViewBag.SalesYTD = salesQuery.Where(s => s.Date >= yearStart).Sum(s => (decimal?)s.TotalAmount) ?? 0;
            ViewBag.GrossRevenue = salesQuery.Sum(s => (decimal?)s.TotalAmount) ?? 0;

            var costOfGoods = _context.SaleItems
                .Include(si => si.Product)
                .Where(si => salesQuery.Select(s => s.Id).Contains(si.SaleId))
                .Sum(si => (decimal?)(si.Quantity * si.Product.Cost)) ?? 0;

            ViewBag.NetProfit = ViewBag.GrossRevenue - costOfGoods;

            // Inventory Value
            ViewBag.InventoryValue = _context.Products.Sum(p => (decimal?)(p.Stock * p.Cost)) ?? 0;

            // Top Products
            ViewBag.TopProducts = _context.SaleItems
                .Include(si => si.Product)
                .Where(si => salesQuery.Select(s => s.Id).Contains(si.SaleId))
                .GroupBy(si => si.Product.Name)
                .Select(g => new { ProductName = g.Key, TotalQuantity = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(5)
                .ToList();

            // Low stock, receivables/payables, and sales trend remain unchanged
            ViewBag.LowStockCount = _context.Products.Count(p => p.Stock <= p.ReorderLevel);

            ViewBag.Receivables = _context.TransactionDetails
                .Where(td => td.AccountingAccount.AccountType == "Asset" && td.AccountingAccount.AccountName == "Accounts Receivable")
                .Sum(td => (decimal?)(td.Debit - td.Credit)) ?? 0;

            ViewBag.Payables = _context.TransactionDetails
                .Where(td => td.AccountingAccount.AccountType == "Liability" && td.AccountingAccount.AccountName == "Accounts Payable")
                .Sum(td => (decimal?)(td.Credit - td.Debit)) ?? 0;

            ViewBag.SalesTrend = salesQuery
                .Where(s => s.Date >= today.AddDays(-6))
                .GroupBy(s => s.Date.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(x => x.TotalAmount) })
                .OrderBy(g => g.Date)
                .ToList();

            return View();
        }

    }
}
