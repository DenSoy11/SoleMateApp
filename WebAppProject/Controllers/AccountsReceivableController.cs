using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class AccountsReceivableController : Controller
    {
        private readonly AppDbContext _context;
        public AccountsReceivableController(AppDbContext context)
        {
            _context = context;
        }

        // Show only unpaid/partially paid sales
        public async Task<IActionResult> Index()
        {
            var receivables = await _context.Sales
                                            .Include(s => s.SaleItems)
                                            .ThenInclude(si => si.Product)
                                            .Where(s => s.TotalAmount > s.AmountPaid)
                                            .OrderBy(s => s.DueDate)
                                            .ToListAsync();

            return View(receivables);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int id, decimal paymentAmount)
        {
            var sale = await _context.Sales.FindAsync(id);
            if (sale == null)
                return NotFound();

            sale.AmountPaid += paymentAmount;
            if (sale.AmountPaid > sale.TotalAmount)
                sale.AmountPaid = sale.TotalAmount;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
