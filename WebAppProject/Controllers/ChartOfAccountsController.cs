using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class ChartOfAccountsController : Controller
    {
        private readonly AppDbContext _context;
        public ChartOfAccountsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var accounts = await _context.AccountingAccounts
                                         .Include(a => a.ParentAccount)
                                         .ToListAsync();
            return View(accounts);
        }

        public IActionResult Create()
        {
            ViewBag.Parents = _context.AccountingAccounts.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccountingAccount account)
        {
            if (ModelState.IsValid)
            {
                _context.Add(account);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Parents = _context.AccountingAccounts.ToList();
            return View(account);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var account = await _context.AccountingAccounts.FindAsync(id);
            if (account == null) return NotFound();

            ViewBag.Parents = _context.AccountingAccounts.ToList();
            return View(account);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AccountingAccount account)
        {
            if (ModelState.IsValid)
            {
                _context.Update(account);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Parents = _context.AccountingAccounts.ToList();
            return View(account);
        }

        // GET: ChartOfAccounts/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var account = await _context.AccountingAccounts
                .Include(a => a.ParentAccount)
                .FirstOrDefaultAsync(a => a.AccountingAccountId == id);

            if (account == null) return NotFound();

            return View(account);
        }

        // POST: ChartOfAccounts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var account = await _context.AccountingAccounts.FindAsync(id);
            if (account != null)
            {
                _context.AccountingAccounts.Remove(account);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}