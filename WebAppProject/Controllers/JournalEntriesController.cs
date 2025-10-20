using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class JournalEntriesController : Controller
    {
        private readonly AppDbContext _context;

        public JournalEntriesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: JournalEntries
        public async Task<IActionResult> Index()
        {
            var entries = await _context.Transactions
                                        .Include(t => t.TransactionDetails)
                                        .ThenInclude(td => td.AccountingAccount)
                                        .ToListAsync();
            return View(entries);
        }

        // GET: JournalEntries/Create
        public IActionResult Create()
        {
            ViewBag.Accounts = _context.AccountingAccounts.ToList();
            var model = new Transaction
            {
                TransactionDetails = new List<TransactionDetail>
        {
            new TransactionDetail() // add one empty row by default
        }
            };
            return View(model);
        }

        // POST: JournalEntries/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Transaction transaction)
        {
            if (transaction.TransactionDetails == null || !transaction.TransactionDetails.Any())
            {
                ModelState.AddModelError("", "At least one debit/credit line is required.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(transaction);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Accounts = _context.AccountingAccounts.ToList();
            return View(transaction);
        }

        // GET: JournalEntries/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var transaction = await _context.Transactions
                                            .Include(t => t.TransactionDetails)
                                            .FirstOrDefaultAsync(t => t.TransactionId == id);
            if (transaction == null) return NotFound();

            ViewBag.Accounts = _context.AccountingAccounts.ToList();
            return View(transaction);
        }

        // POST: JournalEntries/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Transaction transaction)
        {
            if (id != transaction.TransactionId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    
                    var existing = await _context.Transactions
                                                 .Include(t => t.TransactionDetails)
                                                 .FirstOrDefaultAsync(t => t.TransactionId == id);

                    if (existing == null) return NotFound();

                    _context.TransactionDetails.RemoveRange(existing.TransactionDetails);
                    existing.TransactionDate = transaction.TransactionDate;
                    existing.Description = transaction.Description;
                    existing.Reference = transaction.Reference;
                    existing.TransactionDetails = transaction.TransactionDetails;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Transactions.Any(t => t.TransactionId == transaction.TransactionId))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Accounts = _context.AccountingAccounts.ToList();
            return View(transaction);
        }

        
        public async Task<IActionResult> Delete(int id)
        {
            var transaction = await _context.Transactions
                                            .Include(t => t.TransactionDetails)
                                            .ThenInclude(td => td.AccountingAccount)
                                            .FirstOrDefaultAsync(t => t.TransactionId == id);

            if (transaction == null) return NotFound();

            return View(transaction);
        }

        // POST: JournalEntries/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var transaction = await _context.Transactions
                                            .Include(t => t.TransactionDetails)
                                            .FirstOrDefaultAsync(t => t.TransactionId == id);

            if (transaction != null)
            {
                _context.TransactionDetails.RemoveRange(transaction.TransactionDetails);
                _context.Transactions.Remove(transaction);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
