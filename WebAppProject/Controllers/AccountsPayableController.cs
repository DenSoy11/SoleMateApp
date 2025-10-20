using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class AccountsPayableController : Controller
    {
        private readonly AppDbContext _context;
        public AccountsPayableController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var accounts = await _context.Suppliers
                .Select(s => new AccountPayable
                {
                    SupplierId = s.Id,
                    SupplierName = s.Name,
                    Contact = s.ContactNumber,
                    TotalPurchases = _context.Purchases
                        .Where(p => p.SupplierId == s.Id)
                        .Sum(p => (decimal?)p.TotalAmount) ?? 0,
                    AmountPaid = _context.Purchases
                        .Where(p => p.SupplierId == s.Id)
                        .Sum(p => (decimal?)p.AmountPaid) ?? 0
                })
                .ToListAsync();

            foreach (var acc in accounts)
            {
                acc.Balance = acc.TotalPurchases - acc.AmountPaid;
                acc.Status = acc.Balance > 0 ? "Unpaid" : "Paid";
            }

            return View(accounts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int id, decimal paymentAmount)
        {
            var purchases = await _context.Purchases
                .Where(p => p.SupplierId == id && p.AmountPaid < p.TotalAmount)
                .OrderBy(p => p.Date) // oldest first
                .ToListAsync();

            if (!purchases.Any()) return NotFound();

            decimal remainingPayment = paymentAmount;

            foreach (var purchase in purchases)
            {
                var balance = purchase.TotalAmount - purchase.AmountPaid;
                if (remainingPayment <= 0) break;

                if (remainingPayment >= balance)
                {
                    // Pay off this purchase fully
                    purchase.AmountPaid = purchase.TotalAmount;
                    remainingPayment -= balance;
                }
                else
                {
                    // Partial payment
                    purchase.AmountPaid += remainingPayment;
                    remainingPayment = 0;
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
