using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    public class AccountPayController : Controller
    {
        private readonly AppDbContext _context;

        public AccountPayController(AppDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var payables = await _context.AccountsPayables.ToListAsync();
            return View(payables);
        }

        // GET: AccountsPayable/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var ap = await _context.AccountsPayables.FirstOrDefaultAsync(m => m.Id == id);
            if (ap == null) return NotFound();

            return View(ap);
        }

        // GET: AccountsPayable/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: AccountsPayable/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccountsPayable ap)
        {
            if (ModelState.IsValid)
            {
                if (ap.AmountPaid >= ap.Amount)
                    ap.Status = "Paid";
                else if (ap.AmountPaid > 0)
                    ap.Status = "Partial";
                else
                    ap.Status = "Unpaid";

                _context.Add(ap);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(ap);
        }

        // GET: AccountsPayable/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ap = await _context.AccountsPayables.FindAsync(id);
            if (ap == null) return NotFound();

            return View(ap);
        }

        // POST: AccountsPayable/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AccountsPayable ap)
        {
            if (id != ap.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    if (ap.AmountPaid >= ap.Amount)
                        ap.Status = "Paid";
                    else if (ap.AmountPaid > 0)
                        ap.Status = "Partial";
                    else
                        ap.Status = "Unpaid";

                    _context.Update(ap);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.AccountsPayables.Any(e => e.Id == ap.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(ap);
        }

        // GET: AccountsPayable/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var ap = await _context.AccountsPayables.FirstOrDefaultAsync(m => m.Id == id);
            if (ap == null) return NotFound();

            return View(ap);
        }

        // POST: AccountsPayable/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ap = await _context.AccountsPayables.FindAsync(id);
            if (ap != null)
            {
                _context.AccountsPayables.Remove(ap);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
    
