using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class TransactionController : Controller
    {
        
        private readonly AppDbContext _context;

        public TransactionController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search)
        {
            // ✅ Include related Sale for PayMongoReference
            var query = _context.Transactions
                .Include(t => t.Sale)
                .AsQueryable();

            // ✅ Optional search (matches Reference, Description, or PayMongoReference)
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(t =>
                    t.Reference.Contains(search) ||
                    t.Description.Contains(search) ||
                    (t.Sale != null && t.Sale.PayMongoReference.Contains(search))
                );
            }

            var transactions = await query
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            ViewBag.Search = search;
            return View(transactions);
        }
    }
}
