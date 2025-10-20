using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class GeneralLedgerController : Controller
    {
        private readonly AppDbContext _context;
        public GeneralLedgerController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, int? accountId)
        {
            var query = _context.Transactions
                                .Include(t => t.TransactionDetails)
                                .ThenInclude(td => td.AccountingAccount)
                                .AsQueryable();

            
            if (startDate.HasValue)
                query = query.Where(t => t.TransactionDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.TransactionDate <= endDate.Value);

            
            if (accountId.HasValue)
                query = query.Where(t => t.TransactionDetails.Any(td => td.AccountingAccountId == accountId.Value));

            
            ViewBag.Accounts = await _context.AccountingAccounts.ToListAsync();

            var transactions = await query
                                    .OrderBy(t => t.TransactionDate)
                                    .ToListAsync();

            return View(transactions);
        }
    }
}
